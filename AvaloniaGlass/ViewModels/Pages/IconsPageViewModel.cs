using AvaloniaGlass.Models;

using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaGlass.ViewModels.Pages
{
    public sealed partial class IconsPageViewModel : ObservableObject
    {
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Icons))]
        [NotifyPropertyChangedFor(nameof(HasNoResult))]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private double _iconSize = 26;

        [ObservableProperty]
        private double _strokeWidth = 1.8;

        public IReadOnlyList<IconInfo> Icons
        {
            get
            {
                string keyword = SearchText.Trim();
                return IconLibrary.All.FindAll(icon => Matches(icon, keyword));
            }
        }

        public bool HasNoResult
        {
            get { return Icons.Count == 0; }
        }

        private static bool Matches(IconInfo icon, string keyword)
        {
            return keyword.Length == 0
                || icon.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || icon.Label.Contains(keyword, StringComparison.OrdinalIgnoreCase);
        }
    }
}
