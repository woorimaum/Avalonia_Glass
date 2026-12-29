using Avalonia;
using Avalonia.Controls;

using AvaloniaGlass.Features.Motion;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>들어 있는 것의 크기를 스프링으로 따라가는 상자. 넘치는 부분은 잘린다.</summary>
    public sealed class SpringSizeBox : Decorator
    {
        private static readonly SpringSpec DefaultSpring = new(14, 0.86);

        private readonly FrameLoop _loop;
        private readonly Spring _width = new();
        private readonly Spring _height = new();
        private bool _isPlaced;
        private Size _goal;

        public SpringSizeBox()
        {
            ClipToBounds = true;
            _loop = new FrameLoop(this, Step);
        }

        public bool AnimatesWidth { get; set; }

        public bool AnimatesHeight { get; set; } = true;

        public SpringSpec Spring { get; set; } = DefaultSpring;

        /// <summary>처음 자리를 잡을 때 움직이지 않고 바로 그 크기가 된다.</summary>
        public void Snap()
        {
            _isPlaced = false;
            InvalidateMeasure();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            if (Child == null)
            {
                return default;
            }

            Child.Measure(new Size(AnimatesWidth ? double.PositiveInfinity : availableSize.Width, double.PositiveInfinity));
            Size goal = Child.DesiredSize;
            if (!_isPlaced)
            {
                _isPlaced = true;
                _width.SnapTo(goal.Width);
                _height.SnapTo(goal.Height);
            }

            if (goal != _goal)
            {
                _goal = goal;
                _loop.Wake();
            }

            return new Size(AnimatesWidth ? Math.Max(0, _width.Value) : goal.Width, AnimatesHeight ? Math.Max(0, _height.Value) : goal.Height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            Child?.Arrange(new Rect(new Size(AnimatesWidth ? _goal.Width : finalSize.Width, _goal.Height)));
            return finalSize;
        }

        private bool Step(double deltaSeconds)
        {
            bool isMoving = _width.Step(_goal.Width, Spring, deltaSeconds);
            isMoving |= _height.Step(_goal.Height, Spring, deltaSeconds);
            InvalidateMeasure();
            return isMoving;
        }
    }
}
