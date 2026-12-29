using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using AvaloniaGlass.Support.Helpers;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>가장자리로 갈수록 옅어지는 격자 바닥. 유리의 굴절이 눈에 띄게 한다.</summary>
    public sealed class GridStage : Decorator
    {
        public static readonly StyledProperty<double> CellSizeProperty =
            AvaloniaProperty.Register<GridStage, double>(nameof(CellSize), 40);

        private static readonly IBrush FadeMask = CreateFadeMask();

        static GridStage()
        {
            AffectsRender<GridStage>(CellSizeProperty);
        }

        public GridStage()
        {
            ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        }

        public double CellSize
        {
            get { return GetValue(CellSizeProperty); }
            set { SetValue(CellSizeProperty, value); }
        }

        public override void Render(DrawingContext context)
        {
            var pen = new Pen(ThemeResource.GetBrush(this, "GridColor"));
            double startX = Bounds.Width / 2 % CellSize;
            double startY = Bounds.Height / 2 % CellSize;
            using (context.PushOpacityMask(FadeMask, new Rect(Bounds.Size)))
            {
                for (double x = startX; x < Bounds.Width; x += CellSize)
                {
                    double line = Math.Floor(x) + 0.5;
                    context.DrawLine(pen, new Point(line, 0), new Point(line, Bounds.Height));
                }

                for (double y = startY; y < Bounds.Height; y += CellSize)
                {
                    double line = Math.Floor(y) + 0.5;
                    context.DrawLine(pen, new Point(0, line), new Point(Bounds.Width, line));
                }
            }
        }

        private static IBrush CreateFadeMask()
        {
            var brush = new RadialGradientBrush
            {
                Center = RelativePoint.Center,
                GradientOrigin = RelativePoint.Center,
                RadiusX = new RelativeScalar(0.55, RelativeUnit.Relative),
                RadiusY = new RelativeScalar(0.6, RelativeUnit.Relative)
            };
            brush.GradientStops.Add(new GradientStop(Colors.Black, 0));
            brush.GradientStops.Add(new GradientStop(Colors.Black, 0.35));
            brush.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
            return brush.ToImmutable();
        }
    }
}
