using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;

using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.Models.Messaging;
using AvaloniaGlass.ViewModels.Windows;
using AvaloniaGlass.Views.CustomControls;

using CommunityToolkit.Mvvm.Messaging;

namespace AvaloniaGlass.Views.Windows
{
    public sealed partial class MainWindow : Window
    {
        private const double TabStartRadius = 10;

        private PageType _shownPage;
        private Point? _lastPressed;

        public MainWindow()
        {
            InitializeComponent();
            ThemeButton.Click += HandleThemeButtonClick;
            PageTabs.PropertyChanged += HandleTabsPropertyChanged;

            // 물결은 마지막으로 누른 자리에서 시작한다.
            AddHandler(PointerReleasedEvent, (_, e) => _lastPressed = e.GetPosition(Sweep), RoutingStrategies.Tunnel);

            // 머리글 유리 뒤로 화면이 지나가면 다시 굴절시킨다.
            AddHandler(ScrollViewer.ScrollChangedEvent, (_, _) => HeaderGlass.InvalidateVisual());
        }

        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);
            WeakReferenceMessenger.Default.Register<MainWindow, ToastMessage>(this, (window, message) => window.Toasts.Show(message.Text, message.Icon));
            WeakReferenceMessenger.Default.Register<MainWindow, NavigateMessage>(this, (window, message) => window.Navigate(message.Page));
        }

        protected override void OnClosed(EventArgs e)
        {
            WeakReferenceMessenger.Default.UnregisterAll(this);
            base.OnClosed(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            // 글쇠로 화면을 바꾸면 지난번 누른 자리가 아니라 탭에서 물결이 시작한다.
            _lastPressed = null;
            base.OnKeyDown(e);
        }

        private void HandleTabsPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == GlassTabs.SelectedIndexProperty)
            {
                Navigate((PageType)PageTabs.SelectedIndex);
            }
        }

        private void HandleThemeButtonClick(object? sender, RoutedEventArgs e)
        {
            if (Application.Current is not { } application)
            {
                return;
            }

            bool isDark = ActualThemeVariant != ThemeVariant.Dark;
            _ = Sweep.PlayAsync(CenterOf(ThemeButton), ThemeButton.Bounds.Width / 2, isDark, () =>
            {
                application.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
                ThemeButton.Icon = isDark ? "sun" : "moon";
            });
        }

        private void Navigate(PageType page)
        {
            if (DataContext is not MainWindowViewModel viewModel || page == _shownPage)
            {
                return;
            }

            _shownPage = page;
            Point origin = _lastPressed ?? CenterOf(PageTabs);
            bool isDark = ActualThemeVariant == ThemeVariant.Dark;
            _ = Sweep.PlayAsync(origin, TabStartRadius, isDark, () => viewModel.ShowPage(page));
        }

        private Point CenterOf(Visual visual)
        {
            return visual.TranslatePoint(new Rect(visual.Bounds.Size).Center, Sweep) ?? new Rect(Bounds.Size).Center;
        }
    }
}
