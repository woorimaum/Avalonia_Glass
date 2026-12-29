using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Support.Helpers;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>자릿수마다 숫자 띠가 굴러가는 계수기.</summary>
    public sealed class RollingCounter : Control
    {
        public static readonly StyledProperty<int> ValueProperty =
            AvaloniaProperty.Register<RollingCounter, int>(nameof(Value));

        public static readonly StyledProperty<int> DigitsProperty =
            AvaloniaProperty.Register<RollingCounter, int>(nameof(Digits), 1);

        public static readonly StyledProperty<double> FontSizeProperty =
            TextElement.FontSizeProperty.AddOwner<RollingCounter>();

        public static readonly StyledProperty<FontWeight> FontWeightProperty =
            TextElement.FontWeightProperty.AddOwner<RollingCounter>();

        public static readonly StyledProperty<IBrush?> ForegroundProperty =
            TextElement.ForegroundProperty.AddOwner<RollingCounter>();

        private const double SlowestOmega = 9;
        private const double OmegaStep = 2.2;

        private readonly FrameLoop _loop;

        // 자리마다 목표까지 남은 거리. 낮은 자리가 앞에 온다.
        private readonly List<Spring> _wheels = [];

        static RollingCounter()
        {
            AffectsRender<RollingCounter>(ForegroundProperty);
            AffectsMeasure<RollingCounter>(FontSizeProperty, FontWeightProperty);
        }

        public RollingCounter()
        {
            _loop = new FrameLoop(this, Step);
            UpdateWheels();
        }

        public int Value
        {
            get { return GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>최소 자릿수. 모자라면 앞을 0 으로 채운다.</summary>
        public int Digits
        {
            get { return GetValue(DigitsProperty); }
            set { SetValue(DigitsProperty, value); }
        }

        public double FontSize
        {
            get { return GetValue(FontSizeProperty); }
            set { SetValue(FontSizeProperty, value); }
        }

        public FontWeight FontWeight
        {
            get { return GetValue(FontWeightProperty); }
            set { SetValue(FontWeightProperty, value); }
        }

        public IBrush? Foreground
        {
            get { return GetValue(ForegroundProperty); }
            set { SetValue(ForegroundProperty, value); }
        }

        public override void Render(DrawingContext context)
        {
            FormattedText widest = CreateDigit(0);
            using (context.PushClip(new Rect(Bounds.Size)))
            {
                for (int i = 0; i < _wheels.Count; i++)
                {
                    double left = (_wheels.Count - 1 - i) * widest.Width;
                    DrawWheel(context, GoalOf(Value, i) + _wheels[i].Value, left, widest.Width, widest.Height);
                }
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            FormattedText widest = CreateDigit(0);
            return new Size(widest.Width * _wheels.Count, widest.Height);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == DigitsProperty)
            {
                UpdateWheels();
            }
            else if (change.Property == ValueProperty)
            {
                UpdateWheels();
                Roll(change.GetOldValue<int>(), change.GetNewValue<int>());
            }
        }

        private static int GoalOf(int value, int wheel)
        {
            return value / (int)Math.Pow(10, wheel);
        }

        private FormattedText CreateDigit(int digit)
        {
            string text = digit.ToString(CultureInfo.InvariantCulture);
            return ThemeResource.CreateText(this, text, FontSize, FontWeight, Foreground ?? Brushes.Black);
        }

        private void DrawWheel(DrawingContext context, double position, double left, double width, double height)
        {
            int nearest = (int)Math.Round(position);
            for (int i = nearest - 1; i <= nearest + 1; i++)
            {
                double away = i - position;
                double opacity = 1 - Curve.SmoothStep(0.15, 0.95, Math.Abs(away));
                if (opacity <= 0)
                {
                    continue;
                }

                FormattedText text = CreateDigit(((i % 10) + 10) % 10);
                using (context.PushOpacity(opacity))
                {
                    context.DrawText(text, new Point(left + (width - text.Width) / 2, away * height));
                }
            }
        }

        private void UpdateWheels()
        {
            int count = Math.Max(Digits, Math.Max(0, Value).ToString(CultureInfo.InvariantCulture).Length);
            while (_wheels.Count < count)
            {
                _wheels.Add(new Spring());
            }

            if (_wheels.Count > count)
            {
                _wheels.RemoveRange(count, _wheels.Count - count);
            }

            InvalidateMeasure();
        }

        private void Roll(int from, int to)
        {
            for (int i = 0; i < _wheels.Count; i++)
            {
                double left = _wheels[i].Value + GoalOf(from, i) - GoalOf(to, i);
                _wheels[i].Value = TopLevel.GetTopLevel(this) == null ? 0 : left;
            }

            InvalidateVisual();
            _loop.Wake();
        }

        private bool Step(double deltaSeconds)
        {
            bool isMoving = false;
            for (int i = 0; i < _wheels.Count; i++)
            {
                // 낮은 자리부터 먼저 멎는다.
                var spec = new SpringSpec(SlowestOmega + OmegaStep * (_wheels.Count - i), 0.82);
                isMoving |= _wheels[i].Step(0, spec, deltaSeconds);
            }

            return isMoving;
        }
    }
}
