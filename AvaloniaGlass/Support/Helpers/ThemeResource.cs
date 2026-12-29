using System.Globalization;

using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace AvaloniaGlass.Support.Helpers
{
    /// <summary>직접 그리는 컨트롤이 테마 색과 글꼴을 읽는 통로.</summary>
    public static class ThemeResource
    {
        public static Color GetColor(Control control, string key)
        {
            bool isFound = control.TryFindResource(key, control.ActualThemeVariant, out object? value);
            return isFound && value is Color color ? color : Colors.Transparent;
        }

        public static IBrush GetBrush(Control control, string key)
        {
            return new SolidColorBrush(GetColor(control, key));
        }

        public static FormattedText CreateText(Control control, string text, double size, FontWeight weight, IBrush brush)
        {
            var typeface = new Typeface(TextElement.GetFontFamily(control), FontStyle.Normal, weight);
            return new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, size, brush);
        }

        public static Color Mix(Color from, Color to, double amount)
        {
            double ratio = Math.Clamp(amount, 0, 1);
            return Color.FromArgb(
                (byte)(from.A + (to.A - from.A) * ratio),
                (byte)(from.R + (to.R - from.R) * ratio),
                (byte)(from.G + (to.G - from.G) * ratio),
                (byte)(from.B + (to.B - from.B) * ratio));
        }
    }
}
