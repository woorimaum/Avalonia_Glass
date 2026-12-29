using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;

using SkiaSharp;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>
    /// 유리 한 장을 그리는 사용자 정의 그리기 작업. 이 작업보다 먼저 그려진 모든 것이 유리 뒤의 배경이 된다.
    /// </summary>
    internal sealed class GlassRenderOperation : ICustomDrawOperation
    {
        private readonly GlassLens _lens;
        private readonly BackdropCache _backdrop;

        public GlassRenderOperation(GlassLens lens, BackdropCache backdrop)
        {
            _lens = lens;
            _backdrop = backdrop;
        }

        public Rect Bounds
        {
            get { return _lens.Bounds; }
        }

        public void Render(ImmediateDrawingContext context)
        {
            ISkiaSharpApiLeaseFeature? feature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (feature == null)
            {
                return;
            }

            using ISkiaSharpApiLease lease = feature.Lease();
            SKCanvas canvas = lease.SkCanvas;
            SKMatrix matrix = canvas.TotalMatrix;
            SKRect box = _lens.Bounds.ToSKRect();
            SKRectI region = SKRectI.Ceiling(matrix.MapRect(box), true);
            float pixelsPerDip = Math.Max(matrix.MapRadius(1), 0.01f);

            SKShader? sharp = null;
            SKShader? soft = null;
            try
            {
                bool hasBackdrop = _lens.IsClear
                    && matrix.TryInvert(out SKMatrix inverse)
                    && _backdrop.Capture(lease, region, Math.Max((float)_lens.BlurRadius * pixelsPerDip, 0.1f));
                if (hasBackdrop)
                {
                    matrix.TryInvert(out inverse);
                    SKMatrix toLocal = SKMatrix.Concat(inverse, SKMatrix.CreateTranslation(_backdrop.Origin.X, _backdrop.Origin.Y));
                    var sampling = new SKSamplingOptions(SKFilterMode.Linear);
                    sharp = _backdrop.Sharp!.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, sampling, toLocal);
                    soft = _backdrop.Soft!.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, sampling, toLocal);
                }

                sharp ??= SKShader.CreateColor(SKColors.Transparent);
                soft ??= SKShader.CreateColor(SKColors.Transparent);

                SKRuntimeEffect effect = GlassShader.Effect;
                using SKRuntimeEffectUniforms uniforms = CreateUniforms(effect, pixelsPerDip);
                using var children = new SKRuntimeEffectChildren(effect);
                children["uBack"] = sharp;
                children["uSoft"] = soft;

                using SKShader shader = effect.ToShader(uniforms, children);
                using var paint = new SKPaint { Shader = shader };
                paint.Color = SKColors.White.WithAlpha((byte)Math.Clamp(lease.CurrentOpacity * 255, 0, 255));
                canvas.DrawRect(box, paint);
            }
            finally
            {
                sharp?.Dispose();
                soft?.Dispose();
                _backdrop.ReleaseImages();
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

        private static float[] ToVector(Color color)
        {
            return [color.R / 255f, color.G / 255f, color.B / 255f];
        }

        private static float[] ToVector(params double[] values)
        {
            return Array.ConvertAll(values, value => (float)value);
        }

        private SKRuntimeEffectUniforms CreateUniforms(SKRuntimeEffect effect, float pixelsPerDip)
        {
            GlassLens lens = _lens;
            double unit = Math.Max(lens.Unit, 1e-3);
            double halfWidth = Math.Max(lens.HalfWidth / unit, 0.5);
            double halfHeight = Math.Max(lens.HalfHeight / unit, 0.5);
            double shortest = Math.Min(halfWidth, halfHeight);
            double radius = Math.Min(lens.Radius / unit, shortest);
            float[] border = ToVector(lens.BorderColor);
            bool hasSecond = lens.SecondHalfWidth > 0 && lens.SecondHalfHeight > 0;
            double secondX = (lens.SecondCenter.X - lens.Center.X) / unit;
            double secondY = (lens.SecondCenter.Y - lens.Center.Y) / unit;
            double secondHalfWidth = hasSecond ? Math.Max(lens.SecondHalfWidth / unit, 0.5) : 0;
            double secondHalfHeight = hasSecond ? Math.Max(lens.SecondHalfHeight / unit, 0.5) : 0;
            double secondRadius = Math.Min(lens.SecondRadius / unit, Math.Min(secondHalfWidth, secondHalfHeight));

            return new SKRuntimeEffectUniforms(effect)
            {
                ["uUnit"] = (float)unit,
                ["uPixel"] = (float)(1 / (unit * pixelsPerDip)),
                ["uBox"] = ToVector(lens.Bounds.Left, lens.Bounds.Top, lens.Bounds.Right, lens.Bounds.Bottom),
                ["uCenter"] = ToVector(lens.Center.X / unit, lens.Center.Y / unit),
                ["uHalf"] = ToVector(halfWidth, halfHeight),
                ["uRadius"] = (float)radius,
                ["uFieldRadius"] = (float)Math.Min(Math.Max(radius, lens.Band), shortest),
                ["uBodyX"] = (float)(lens.BodyOffset / unit),
                ["uDrop"] = ToVector(lens.DropletX / unit, lens.DropletRadius / unit, lens.DropletSoftness / unit),
                ["uSecond"] = ToVector(secondX, secondY, secondHalfWidth, secondHalfHeight),
                ["uSecondShape"] = ToVector(secondRadius, lens.SecondSoftness / unit),
                ["uBevel"] = (float)Math.Max(lens.Bevel, 2),
                ["uBand"] = (float)lens.Band,
                ["uShadow"] = ToVector(lens.Shadow, lens.ShadowSoftness, lens.ShadowOffset),
                ["uSurface"] = ToVector(lens.Surface),
                ["uColor"] = ToVector(lens.Color),
                ["uBorder"] = new[] { border[0], border[1], border[2], (float)lens.BorderAlpha },
                ["uBorderWidth"] = (float)(lens.BorderWidth / unit),
                ["uEdgeClear"] = (float)lens.EdgeClear,
                ["uClear"] = lens.IsClear ? 1f : 0f,
                ["uRefract"] = (float)lens.Refraction,
                ["uMagnify"] = (float)lens.Magnify,
                ["uDispersion"] = (float)lens.Dispersion,
                ["uSoftMix"] = ToVector(lens.SoftCenter, lens.SoftEdge),
                ["uFrost"] = (float)Math.Clamp(lens.Frost, 0, 1),
                ["uRadial"] = (float)(lens.RadialBend / unit),
                ["uSaturation"] = (float)lens.Saturation,
                ["uBendCurve"] = (float)lens.BendCurve,
                ["uEdgeBand"] = (float)(0.35 * lens.BendDepth),
                ["uStrength"] = (float)lens.Strength,
                ["uMirror"] = (float)lens.Mirror,
                ["uLightDir"] = ToVector(Math.Cos(lens.CursorAngle), Math.Sin(lens.CursorAngle)),
                ["uLightMix"] = (float)lens.CursorMix,
                ["uGlow"] = ToVector(lens.GlowCenter.X / unit, lens.GlowCenter.Y / unit, lens.GlowRadius / unit, lens.GlowAmount),
                ["uLight"] = ToVector(lens.LightRadius / unit, lens.LightAmount)
            };
        }
    }
}
