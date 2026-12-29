using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using AvaloniaGlass.Features.Motion;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>색 알약이 줄마다 서로 반대로 흐르는 배경. 위에 얹은 유리가 무엇을 하는지 보여 준다.</summary>
    public sealed class ColorMarquee : Control
    {
        private const double PillWidth = 96;
        private const double PillHeight = 48;
        private const double Gap = 12;
        private const double SideFade = 0.14;

        private static readonly Color[] Palette =
        [
            Color.FromRgb(10, 132, 255),
            Color.FromRgb(255, 107, 61),
            Color.FromRgb(48, 209, 88),
            Color.FromRgb(255, 55, 95),
            Color.FromRgb(255, 214, 10),
            Color.FromRgb(191, 90, 242)
        ];

        private static readonly IBrush FadeMask = CreateFadeMask();

        private double _time;

        public ColorMarquee()
        {
            ClipToBounds = true;
            _ = new FrameLoop(this, Step);
        }

        public override void Render(DrawingContext context)
        {
            double loop = Palette.Length * (PillWidth + Gap);
            int rows = (int)Math.Ceiling((Bounds.Height + Gap) / (PillHeight + Gap));
            double top = (Bounds.Height - rows * (PillHeight + Gap) + Gap) / 2;

            using (context.PushOpacityMask(FadeMask, new Rect(Bounds.Size)))
            {
                for (int row = 0; row < rows; row++)
                {
                    double seconds = row % 2 == 0 ? 40 : 48;
                    double turn = (_time / seconds + row * 0.37) % 1;
                    double shift = (row % 2 == 0 ? turn : 1 - turn) * loop;
                    DrawRow(context, row, top + row * (PillHeight + Gap), shift);
                }
            }
        }

        private static IBrush CreateFadeMask()
        {
            var brush = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative)
            };
            brush.GradientStops.Add(new GradientStop(Colors.Transparent, 0));
            brush.GradientStops.Add(new GradientStop(Colors.Black, SideFade));
            brush.GradientStops.Add(new GradientStop(Colors.Black, 1 - SideFade));
            brush.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
            return brush.ToImmutable();
        }

        private void DrawRow(DrawingContext context, int row, double top, double shift)
        {
            int index = row * 2;
            for (double left = -shift; left < Bounds.Width; left += PillWidth + Gap)
            {
                var pill = new Rect(left, top, PillWidth, PillHeight);
                context.DrawRectangle(new SolidColorBrush(Palette[index % Palette.Length]), null, new RoundedRect(pill, PillHeight / 2));
                index++;
            }
        }

        private bool Step(double deltaSeconds)
        {
            _time += deltaSeconds;
            return true;
        }
    }
}
