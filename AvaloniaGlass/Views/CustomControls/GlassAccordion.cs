using System.Windows.Input;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

using AvaloniaGlass.Features.Motion;

using CommunityToolkit.Mvvm.Input;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 유리 알약의 목록. 알약 하나를 누르면 폭과 높이가 함께 자라 내용을 담은 카드가 되고, 위아래 알약은 자리를 비켜 준다.
    /// 한 번에 하나만 열린다. 앞뒤로 옮기는 명령과 닫는 명령은 원하는 자리에 단추로 놓는다.
    /// </summary>
    public sealed class GlassAccordion : StackPanel
    {
        public static readonly DirectProperty<GlassAccordion, bool> IsAnyOpenProperty =
            AvaloniaProperty.RegisterDirect<GlassAccordion, bool>(nameof(IsAnyOpen), owner => owner.IsAnyOpen);

        public static readonly StyledProperty<bool> AllowsMultipleProperty =
            AvaloniaProperty.Register<GlassAccordion, bool>(nameof(AllowsMultiple));

        private bool _isAnyOpen;
        private bool _isSyncing;

        public GlassAccordion()
        {
            Spacing = 12;
            NextCommand = new RelayCommand(() => Step(1));
            PreviousCommand = new RelayCommand(() => Step(-1));
            CloseCommand = new RelayCommand(CloseAll);
            AddHandler(GlassAccordionItem.OpenChangedEvent, HandleOpenChanged);
        }

        public bool IsAnyOpen
        {
            get { return _isAnyOpen; }
            private set { SetAndRaise(IsAnyOpenProperty, ref _isAnyOpen, value); }
        }

        /// <summary>여럿이 함께 열려 있어도 되는지.</summary>
        public bool AllowsMultiple
        {
            get { return GetValue(AllowsMultipleProperty); }
            set { SetValue(AllowsMultipleProperty, value); }
        }

        /// <summary>열린 카드 아래의 항목을 연다. 닫힌 항목은 건너뛰지 않는다.</summary>
        public ICommand NextCommand { get; }

        public ICommand PreviousCommand { get; }

        public ICommand CloseCommand { get; }

        private List<GlassAccordionItem> Items
        {
            get { return Children.OfType<GlassAccordionItem>().ToList(); }
        }

        public void CloseAll()
        {
            foreach (GlassAccordionItem item in Items)
            {
                item.IsOpen = false;
            }
        }

        private void Step(int direction)
        {
            List<GlassAccordionItem> items = Items.Where(item => item.IsEnabled).ToList();
            if (items.Count == 0)
            {
                return;
            }

            int current = items.FindIndex(item => item.IsOpen);
            int next = current < 0 ? (direction > 0 ? 0 : items.Count - 1) : Math.Clamp(current + direction, 0, items.Count - 1);
            items[next].IsOpen = true;
            items[next].FocusContent();
        }

        private void HandleOpenChanged(object? sender, RoutedEventArgs e)
        {
            if (_isSyncing)
            {
                return;
            }

            _isSyncing = true;
            if (e.Source is GlassAccordionItem { IsOpen: true } opened && !AllowsMultiple)
            {
                foreach (GlassAccordionItem item in Items.Where(item => item != opened))
                {
                    item.IsOpen = false;
                }
            }

            _isSyncing = false;
            IsAnyOpen = Items.Any(item => item.IsOpen);
        }
    }

    /// <summary>아코디언의 항목 하나. 닫히면 이름만 담은 알약, 열리면 내용을 담은 카드다.</summary>
    public sealed class GlassAccordionItem : ContentControl
    {
        public static readonly StyledProperty<string> HeaderProperty =
            AvaloniaProperty.Register<GlassAccordionItem, string>(nameof(Header), string.Empty);

        public static readonly StyledProperty<bool> IsOpenProperty =
            AvaloniaProperty.Register<GlassAccordionItem, bool>(nameof(IsOpen), defaultBindingMode: BindingMode.TwoWay);

        public static readonly RoutedEvent<RoutedEventArgs> OpenChangedEvent =
            RoutedEvent.Register<GlassAccordionItem, RoutedEventArgs>("OpenChanged", RoutingStrategies.Bubble);

        private AccordionMorph? _morph;

        static GlassAccordionItem()
        {
            ClipToBoundsProperty.OverrideDefaultValue<GlassAccordionItem>(false);
        }

        public string Header
        {
            get { return GetValue(HeaderProperty); }
            set { SetValue(HeaderProperty, value); }
        }

        public bool IsOpen
        {
            get { return GetValue(IsOpenProperty); }
            set { SetValue(IsOpenProperty, value); }
        }

        internal void FocusContent()
        {
            Focus();
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            if (e.NameScope.Find<Button>("PART_Header") is { } header)
            {
                header.Click += (_, _) =>
                {
                    IsOpen = true;
                    Focus();
                };
            }

            _morph = e.NameScope.Find<AccordionMorph>("PART_Morph");
            if (_morph != null)
            {
                _morph.IsOpen = IsOpen;
                _morph.Snap();
            }

            if (e.NameScope.Find<GlassLayer>("PART_Glass") is { } layer)
            {
                layer.ContentTarget = _morph;
            }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsOpenProperty)
            {
                if (_morph != null)
                {
                    _morph.IsOpen = IsOpen;
                }

                RaiseEvent(new RoutedEventArgs(OpenChangedEvent));
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Escape && IsOpen)
            {
                IsOpen = false;
                e.Handled = true;
            }
        }
    }

    /// <summary>
    /// 알약과 카드 사이를 오가는 상자. 첫째 자식은 이름, 둘째 자식은 내용이다.
    /// 폭과 높이가 함께 자라고, 이름은 곧바로 떠나며, 내용은 카드에 자리가 생긴 다음 조금 떠오르며 들어온다.
    /// </summary>
    public sealed class AccordionMorph : Panel
    {
        public static readonly StyledProperty<bool> IsOpenProperty =
            AvaloniaProperty.Register<AccordionMorph, bool>(nameof(IsOpen));

        public static readonly StyledProperty<double> CardWidthProperty =
            AvaloniaProperty.Register<AccordionMorph, double>(nameof(CardWidth), 400);

        private const double SideRoom = 80;

        private static readonly SpringSpec OpenSpring = new(11.5, 0.86);
        private static readonly SpringSpec CloseSpring = new(16, 1);

        private readonly FrameLoop _loop;
        private readonly Spring _open = new();
        private double _label = 1;
        private Size _closed;
        private Size _card;

        public AccordionMorph()
        {
            ClipToBounds = true;
            _loop = new FrameLoop(this, Step);
        }

        public bool IsOpen
        {
            get { return GetValue(IsOpenProperty); }
            set { SetValue(IsOpenProperty, value); }
        }

        /// <summary>열린 카드의 가장 넓은 폭. 아코디언보다 80 DIP 좁은 것을 넘지 않는다.</summary>
        public double CardWidth
        {
            get { return GetValue(CardWidthProperty); }
            set { SetValue(CardWidthProperty, value); }
        }

        public void Snap()
        {
            _open.SnapTo(IsOpen ? 1 : 0);
            _label = IsOpen ? 0 : 1;
            Apply();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsOpenProperty)
            {
                _loop.Wake();
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            if (Children.Count < 2)
            {
                return default;
            }

            Control label = Children[0];
            Control content = Children[1];
            label.Measure(Size.Infinity);
            double room = double.IsInfinity(availableSize.Width) ? CardWidth : availableSize.Width - SideRoom;
            double width = Math.Max(label.DesiredSize.Width, Math.Min(CardWidth, room));
            content.Measure(new Size(width, double.PositiveInfinity));
            _closed = label.DesiredSize;
            _card = new Size(width, content.DesiredSize.Height);

            double open = Math.Max(_open.Value, 0);
            return new Size(Curve.Lerp(_closed.Width, _card.Width, open), Curve.Lerp(_closed.Height, _card.Height, open));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (Children.Count >= 2)
            {
                Children[0].Arrange(new Rect(_closed));
                Children[1].Arrange(new Rect(_card));
            }

            return finalSize;
        }

        private void Apply()
        {
            if (Children.Count < 2)
            {
                return;
            }

            Control label = Children[0];
            Control content = Children[1];
            label.Opacity = _label;
            label.IsHitTestVisible = !IsOpen;
            double shown = Curve.SmoothStep(0.62, 1, _open.Value);
            content.Opacity = IsOpen ? shown : Curve.SmoothStep(0.5, 0.9, _open.Value);
            content.IsHitTestVisible = IsOpen;
            content.RenderTransform = new TranslateTransform(0, (1 - shown) * 10);
            InvalidateMeasure();
        }

        private bool Step(double deltaSeconds)
        {
            bool isMoving = _open.Step(IsOpen ? 1 : 0, IsOpen ? OpenSpring : CloseSpring, deltaSeconds);

            // 이름은 열릴 때 곧바로 떠나고, 닫힐 때는 알약이 거의 돌아왔을 때 돌아온다.
            double labelGoal = IsOpen ? 0 : _open.Value < 0.35 ? 1 : 0;
            _label = Curve.Approach(_label, labelGoal, IsOpen ? 40 : 14, deltaSeconds);
            if (Math.Abs(_label - labelGoal) < 0.01)
            {
                _label = labelGoal;
            }
            else
            {
                isMoving = true;
            }

            Apply();
            return isMoving;
        }
    }
}
