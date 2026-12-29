using System.Globalization;
using System.Windows.Input;

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Models;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 여러 갈래를 한꺼번에 찾는 칸. 비어 있는 채로 가리키거나 초점을 두고 잠시 기다리면 갈래들이 칸의 끝에서 물방울로 맺혀 나온다.
    /// 글을 쓰면 물방울은 녹아 들어가고, 칸이 아래로 자라 찾은 것을 보여 준다.
    /// </summary>
    public sealed class GlassSearch : UserControl
    {
        public static readonly StyledProperty<IReadOnlyList<SearchLayer>> LayersProperty =
            AvaloniaProperty.Register<GlassSearch, IReadOnlyList<SearchLayer>>(nameof(Layers), []);

        public static readonly StyledProperty<string?> QueryProperty =
            AvaloniaProperty.Register<GlassSearch, string?>(nameof(Query), defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<string?> WatermarkProperty =
            AvaloniaProperty.Register<GlassSearch, string?>(nameof(Watermark));

        public static readonly StyledProperty<string> EmptyTextProperty =
            AvaloniaProperty.Register<GlassSearch, string>(nameof(EmptyText), "찾는 것이 없습니다");

        /// <summary>고른 것을 받는 명령. 매개변수는 SearchResult 다.</summary>
        public static readonly StyledProperty<ICommand?> ActionCommandProperty =
            AvaloniaProperty.Register<GlassSearch, ICommand?>(nameof(ActionCommand));

        public static readonly StyledProperty<int> LimitProperty =
            AvaloniaProperty.Register<GlassSearch, int>(nameof(Limit), 6);

        /// <summary>빈 칸이 갈래를 내보내기까지 기다리는 시간.</summary>
        public static readonly StyledProperty<TimeSpan> LayersAfterProperty =
            AvaloniaProperty.Register<GlassSearch, TimeSpan>(nameof(LayersAfter), TimeSpan.FromSeconds(2));

        private const double RowHeight = 48;
        private const double DropSize = 40;
        private const double DropStep = 48;
        private const double DropStagger = 0.14;

        private static readonly SpringSpec BudSpring = new(7.5, 0.68);
        private static readonly SpringSpec MeltSpring = new(20, 1);
        private static readonly CompareInfo Compare = CultureInfo.CurrentCulture.CompareInfo;
        private static readonly CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

        private readonly FrameLoop _loop;
        private readonly Spring _bud = new();
        private readonly Canvas _dropLayer = new() { Height = RowHeight, VerticalAlignment = VerticalAlignment.Top };
        private readonly Panel _body = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        private readonly TextBox _box = new() { Classes = { "bare" } };
        private readonly TextBlock _ghost = new() { VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        private readonly Border _chip = new();
        private readonly TextBlock _chipText = new() { FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
        private readonly GlassIcon _chipIcon = new() { Size = 14, VerticalAlignment = VerticalAlignment.Center };
        private readonly StackPanel _results = new() { MaxHeight = 0 };
        private readonly StackPanel _chips = new() { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(12, 10, 12, 4) };
        private readonly StackPanel _list = new() { Margin = new Thickness(6, 2, 6, 8) };
        private readonly TextBlock _empty = new() { Margin = new Thickness(18, 12, 18, 18), FontSize = 14 };
        private readonly List<GlassButton> _drops = [];
        private List<SearchResult> _found = [];
        private SearchLayer? _layer;
        private string? _completion;
        private double _idle;
        private int _current;
        private bool _isSyncing;

        public GlassSearch()
        {
            _loop = new FrameLoop(this, Step);
            Content = BuildTree();
            AddHandler(KeyDownEvent, HandleKeyDown, RoutingStrategies.Tunnel);
            _box.TextChanged += (_, _) =>
            {
                if (!_isSyncing)
                {
                    SetCurrentValue(QueryProperty, _box.Text);
                }
            };
        }

        public IReadOnlyList<SearchLayer> Layers
        {
            get { return GetValue(LayersProperty); }
            set { SetValue(LayersProperty, value); }
        }

        public string? Query
        {
            get { return GetValue(QueryProperty); }
            set { SetValue(QueryProperty, value); }
        }

        public string? Watermark
        {
            get { return GetValue(WatermarkProperty); }
            set { SetValue(WatermarkProperty, value); }
        }

        public string EmptyText
        {
            get { return GetValue(EmptyTextProperty); }
            set { SetValue(EmptyTextProperty, value); }
        }

        public ICommand? ActionCommand
        {
            get { return GetValue(ActionCommandProperty); }
            set { SetValue(ActionCommandProperty, value); }
        }

        public int Limit
        {
            get { return GetValue(LimitProperty); }
            set { SetValue(LimitProperty, value); }
        }

        public TimeSpan LayersAfter
        {
            get { return GetValue(LayersAfterProperty); }
            set { SetValue(LayersAfterProperty, value); }
        }

        private double DropRoom
        {
            get { return _drops.Count * DropStep + 4; }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == LayersProperty)
            {
                BuildDroplets();
                UpdateResults();
            }
            else if (change.Property == QueryProperty)
            {
                if (_box.Text != Query)
                {
                    _isSyncing = true;
                    _box.Text = Query;
                    _box.CaretIndex = Query?.Length ?? 0;
                    _isSyncing = false;
                }

                UpdateResults();
                _loop.Wake();
            }
            else if (change.Property == WatermarkProperty)
            {
                _box.PlaceholderText = Watermark;
            }
            else if (change.Property == EmptyTextProperty)
            {
                _empty.Text = EmptyText;
            }
            else if (change.Property == IsKeyboardFocusWithinProperty || change.Property == IsPointerOverProperty)
            {
                _loop.Wake();
            }
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            Size size = base.ArrangeOverride(finalSize);
            PlaceBody();
            return size;
        }

        /// <summary>찾는 말이 이름의 처음, 낱말의 처음, 가운데, 찾을 말 순으로 앞에 선다. 대소문자와 꾸밈표는 가리지 않는다.</summary>
        private static int Rank(SearchItem item, string query)
        {
            if (Compare.IsPrefix(item.Title, query, Loose))
            {
                return 0;
            }

            string[] words = item.Title.Split([' ', '-', '_', '.', '·'], StringSplitOptions.RemoveEmptyEntries);
            if (words.Any(word => Compare.IsPrefix(word, query, Loose)))
            {
                return 1;
            }

            if (Compare.IndexOf(item.Title, query, Loose) >= 0)
            {
                return 2;
            }

            bool isKeyword = item.Keywords?.Any(keyword => Compare.IndexOf(keyword, query, Loose) >= 0) == true
                || (item.Subtitle != null && Compare.IndexOf(item.Subtitle, query, Loose) >= 0);
            return isKeyword ? 3 : -1;
        }

        private Control BuildTree()
        {
            var searchIcon = new GlassIcon { Kind = "search", Size = 18, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
            searchIcon.Bind(GlassIcon.ForegroundProperty, searchIcon.GetResourceObservable("MutedBrush"));

            _chip.CornerRadius = new CornerRadius(11);
            _chip.Padding = new Thickness(8, 3, 10, 3);
            _chip.Margin = new Thickness(0, 0, 8, 0);
            _chip.VerticalAlignment = VerticalAlignment.Center;
            _chip.IsVisible = false;
            _chip.Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Children = { _chipIcon, _chipText } };
            _chip.Bind(Border.BackgroundProperty, _chip.GetResourceObservable("TrackBrush"));

            _ghost.Bind(TextBlock.ForegroundProperty, _ghost.GetResourceObservable("MutedBrush"));
            _empty.Bind(TextBlock.ForegroundProperty, _empty.GetResourceObservable("MutedBrush"));
            _empty.Text = EmptyText;

            var row = new Grid { Height = RowHeight, ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*"), Margin = new Thickness(18, 0, 18, 0) };
            var field = new Panel { Children = { _ghost, _box } };
            Grid.SetColumn(_chip, 1);
            Grid.SetColumn(field, 2);
            row.Children.Add(searchIcon);
            row.Children.Add(_chip);
            row.Children.Add(field);

            var line = new Border { Height = 1, Margin = new Thickness(18, 0) };
            line.Bind(Border.BackgroundProperty, line.GetResourceObservable("LineBrush"));
            _results.Children.Add(line);
            _results.Children.Add(_chips);
            _results.Children.Add(_list);
            _results.Children.Add(_empty);

            var glass = new GlassLayer { IsSwelling = false, Tint = 0.74, BlurRadius = 3.5, Radius = 24 };
            _body.Children.Add(glass);
            _body.Children.Add(new StackPanel { Children = { row, new SpringSizeBox { Child = _results, Spring = new SpringSpec(13, 0.8) } } });
            _body.Background = Brushes.Transparent;
            _body.Cursor = new Cursor(StandardCursorType.Ibeam);
            _body.PointerPressed += (_, e) =>
            {
                if (e.Source == _body)
                {
                    _box.Focus();
                }
            };

            // 물방울은 몸통 아래에 깔려 있다가 몸통의 끝에서 빠져나온다.
            return new Panel { Children = { _dropLayer, _body } };
        }

        private void BuildDroplets()
        {
            _dropLayer.Children.Clear();
            _drops.Clear();
            foreach (SearchLayer layer in Layers)
            {
                var drop = new GlassButton
                {
                    Width = DropSize,
                    Height = DropSize,
                    Padding = default,
                    Icon = layer.Icon,
                    IconSize = 17,
                    Tint = 0.74,
                    IsVisible = false
                };
                ToolTip.SetTip(drop, layer.Name);
                AutomationProperties.SetName(drop, layer.Name);
                drop.Click += (_, _) => ChooseLayer(layer);
                Canvas.SetTop(drop, (RowHeight - DropSize) / 2);
                _dropLayer.Children.Add(drop);
                _drops.Add(drop);
            }
        }

        private void ChooseLayer(SearchLayer? layer)
        {
            _layer = layer;
            _chip.IsVisible = layer != null;
            if (layer != null)
            {
                _chipIcon.Kind = layer.Icon;
                _chipText.Text = layer.Name;
            }

            _idle = 0;
            _box.Focus();
            UpdateResults();
            _loop.Wake();
        }

        private void UpdateResults()
        {
            string query = Query?.Trim() ?? string.Empty;
            bool isShown = query.Length > 0;
            _results.MaxHeight = isShown ? double.PositiveInfinity : 0;
            if (!isShown)
            {
                _completion = null;
                UpdateGhost();
                return;
            }

            IEnumerable<SearchLayer> layers = _layer != null ? [_layer] : Layers;
            List<SearchResult> ranked = layers
                .SelectMany((layer, layerIndex) => layer.Items.Select((item, itemIndex) => (Result: new SearchResult(layer, item), Rank: Rank(item, query), Order: layerIndex * 1000 + itemIndex)))
                .Where(entry => entry.Rank >= 0)
                .OrderBy(entry => entry.Rank)
                .ThenBy(entry => entry.Order)
                .Select(entry => entry.Result)
                .ToList();
            _found = ranked.Take(Limit).ToList();
            _current = 0;

            BuildChips(ranked);
            _list.Children.Clear();
            foreach (SearchResult result in _found)
            {
                var row = new GlassMenuItem
                {
                    Icon = result.Item.Icon ?? result.Layer.Icon,
                    Text = result.Item.Title,
                    Shortcut = result.Item.Subtitle ?? result.Layer.Name,
                    Focusable = false
                };
                row.Click += (_, _) => Run(result);
                _list.Children.Add(row);
            }

            _empty.IsVisible = _found.Count == 0;
            HighlightCurrent();

            SearchItem? best = _found.FirstOrDefault()?.Item;
            _completion = best != null && Compare.IsPrefix(best.Title, query, Loose) && best.Title.Length > query.Length ? best.Title : null;
            UpdateGhost();
        }

        private void BuildChips(List<SearchResult> ranked)
        {
            _chips.Children.Clear();
            _chips.IsVisible = _layer == null;
            if (_layer != null)
            {
                return;
            }

            foreach (IGrouping<SearchLayer, SearchResult> group in ranked.GroupBy(result => result.Layer))
            {
                SearchLayer layer = group.Key;
                var pill = new Border
                {
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(10, 4),
                    Child = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 5,
                        Children =
                        {
                            new GlassIcon { Kind = layer.Icon, Size = 13, VerticalAlignment = VerticalAlignment.Center },
                            new TextBlock { Text = $"{layer.Name} {group.Count()}", FontSize = 12, FontWeight = FontWeight.Medium, VerticalAlignment = VerticalAlignment.Center }
                        }
                    }
                };
                pill.Bind(Border.BackgroundProperty, pill.GetResourceObservable("TrackBrush"));
                var chip = new Button { Content = pill, Focusable = false };
                chip.Bind(ThemeProperty, chip.GetResourceObservable("BareButton"));
                chip.Click += (_, _) => ChooseLayer(layer);
                _chips.Children.Add(chip);
            }
        }

        private void HighlightCurrent()
        {
            for (int i = 0; i < _list.Children.Count; i++)
            {
                _list.Children[i].Classes.Set("current", i == _current);
            }
        }

        /// <summary>쓴 글 뒤에 가장 잘 맞는 이름의 나머지를 옅게 이어 쓴다.</summary>
        private void UpdateGhost()
        {
            _ghost.Inlines?.Clear();
            string typed = Query ?? string.Empty;
            if (_completion == null || typed.Length == 0)
            {
                return;
            }

            _ghost.Inlines ??= [];
            _ghost.Inlines.Add(new Run(typed) { Foreground = Brushes.Transparent });
            _ghost.Inlines.Add(new Run(_completion[typed.Length..]));
        }

        private void Run(SearchResult result)
        {
            if (ActionCommand?.CanExecute(result) == true)
            {
                ActionCommand.Execute(result);
            }

            SetCurrentValue(QueryProperty, string.Empty);
        }

        private void HandleKeyDown(object? sender, KeyEventArgs e)
        {
            bool hasQuery = !string.IsNullOrEmpty(Query);
            switch (e.Key)
            {
                case Key.Down when _found.Count > 0:
                    _current = (_current + 1) % _found.Count;
                    HighlightCurrent();
                    e.Handled = true;
                    break;
                case Key.Up when _found.Count > 0:
                    _current = (_current - 1 + _found.Count) % _found.Count;
                    HighlightCurrent();
                    e.Handled = true;
                    break;
                case Key.Enter when _found.Count > 0:
                    Run(_found[_current]);
                    e.Handled = true;
                    break;
                case Key.Tab or Key.Right when _completion != null && _box.CaretIndex >= (Query?.Length ?? 0):
                    SetCurrentValue(QueryProperty, _completion);
                    e.Handled = true;
                    break;
                case Key.Escape when hasQuery:
                    SetCurrentValue(QueryProperty, string.Empty);
                    e.Handled = true;
                    break;
                case Key.Escape or Key.Back when !hasQuery && _layer != null:
                    ChooseLayer(null);
                    e.Handled = true;
                    break;
            }
        }

        private void PlaceBody()
        {
            double width = Bounds.Width;
            if (width <= 0)
            {
                return;
            }

            double bud = Math.Clamp(_bud.Value, 0, 1.05);
            double bodyWidth = width - DropRoom * bud;
            _body.Width = Math.Max(RowHeight, bodyWidth);

            int count = _drops.Count;
            double span = Math.Max(1 - (count - 1) * DropStagger, 0.2);
            for (int i = 0; i < count; i++)
            {
                // 가까운 것부터 몸통에서 떨어져 나와 제자리로 간다.
                double drop = Curve.Saturate((bud - i * DropStagger) / span);
                double start = bodyWidth - DropSize / 2 - 4;
                double end = width - DropRoom + 4 + DropStep / 2 + i * DropStep;
                double center = Curve.Lerp(start, end, drop);
                double scale = Curve.Lerp(0.45, 1, drop);
                GlassButton button = _drops[i];
                button.IsVisible = drop > 0.02;
                button.IsHitTestVisible = drop > 0.9;
                button.IsTabStop = drop > 0.9;
                Canvas.SetLeft(button, center - DropSize / 2);
                button.RenderTransform = drop >= 1 ? null : new ScaleTransform(scale, scale);
            }
        }

        private bool Step(double deltaSeconds)
        {
            bool isWaiting = _layer == null && string.IsNullOrEmpty(Query) && (IsKeyboardFocusWithin || IsPointerOver) && _drops.Count > 0;
            _idle = isWaiting ? _idle + deltaSeconds : 0;
            bool isOut = isWaiting && _idle >= LayersAfter.TotalSeconds;
            bool isMoving = _bud.Step(isOut ? 1 : 0, isOut ? BudSpring : MeltSpring, deltaSeconds);
            PlaceBody();
            return isMoving || (isWaiting && !isOut);
        }
    }
}
