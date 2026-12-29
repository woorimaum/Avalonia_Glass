using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Features.Rendering;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 창 맨 위에 깔아 두는 막. 화면이 바뀔 때 누른 자리에서 물결이 번지며 새 화면을 드러낸다.
    /// </summary>
    public sealed class SweepOverlay : Control
    {
        private readonly FrameLoop _loop;
        private WaveStage? _stage;
        private TaskCompletionSource? _completion;
        private Action? _change;
        private Point _origin;
        private double _startRadius;
        private double _seconds;
        private bool _isDark;
        private bool _isCaptured;

        public SweepOverlay()
        {
            IsHitTestVisible = false;
            _loop = new FrameLoop(this, Step);
        }

        public bool IsPlaying
        {
            get { return _completion != null; }
        }

        /// <summary>
        /// 지금 화면을 찍고, change 로 화면을 바꾼 다음, origin 에서 물결로 드러낸다.
        /// 물결이 도는 중에 또 부르면 물결 없이 바로 바꾼다.
        /// </summary>
        /// <param name="origin">물결이 시작하는 자리 (이 컨트롤 좌표).</param>
        /// <param name="startRadius">처음 고리의 반지름.</param>
        /// <param name="isDark">바뀐 뒤의 화면이 어두운지.</param>
        /// <param name="change">화면을 바꾸는 일.</param>
        public Task PlayAsync(Point origin, double startRadius, bool isDark, Action change)
        {
            if (IsPlaying)
            {
                // 아직 찍기 전이면 앞선 변경도 잊지 않고 함께 처리한다.
                if (_isCaptured)
                {
                    change();
                }
                else
                {
                    _change += change;
                }

                return _completion!.Task;
            }

            _origin = origin;
            _startRadius = startRadius;
            _isDark = isDark;
            _change = change;
            _seconds = 0;
            _isCaptured = false;
            _completion = new TaskCompletionSource();
            _stage = new WaveStage(() => Dispatcher.UIThread.Post(OnCaptured));
            InvalidateVisual();
            _loop.Wake();
            return _completion.Task;
        }

        public override void Render(DrawingContext context)
        {
            if (_stage == null)
            {
                return;
            }

            WaveFrame? frame = IsPlaying ? WaveTimeline.At(_seconds, Bounds.Size, _origin, _startRadius, _isDark) : null;
            context.Custom(new WaveRenderOperation(_stage, frame, new Rect(Bounds.Size)));
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            _completion?.TrySetResult();
            _completion = null;
            _stage = null;
        }

        private void OnCaptured()
        {
            _isCaptured = true;
            Action? change = _change;
            _change = null;
            change?.Invoke();
        }

        private bool Step(double deltaSeconds)
        {
            if (!IsPlaying)
            {
                return false;
            }

            if (_isCaptured)
            {
                _seconds += deltaSeconds;
            }

            if (_seconds < WaveTimeline.Duration)
            {
                return true;
            }

            // 마지막으로 한 번 더 그려 사진을 놓는다.
            TaskCompletionSource? completion = _completion;
            _completion = null;
            completion?.TrySetResult();
            return false;
        }
    }
}
