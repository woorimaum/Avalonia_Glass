using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

using AvaloniaGlass.Common.Enums;
using AvaloniaGlass.Features.Motion;

using CommunityToolkit.Mvvm.Input;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 비동기 작업 하나를 위한 단추. 떨어져 있던 화살표 물방울이 누르면 몸통에 녹아들고,
    /// 진행 표시를 거쳐 체크가 그려진다.
    /// </summary>
    public sealed class GlassActionButton : GlassButton
    {
        public static readonly StyledProperty<string> TextProperty =
            AvaloniaProperty.Register<GlassActionButton, string>(nameof(Text), string.Empty);

        public static readonly StyledProperty<string> PendingTextProperty =
            AvaloniaProperty.Register<GlassActionButton, string>(nameof(PendingText), string.Empty);

        public static readonly StyledProperty<string> SuccessTextProperty =
            AvaloniaProperty.Register<GlassActionButton, string>(nameof(SuccessText), string.Empty);

        public static readonly StyledProperty<string> ErrorTextProperty =
            AvaloniaProperty.Register<GlassActionButton, string>(nameof(ErrorText), "실패, 다시 시도");

        /// <summary>성공한 뒤 처음으로 돌아가기까지의 시간. 0 이면 그대로 남는다.</summary>
        public static readonly StyledProperty<TimeSpan> ResetAfterProperty =
            AvaloniaProperty.Register<GlassActionButton, TimeSpan>(nameof(ResetAfter));

        // 물방울과 틈이 차지하는 폭, 한 몸일 때 아이콘이 차지하는 폭 (높이 대비).
        private const double ApartWidth = 1.625;
        private const double MergedWidth = 0.9;

        private GlassLayer? _layer;
        private GlassIcon? _icon;
        private SwapText? _label;
        private Control? _spacer;
        private ActionState _state;

        public string Text
        {
            get { return GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        public string PendingText
        {
            get { return GetValue(PendingTextProperty); }
            set { SetValue(PendingTextProperty, value); }
        }

        public string SuccessText
        {
            get { return GetValue(SuccessTextProperty); }
            set { SetValue(SuccessTextProperty, value); }
        }

        public string ErrorText
        {
            get { return GetValue(ErrorTextProperty); }
            set { SetValue(ErrorTextProperty, value); }
        }

        public TimeSpan ResetAfter
        {
            get { return GetValue(ResetAfterProperty); }
            set { SetValue(ResetAfterProperty, value); }
        }

        // 진행 중에는 명령이 잠긴다. 비활성으로 흐려지지 않고 진행 표시를 보여 준다.
        protected override bool IsEnabledCore
        {
            get { return _state != ActionState.Idle || base.IsEnabledCore; }
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            _layer = e.NameScope.Find<GlassLayer>("PART_Glass");
            _icon = e.NameScope.Find<GlassIcon>("PART_ActionIcon");
            _label = e.NameScope.Find<SwapText>("PART_Label");
            _spacer = e.NameScope.Find<Control>("PART_Spacer");
            if (_layer != null)
            {
                _layer.OnStepped += (_, _) => UpdateSpacer();
            }

            SetState(ActionState.Idle, Text);
            UpdateSpacer();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == TextProperty && _state == ActionState.Idle && _label != null)
            {
                _label.Text = Text;
            }
        }

        protected override async void OnClick()
        {
            if (_state != ActionState.Idle)
            {
                return;
            }

            if (Command is not IAsyncRelayCommand command)
            {
                base.OnClick();
                return;
            }

            SetState(ActionState.Pending, PendingText);
            try
            {
                await command.ExecuteAsync(CommandParameter);
            }
            catch (Exception)
            {
                // 무엇이 실패했는지는 명령의 주인이 안다. 여기서는 다시 누를 수 있게만 되돌린다.
                SetState(ActionState.Idle, ErrorText);
                return;
            }

            SetState(ActionState.Success, SuccessText);
            _layer?.Pulse();
            if (ResetAfter > TimeSpan.Zero)
            {
                await Task.Delay(ResetAfter);
                SetState(ActionState.Idle, Text);
            }
        }

        private void SetState(ActionState state, string label)
        {
            _state = state;
            UpdateIsEffectivelyEnabled();
            if (_layer != null)
            {
                _layer.Droplet = state == ActionState.Idle ? DropletMode.Apart : DropletMode.Merged;
            }

            if (_label != null)
            {
                _label.Text = label;
            }

            if (_icon != null)
            {
                _icon.IsBusy = state == ActionState.Pending;
                _icon.Kind = state == ActionState.Success ? "check" : "arrow-right";
                if (state == ActionState.Success)
                {
                    _icon.Play();
                }
            }
        }

        private void UpdateSpacer()
        {
            if (_spacer != null && _layer != null)
            {
                double ratio = Curve.Lerp(MergedWidth, ApartWidth, Math.Clamp(_layer.DropletProgress, 0, 1.06));
                _spacer.Width = Height * ratio;
            }
        }
    }
}
