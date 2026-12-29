namespace AvaloniaGlass.Common.Enums
{
    /// <summary>면이 컨트롤에서 열리는 방식.</summary>
    public enum PopupMotion
    {
        /// <summary>컨트롤 전체에서 목록이 부풀어 나오고, 둘 사이의 목이 늘어나다 끊어진다.</summary>
        Neck,

        /// <summary>컨트롤이 제자리에서 면으로 펼쳐진다. 컨트롤이 면의 한가운데에 놓인다.</summary>
        Morph,

        /// <summary>컨트롤의 유리가 면 쪽으로 던져져 부풀었다가 면에 내려앉는다.</summary>
        Grow
    }
}
