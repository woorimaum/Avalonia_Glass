using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Features.Rendering;
using AvaloniaGlass.Support.Helpers;
using AvaloniaGlass.Views.AttachedProperties;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>유리 알약 안에서 글이 쉬지 않고 흐르는 배지. 커서를 올리면 빨라진다.</summary>
    public sealed class GlassBadge : Control
    {
        public static readonly StyledProperty<string> TextProperty =
            AvaloniaProperty.Register<GlassBadge, string>(nameof(Text), string.Empty);

        public static readonly StyledProperty<Color> FillProperty =
            AvaloniaProperty.Register<GlassBadge, Color>(nameof(Fill), Colors.White);

        public static readonly StyledProperty<double> FontSizeProperty =
            AvaloniaProperty.Register<GlassBadge, double>(nameof(FontSize), 13);

        private const double DesignHeight = 80;
        private const double PixelsPerSecond = 26;
        private const double HoverSpeed = 3.5;
        private const double SeparatorGap = 14;
        private const double SeparatorSize = 4;

        private readonly GlassPainter _painter;
        private readonly Spring _speed = new(1);
        private double _offset;

        static GlassBadge()
        {
            AffectsMeasure<GlassBadge>(TextProperty, FontSizeProperty);
            AffectsRender<GlassBadge>(FillProperty);
        }

        public GlassBadge()
        {
            _painter = new GlassPainter(this);
            _ = new FrameLoop(this, Step);
        }

        public string Text
        {
            get { return GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        public Color Fill
        {
            get { return GetValue(FillProperty); }
            set { SetValue(FillProperty, value); }
        }

        public double FontSize
        {
            get { return GetValue(FontSizeProperty); }
            set { SetValue(FontSizeProperty, value); }
        }

        public override void Render(DrawingContext context)
        {
            var pill = new Rect(Bounds.Size);
            var shape = new RoundedRect(pill, pill.Height / 2);
            context.DrawRectangle(new SolidColorBrush(Fill, 0.82), null, shape);

            IBrush brush = new SolidColorBrush(GlassScene.IsDark(Fill) ? Colors.White : Color.FromRgb(11, 11, 12));
            FormattedText text = CreateText(brush);
            double length = LoopLength(text);
            using (context.PushClip(shape))
            {
                for (double left = -_offset; left < pill.Width; left += length)
                {
                    context.DrawText(text, new Point(left, (pill.Height - text.Height) / 2));
                    double squareX = left + text.Width + SeparatorGap;
                    context.DrawRectangle(brush, null, new Rect(squareX, (pill.Height - SeparatorSize) / 2, SeparatorSize, SeparatorSize));
                }
            }

            double unit = pill.Height / DesignHeight;
            _painter.Draw(context, new GlassLens
            {
                Bounds = GlassLens.ExpandForShadow(pill, unit, 0.1, 22, 12),
                Unit = unit,
                Center = pill.Center,
                HalfWidth = pill.Width / 2,
                HalfHeight = pill.Height / 2,
                Bevel = 34,
                Refraction = 20,
                Magnify = 0.1,
                SoftEdge = 0.2,
                Shadow = 0.1,
                ShadowSoftness = 22,
                ShadowOffset = 12,
                Surface = GlassScene.GetSurface(this)
            });
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(Math.Min(availableSize.Width, 150), 34);
        }

        private static double LoopLength(FormattedText text)
        {
            return text.Width + SeparatorGap * 2 + SeparatorSize;
        }

        private FormattedText CreateText(IBrush brush)
        {
            return ThemeResource.CreateText(this, Text, FontSize, FontWeight.SemiBold, brush);
        }

        private bool Step(double deltaSeconds)
        {
            _speed.Step(IsPointerOver ? HoverSpeed : 1, Springs.Smooth, deltaSeconds);
            _offset = (_offset + PixelsPerSecond * _speed.Value * deltaSeconds) % LoopLength(CreateText(Brushes.Black));
            return true;
        }
    }
}
