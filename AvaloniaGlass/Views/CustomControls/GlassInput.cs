using System.Text.RegularExpressions;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.Features.Motion;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 서리 낀 유리의 글 입력 칸. 글을 쓰면 지우기 단추가 끝에서 물방울로 떨어져 나오고, 비우면 다시 녹아든다.
    /// 검사에 걸리면 칸이 좌우로 떨리고 아래에서 알림 알약이 떠오른다.
    /// </summary>
    public sealed class GlassInput : TemplatedControl
    {
        public static readonly StyledProperty<string?> TextProperty =
            AvaloniaProperty.Register<GlassInput, string?>(nameof(Text), defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<string?> WatermarkProperty =
            AvaloniaProperty.Register<GlassInput, string?>(nameof(Watermark));

        public static readonly StyledProperty<string?> StartIconProperty =
            AvaloniaProperty.Register<GlassInput, string?>(nameof(StartIcon));

        public static readonly StyledProperty<string?> StartTextProperty =
            AvaloniaProperty.Register<GlassInput, string?>(nameof(StartText));

        public static readonly StyledProperty<string?> EndTextProperty =
            AvaloniaProperty.Register<GlassInput, string?>(nameof(EndText));

        public static readonly StyledProperty<bool> IsClearableProperty =
            AvaloniaProperty.Register<GlassInput, bool>(nameof(IsClearable), true);

        public static readonly StyledProperty<bool> IsRequiredProperty =
            AvaloniaProperty.Register<GlassInput, bool>(nameof(IsRequired));

        /// <summary>값 전체가 맞아야 하는 정규식.</summary>
        public static readonly StyledProperty<string?> PatternProperty =
            AvaloniaProperty.Register<GlassInput, string?>(nameof(Pattern));

        public static readonly StyledProperty<string> RequiredMessageProperty =
            AvaloniaProperty.Register<GlassInput, string>(nameof(RequiredMessage), "값을 입력하세요");

        public static readonly StyledProperty<string> PatternMessageProperty =
            AvaloniaProperty.Register<GlassInput, string>(nameof(PatternMessage), "형식이 맞지 않습니다");

        public static readonly StyledProperty<GlassMaterial> MaterialProperty =
            GlassLayer.MaterialProperty.AddOwner<GlassInput>();

        public static readonly StyledProperty<Color> FillProperty =
            GlassLayer.FillProperty.AddOwner<GlassInput>();

        public static readonly StyledProperty<double> TintProperty =
            GlassLayer.TintProperty.AddOwner<GlassInput>();

        public static readonly DirectProperty<GlassInput, string?> ErrorMessageProperty =
            AvaloniaProperty.RegisterDirect<GlassInput, string?>(nameof(ErrorMessage), owner => owner.ErrorMessage);

        // 몸통이 물방울에 내어 주는 폭 (높이 대비). 물방울 지름과 틈이다.
        private const double DropletRoom = 1.25;
        private const double ShakeSeconds = 0.2;
        private const double ShakeDistance = 2;
        private const double ErrorSeconds = 2;

        private static readonly SpringSpec PillIn = new(16, 0.62);
        private static readonly SpringSpec PillOut = new(14, 1);

        private readonly FrameLoop _loop;
        private readonly Spring _pill = new();
        private GlassLayer? _layer;
        private TextBox? _box;
        private Control? _field;
        private Control? _row;
        private Control? _clear;
        private Control? _error;
        private string? _errorMessage;
        private double _shakeLeft;
        private double _errorLeft;

        static GlassInput()
        {
            ClipToBoundsProperty.OverrideDefaultValue<GlassInput>(false);
        }

        public GlassInput()
        {
            _loop = new FrameLoop(this, Step);
        }

        public string? Text
        {
            get { return GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        public string? Watermark
        {
            get { return GetValue(WatermarkProperty); }
            set { SetValue(WatermarkProperty, value); }
        }

        public string? StartIcon
        {
            get { return GetValue(StartIconProperty); }
            set { SetValue(StartIconProperty, value); }
        }

        /// <summary>값에 들지 않는, 글 앞의 고정된 말. https:// 같은 것.</summary>
        public string? StartText
        {
            get { return GetValue(StartTextProperty); }
            set { SetValue(StartTextProperty, value); }
        }

        /// <summary>값에 들지 않는, 글 뒤의 고정된 말. .com 이나 단위.</summary>
        public string? EndText
        {
            get { return GetValue(EndTextProperty); }
            set { SetValue(EndTextProperty, value); }
        }

        public bool IsClearable
        {
            get { return GetValue(IsClearableProperty); }
            set { SetValue(IsClearableProperty, value); }
        }

        public bool IsRequired
        {
            get { return GetValue(IsRequiredProperty); }
            set { SetValue(IsRequiredProperty, value); }
        }

        public string? Pattern
        {
            get { return GetValue(PatternProperty); }
            set { SetValue(PatternProperty, value); }
        }

        public string RequiredMessage
        {
            get { return GetValue(RequiredMessageProperty); }
            set { SetValue(RequiredMessageProperty, value); }
        }

        public string PatternMessage
        {
            get { return GetValue(PatternMessageProperty); }
            set { SetValue(PatternMessageProperty, value); }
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

        /// <summary>마지막 검사에서 걸린 까닭. 통과했으면 null.</summary>
        public string? ErrorMessage
        {
            get { return _errorMessage; }
            private set { SetAndRaise(ErrorMessageProperty, ref _errorMessage, value); }
        }

        /// <summary>엔터를 누르거나 Validate 가 불려 검사를 통과했다.</summary>
        public event EventHandler<RoutedEventArgs>? Submitted;

        private bool HasText
        {
            get { return !string.IsNullOrEmpty(Text); }
        }

        /// <summary>값을 검사한다. 걸리면 칸을 떨고 알림 알약을 띄우며 초점을 칸으로 옮긴다.</summary>
        public bool Validate()
        {
            string value = Text ?? string.Empty;
            string? problem = null;
            if (IsRequired && value.Length == 0)
            {
                problem = RequiredMessage;
            }
            else if (value.Length > 0 && !string.IsNullOrEmpty(Pattern) && !Regex.IsMatch(value, "^(?:" + Pattern + ")$"))
            {
                problem = PatternMessage;
            }

            ErrorMessage = problem;
            if (problem == null)
            {
                _errorLeft = 0;
                _loop.Wake();
                return true;
            }

            _shakeLeft = ShakeSeconds;
            _errorLeft = ErrorSeconds;
            _pill.Velocity = 0;
            _box?.Focus();
            _loop.Wake();
            return false;
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            if (_box != null)
            {
                _box.KeyDown -= HandleBoxKeyDown;
            }

            if (_clear is Button oldClear)
            {
                oldClear.Click -= HandleClearClick;
            }

            _layer = e.NameScope.Find<GlassLayer>("PART_Glass");
            _box = e.NameScope.Find<TextBox>("PART_TextBox");
            _field = e.NameScope.Find<Control>("PART_Field");
            _row = e.NameScope.Find<Control>("PART_Row");
            _clear = e.NameScope.Find<Control>("PART_Clear");
            _error = e.NameScope.Find<Control>("PART_Error");
            if (_box != null)
            {
                _box.KeyDown += HandleBoxKeyDown;
            }

            if (_clear is Button clear)
            {
                clear.Click += HandleClearClick;
            }

            if (_layer != null)
            {
                _layer.OnStepped += (_, _) => UpdateDroplet();
            }

            UpdateDropletMode();
            UpdateDroplet();
            Step(0);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == TextProperty || change.Property == IsClearableProperty)
            {
                UpdateDropletMode();
                if (change.Property == TextProperty && ErrorMessage != null)
                {
                    // 고치기 시작하면 알약은 물러난다. 다음 검사에서 다시 판단한다.
                    _errorLeft = 0;
                    _loop.Wake();
                }
            }
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (e.Source is Visual source && source.FindAncestorOfType<TextBox>(true) == null)
            {
                _box?.Focus();
            }
        }

        private void HandleBoxKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && Validate())
            {
                Submitted?.Invoke(this, new RoutedEventArgs());
            }
            else if (e.Key == Key.Escape && HasText && IsClearable)
            {
                SetCurrentValue(TextProperty, string.Empty);
                e.Handled = true;
            }
        }

        private void HandleClearClick(object? sender, RoutedEventArgs e)
        {
            SetCurrentValue(TextProperty, string.Empty);
            _box?.Focus();
        }

        private void UpdateDropletMode()
        {
            if (_layer != null)
            {
                _layer.Droplet = HasText && IsClearable ? DropletMode.Apart : DropletMode.Merged;
            }

            if (_clear != null)
            {
                _clear.IsHitTestVisible = HasText && IsClearable;
                ((InputElement)_clear).IsTabStop = HasText && IsClearable;
            }
        }

        /// <summary>몸통이 물방울에 자리를 내준 만큼 글 줄을 줄이고, 물방울이 나온 다음에 가위표를 보인다.</summary>
        private void UpdateDroplet()
        {
            if (_layer == null || _row == null || _clear == null)
            {
                return;
            }

            double apart = Math.Clamp(_layer.DropletProgress, 0, 1.06);
            double height = Math.Max(_layer.Bounds.Height, 1);
            Thickness margin = _row.Margin;
            _row.Margin = new Thickness(margin.Left, margin.Top, height * DropletRoom * apart + 14 * (1 - Curve.Saturate(apart)), margin.Bottom);
            double shown = Curve.SmoothStep(0.65, 1, apart);
            _clear.Opacity = shown;
            _clear.RenderTransform = new ScaleTransform(0.6 + 0.4 * shown, 0.6 + 0.4 * shown);
        }

        private bool Step(double deltaSeconds)
        {
            _shakeLeft = Math.Max(0, _shakeLeft - deltaSeconds);
            _errorLeft = Math.Max(0, _errorLeft - deltaSeconds);
            bool isShown = _errorLeft > 0;
            bool isMoving = _pill.Step(isShown ? 1 : 0, isShown ? PillIn : PillOut, deltaSeconds);

            if (_field != null)
            {
                // 2 DIP 씩 좌우로 두 번 오간다.
                double phase = 1 - _shakeLeft / ShakeSeconds;
                double shake = _shakeLeft > 0 ? Math.Sin(phase * Math.PI * 4) * ShakeDistance : 0;
                _field.RenderTransform = shake == 0 ? null : new TranslateTransform(shake, 0);
            }

            if (_error != null)
            {
                // 들어올 때는 아래에서 조금 작게 떠오르고, 나갈 때는 위로 올라가며 커지고 흐려진다.
                double pill = _pill.Value;
                bool isLeaving = !isShown;
                double rise = isLeaving ? Curve.Lerp(-10, 0, Curve.Saturate(pill)) : Curve.Lerp(10, 0, pill);
                double scale = isLeaving ? Curve.Lerp(1.08, 1, Curve.Saturate(pill)) : Curve.Lerp(0.9, 1, pill);
                _error.Opacity = Curve.Saturate(pill);
                _error.IsVisible = pill > 0.01;
                _error.RenderTransform = new TransformGroup
                {
                    Children = { new ScaleTransform(scale, scale), new TranslateTransform(0, rise) }
                };
            }

            return isMoving || _shakeLeft > 0 || _errorLeft > 0;
        }
    }
}
