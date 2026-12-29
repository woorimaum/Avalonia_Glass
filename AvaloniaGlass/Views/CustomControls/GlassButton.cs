using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;

using AvaloniaGlass.Common.Enums;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>유리 단추. 커서가 올라오면 아이콘도 함께 움직인다.</summary>
    public class GlassButton : Button
    {
        public static readonly StyledProperty<GlassMaterial> MaterialProperty =
            GlassLayer.MaterialProperty.AddOwner<GlassButton>();

        public static readonly StyledProperty<Color> FillProperty =
            GlassLayer.FillProperty.AddOwner<GlassButton>();

        public static readonly StyledProperty<double> TintProperty =
            GlassLayer.TintProperty.AddOwner<GlassButton>();

        public static readonly StyledProperty<string?> IconProperty =
            AvaloniaProperty.Register<GlassButton, string?>(nameof(Icon));

        public static readonly StyledProperty<double> IconSizeProperty =
            AvaloniaProperty.Register<GlassButton, double>(nameof(IconSize), 18);

        private GlassIcon? _icon;

        static GlassButton()
        {
            // 그림자와 부푼 몸이 컨트롤 바깥으로 나간다.
            ClipToBoundsProperty.OverrideDefaultValue<GlassButton>(false);
        }

        public GlassMaterial Material
        {
            get { return GetValue(MaterialProperty); }
            set { SetValue(MaterialProperty, value); }
        }

        public Color Fill
        {
            get { return GetValue(FillProperty); }
            set { SetValue(FillProperty, value); }
        }

        public double Tint
        {
            get { return GetValue(TintProperty); }
            set { SetValue(TintProperty, value); }
        }

        public string? Icon
        {
            get { return GetValue(IconProperty); }
            set { SetValue(IconProperty, value); }
        }

        public double IconSize
        {
            get { return GetValue(IconSizeProperty); }
            set { SetValue(IconSizeProperty, value); }
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            _icon = e.NameScope.Find<GlassIcon>("PART_Icon");
            GlassLayer? layer = e.NameScope.Find<GlassLayer>("PART_Glass");
            if (layer != null)
            {
                layer.ContentTarget = e.NameScope.Find<Control>("PART_Content");
            }
        }

        protected override void OnPointerEntered(PointerEventArgs e)
        {
            base.OnPointerEntered(e);
            _icon?.Play();
        }
    }
}
