using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.Models.Messaging;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace AvaloniaGlass.ViewModels.Pages
{
    public sealed partial class HomePageViewModel : ObservableObject
    {
        [RelayCommand]
        private static void Explore()
        {
            WeakReferenceMessenger.Default.Send(new NavigateMessage(PageType.Components));
        }
    }
}
