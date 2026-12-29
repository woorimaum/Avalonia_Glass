using SkiaSharp;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>
    /// 물결 한 번 동안 붙들어 두는 이전 화면의 사진. 렌더 스레드가 만들고 렌더 스레드가 놓는다.
    /// </summary>
    internal sealed class WaveStage
    {
        private readonly Action _onCaptured;

        /// <param name="onCaptured">이전 화면을 찍은 직후 (렌더 스레드에서) 한 번 불린다.</param>
        public WaveStage(Action onCaptured)
        {
            _onCaptured = onCaptured;
        }

        public SKImage? OldPage { get; private set; }

        public SKImage? OldPageSoft { get; private set; }

        public void SetOldPage(SKImage page, SKImage softPage)
        {
            OldPage = page;
            OldPageSoft = softPage;
            _onCaptured();
        }

        public void Release()
        {
            OldPage?.Dispose();
            OldPageSoft?.Dispose();
            OldPage = null;
            OldPageSoft = null;
        }
    }
}
