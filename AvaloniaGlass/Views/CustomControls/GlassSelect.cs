using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;

using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.Support.Helpers;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 고른 값을 보여 주는 단추. 누르면 단추 전체에서 목록이 부풀어 나오고, 둘 사이의 목이 늘어나다 끊어진다.
    /// 닫을 때는 같은 움직임을 거꾸로 되짚는다.
    /// </summary>
    public sealed class GlassSelect : GlassPopupButton
    {
        public static readonly StyledProperty<IReadOnlyList<string>> ItemsProperty =
            AvaloniaProperty.Register<GlassSelect, IReadOnlyList<string>>(nameof(Items), []);

        public static readonly StyledProperty<int> SelectedIndexProperty =
            AvaloniaProperty.Register<GlassSelect, int>(nameof(SelectedIndex), -1, defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<string> PlaceholderTextProperty =
            AvaloniaProperty.Register<GlassSelect, string>(nameof(PlaceholderText), string.Empty);

        private TextBlock? _text;

        public IReadOnlyList<string> Items
        {
            get { return GetValue(ItemsProperty); }
            set { SetValue(ItemsProperty, value); }
        }

        public int SelectedIndex
        {
            get { return GetValue(SelectedIndexProperty); }
            set { SetValue(SelectedIndexProperty, value); }
        }

        public string PlaceholderText
        {
            get { return GetValue(PlaceholderTextProperty); }
            set { SetValue(PlaceholderTextProperty, value); }
        }

        protected override bool MatchWidth
        {
            get { return true; }
        }

        private bool HasSelection
        {
            get { return SelectedIndex >= 0 && SelectedIndex < Items.Count; }
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            _text = e.NameScope.Find<TextBlock>("PART_Text");
            UpdateText();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == SelectedIndexProperty || change.Property == ItemsProperty || change.Property == PlaceholderTextProperty)
            {
                UpdateText();
            }
        }

        protected override Control? CreatePopupContent()
        {
            var list = new GlassMenuList { MinWidth = 0 };
            for (int i = 0; i < Items.Count; i++)
            {
                int index = i;
                var item = new GlassMenuItem
                {
                    Text = Items[i],
                    Kind = MenuItemKind.Radio,
                    GroupName = "select",
                    ClosesMenu = true,
                    IsChecked = i == SelectedIndex
                };
                item.Click += (_, _) => SetCurrentValue(SelectedIndexProperty, index);
                list.Children.Add(item);
            }

            return list;
        }

        protected override Control? CreateFace()
        {
            var face = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = Padding };
            var text = new TextBlock
            {
                Text = HasSelection ? Items[SelectedIndex] : PlaceholderText,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            if (!HasSelection)
            {
                text.Foreground = ThemeResource.GetBrush(this, "MutedColor");
            }

            var chevron = new GlassIcon { Kind = "chevron-down", Size = 16, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(chevron, 1);
            face.Children.Add(text);
            face.Children.Add(chevron);
            TextElement.SetFontSize(face, FontSize);
            TextElement.SetFontWeight(face, FontWeight);
            TextElement.SetForeground(face, Foreground);
            return face;
        }

        private void UpdateText()
        {
            if (_text == null)
            {
                return;
            }

            _text.Text = HasSelection ? Items[SelectedIndex] : PlaceholderText;
            _text.Classes.Set("placeholder", !HasSelection);
        }
    }
}
