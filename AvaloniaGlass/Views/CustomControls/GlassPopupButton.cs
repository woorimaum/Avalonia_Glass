using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;

using AvaloniaGlass.Common.Enums;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>
    /// 누르면 유리 면을 여는 단추. 열리는 방식과 자리는 하위 클래스가 정한다.
    /// </summary>
    public abstract class GlassPopupButton : GlassButton
    {
        public static readonly StyledProperty<Control?> PopupContentProperty =
            AvaloniaProperty.Register<GlassPopupButton, Control?>(nameof(PopupContent));

        public static readonly StyledProperty<PopupMotion> MotionProperty =
            AvaloniaProperty.Register<GlassPopupButton, PopupMotion>(nameof(Motion));

        public static readonly StyledProperty<PopupSide> SideProperty =
            AvaloniaProperty.Register<GlassPopupButton, PopupSide>(nameof(Side));

        public static readonly StyledProperty<PopupAlign> AlignProperty =
            AvaloniaProperty.Register<GlassPopupButton, PopupAlign>(nameof(Align), PopupAlign.Center);

        public static readonly StyledProperty<double> GapProperty =
            AvaloniaProperty.Register<GlassPopupButton, double>(nameof(Gap), 12);

        private PopupStage? _stage;

        /// <summary>면에 얹을 내용.</summary>
        public Control? PopupContent
        {
            get { return GetValue(PopupContentProperty); }
            set { SetValue(PopupContentProperty, value); }
        }

        public PopupMotion Motion
        {
            get { return GetValue(MotionProperty); }
            set { SetValue(MotionProperty, value); }
        }

        public PopupSide Side
        {
            get { return GetValue(SideProperty); }
            set { SetValue(SideProperty, value); }
        }

        public PopupAlign Align
        {
            get { return GetValue(AlignProperty); }
            set { SetValue(AlignProperty, value); }
        }

        public double Gap
        {
            get { return GetValue(GapProperty); }
            set { SetValue(GapProperty, value); }
        }

        public bool IsOpen
        {
            get { return _stage is { IsOpen: true }; }
        }

        public void Open()
        {
            if (_stage is { IsAlive: true })
            {
                _stage.Open();
                return;
            }

            Control? content = CreatePopupContent();
            if (content == null)
            {
                return;
            }

            _stage = CreateStage(content, CreateFace());
            _stage.Open();
        }

        public void Close()
        {
            _stage?.Close();
        }

        protected virtual bool MatchWidth
        {
            get { return false; }
        }

        protected virtual Control? CreatePopupContent()
        {
            return PopupContent;
        }

        protected virtual PopupStage CreateStage(Control content, Control? face)
        {
            return new PopupStage(this, content, face)
            {
                Motion = Motion,
                Side = Side,
                Align = Align,
                Gap = Gap,
                MatchWidth = MatchWidth
            };
        }

        /// <summary>단추가 숨는 동안 그 자리에 그릴 얼굴. 단추의 틀과 같은 자리에 아이콘과 글을 놓는다.</summary>
        protected virtual Control? CreateFace()
        {
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 9,
                Margin = Padding,
                HorizontalAlignment = HorizontalContentAlignment,
                VerticalAlignment = VerticalContentAlignment
            };
            if (!string.IsNullOrEmpty(Icon))
            {
                row.Children.Add(new GlassIcon { Kind = Icon, Size = IconSize });
            }

            if (Content is string text)
            {
                row.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
            }

            var face = new Panel { Children = { row } };
            TextElement.SetFontSize(face, FontSize);
            TextElement.SetFontWeight(face, FontWeight);
            TextElement.SetForeground(face, Foreground);
            return face;
        }

        protected override void OnClick()
        {
            base.OnClick();
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            _stage?.Close();
        }
    }

    /// <summary>할 일 몇 가지를 담은 목록이 단추에서 목으로 이어져 부풀어 나온다.</summary>
    public sealed class GlassDropdownMenu : GlassPopupButton
    {
        protected override Type StyleKeyOverride
        {
            get { return typeof(GlassButton); }
        }
    }

    /// <summary>단추의 유리가 메뉴 쪽으로 던져져 메뉴가 된다. 켜고 끄는 줄, 고르는 줄, 머리글, 단축키를 담는다.</summary>
    public sealed class GlassMenu : GlassPopupButton
    {
        static GlassMenu()
        {
            MotionProperty.OverrideDefaultValue<GlassMenu>(PopupMotion.Grow);
            AlignProperty.OverrideDefaultValue<GlassMenu>(PopupAlign.Start);
            GapProperty.OverrideDefaultValue<GlassMenu>(8);
        }

        protected override Type StyleKeyOverride
        {
            get { return typeof(GlassButton); }
        }
    }

    /// <summary>단추가 제자리에서 작은 면으로 펼쳐진다. 단추가 면의 한가운데에 놓인다.</summary>
    public sealed class GlassPopover : GlassPopupButton
    {
        static GlassPopover()
        {
            MotionProperty.OverrideDefaultValue<GlassPopover>(PopupMotion.Morph);
        }

        protected override Type StyleKeyOverride
        {
            get { return typeof(GlassButton); }
        }
    }
}
