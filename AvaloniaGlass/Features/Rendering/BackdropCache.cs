using System.Collections.Concurrent;

using Avalonia.Skia;

using SkiaSharp;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>
    /// 유리 뒤에 이미 그려진 화면의 사본. 렌더 스레드에서만 쓴다.
    ///
    /// Avalonia 는 바뀐 영역만 다시 그린다. 클립 밖의 픽셀에는 지난 프레임의 "유리까지 그려진" 결과가
    /// 남아 있어 그대로 읽으면 유리가 자기 자신을 되비춘다. 그래서 이번에 새로 그려진 부분만 옮겨 담고
    /// 나머지는 지난번 사본을 쓴다.
    /// </summary>
    internal sealed class BackdropCache
    {
        // 스프링이 크기를 매 프레임 바꿔도 표면을 다시 만들지 않게 이 단위로 올림한다.
        private const int SizeStep = 64;

        private static readonly ConcurrentQueue<BackdropCache> Retired = new();

        private GRContext? _context;
        private SKSurface? _sharp;
        private SKSurface? _soft;
        private SKSizeI _capacity;
        private SKPointI _origin;

        public SKImage? Sharp { get; private set; }

        public SKImage? Soft { get; private set; }

        /// <summary>사본의 왼쪽 위가 놓인 장치 픽셀.</summary>
        public SKPointI Origin
        {
            get { return _origin; }
        }

        /// <summary>
        /// region (장치 픽셀) 안에서 이번 프레임에 새로 그려진 부분을 옮겨 담는다.
        /// </summary>
        public bool Capture(ISkiaSharpApiLease lease, SKRectI region, float blurPixels)
        {
            DrainRetired();

            SKSurface? target = lease.SkSurface;
            if (target == null || region.Width <= 0 || region.Height <= 0)
            {
                return false;
            }

            EnsureSurfaces(lease.GrContext, region.Width, region.Height);
            if (_sharp == null || _soft == null)
            {
                return false;
            }

            if (_origin != region.Location)
            {
                _origin = region.Location;
                _sharp.Canvas.Clear(SKColors.Transparent);
            }

            SKRectI fresh = SKRectI.Intersect(region, lease.SkCanvas.DeviceClipBounds);
            if (fresh.Width > 0 && fresh.Height > 0)
            {
                using SKImage? painted = target.Snapshot(fresh);
                if (painted != null)
                {
                    using var copy = new SKPaint { BlendMode = SKBlendMode.Src };
                    _sharp.Canvas.DrawImage(painted, fresh.Left - region.Left, fresh.Top - region.Top, copy);
                }
            }

            ReleaseImages();
            Sharp = _sharp.Snapshot();

            using SKImageFilter blur = SKImageFilter.CreateBlur(blurPixels, blurPixels, SKShaderTileMode.Clamp);
            using var blurPaint = new SKPaint { ImageFilter = blur, BlendMode = SKBlendMode.Src };
            _soft.Canvas.Clear(SKColors.Transparent);
            _soft.Canvas.DrawImage(Sharp, 0, 0, blurPaint);
            Soft = _soft.Snapshot();
            return true;
        }

        /// <summary>이번 프레임의 이미지를 놓는다. 표면은 다음 프레임에 다시 쓴다.</summary>
        public void ReleaseImages()
        {
            Sharp?.Dispose();
            Soft?.Dispose();
            Sharp = null;
            Soft = null;
        }

        /// <summary>
        /// 컨트롤이 화면에서 빠졌다. GPU 자원은 렌더 스레드에서만 놓을 수 있어 다음 렌더링에 맡긴다.
        /// </summary>
        public void Retire()
        {
            Retired.Enqueue(this);
        }

        private static void DrainRetired()
        {
            while (Retired.TryDequeue(out BackdropCache? cache))
            {
                cache.DisposeSurfaces();
            }
        }

        private void EnsureSurfaces(GRContext? context, int width, int height)
        {
            bool isLargeEnough = _capacity.Width >= width && _capacity.Height >= height;
            if (_sharp != null && isLargeEnough && ReferenceEquals(_context, context))
            {
                return;
            }

            DisposeSurfaces();
            _context = context;
            _capacity = new SKSizeI(RoundUp(width), RoundUp(height));
            var info = new SKImageInfo(_capacity.Width, _capacity.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
            _sharp = CreateSurface(context, info);
            _soft = CreateSurface(context, info);
            _sharp?.Canvas.Clear(SKColors.Transparent);
        }

        private static SKSurface? CreateSurface(GRContext? context, SKImageInfo info)
        {
            return context == null ? SKSurface.Create(info) : SKSurface.Create(context, true, info);
        }

        private static int RoundUp(int size)
        {
            return (size + SizeStep - 1) / SizeStep * SizeStep;
        }

        private void DisposeSurfaces()
        {
            _sharp?.Dispose();
            _soft?.Dispose();
            _sharp = null;
            _soft = null;
            _capacity = default;
        }
    }
}
