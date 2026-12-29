using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace AvaloniaGlass.Features.Motion
{
    /// <summary>
    /// 컨트롤 하나의 프레임 루프. 스프링이 움직이는 동안만 돌고, 멈추면 완전히 쉰다.
    /// </summary>
    public sealed class FrameLoop
    {
        private const double FirstFrameSeconds = 1.0 / 60;
        private const double LongestFrameSeconds = 1.0 / 20;

        private readonly Visual _owner;
        private readonly Func<double, bool> _step;
        private bool _isRunning;
        private TimeSpan? _lastFrame;

        /// <param name="owner">움직일 때마다 다시 그릴 컨트롤.</param>
        /// <param name="step">경과 시간(초)을 받아 스프링을 진행하고, 아직 움직이면 true 를 돌려준다.</param>
        public FrameLoop(Visual owner, Func<double, bool> step)
        {
            _owner = owner;
            _step = step;
            _owner.AttachedToVisualTree += (_, _) => Wake();
        }

        public void Wake()
        {
            if (_isRunning)
            {
                return;
            }

            TopLevel? topLevel = TopLevel.GetTopLevel(_owner);
            if (topLevel == null)
            {
                return;
            }

            _isRunning = true;
            _lastFrame = null;
            topLevel.RequestAnimationFrame(OnFrame);
        }

        private void OnFrame(TimeSpan now)
        {
            TopLevel? topLevel = TopLevel.GetTopLevel(_owner);
            if (topLevel == null)
            {
                // 화면에서 빠졌다. 다시 붙을 때 AttachedToVisualTree 가 깨운다.
                _isRunning = false;
                return;
            }

            double deltaSeconds = _lastFrame == null ? FirstFrameSeconds : (now - _lastFrame.Value).TotalSeconds;
            _lastFrame = now;

            bool isMoving = _step(Math.Clamp(deltaSeconds, 0, LongestFrameSeconds));
            if (!isMoving || IsOnScreen(topLevel))
            {
                _owner.InvalidateVisual();
            }

            if (isMoving)
            {
                topLevel.RequestAnimationFrame(OnFrame);
            }
            else
            {
                _isRunning = false;
            }
        }

        /// <summary>스크롤로 화면 밖에 나간 컨트롤은 시간만 흐르게 하고 그리지 않는다.</summary>
        private bool IsOnScreen(TopLevel topLevel)
        {
            Matrix? transform = _owner.TransformToVisual(topLevel);
            if (transform == null)
            {
                return false;
            }

            Rect placed = new Rect(_owner.Bounds.Size).TransformToAABB(transform.Value).Inflate(80);
            return placed.Intersects(new Rect(topLevel.ClientSize));
        }
    }
}
