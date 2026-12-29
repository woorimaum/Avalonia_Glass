using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;

using SkiaSharp;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>
    /// 물결의 한 프레임. 첫 프레임에서 지금까지 그려진 화면을 찍어 두고, 그 뒤로는
    /// 찍어 둔 이전 화면과 실시간으로 그려지는 새 화면을 물결로 잇는다.
    /// </summary>
    internal sealed class WaveRenderOperation : ICustomDrawOperation
    {
        // 흐린 사본은 작게 만든다. 어차피 흐려지므로 차이가 보이지 않고 전체 화면에서 훨씬 싸다.
        private const int SoftScale = 4;
        private const float BlurRadius = 8;
        private const int ParticleCount = 72;

        private static readonly float[] LightPalette = CreatePalette(0xFFBA00, 0x46A0FF, 0xB428E6, 0xEB5A96, 0xFF8C50, 0x786EFF, 0x28BEDC);
        private static readonly float[] DarkPalette = CreatePalette(0xFFC915, 0x7EC4FF, 0xB428E6, 0xEB64A0, 0xFFB07A, 0x9AA0FF, 0x7FD9EE);

        private readonly WaveStage _stage;
        private readonly WaveFrame? _frame;

        /// <param name="stage">이전 화면의 사진.</param>
        /// <param name="frame">null 이면 물결이 끝난 것으로 보고 사진을 놓는다.</param>
        /// <param name="bounds">덮을 영역.</param>
        public WaveRenderOperation(WaveStage stage, WaveFrame? frame, Rect bounds)
        {
            _stage = stage;
            _frame = frame;
            Bounds = bounds;
        }

        public Rect Bounds { get; }

        public void Render(ImmediateDrawingContext context)
        {
            if (_frame == null)
            {
                _stage.Release();
                return;
            }

            ISkiaSharpApiLeaseFeature? feature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (feature == null)
            {
                return;
            }

            using ISkiaSharpApiLease lease = feature.Lease();
            SKCanvas canvas = lease.SkCanvas;
            SKMatrix matrix = canvas.TotalMatrix;
            SKRectI region = SKRectI.Round(matrix.MapRect(Bounds.ToSKRect()));
            region = SKRectI.Intersect(region, canvas.DeviceClipBounds);
            if (lease.SkSurface == null || region.Width <= 0 || region.Height <= 0 || !matrix.TryInvert(out SKMatrix inverse))
            {
                return;
            }

            float pixelsPerDip = Math.Max(matrix.MapRadius(1), 0.01f);
            SKImage page = lease.SkSurface.Snapshot(region);
            SKImage? softPage = CreateSoftCopy(lease.GrContext, page, pixelsPerDip);
            if (softPage == null)
            {
                page.Dispose();
                return;
            }

            bool isFirst = _stage.OldPage == null;
            if (isFirst)
            {
                _stage.SetOldPage(page, softPage);
            }

            try
            {
                SKMatrix toLocal = SKMatrix.Concat(inverse, SKMatrix.CreateTranslation(region.Left, region.Top));
                DrawWave(canvas, page, softPage, toLocal);
                DrawParticles(canvas);
            }
            finally
            {
                if (!isFirst)
                {
                    page.Dispose();
                    softPage.Dispose();
                }
            }
        }

        public bool HitTest(Point point)
        {
            return false;
        }

        public bool Equals(ICustomDrawOperation? other)
        {
            return ReferenceEquals(this, other);
        }

        public void Dispose()
        {
        }

        private static float[] CreatePalette(params int[] colors)
        {
            var values = new float[colors.Length * 3];
            for (int i = 0; i < colors.Length; i++)
            {
                values[i * 3] = ((colors[i] >> 16) & 255) / 255f;
                values[i * 3 + 1] = ((colors[i] >> 8) & 255) / 255f;
                values[i * 3 + 2] = (colors[i] & 255) / 255f;
            }

            return values;
        }

        private static SKImage? CreateSoftCopy(GRContext? context, SKImage page, float pixelsPerDip)
        {
            var info = new SKImageInfo(
                Math.Max(1, page.Width / SoftScale),
                Math.Max(1, page.Height / SoftScale),
                SKColorType.Rgba8888,
                SKAlphaType.Premul);
            using SKSurface? surface = context == null ? SKSurface.Create(info) : SKSurface.Create(context, true, info);
            if (surface == null)
            {
                return null;
            }

            float sigma = BlurRadius * pixelsPerDip / SoftScale;
            using SKImageFilter blur = SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Clamp);
            using var paint = new SKPaint { ImageFilter = blur };
            surface.Canvas.DrawImage(page, SKRect.Create(info.Width, info.Height), new SKSamplingOptions(SKFilterMode.Linear), paint);
            return surface.Snapshot();
        }

        private static SKShader ToShader(SKImage image, SKMatrix matrix)
        {
            return image.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, new SKSamplingOptions(SKFilterMode.Linear), matrix);
        }

        private static float Hash(int index, double salt)
        {
            double value = Math.Sin(index * 12.9898 + salt) * 43758.5453;
            return (float)(value - Math.Floor(value));
        }

        private void DrawWave(SKCanvas canvas, SKImage page, SKImage softPage, SKMatrix toLocal)
        {
            WaveFrame frame = _frame!;
            SKMatrix softToLocal = SKMatrix.Concat(toLocal, SKMatrix.CreateScale(page.Width / (float)softPage.Width, page.Height / (float)softPage.Height));

            using SKShader oldShader = ToShader(_stage.OldPage!, toLocal);
            using SKShader oldSoftShader = ToShader(_stage.OldPageSoft!, softToLocal);
            using SKShader newShader = ToShader(page, toLocal);
            using SKShader newSoftShader = ToShader(softPage, softToLocal);

            SKRuntimeEffect effect = WaveShader.Effect;
            using var uniforms = new SKRuntimeEffectUniforms(effect)
            {
                ["uSize"] = new[] { (float)frame.Size.Width, (float)frame.Size.Height },
                ["uOrigin"] = new[] { (float)frame.Origin.X, (float)frame.Origin.Y },
                ["uRadius"] = (float)frame.Radius,
                ["uTime"] = (float)frame.Time,
                ["uEnergy"] = (float)frame.Energy,
                ["uSwell"] = (float)frame.Swell,
                ["uGravity"] = (float)frame.Gravity,
                ["uGlow"] = (float)frame.Glow,
                ["uRim"] = (float)frame.Rim,
                ["uDark"] = frame.IsDark ? 1f : 0f,
                ["uPalette"] = frame.IsDark ? DarkPalette : LightPalette
            };
            using var children = new SKRuntimeEffectChildren(effect);
            children["uOld"] = oldShader;
            children["uOldSoft"] = oldSoftShader;
            children["uNew"] = newShader;
            children["uNewSoft"] = newSoftShader;

            using SKShader shader = effect.ToShader(uniforms, children);
            using var paint = new SKPaint { Shader = shader };
            canvas.DrawRect(Bounds.ToSKRect(), paint);
        }

        /// <summary>고리 앞에서 튀어 나가는 빛 알갱이.</summary>
        private void DrawParticles(SKCanvas canvas)
        {
            WaveFrame frame = _frame!;
            if (frame.Energy <= 0.01)
            {
                return;
            }

            using var paint = new SKPaint { IsAntialias = true };
            for (int i = 1; i <= ParticleCount; i++)
            {
                double heading = Hash(i, 0.7) * 2 * Math.PI;
                double drift = 8 + 70 * Hash(i, 3.1) + 5 * Math.Sin(frame.Time * 4 + i);
                double distance = frame.Radius - 30 + drift;
                double twinkle = 0.6 + 0.4 * Math.Sin(frame.Time * (8 + 12 * Hash(i, 5.3)) + i);
                double alpha = frame.Energy * twinkle * (0.35 + 0.65 * Hash(i, 9.2));
                var place = new SKPoint(
                    (float)(frame.Origin.X + Math.Cos(heading) * distance),
                    (float)(frame.Origin.Y + Math.Sin(heading) * distance));
                SKColor color = frame.IsDark ? SKColors.White : new SKColor(20, 20, 26);
                paint.Color = color.WithAlpha((byte)(Math.Clamp(alpha, 0, 1) * 255));
                canvas.DrawCircle(place, 0.9f + 1.1f * Hash(i, 2.4), paint);
            }
        }
    }
}
