using AvaloniaGlass.Common.Enums;

namespace AvaloniaGlass.Models.Messaging
{
    /// <summary>다른 화면으로 넘어가 달라는 요청.</summary>
    public sealed record NavigateMessage(PageType Page);
}
