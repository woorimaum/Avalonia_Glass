using Avalonia;

using AvaloniaGlass.Features.Motion;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>
    /// 물결의 시간표. 숫자는 Distortion Waves (MIT, Jakub Antalik) 의 고리형 기본값에서 가져왔다.
    /// </summary>
    internal static class WaveTimeline
    {
        /// <summary>화면이 원점으로 빨려 드는 준비 시간.</summary>
        public const double Anticipation = 0.4;

        public const double Duration = 3.2;

        private const double Travel = 3.43;
        private const double Pull = 26;
        private const double Inhale = 33.6;
        private const double Swell = 13.2;
        private const double Overshoot = 120;
        private const double ReleaseSeconds = 0.22;

        public static WaveFrame At(double seconds, Size size, Point origin, double startRadius, bool isDark)
        {
            double sinceLaunch = seconds - Anticipation;
            double gathered = Curve.SmoothStep(0, Anticipation, seconds);
            double progress = Curve.Saturate(sinceLaunch / Travel);
            double moved = Curve.Bezier(0.22, 1, 0.36, 1, progress);
            double settling = 1 - Curve.SmoothStep(0.2, 0.55, progress);
            double reach = FarthestCorner(size, origin) + Overshoot;

            return new WaveFrame
            {
                Size = size,
                Origin = origin,
                Time = seconds,
                IsDark = isDark,
                Radius = sinceLaunch < 0
                    ? startRadius + Inhale * (1 - gathered)
                    : Curve.Lerp(startRadius, reach, moved),
                Energy = Curve.SmoothStep(0, 0.05, progress) * settling,
                Swell = Swell * Curve.SmoothStep(0, 0.3, moved),
                Gravity = Pull * gathered * (1 - Curve.SmoothStep(0, ReleaseSeconds, sinceLaunch)),
                Glow = Curve.SmoothStep(0, 0.07, progress) * settling,
                Rim = Curve.SmoothStep(0, 0.1, progress) * (1 - Curve.SmoothStep(1.3, Duration - 0.05, seconds))
            };
        }

        private static double FarthestCorner(Size size, Point origin)
        {
            double x = Math.Max(origin.X, size.Width - origin.X);
            double y = Math.Max(origin.Y, size.Height - origin.Y);
            return Math.Sqrt(x * x + y * y);
        }
    }
}
