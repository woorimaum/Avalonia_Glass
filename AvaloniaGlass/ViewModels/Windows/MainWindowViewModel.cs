using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.ViewModels.Pages;

using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaGlass.ViewModels.Windows
{
    public sealed partial class MainWindowViewModel : ObservableObject
    {
        private readonly HomePageViewModel _home = new();
        private readonly ComponentsPageViewModel _components = new();
        private readonly IconsPageViewModel _icons = new();

        /// <summary>탭에서 고른 자리. 화면은 물결이 준비된 다음 ShowPage 로 바뀐다.</summary>
        [ObservableProperty]
        private int _selectedTab;

        [ObservableProperty]
        private ObservableObject _page;

        public MainWindowViewModel()
        {
            _page = _home;
        }

        public IReadOnlyList<string> TabNames { get; } = ["홈", "컴포넌트", "아이콘"];

        public void ShowPage(PageType page)
        {
            SelectedTab = (int)page;
            Page = page switch
            {
                PageType.Components => _components,
                PageType.Icons => _icons,
                _ => _home
            };
        }
    }
}
