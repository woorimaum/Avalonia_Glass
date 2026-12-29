using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

using AvaloniaGlass.Models;
using AvaloniaGlass.Models.Messaging;
using AvaloniaGlass.Views.CustomControls;

using CommunityToolkit.Mvvm.Messaging;

namespace AvaloniaGlass.Views.Pages
{
    public sealed partial class IconsPage : UserControl
    {
        public IconsPage()
        {
            InitializeComponent();
        }

        private static void PlayIcon(object? sender)
        {
            (sender as Control)?.FindDescendantOfType<GlassIcon>()?.Play();
        }

        private void HandleIconPointerEntered(object? sender, PointerEventArgs e)
        {
            PlayIcon(sender);
        }

        private async void HandleIconClick(object? sender, RoutedEventArgs e)
        {
            IClipboard? clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null || (sender as Control)?.DataContext is not IconInfo icon)
            {
                return;
            }

            PlayIcon(sender);
            try
            {
                await clipboard.SetTextAsync(icon.PathData);
            }
            catch (Exception)
            {
                // 다른 프로그램이 클립보드를 쥐고 있으면 실패한다. 앱이 죽을 일은 아니다.
                WeakReferenceMessenger.Default.Send(new ToastMessage("클립보드를 쓸 수 없습니다", "close"));
                return;
            }

            WeakReferenceMessenger.Default.Send(new ToastMessage($"{icon.Name} 경로를 복사했습니다", "copy"));
        }
    }
}
