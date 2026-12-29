using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;

using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Features.Rendering;
using AvaloniaGlass.Support.Helpers;
using AvaloniaGlass.Views.AttachedProperties;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>선택 표시가 유리 렌즈가 되어 글자 위를 미끄러지는 탭. 표시를 잡아끌 수도 있다.</summary>
    public sealed class GlassTabs : Control, ICustomHitTest
    {
        public static readonly StyledProperty<IReadOnlyList<string>> ItemsProperty =
            AvaloniaProperty.Register<GlassTabs, IReadOnlyList<string>>(nameof(Items), []);

        public static readonly StyledProperty<int> SelectedIndexProperty =
            AvaloniaProperty.Register<GlassTabs, int>(nameof(SelectedIndex), 0, defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<double> ItemHeightProperty =
            AvaloniaProperty.Register<GlassTabs, double>(nameof(ItemHeight), 38);

        public static readonly StyledProperty<double> ItemPaddingProperty =
            AvaloniaProperty.Register<GlassTabs, double>(nameof(ItemPadding), 18);

        public static readonly StyledProperty<double> FontSizeProperty =
            AvaloniaProperty.Register<GlassTabs, double>(nameof(FontSize), 14);

        public static readonly StyledProperty<bool> HasTrackProperty =
            AvaloniaProperty.Register<GlassTabs, bool>(nameof(HasTrack), true);

        private const double TrackPadding = 4;
        private const double ItemGap = 4;
        private const double DesignHeight = 80;
        private const double OpticsScale = 0.9;
        private const double WideGrow = 1.12;
        private const double TallGrow = 1.35;
        private const double TravelMargin = 8;
        private const double DragThreshold = 4;

        private readonly GlassPainter _painter;
        private readonly FrameLoop _loop;
        private readonly Spring _press = new();
        private readonly Spring _center = new();
        private readonly Spring _width = new();
        private bool _isHeld;
        private bool _isDragging;
        private bool _isPlaced;
        private double _pressedX;
        private double _dragCenter;

        static GlassTabs()
        {
            AffectsMeasure<GlassTabs>(ItemsProperty, ItemHeightProperty, ItemPaddingProperty, FontSizeProperty);
            FocusableProperty.OverrideDefaultValue<GlassTabs>(true);
        }

        public GlassTabs()
        {
            _painter = new GlassPainter(this);
            _loop = new FrameLoop(this, Step);
            Cursor = new Cursor(StandardCursorType.Hand);
            ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        }

        public IReadOnlyList<string> Items
        {
            get { return GetValue(ItemsProperty); }
            set { SetValue(ItemsProperty, value); }
        }

        public int SelectedIndex
        {
            get { return GetValue(SelectedIndexProperty); }
            set { SetValue(SelectedIndexProperty, value); }
        }

        public double ItemHeight
        {
            get { return GetValue(ItemHeightProperty); }
            set { SetValue(ItemHeightProperty, value); }
        }

        public double ItemPadding
        {
            get { return GetValue(ItemPaddingProperty); }
            set { SetValue(ItemPaddingProperty, value); }
        }

        public double FontSize
        {
            get { return GetValue(FontSizeProperty); }
            set { SetValue(FontSizeProperty, value); }
        }

        /// <summary>바닥을 칠할지. 이미 유리 위에 얹었다면 끈다.</summary>
        public bool HasTrack
        {
            get { return GetValue(HasTrackProperty); }
            set { SetValue(HasTrackProperty, value); }
        }

        public bool HitTest(Point point)
        {
            return new Rect(Bounds.Size).Contains(point);
        }

        /// <summary>탭 하나가 차지하는 자리.</summary>
        public Rect GetItemBounds(int index)
        {
            double left = TrackPadding;
            for (int i = 0; i < index; i++)
            {
                left += MeasureItem(i) + ItemGap;
            }

            return new Rect(left, TrackPadding, MeasureItem(index), ItemHeight);
        }

        public override void Render(DrawingContext context)
        {
            if (Items.Count == 0)
            {
                return;
            }

            if (HasTrack)
            {
                var track = new RoundedRect(new Rect(Bounds.Size), Bounds.Height / 2);
                context.DrawRectangle(ThemeResource.GetBrush(this, "TrackColor"), null, track);
            }

            DrawLabels(context, ThemeResource.GetBrush(this, "MutedColor"));

            double unit = ItemHeight / DesignHeight;
            var rest = new Size(_width.Value / unit, DesignHeight);
            var held = new Size(rest.Width * WideGrow, rest.Height * TallGrow);
            var center = new Point(_center.Value, Bounds.Height / 2);
            GlassLens lens = ThumbLens.Create(_press.Value, rest, held, OpticsScale, 37 * OpticsScale, unit, center) with
            {
                Color = ThemeResource.GetColor(this, "HighlightColor"),
                Surface = GlassScene.GetSurface(this)
            };
            _painter.Draw(context, lens);

            // 쉬고 있을 때는 렌즈가 불투명하므로 선택된 글자를 위에 그린다. 투명해질수록 뒤의 굴절된 글자로 넘어간다.
            var body = new Rect(center.X - lens.HalfWidth, center.Y - lens.HalfHeight, lens.HalfWidth * 2, lens.HalfHeight * 2);
            using (context.PushClip(new RoundedRect(body, lens.HalfHeight)))
            using (context.PushOpacity(lens.Frost))
            {
                DrawLabels(context, ThemeResource.GetBrush(this, "ForegroundColor"));
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = TrackPadding * 2 + Math.Max(0, Items.Count - 1) * ItemGap;
            for (int i = 0; i < Items.Count; i++)
            {
                width += MeasureItem(i);
            }

            return new Size(width, ItemHeight + TrackPadding * 2);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (!_isPlaced && Items.Count > 0)
            {
                _isPlaced = true;
                Rect item = GetItemBounds(ClampIndex(SelectedIndex));
                _center.SnapTo(item.Center.X);
                _width.SnapTo(item.Width);
            }

            return base.ArrangeOverride(finalSize);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == SelectedIndexProperty)
            {
                _loop.Wake();
            }
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || Items.Count == 0)
            {
                return;
            }

            _pressedX = e.GetPosition(this).X;
            _isHeld = true;
            _isDragging = false;
            e.Pointer.Capture(this);
            e.Handled = true;
            _loop.Wake();
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (!_isHeld)
            {
                return;
            }

            double pointerX = e.GetPosition(this).X;
            _isDragging |= Math.Abs(pointerX - _pressedX) > DragThreshold;
            _dragCenter = Math.Clamp(pointerX, GetItemBounds(0).Center.X, GetItemBounds(Items.Count - 1).Center.X);
            _loop.Wake();
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            if (_isHeld)
            {
                _isHeld = false;
                SetCurrentValue(SelectedIndexProperty, IndexAt(e.GetPosition(this).X));
                _loop.Wake();
            }
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            _isHeld = false;
            _loop.Wake();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int direction = e.Key switch
            {
                Key.Right => 1,
                Key.Left => -1,
                _ => 0
            };
            if (direction != 0)
            {
                SetCurrentValue(SelectedIndexProperty, ClampIndex(SelectedIndex + direction));
                e.Handled = true;
            }
        }

        private double MeasureItem(int index)
        {
            return Math.Ceiling(CreateLabel(index, Brushes.Black).Width) + ItemPadding * 2;
        }

        private FormattedText CreateLabel(int index, IBrush brush)
        {
            return ThemeResource.CreateText(this, Items[index], FontSize, FontWeight.Medium, brush);
        }

        private void DrawLabels(DrawingContext context, IBrush brush)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                Rect item = GetItemBounds(i);
                FormattedText label = CreateLabel(i, brush);
                context.DrawText(label, new Point(item.Center.X - label.Width / 2, item.Center.Y - label.Height / 2));
            }
        }

        private int ClampIndex(int index)
        {
            return Math.Clamp(index, 0, Math.Max(0, Items.Count - 1));
        }

        private int IndexAt(double pointerX)
        {
            int index = 0;
            while (index < Items.Count - 1 && pointerX > GetItemBounds(index).Right + ItemGap / 2)
            {
                index++;
            }

            return index;
        }

        private bool Step(double deltaSeconds)
        {
            if (Items.Count == 0 || !_isPlaced)
            {
                return false;
            }

            bool isFollowing = _isHeld && _isDragging;
            Rect item = GetItemBounds(isFollowing ? IndexAt(_dragCenter) : ClampIndex(SelectedIndex));
            double goal = isFollowing ? _dragCenter : item.Center.X;
            bool isTravelling = Math.Abs(_center.Value - goal) > TravelMargin;
            bool isMoving = _center.Step(goal, isFollowing ? Springs.Drag : Springs.Slide, deltaSeconds);
            isMoving |= _width.Step(item.Width, Springs.Slide, deltaSeconds);
            isMoving |= _press.Step(_isHeld || isTravelling ? 1 : 0, Springs.Press, deltaSeconds);
            return isMoving;
        }
    }
}
