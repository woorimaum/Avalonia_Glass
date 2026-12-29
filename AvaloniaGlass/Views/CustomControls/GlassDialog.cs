using System.Windows.Input;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Rendering;
using Avalonia.Threading;
using Avalonia.VisualTree;

using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.Features.Motion;
using AvaloniaGlass.Features.Rendering;
using AvaloniaGlass.Support.Helpers;
using AvaloniaGlass.Views.AttachedProperties;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 화면 전체 위로 떠오르는 유리 창. 화면이 어두워져 기다리고, 창은 한가운데에서 제 크기를 조금 지나쳤다가 자리를 잡는다.
    /// 자리에는 아무것도 그리지 않는다. IsOpen 을 켜면 창의 오버레이 층에 열린다.
    /// </summary>
    public sealed class GlassDialog : Control
    {
        public static readonly StyledProperty<bool> IsOpenProperty =
            AvaloniaProperty.Register<GlassDialog, bool>(nameof(IsOpen), defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<string> TitleProperty =
            AvaloniaProperty.Register<GlassDialog, string>(nameof(Title), string.Empty);

        public static readonly StyledProperty<string?> MessageProperty =
            AvaloniaProperty.Register<GlassDialog, string?>(nameof(Message));

        public static readonly StyledProperty<Control?> BodyProperty =
            AvaloniaProperty.Register<GlassDialog, Control?>(nameof(Body));

        public static readonly StyledProperty<string> PrimaryTextProperty =
            AvaloniaProperty.Register<GlassDialog, string>(nameof(PrimaryText), "확인");

        public static readonly StyledProperty<string> CancelTextProperty =
            AvaloniaProperty.Register<GlassDialog, string>(nameof(CancelText), "취소");

        public static readonly StyledProperty<ICommand?> PrimaryCommandProperty =
            AvaloniaProperty.Register<GlassDialog, ICommand?>(nameof(PrimaryCommand));

        public static readonly StyledProperty<bool> IsDestructiveProperty =
            AvaloniaProperty.Register<GlassDialog, bool>(nameof(IsDestructive));

        /// <summary>답해야 하는 질문. 바깥을 눌러도 닫히지 않고, 처음에는 취소에 초점이 간다.</summary>
        public static readonly StyledProperty<bool> IsAlertProperty =
            AvaloniaProperty.Register<GlassDialog, bool>(nameof(IsAlert));

        private DialogStage? _stage;

        public bool IsOpen
        {
            get { return GetValue(IsOpenProperty); }
            set { SetValue(IsOpenProperty, value); }
        }

        public string Title
        {
            get { return GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        public string? Message
        {
            get { return GetValue(MessageProperty); }
            set { SetValue(MessageProperty, value); }
        }

        /// <summary>제목과 단추 사이에 놓을 내용. 입력 칸이나 체크 박스.</summary>
        public Control? Body
        {
            get { return GetValue(BodyProperty); }
            set { SetValue(BodyProperty, value); }
        }

        public string PrimaryText
        {
            get { return GetValue(PrimaryTextProperty); }
            set { SetValue(PrimaryTextProperty, value); }
        }

        public string CancelText
        {
            get { return GetValue(CancelTextProperty); }
            set { SetValue(CancelTextProperty, value); }
        }

        public ICommand? PrimaryCommand
        {
            get { return GetValue(PrimaryCommandProperty); }
            set { SetValue(PrimaryCommandProperty, value); }
        }

        public bool IsDestructive
        {
            get { return GetValue(IsDestructiveProperty); }
            set { SetValue(IsDestructiveProperty, value); }
        }

        public bool IsAlert
        {
            get { return GetValue(IsAlertProperty); }
            set { SetValue(IsAlertProperty, value); }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return default;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsOpenProperty)
            {
                if (IsOpen)
                {
                    Show();
                }
                else
                {
                    _stage?.Close();
                }
            }
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            SetCurrentValue(IsOpenProperty, false);
        }

        internal void Answer(bool isPrimary)
        {
            if (isPrimary && PrimaryCommand?.CanExecute(null) == true)
            {
                PrimaryCommand.Execute(null);
            }

            SetCurrentValue(IsOpenProperty, false);
        }

        private void Show()
        {
            if (_stage is { IsAlive: true })
            {
                _stage.Open();
                return;
            }

            if (OverlayLayer.GetOverlayLayer(this) is not { } layer)
            {
                return;
            }

            _stage = new DialogStage(this) { DataContext = DataContext };
            GlassScene.SetSurface(_stage, GlassScene.GetSurface((Control?)TopLevel.GetTopLevel(this) ?? this));
            layer.Children.Add(_stage);
            _stage.Open();
        }
    }

    /// <summary>대화 상자 하나를 띄우는 무대. 어두운 막, 유리 창, 그 위의 글과 단추를 그린다.</summary>
    internal sealed class DialogStage : Panel, ICustomHitTest
    {
        private const double PaneWidth = 340;
        private const double PaneRadius = 30;

        private static readonly SpringSpec RiseSpring = new(13, 0.62);
        private static readonly SpringSpec LeaveSpring = new(18, 1);

        private readonly GlassDialog _owner;
        private readonly DrawLayer _canvas;
        private readonly GlassPainter _painter;
        private readonly FrameLoop _loop;
        private readonly Spring _rise = new();
        private readonly StackPanel _pane;
        private readonly Control? _body;
        private readonly GlassButton _cancel;
        private readonly GlassButton _primary;
        private IInputElement? _focusBefore;
        private double _fade;
        private bool _isOpen;
        private bool _isFinished;

        public DialogStage(GlassDialog owner)
        {
            _owner = owner;
            _canvas = new DrawLayer(Draw);
            _painter = new GlassPainter(_canvas);
            _loop = new FrameLoop(_canvas, Step);
            Children.Add(_canvas);
            _body = owner.Body;
            _cancel = CreateButton(owner.CancelText, false);
            _primary = CreateButton(owner.PrimaryText, true);
            _cancel.Click += (_, _) => _owner.Answer(false);
            _primary.Click += (_, _) => _owner.Answer(true);
            _pane = CreatePane();
            Children.Add(_pane);
            Focusable = true;
            ActualThemeVariantChanged += (_, _) => _canvas.InvalidateVisual();
        }

        public bool IsAlive
        {
            get { return !_isFinished && Parent != null; }
        }

        public bool HitTest(Point point)
        {
            return true;
        }

        public void Open()
        {
            if (!_isOpen)
            {
                _focusBefore = TopLevel.GetTopLevel(_owner)?.FocusManager?.GetFocusedElement();
            }

            _isOpen = true;
            _loop.Wake();
            Dispatcher.UIThread.Post(FocusInitial, DispatcherPriority.Loaded);
        }

        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            _loop.Wake();
            _focusBefore?.Focus();
        }

        private void Draw(DrawingContext context)
        {
            if (_fade <= 0.001)
            {
                return;
            }

            bool isDark = GlassScene.IsDark(GlassScene.GetSurface(this));
            byte dim = (byte)(_fade * (isDark ? 120 : 70));
            context.DrawRectangle(new SolidColorBrush(Color.FromArgb(dim, 0, 0, 0)), null, new Rect(Bounds.Size));

            Rect pane = CurrentPane();
            using (context.PushOpacity(Curve.Saturate(_fade * 1.4)))
            {
                _painter.Draw(context, SurfaceLens.Create(pane, PaneRadius * CurrentScale(), GlassScene.GetSurface(this), Colors.Transparent, shadow: 0.14));
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            _pane.Measure(new Size(PaneWidth, double.PositiveInfinity));
            return new Size(
                double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width,
                double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            Size size = _pane.DesiredSize;
            _canvas.Arrange(new Rect(finalSize));
            _pane.Arrange(new Rect(new Point((finalSize.Width - size.Width) / 2, (finalSize.Height - size.Height) / 2), size));
            return finalSize;
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (e.Source == this && !_owner.IsAlert)
            {
                _owner.Answer(false);
            }

            e.Handled = true;
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            e.Handled = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Escape)
            {
                _owner.Answer(false);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && e.Source is TextBox)
            {
                _owner.Answer(true);
                e.Handled = true;
            }
        }

        private static GlassButton CreateButton(string text, bool isPrimary)
        {
            return new GlassButton
            {
                Content = text,
                Height = 48,
                Padding = new Thickness(12, 0),
                FontSize = 15,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Material = GlassMaterial.Tinted
            };
        }

        private StackPanel CreatePane()
        {
            var header = new StackPanel { Margin = new Thickness(22, 24, 22, 0), Spacing = 6 };
            header.Children.Add(new TextBlock
            {
                Text = _owner.Title,
                FontSize = 18,
                FontWeight = FontWeight.SemiBold,
                TextWrapping = TextWrapping.Wrap
            });
            if (!string.IsNullOrEmpty(_owner.Message))
            {
                var message = new TextBlock { Text = _owner.Message, FontSize = 14, LineHeight = 20, TextWrapping = TextWrapping.Wrap };
                message.Bind(TextBlock.ForegroundProperty, message.GetResourceObservable("MutedBrush"));
                header.Children.Add(message);
            }

            var pane = new StackPanel { Width = PaneWidth };
            pane.Children.Add(header);
            if (_body != null)
            {
                _body.Margin = new Thickness(22, 16, 22, 0);
                pane.Children.Add(_body);
            }

            var buttons = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 10, Margin = new Thickness(14, 22, 14, 14) };
            Grid.SetColumn(_primary, 1);
            buttons.Children.Add(_cancel);
            buttons.Children.Add(_primary);
            pane.Children.Add(buttons);

            _cancel.Bind(GlassButton.FillProperty, _cancel.GetResourceObservable("QuietFillColor"));
            _primary.Fill = _owner.IsDestructive ? Color.FromRgb(255, 59, 48) : Color.FromRgb(50, 145, 255);
            _primary.Foreground = Brushes.White;
            return pane;
        }

        private void FocusInitial()
        {
            if (!_isOpen)
            {
                return;
            }

            TextBox? field = _body?.GetSelfAndVisualDescendants().OfType<TextBox>().FirstOrDefault();
            if (field != null && !_owner.IsAlert)
            {
                field.Focus();
                field.SelectAll();
            }
            else
            {
                _cancel.Focus();
            }
        }

        private double CurrentScale()
        {
            return Curve.Lerp(0.9, 1, _rise.Value);
        }

        private Rect CurrentPane()
        {
            Rect pane = _pane.Bounds;
            double scale = CurrentScale();
            return new Rect(
                pane.Center.X - pane.Width * scale / 2,
                pane.Center.Y - pane.Height * scale / 2 + (1 - _rise.Value) * 18,
                pane.Width * scale,
                pane.Height * scale);
        }

        private bool Step(double deltaSeconds)
        {
            bool isMoving = _rise.Step(_isOpen ? 1 : 0, _isOpen ? RiseSpring : LeaveSpring, deltaSeconds);
            double goal = _isOpen ? 1 : 0;
            _fade = Curve.Approach(_fade, goal, _isOpen ? 9 : 14, deltaSeconds);
            if (Math.Abs(_fade - goal) < 0.004)
            {
                _fade = goal;
            }
            else
            {
                isMoving = true;
            }

            double scale = CurrentScale();
            _pane.Opacity = Curve.Saturate(_fade * 1.4);
            _pane.RenderTransform = new TransformGroup
            {
                Children =
                {
                    new ScaleTransform(scale, scale),
                    new TranslateTransform(0, (1 - _rise.Value) * 18)
                }
            };

            if (!_isOpen && !isMoving)
            {
                Finish();
                return false;
            }

            return true;
        }

        private void Finish()
        {
            if (_isFinished)
            {
                return;
            }

            _isFinished = true;
            if (_body != null)
            {
                _pane.Children.Remove(_body);
            }

            if (Parent is Panel layer)
            {
                layer.Children.Remove(this);
            }
        }
    }
}
