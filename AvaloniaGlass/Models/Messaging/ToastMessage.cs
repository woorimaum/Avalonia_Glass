namespace AvaloniaGlass.Models.Messaging
{
    /// <summary>창 아래에 알림을 띄워 달라는 요청.</summary>
    public sealed record ToastMessage(string Text, string Icon);
}
