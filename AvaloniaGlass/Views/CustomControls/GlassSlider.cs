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
    /// <summary>쥐면 손잡이가 투명한 렌즈로 부풀어 트랙의 색을 휘는 슬라이더.</summary>
    public sealed class GlassSlider : RangeBase, ICustomHitTest
    {
        private const double TrackHeight = 12;
        private const double Unit = TrackHeight / 32;
        private const double EdgePull = 0.44;
        private const double StretchLimit = 0.04;

        private static readonly Size RestSize = new(132, 68);
        private static readonly Size HeldSize = new(245, 120);
        private static readonly SpringSpec ValueSpring = new(30, 1);

        private readonly GlassPainter _painter;
        private readonly FrameLoop _loop;
        private readonly Spring _press = new();
        private readonly Spring _ratio = new();
        private bool _isHeld;
        private double _grabOffset;

        static GlassSlider()
        {
            ClipToBoundsProperty.OverrideDefaultValue<GlassSlider>(false);
            FocusableProperty.OverrideDefaultValue<GlassSlider>(true);
        }

        public GlassSlider()
        {
            _painter = new GlassPainter(this);
            _loop = new FrameLoop(this, Step);
            Cursor = new Cursor(StandardCursorType.Hand);
            ActualThemeVariantChanged += (_, _) => InvalidateVisual();
            AttachedToVisualTree += (_, _) => _ratio.SnapTo(GoalRatio());
        }

        public bool HitTest(Point point)
        {
            return new Rect(Bounds.Size).Inflate(6).Contains(point);
        }

        public override void Render(DrawingContext context)
        {
            double middle = Bounds.Height / 2;
            double thumbX = ThumbCenter(_ratio.Value);
            var track = new Rect(0, middle - TrackHeight / 2, Bounds.Width, TrackHeight);
            var filled = new Rect(track.X, track.Y, Math.Clamp(thumbX, 0, Bounds.Width), track.Height);
            context.DrawRectangle(ThemeResource.GetBrush(this, "SliderTrackColor"), null, new RoundedRect(track, TrackHeight / 2));
            context.DrawRectangle(ThemeResource.GetBrush(this, "AccentColor"), null, new RoundedRect(filled, TrackHeight / 2));

            double stretch = Math.Clamp(_ratio.Velocity * 0.03, -StretchLimit, StretchLimit);
            double wide = 1 + Math.Abs(stretch);
            var held = new Size(HeldSize.Width * wide, HeldSize.Height / wide);
            GlassLens lens = ThumbLens.Create(_press.Value, RestSize, held, 1, 37, Unit, new Point(thumbX, middle));
            _painter.Draw(context, lens with { Surface = GlassScene.GetSurface(this) });
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? 220 : availableSize.Width;
            return new Size(width, RestSize.Height * Unit + 4);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == ValueProperty || change.Property == MinimumProperty || change.Property == MaximumProperty)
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

            // 손잡이를 쥐면 쥔 자리를 지키고, 트랙을 누르면 그 자리로 온다.
            double pointerX = e.GetPosition(this).X;
            double offset = pointerX - ThumbCenter(_ratio.Value);
            _grabOffset = Math.Abs(offset) <= RestSize.Width * Unit / 2 ? offset : 0;
            _isHeld = true;
            e.Pointer.Capture(this);
            e.Handled = true;
            SetFromPointer(pointerX);
            _loop.Wake();
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (_isHeld)
            {
                SetFromPointer(e.GetPosition(this).X);
            }
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            Release();
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            Release();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            double direction = e.Key switch
            {
                Key.Right or Key.Up => 1,
                Key.Left or Key.Down => -1,
                _ => 0
            };
            if (direction != 0)
            {
                Value += direction * SmallChange;
                e.Handled = true;
            }
        }

        private void Release()
        {
            _isHeld = false;
            _loop.Wake();
        }

        private void SetFromPointer(double pointerX)
        {
            double inset = ThumbInset();
            double ratio = Curve.Saturate((pointerX - _grabOffset - inset) / Math.Max(Bounds.Width - inset * 2, 1));
            Value = Curve.Lerp(Minimum, Maximum, ratio);
        }

        private double GoalRatio()
        {
            return Maximum > Minimum ? (Value - Minimum) / (Maximum - Minimum) : 0;
        }

        /// <summary>손잡이 중심이 트랙 끝에서 멈추는 거리. 렌즈가 커지면 끝을 조금 넘어선다.</summary>
        private double ThumbInset()
        {
            double pressed = Curve.Saturate(_press.Value);
            return Curve.Lerp(RestSize.Width, HeldSize.Width, pressed) / 2 * Unit * (1 - EdgePull * pressed);
        }

        private double ThumbCenter(double ratio)
        {
            return Curve.Lerp(ThumbInset(), Bounds.Width - ThumbInset(), ratio);
        }

        private bool Step(double deltaSeconds)
        {
            bool isMoving = _press.Step(_isHeld ? 1 : 0, Springs.Press, deltaSeconds);
            isMoving |= _ratio.Step(GoalRatio(), ValueSpring, deltaSeconds);
            return isMoving;
        }
    }
}
