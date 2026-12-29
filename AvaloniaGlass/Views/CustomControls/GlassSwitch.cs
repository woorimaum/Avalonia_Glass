using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;

using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Features.Rendering;
using AvaloniaGlass.Support.Helpers;
using AvaloniaGlass.Views.AttachedProperties;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>손잡이가 유리 방울로 부풀어 건너가는 스위치. 눌러도 되고 끌어도 된다.</summary>
    public sealed class GlassSwitch : ToggleButton, ICustomHitTest
    {
        public static readonly StyledProperty<Color> AccentProperty =
            AvaloniaProperty.Register<GlassSwitch, Color>(nameof(Accent), Color.FromRgb(48, 209, 88));

        private const double Unit = 28.0 / 60;
        private const double TrackWidth = 137;
        private const double TrackHeight = 60;
        private const double KnobInset = 4.5;
        private const double LensScale = 1.55;
        private const double DragThreshold = 3;

        // 이만큼 남았으면 아직 건너가는 중이라고 보고 부푼 채로 둔다.
        private const double TravelMargin = 0.08;

        // DIP/초. 이보다 빠르게 던지면 절반을 넘지 않았어도 그쪽으로 간다.
        private const double FlickSpeed = 110;

        private static readonly Size KnobSize = new(81, 51);
        private static readonly SpringSpec TravelSpring = new(15, 0.7);

        private readonly GlassPainter _painter;
        private readonly FrameLoop _loop;
        private readonly Spring _press = new();
        private readonly Spring _position = new();
        private double _pressedX;
        private double _dragPosition;
        private double _pressedPosition;
        private bool _isHeld;
        private bool _isDragging;

        static GlassSwitch()
        {
            ClipToBoundsProperty.OverrideDefaultValue<GlassSwitch>(false);
            AffectsRender<GlassSwitch>(AccentProperty);
        }

        public GlassSwitch()
        {
            _painter = new GlassPainter(this);
            _loop = new FrameLoop(this, Step);
            Cursor = new Cursor(StandardCursorType.Hand);
            ActualThemeVariantChanged += (_, _) => InvalidateVisual();
            AttachedToVisualTree += (_, _) => _position.SnapTo(IsChecked == true ? 1 : 0);
        }

        public Color Accent
        {
            get { return GetValue(AccentProperty); }
            set { SetValue(AccentProperty, value); }
        }

        private static double TravelDistance
        {
            get { return (TrackWidth - KnobSize.Width - KnobInset * 2) * Unit; }
        }

        public bool HitTest(Point point)
        {
            return new Rect(Bounds.Size).Contains(point);
        }

        public override void Render(DrawingContext context)
        {
            double position = _position.Value;
            var track = new Rect(0, (Bounds.Height - TrackHeight * Unit) / 2, TrackWidth * Unit, TrackHeight * Unit);
            Color color = ThemeResource.Mix(ThemeResource.GetColor(this, "SliderTrackColor"), Accent, position);
            context.DrawRectangle(new SolidColorBrush(color), null, new RoundedRect(track, track.Height / 2));

            double knobX = (KnobInset + KnobSize.Width / 2) * Unit + position * TravelDistance;
            GlassLens lens = ThumbLens.Create(_press.Value, KnobSize, KnobSize * LensScale, 0.66, 26, Unit, new Point(knobX, track.Center.Y));
            _painter.Draw(context, lens with { Surface = GlassScene.GetSurface(this) });
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(TrackWidth * Unit, TrackHeight * Unit);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsCheckedProperty)
            {
                _loop.Wake();
            }
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                return;
            }

            _isHeld = true;
            _isDragging = false;
            _pressedX = e.GetPosition(this).X;
            _pressedPosition = _position.Value;
            _loop.Wake();
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (!_isHeld)
            {
                return;
            }

            double moved = e.GetPosition(this).X - _pressedX;
            _isDragging |= Math.Abs(moved) > DragThreshold;
            _dragPosition = Curve.Saturate(_pressedPosition + moved / TravelDistance);
            _loop.Wake();
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            // 끌었다면 뗀 자리가 답이다. 이어지는 클릭은 OnClick 에서 무시한다.
            if (_isHeld && _isDragging)
            {
                double speed = _position.Velocity * TravelDistance;
                bool isOn = Math.Abs(speed) > FlickSpeed ? speed > 0 : _dragPosition > 0.5;
                SetCurrentValue(IsCheckedProperty, isOn);
            }

            _isHeld = false;
            base.OnPointerReleased(e);
            _isDragging = false;
            _loop.Wake();
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            _isHeld = false;
            _isDragging = false;
            _loop.Wake();
        }

        protected override void OnClick()
        {
            if (!_isDragging)
            {
                base.OnClick();
            }
        }

        private bool Step(double deltaSeconds)
        {
            bool isFollowing = _isHeld && _isDragging;
            double goal = isFollowing ? _dragPosition : IsChecked == true ? 1 : 0;
            bool isTravelling = Math.Abs(_position.Value - goal) > TravelMargin;
            bool isMoving = _position.Step(goal, isFollowing ? Springs.Drag : TravelSpring, deltaSeconds);
            isMoving |= _press.Step(_isHeld || isTravelling ? 1 : 0, Springs.Press, deltaSeconds);
            return isMoving;
        }
    }
}
