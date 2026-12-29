using Avalonia;
using Avalonia.Media;

using AvaloniaGlass.Views.AttachedProperties;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>
    /// 화면 위로 열리는 면 (목록, 팝오버, 메뉴, 대화 상자) 의 유리.
    /// 60% 를 덮는 색, 10 DIP 의 서리, 테두리 가까이에서만 휘는 굴절이다.
    /// </summary>
    public static class SurfaceLens
    {
        public const double DefaultTint = 0.6;
        public const double DefaultBlur = 10;

        // 설계 단위 하나의 DIP 크기. 54 DIP 높이 단추의 유리와 같은 결로 맞췄다.
        private const double Unit = 0.45;

        /// <param name="body">몸통 (DIP).</param>
        /// <param name="radius">몸통의 모서리 (DIP).</param>
        /// <param name="surface">유리가 놓인 바닥색.</param>
        /// <param name="fill">색유리로 칠할 색. 투명이면 투명 유리다.</param>
        public static GlassLens Create(Rect body, double radius, Color surface, Color fill, double tint = DefaultTint, double blur = DefaultBlur, double shadow = 0.1)
        {
            bool isDark = GlassScene.IsDark(surface);
            bool isClear = fill.A == 0;
            double halfWidth = Math.Max(body.Width / 2, 0.5);
            double halfHeight = Math.Max(body.Height / 2, 0.5);
            double shortest = Math.Min(halfWidth, halfHeight);
            const double Softness = 30;
            const double Offset = 16;

            return new GlassLens
            {
                Bounds = GlassLens.ExpandForShadow(body, Unit, shadow, Softness, Offset),
                Unit = Unit,
                Center = body.Center,
                HalfWidth = halfWidth,
                HalfHeight = halfHeight,
                Radius = Math.Min(radius, shortest),
                Bevel = Math.Min(40, shortest / Unit * 1.2),
                Shadow = shadow,
                ShadowSoftness = Softness,
                ShadowOffset = Offset,
                Surface = surface,
                Color = isClear ? (isDark ? Color.FromRgb(24, 24, 27) : Colors.White) : fill,
                IsClear = isClear,
                EdgeClear = isClear ? 0 : 0.12,
                Refraction = 30,
                Dispersion = 0.08,
                Frost = tint,
                Strength = 0.7,
                SoftCenter = 1,
                SoftEdge = 1,
                BlurRadius = blur,
                BorderColor = Colors.White,
                BorderAlpha = isDark ? 0.12 : 0.35,
                BorderWidth = 0.8
            };
        }

        /// <summary>몸통에 두 번째 몸통을 목으로 잇는다. softness 가 둘 사이의 틈보다 크면 이어진다.</summary>
        public static GlassLens Join(GlassLens lens, Rect second, double radius, double softness)
        {
            Rect body = new(lens.Center.X - lens.HalfWidth, lens.Center.Y - lens.HalfHeight, lens.HalfWidth * 2, lens.HalfHeight * 2);
            Rect union = body.Union(second);
            Rect bounds = lens.Bounds.Union(GlassLens.ExpandForShadow(second, lens.Unit, lens.Shadow, lens.ShadowSoftness, lens.ShadowOffset));
            return lens with
            {
                Bounds = bounds.Union(union.Inflate(14)),
                SecondCenter = second.Center,
                SecondHalfWidth = second.Width / 2,
                SecondHalfHeight = second.Height / 2,
                SecondRadius = Math.Min(radius, Math.Min(second.Width, second.Height) / 2),
                SecondSoftness = softness
            };
        }
    }
}
