using Avalonia.Controls;

using AvaloniaGlass.ViewModels.Pages;

namespace AvaloniaGlass.Views.Pages
{
    public sealed partial class ComponentsPage : UserControl
    {
        public ComponentsPage()
        {
            InitializeComponent();

            // 검사는 칸이 한다. 통과했을 때만 뷰 모델에 맡긴다.
            SubscribeButton.Click += (_, _) => Submit();
            EmailInput.Submitted += (_, _) => Submit();
        }

        private void Submit()
        {
            if (EmailInput.Validate() && DataContext is ComponentsPageViewModel viewModel)
            {
                viewModel.SubscribeCommand.Execute(null);
            }
        }
    }
}
