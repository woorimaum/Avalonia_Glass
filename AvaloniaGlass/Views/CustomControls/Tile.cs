using Avalonia;
using Avalonia.Controls.Primitives;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>컨트롤 하나를 무대 위에 올려 이름과 설명을 붙인 칸.</summary>
    public sealed class Tile : HeaderedContentControl
    {
        public static readonly StyledProperty<string> DescriptionProperty =
            AvaloniaProperty.Register<Tile, string>(nameof(Description), string.Empty);

        public string Description
        {
            get { return GetValue(DescriptionProperty); }
            set { SetValue(DescriptionProperty, value); }
        }
    }
}
