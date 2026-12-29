namespace AvaloniaGlass.Common.Enums
{
    public enum MenuItemKind
    {
        /// <summary>누르면 일을 하고 메뉴가 닫힌다.</summary>
        Action,

        /// <summary>켜고 끄는 선택지. 메뉴가 열려 있는 채로 남는다.</summary>
        Check,

        /// <summary>같은 GroupName 끼리 하나만 고르는 선택지. 메뉴가 열려 있는 채로 남는다.</summary>
        Radio
    }
}
