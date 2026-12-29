using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using AvaloniaGlass.Features.Motion;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 알림이 아래에서 튀어 올라 쌓이는 자리. 흐려지게 하면 유리가 뒤를 읽지 못하므로 밀려 들어오고 밀려 나가기만 한다.
    /// </summary>
    public sealed class ToastHost : Panel
    {
        private const double VisibleSeconds = 2.8;
        private const double Gap = 10;
        private const double BottomMargin = 28;
        private const double HiddenMargin = 50;
        private const int MaxCount = 3;

        private static readonly SpringSpec RiseSpring = new(13, 0.62);
        private static readonly SpringSpec LeaveSpring = new(11, 1);

        private readonly FrameLoop _loop;

        public ToastHost()
        {
            IsHitTestVisible = false;
            _loop = new FrameLoop(this, Step);
        }

        public void Show(string text, string icon)
        {
            var toast = new GlassToast { Text = text, Icon = icon };
            toast.Offset.SnapTo(HiddenOffset(toast));
            Children.Add(toast);

            // 넘치면 가장 오래된 것부터 나가게 한다.
            int extra = Children.Count - MaxCount;
            for (int i = 0; i < extra; i++)
            {
                ToastAt(i).Age = Math.Max(ToastAt(i).Age, VisibleSeconds);
            }

            _loop.Wake();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            foreach (Control child in Children)
            {
                child.Measure(Size.Infinity);
            }

            return default;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            foreach (Control child in Children)
            {
                Size size = child.DesiredSize;
                child.Arrange(new Rect(new Point((finalSize.Width - size.Width) / 2, finalSize.Height - BottomMargin - size.Height), size));
            }

            return finalSize;
        }

        private static double HiddenOffset(GlassToast toast)
        {
            return Math.Max(toast.Bounds.Height, 48) + BottomMargin + HiddenMargin;
        }

        private GlassToast ToastAt(int index)
        {
            return (GlassToast)Children[index];
        }

        private bool Step(double deltaSeconds)
        {
            // 새 알림이 맨 아래, 먼저 온 알림은 위로 밀려 올라간다.
            double stack = 0;
            for (int i = Children.Count - 1; i >= 0; i--)
            {
                GlassToast toast = ToastAt(i);
                toast.Age += deltaSeconds;
                bool isLeaving = toast.Age >= VisibleSeconds;
                bool isMoving = toast.Offset.Step(isLeaving ? HiddenOffset(toast) : -stack, isLeaving ? LeaveSpring : RiseSpring, deltaSeconds);
                toast.RenderTransform = new TranslateTransform(0, toast.Offset.Value);

                if (isLeaving && !isMoving)
                {
                    Children.RemoveAt(i);
                }
                else if (!isLeaving)
                {
                    stack += toast.Bounds.Height + Gap;
                }
            }

            return Children.Count > 0;
        }
    }
}
