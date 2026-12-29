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
    /// <summary>유리 칸이 부풀며 색이 차오르고 체크가 획으로 그려지는 체크 박스.</summary>
    public sealed class GlassCheckBox : ToggleButton, ICustomHitTest
    {
        public static readonly StyledProperty<bool> IsCircleProperty =
            AvaloniaProperty.Register<GlassCheckBox, bool>(nameof(IsCircle));

        public static readonly StyledProperty<string> TextProperty =
            AvaloniaProperty.Register<GlassCheckBox, string>(nameof(Text), string.Empty);

        private const double BoxSize = 24;
        private const double LabelGap = 12;
        private const double Swell = 0.18;
        private const double CheckStroke = 0.12;
        private const double CornerRatio = 0.3;

        private static readonly SpringSpec FillSpring = new(18, 1);
        private static readonly Point CheckStart = new(-0.27, 0.02);
        private static readonly Point CheckTurn = new(-0.08, 0.2);
        private static readonly Point CheckEnd = new(0.29, -0.2);

        private readonly GlassPainter _painter;
        private readonly FrameLoop _loop;
        private readonly Spring _press = new();
        private readonly Spring _hover = new();
        private readonly Spring _fill = new();

        static GlassCheckBox()
        {
            ClipToBoundsProperty.OverrideDefaultValue<GlassCheckBox>(false);
            AffectsRender<GlassCheckBox>(IsCircleProperty, ForegroundProperty);
            AffectsMeasure<GlassCheckBox>(TextProperty, FontSizeProperty);
        }

        public GlassCheckBox()
        {
            _painter = new GlassPainter(this);
            _loop = new FrameLoop(this, Step);
            Cursor = new Cursor(StandardCursorType.Hand);
            ActualThemeVariantChanged += (_, _) => InvalidateVisual();
            AttachedToVisualTree += (_, _) => _fill.SnapTo(IsChecked == true ? 1 : 0);
        }

        public bool IsCircle
        {
            get { return GetValue(IsCircleProperty); }
            set { SetValue(IsCircleProperty, value); }
        }

        public string Text
        {
            get { return GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        public bool HitTest(Point point)
        {
            return new Rect(Bounds.Size).Inflate(4).Contains(point);
        }

        public override void Render(DrawingContext context)
        {
            double fill = Curve.Saturate(_fill.Value);
            double size = BoxSize * (1 + Swell * _press.Value + 0.06 * _hover.Value);
            var center = new Point(BoxSize / 2, Bounds.Height / 2);
            var box = new Rect(center.X - size / 2, center.Y - size / 2, size, size);
            double radius = IsCircle ? size / 2 : size * CornerRatio;

            context.DrawRectangle(ThemeResource.GetBrush(this, "WellColor"), null, new RoundedRect(box, radius));
            if (fill > 0)
            {
                // 색은 가운데에서 차오른다.
                Rect inner = box.Deflate(size / 2 * (1 - fill));
                Color accent = ThemeResource.GetColor(this, "AccentColor");
                context.DrawRectangle(new SolidColorBrush(accent), null, new RoundedRect(inner, Curve.Lerp(inner.Width / 2, radius, fill)));
            }

            double unit = size / 120;
            var lens = new GlassLens
            {
                Bounds = GlassLens.ExpandForShadow(box, unit, 0.08, 24, 14),
                Unit = unit,
                Center = center,
                HalfWidth = size / 2,
                HalfHeight = size / 2,
                Radius = radius,
                Bevel = IsCircle ? 50 : 36,
                Refraction = Curve.Lerp(24, 44, Curve.Saturate(_press.Value)),
                Shadow = 0.08,
                ShadowSoftness = 24,
                ShadowOffset = 14,
                Surface = GlassScene.GetSurface(this),
                SoftEdge = 0
            };
            _painter.Draw(context, lens);
            DrawCheck(context, center, size, Curve.SmoothStep(0.25, 1, _fill.Value));

            if (Text.Length > 0)
            {
                FormattedText text = CreateLabel(Foreground ?? Brushes.Black);
                context.DrawText(text, new Point(BoxSize + LabelGap, (Bounds.Height - text.Height) / 2));
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            if (Text.Length == 0)
            {
                return new Size(BoxSize, BoxSize);
            }

            FormattedText text = CreateLabel(Brushes.Black);
            return new Size(Math.Ceiling(BoxSize + LabelGap + text.Width), Math.Max(BoxSize, Math.Ceiling(text.Height)));
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsCheckedProperty || change.Property == IsPressedProperty || change.Property == IsPointerOverProperty)
            {
                _loop.Wake();
            }
        }

        private static void DrawCheck(DrawingContext context, Point center, double size, double drawn)
        {
            if (drawn <= 0)
            {
                return;
            }

            Point start = center + CheckStart * size;
            Point turn = center + CheckTurn * size;
            Point end = center + CheckEnd * size;
            double first = Point.Distance(start, turn);
            double second = Point.Distance(turn, end);
            double length = drawn * (first + second);

            var geometry = new StreamGeometry();
            using (StreamGeometryContext path = geometry.Open())
            {
                path.BeginFigure(start, false);
                path.LineTo(start + (turn - start) * Math.Min(1, length / first));
                if (length > first)
                {
                    path.LineTo(turn + (end - turn) * ((length - first) / second));
                }

                path.EndFigure(false);
            }

            var pen = new Pen(Brushes.White, size * CheckStroke, null, PenLineCap.Round, PenLineJoin.Round);
            context.DrawGeometry(null, pen, geometry);
        }

        private FormattedText CreateLabel(IBrush brush)
        {
            return ThemeResource.CreateText(this, Text, FontSize, FontWeight, brush);
        }

        private bool Step(double deltaSeconds)
        {
            bool isMoving = _fill.Step(IsChecked == true ? 1 : 0, FillSpring, deltaSeconds);
            isMoving |= _press.Step(IsPressed ? 1 : 0, Springs.Press, deltaSeconds);
            isMoving |= _hover.Step(IsPointerOver ? 1 : 0, Springs.HoverX, deltaSeconds);
            return isMoving;
        }
    }
}
