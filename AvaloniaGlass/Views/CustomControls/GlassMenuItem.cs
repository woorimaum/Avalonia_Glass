using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Media;

using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.Support.Helpers;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>유리 면 위에 놓이는 메뉴 한 줄. 일을 하는 줄, 켜고 끄는 줄, 하나를 고르는 줄이 있다.</summary>
    public sealed class GlassMenuItem : Button
    {
        public static readonly StyledProperty<string?> IconProperty =
            AvaloniaProperty.Register<GlassMenuItem, string?>(nameof(Icon));

        public static readonly StyledProperty<string> TextProperty =
            AvaloniaProperty.Register<GlassMenuItem, string>(nameof(Text), string.Empty);

        public static readonly StyledProperty<string?> ShortcutProperty =
            AvaloniaProperty.Register<GlassMenuItem, string?>(nameof(Shortcut));

        public static readonly StyledProperty<MenuItemKind> KindProperty =
            AvaloniaProperty.Register<GlassMenuItem, MenuItemKind>(nameof(Kind));

        public static readonly StyledProperty<bool> IsCheckedProperty =
            AvaloniaProperty.Register<GlassMenuItem, bool>(nameof(IsChecked), defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<string?> GroupNameProperty =
            AvaloniaProperty.Register<GlassMenuItem, string?>(nameof(GroupName));

        public static readonly StyledProperty<bool> IsDestructiveProperty =
            AvaloniaProperty.Register<GlassMenuItem, bool>(nameof(IsDestructive));

        /// <summary>눌렀을 때 메뉴를 닫을지. 비워 두면 일을 하는 줄만 닫는다.</summary>
        public static readonly StyledProperty<bool?> ClosesMenuProperty =
            AvaloniaProperty.Register<GlassMenuItem, bool?>(nameof(ClosesMenu));

        /// <summary>메뉴를 닫아야 하는 줄이 눌렸다. 면을 띄운 무대가 받는다.</summary>
        public static readonly RoutedEvent<RoutedEventArgs> InvokedEvent =
            RoutedEvent.Register<GlassMenuItem, RoutedEventArgs>(nameof(Invoked), RoutingStrategies.Bubble);

        private GlassIcon? _check;

        public event EventHandler<RoutedEventArgs>? Invoked
        {
            add { AddHandler(InvokedEvent, value); }
            remove { RemoveHandler(InvokedEvent, value); }
        }

        public string? Icon
        {
            get { return GetValue(IconProperty); }
            set { SetValue(IconProperty, value); }
        }

        public string Text
        {
            get { return GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        public string? Shortcut
        {
            get { return GetValue(ShortcutProperty); }
            set { SetValue(ShortcutProperty, value); }
        }

        public MenuItemKind Kind
        {
            get { return GetValue(KindProperty); }
            set { SetValue(KindProperty, value); }
        }

        public bool IsChecked
        {
            get { return GetValue(IsCheckedProperty); }
            set { SetValue(IsCheckedProperty, value); }
        }

        public string? GroupName
        {
            get { return GetValue(GroupNameProperty); }
            set { SetValue(GroupNameProperty, value); }
        }

        public bool IsDestructive
        {
            get { return GetValue(IsDestructiveProperty); }
            set { SetValue(IsDestructiveProperty, value); }
        }

        public bool? ClosesMenu
        {
            get { return GetValue(ClosesMenuProperty); }
            set { SetValue(ClosesMenuProperty, value); }
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            _check = e.NameScope.Find<GlassIcon>("PART_Check");
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsCheckedProperty && IsChecked)
            {
                _check?.Play();
            }
        }

        protected override void OnClick()
        {
            switch (Kind)
            {
                case MenuItemKind.Check:
                    SetCurrentValue(IsCheckedProperty, !IsChecked);
                    break;
                case MenuItemKind.Radio:
                    CheckWithinGroup();
                    break;
            }

            base.OnClick();
            if (ClosesMenu ?? Kind == MenuItemKind.Action)
            {
                RaiseEvent(new RoutedEventArgs(InvokedEvent));
            }
        }

        private void CheckWithinGroup()
        {
            SetCurrentValue(IsCheckedProperty, true);
            if (Parent is not Panel panel)
            {
                return;
            }

            foreach (Control sibling in panel.Children)
            {
                if (sibling != this && sibling is GlassMenuItem { Kind: MenuItemKind.Radio } other && other.GroupName == GroupName)
                {
                    other.SetCurrentValue(IsCheckedProperty, false);
                }
            }
        }
    }

    /// <summary>메뉴 줄을 담는 세로 목록.</summary>
    public sealed class GlassMenuList : StackPanel
    {
        public GlassMenuList()
        {
            Margin = new Thickness(6);
            MinWidth = 196;
        }

        /// <summary>눌러서 고를 수 있는 줄.</summary>
        public IEnumerable<GlassMenuItem> Items
        {
            get { return Children.OfType<GlassMenuItem>(); }
        }
    }

    /// <summary>메뉴 줄 사이의 가는 선.</summary>
    public sealed class GlassMenuSeparator : Control
    {
        public GlassMenuSeparator()
        {
            ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            double y = Math.Floor(Bounds.Height / 2) + 0.5;
            var pen = new Pen(ThemeResource.GetBrush(this, "LineColor"));
            context.DrawLine(pen, new Point(10, y), new Point(Bounds.Width - 10, y));
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(0, 9);
        }
    }

    /// <summary>메뉴 줄 묶음의 조용한 머리글.</summary>
    public sealed class GlassMenuLabel : TextBlock
    {
        protected override Type StyleKeyOverride
        {
            get { return typeof(GlassMenuLabel); }
        }
    }
}
