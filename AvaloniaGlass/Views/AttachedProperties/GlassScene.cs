using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AvaloniaGlass.Views.AttachedProperties
{
    /// <summary>유리가 놓인 바닥의 색. 자식에게 물려주므로 바닥마다 한 번만 지정하면 된다.</summary>
    public static class GlassScene
    {
        public static readonly AttachedProperty<Color> SurfaceProperty =
            AvaloniaProperty.RegisterAttached<Control, Color>("Surface", typeof(GlassScene), Color.FromRgb(251, 251, 252), true);

        public static Color GetSurface(Control control)
        {
            return control.GetValue(SurfaceProperty);
        }

        public static void SetSurface(Control control, Color value)
        {
            control.SetValue(SurfaceProperty, value);
        }

        public static bool IsDark(Color surface)
        {
            return 0.2126 * surface.R + 0.7152 * surface.G + 0.0722 * surface.B < 127;
        }
    }
}
