using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.Features.Motion;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 서로 관련된 단추를 한 몸의 유리에 담는다. 어느 단추를 가리켜도 몸 전체가 부푼다.
    /// 단추는 유리를 따로 갖지 않는다.
    /// </summary>
    public sealed class GlassButtonGroup : ItemsControl
    {
        public static readonly StyledProperty<Orientation> OrientationProperty =
            AvaloniaProperty.Register<GlassButtonGroup, Orientation>(nameof(Orientation), Orientation.Horizontal);

        public static readonly StyledProperty<GlassMaterial> MaterialProperty =
            GlassLayer.MaterialProperty.AddOwner<GlassButtonGroup>();

        public static readonly StyledProperty<Color> FillProperty =
            GlassLayer.FillProperty.AddOwner<GlassButtonGroup>();

        public static readonly StyledProperty<double> TintProperty =
            GlassLayer.TintProperty.AddOwner<GlassButtonGroup>();

        public static readonly StyledProperty<double> RadiusProperty =
            GlassLayer.RadiusProperty.AddOwner<GlassButtonGroup>();

        static GlassButtonGroup()
        {
            ClipToBoundsProperty.OverrideDefaultValue<GlassButtonGroup>(false);
        }

        public GlassButtonGroup()
        {
            UpdatePanel();
        }

        public Orientation Orientation
        {
            get { return GetValue(OrientationProperty); }
            set { SetValue(OrientationProperty, value); }
        }

        public GlassMaterial Material
        {
            get { return GetValue(MaterialProperty); }
            set { SetValue(MaterialProperty, value); }
        }

        public Color Fill
        {
            get { return GetValue(FillProperty); }
            set { SetValue(FillProperty, value); }
        }

        public double Tint
        {
            get { return GetValue(TintProperty); }
            set { SetValue(TintProperty, value); }
        }

        public double Radius
        {
            get { return GetValue(RadiusProperty); }
            set { SetValue(RadiusProperty, value); }
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            GlassLayer? layer = e.NameScope.Find<GlassLayer>("PART_Glass");
            if (layer != null)
            {
                layer.ContentTarget = e.NameScope.Find<Control>("PART_ItemsPresenter");
            }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == OrientationProperty)
            {
                UpdatePanel();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int step = (e.Key, Orientation) switch
            {
                (Key.Right, Orientation.Horizontal) or (Key.Down, Orientation.Vertical) => 1,
                (Key.Left, Orientation.Horizontal) or (Key.Up, Orientation.Vertical) => -1,
                _ => 0
            };
            if (step == 0)
            {
                return;
            }

            List<GlassButtonGroupItem> items = this.GetVisualDescendants().OfType<GlassButtonGroupItem>().ToList();
            int current = items.FindIndex(item => item.IsFocused);
            if (current >= 0)
            {
                items[(current + step + items.Count) % items.Count].Focus(NavigationMethod.Directional);
                e.Handled = true;
            }
        }

        private void UpdatePanel()
        {
            Orientation orientation = Orientation;
            ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Orientation = orientation });
        }
    }

    /// <summary>단추 묶음 안의 단추 하나. 유리 없이 묶음의 유리 위에 놓인다.</summary>
    public sealed class GlassButtonGroupItem : Button
    {
        public static readonly StyledProperty<string?> IconProperty =
            AvaloniaProperty.Register<GlassButtonGroupItem, string?>(nameof(Icon));

        public static readonly StyledProperty<double> IconSizeProperty =
            AvaloniaProperty.Register<GlassButtonGroupItem, double>(nameof(IconSize), 18);

        /// <summary>아이콘만 두고, 가리키거나 초점이 오면 글이 옆에 들어온다.</summary>
        public static readonly StyledProperty<bool> IsRevealingProperty =
            AvaloniaProperty.Register<GlassButtonGroupItem, bool>(nameof(IsRevealing));

        /// <summary>누르면 묶음의 유리가 자라 이 메뉴가 된다.</summary>
        public static readonly StyledProperty<Control?> PopupContentProperty =
            AvaloniaProperty.Register<GlassButtonGroupItem, Control?>(nameof(PopupContent));

        private GlassIcon? _icon;
        private RevealBox? _reveal;
        private PopupStage? _stage;

        public string? Icon
        {
            get { return GetValue(IconProperty); }
            set { SetValue(IconProperty, value); }
        }

        public double IconSize
        {
            get { return GetValue(IconSizeProperty); }
            set { SetValue(IconSizeProperty, value); }
        }

        public bool IsRevealing
        {
            get { return GetValue(IsRevealingProperty); }
            set { SetValue(IsRevealingProperty, value); }
        }

        public Control? PopupContent
        {
            get { return GetValue(PopupContentProperty); }
            set { SetValue(PopupContentProperty, value); }
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            _icon = e.NameScope.Find<GlassIcon>("PART_Icon");
            _reveal = e.NameScope.Find<RevealBox>("PART_Reveal");
            UpdateReveal();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsRevealingProperty || change.Property == IsPointerOverProperty || change.Property == IsFocusedProperty)
            {
                UpdateReveal();
            }
        }

        protected override void OnPointerEntered(PointerEventArgs e)
        {
            base.OnPointerEntered(e);
            _icon?.Play();
        }

        protected override void OnClick()
        {
            base.OnClick();
            if (PopupContent == null || this.FindAncestorOfType<GlassButtonGroup>() is not { } group)
            {
                return;
            }

            if (_stage is { IsOpen: true })
            {
                _stage.Close();
                return;
            }

            if (_stage is not { IsAlive: true })
            {
                _stage = new PopupStage(group, PopupContent, null)
                {
                    Motion = PopupMotion.Grow,
                    Side = PopupSide.Bottom,
                    Align = PopupAlign.End,
                    Gap = 8,
                    Fill = group.Material == GlassMaterial.Tinted ? group.Fill : Colors.Transparent
                };
            }

            _stage.Open();
        }

        private void UpdateReveal()
        {
            if (_reveal != null)
            {
                _reveal.IsRevealed = !IsRevealing || IsPointerOver || IsFocused;
            }
        }
    }

    /// <summary>묶음 안의 단추 사이를 나누는 가는 선. 묶음의 방향을 따라 돈다.</summary>
    public sealed class GlassButtonGroupSeparator : Control
    {
        private const double Thickness = 1;
        private const double Room = 6;

        private bool IsVertical
        {
            get { return this.FindAncestorOfType<StackPanel>() is { Orientation: Orientation.Vertical }; }
        }

        public override void Render(DrawingContext context)
        {
            IBrush? brush = GetValue(TextElement.ForegroundProperty);
            Color color = brush is ISolidColorBrush solid ? solid.Color : Colors.Gray;
            var pen = new Pen(new SolidColorBrush(color, 0.22), Thickness);
            if (IsVertical)
            {
                double y = Math.Floor(Bounds.Height / 2) + 0.5;
                double inset = Bounds.Width * 0.24;
                context.DrawLine(pen, new Point(inset, y), new Point(Bounds.Width - inset, y));
            }
            else
            {
                double x = Math.Floor(Bounds.Width / 2) + 0.5;
                double inset = Bounds.Height * 0.26;
                context.DrawLine(pen, new Point(x, inset), new Point(x, Bounds.Height - inset));
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return IsVertical ? new Size(0, Thickness + Room * 2) : new Size(Thickness + Room * 2, 0);
        }
    }

    /// <summary>
    /// 들어 있는 것을 접었다 폈다 하는 상자. 펼칠 때는 폭이 늘어나며 글이 따라 들어오고, 접을 때는 거꾸로 간다.
    /// 처음과 끝이 똑같이 부드러운 320 ms 의 곡선을 따른다.
    /// </summary>
    public sealed class RevealBox : Decorator
    {
        public static readonly StyledProperty<bool> IsRevealedProperty =
            AvaloniaProperty.Register<RevealBox, bool>(nameof(IsRevealed), true);

        private const double Seconds = 0.32;

        private readonly FrameLoop _loop;
        private double _progress = -1;

        public RevealBox()
        {
            ClipToBounds = true;
            _loop = new FrameLoop(this, Step);
        }

        public bool IsRevealed
        {
            get { return GetValue(IsRevealedProperty); }
            set { SetValue(IsRevealedProperty, value); }
        }

        private double Eased
        {
            get { return Curve.SmoothStep(0, 1, _progress); }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsRevealedProperty)
            {
                if (_progress < 0)
                {
                    _progress = IsRevealed ? 1 : 0;
                }

                _loop.Wake();
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            if (_progress < 0)
            {
                _progress = IsRevealed ? 1 : 0;
            }

            if (Child == null)
            {
                return default;
            }

            Child.Measure(Size.Infinity);
            Child.Opacity = Eased;
            return new Size(Child.DesiredSize.Width * Eased, Child.DesiredSize.Height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            Child?.Arrange(new Rect(new Size(Child.DesiredSize.Width, finalSize.Height)));
            return finalSize;
        }

        private bool Step(double deltaSeconds)
        {
            double goal = IsRevealed ? 1 : 0;
            double before = _progress;
            _progress = goal > _progress
                ? Math.Min(goal, _progress + deltaSeconds / Seconds)
                : Math.Max(goal, _progress - deltaSeconds / Seconds);
            if (before != _progress)
            {
                InvalidateMeasure();
            }

            return _progress != goal;
        }
    }
}
