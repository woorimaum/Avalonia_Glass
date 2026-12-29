using Avalonia;
using Avalonia.Controls;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>내용을 담는 유리 카드. 뒤로 지나가는 색이 테두리에서 휜다.</summary>
    public class GlassCard : ContentControl
    {
        public static readonly StyledProperty<bool> IsLiveProperty =
            GlassLayer.IsLiveProperty.AddOwner<GlassCard>();

        public static readonly StyledProperty<double> TintProperty =
            GlassLayer.TintProperty.AddOwner<GlassCard>();

        static GlassCard()
        {
            // 그림자와 부푼 몸이 컨트롤 바깥으로 나간다.
            ClipToBoundsProperty.OverrideDefaultValue<GlassCard>(false);
        }

        public bool IsLive
        {
            get { return GetValue(IsLiveProperty); }
            set { SetValue(IsLiveProperty, value); }
        }

        public double Tint
        {
            get { return GetValue(TintProperty); }
            set { SetValue(TintProperty, value); }
        }
    }
}
