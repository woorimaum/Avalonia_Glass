using Avalonia;
using Avalonia.Media;

using AvaloniaGlass.Features.Motion;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>
    /// 쉬고 있는 작은 손잡이와 눌린 커다란 투명 렌즈 사이의 변형. 슬라이더, 스위치, 탭이 함께 쓴다.
    /// </summary>
    public static class ThumbLens
    {
        private const double BevelWidth = 62;
        private const double RestRefraction = 6;

        /// <param name="press">눌린 정도. 스프링이 0–1 을 조금 넘나들어도 된다.</param>
        /// <param name="rest">쉴 때 크기 (설계 단위).</param>
        /// <param name="held">눌렸을 때 크기 (설계 단위).</param>
        /// <param name="opticsScale">120 단위 렌즈에 대한 광학 값의 배율.</param>
        /// <param name="refraction">눌렸을 때 굴절량 (설계 단위).</param>
        /// <param name="unit">설계 단위 하나의 DIP 크기.</param>
        /// <param name="center">렌즈 중심 (DIP).</param>
        public static GlassLens Create(double press, Size rest, Size held, double opticsScale, double refraction, double unit, Point center)
        {
            double loose = Math.Clamp(press, -0.12, 1.15);
            double pressed = Curve.Saturate(press);
            double halfWidth = Curve.Lerp(rest.Width, held.Width, loose) / 2 * unit;
            double halfHeight = Curve.Lerp(rest.Height, held.Height, loose) / 2 * unit;
            double shadow = 0.12 * Curve.Lerp(0.55, 1, pressed);
            double softness = 34 * opticsScale * Curve.Lerp(0.6, 1, pressed);
            double offset = 22 * opticsScale * Curve.Lerp(0.5, 1, pressed);
            var body = new Rect(center.X - halfWidth, center.Y - halfHeight, halfWidth * 2, halfHeight * 2);

            return new GlassLens
            {
                Bounds = GlassLens.ExpandForShadow(body, unit, shadow, softness, offset),
                Unit = unit,
                Center = center,
                HalfWidth = halfWidth,
                HalfHeight = halfHeight,
                Bevel = Math.Max(Curve.Lerp(rest.Height * 0.42, BevelWidth * opticsScale, pressed), 2),
                Refraction = Curve.Lerp(RestRefraction * opticsScale, refraction, pressed),
                Dispersion = 0.12 * pressed,
                Frost = 1 - pressed,
                Strength = Curve.Lerp(0.12, 1, pressed),
                Shadow = shadow,
                ShadowSoftness = softness,
                ShadowOffset = offset,
                Color = Colors.White
            };
        }
    }
}
