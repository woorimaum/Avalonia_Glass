using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Support.Helpers;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>글이 바뀌면 글자가 하나씩 떠오르고, 폭은 새 글에 맞춰 스프링으로 늘고 준다.</summary>
    public sealed class SwapText : Control
    {
        public static readonly StyledProperty<string> TextProperty =
            AvaloniaProperty.Register<SwapText, string>(nameof(Text), string.Empty);

        public static readonly StyledProperty<double> FontSizeProperty =
            TextElement.FontSizeProperty.AddOwner<SwapText>();

        public static readonly StyledProperty<FontWeight> FontWeightProperty =
            TextElement.FontWeightProperty.AddOwner<SwapText>();

        public static readonly StyledProperty<IBrush?> ForegroundProperty =
            TextElement.ForegroundProperty.AddOwner<SwapText>();

        private const double LetterSeconds = 0.28;
        private const double LetterGap = 0.028;
        private const double RiseDistance = 7;

        private static readonly SpringSpec WidthSpring = new(20, 0.85);

        private readonly FrameLoop _loop;
        private readonly Spring _width = new();
        private double _time = double.MaxValue;
        private bool _isMeasured;

        static SwapText()
        {
            AffectsRender<SwapText>(TextProperty, ForegroundProperty);
            AffectsMeasure<SwapText>(TextProperty, FontSizeProperty, FontWeightProperty);
        }

        public SwapText()
        {
            _loop = new FrameLoop(this, Step);
        }

        public string Text
        {
            get { return GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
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
            IBrush brush = Foreground ?? Brushes.Black;
            for (int i = 0; i < Text.Length; i++)
            {
                double progress = Curve.Saturate((_time - i * LetterGap) / LetterSeconds);
                if (progress <= 0)
                {
                    continue;
                }

                double eased = 1 - Math.Pow(1 - progress, 3);
                FormattedText letter = CreateText(Text.Substring(i, 1), brush);
                double left = CreateText(Text[..i], brush).WidthIncludingTrailingWhitespace;
                using (context.PushOpacity(eased))
                {
                    context.DrawText(letter, new Point(left, (Bounds.Height - letter.Height) / 2 + RiseDistance * (1 - eased)));
                }
            }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == TextProperty && _isMeasured)
            {
                _time = 0;
                _loop.Wake();
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            FormattedText text = CreateText(Text, Brushes.Black);
            if (!_isMeasured)
            {
                _isMeasured = true;
                _width.SnapTo(text.WidthIncludingTrailingWhitespace);
            }

            return new Size(Math.Ceiling(Math.Max(0, _width.Value)), Math.Ceiling(text.Height));
        }

        private FormattedText CreateText(string text, IBrush brush)
        {
            return ThemeResource.CreateText(this, text, FontSize, FontWeight, brush);
        }

        private bool Step(double deltaSeconds)
        {
            double goal = CreateText(Text, Brushes.Black).WidthIncludingTrailingWhitespace;
            bool isResizing = _width.Step(goal, WidthSpring, deltaSeconds);
            InvalidateMeasure();

            double end = Text.Length * LetterGap + LetterSeconds;
            _time = Math.Min(end, _time + deltaSeconds);
            return isResizing || _time < end;
        }
    }
}
