using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

using AvaloniaGlass.Features.Motion;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>잠깐 떠 있다 사라지는 알림 하나. 자리는 ToastHost 가 정한다.</summary>
    public sealed class GlassToast : TemplatedControl
    {
        public static readonly StyledProperty<string> TextProperty =
            AvaloniaProperty.Register<GlassToast, string>(nameof(Text), string.Empty);

        public static readonly StyledProperty<string> IconProperty =
            AvaloniaProperty.Register<GlassToast, string>(nameof(Icon), "check");

        static GlassToast()
        {
            // 그림자와 부푼 몸이 컨트롤 바깥으로 나간다.
            ClipToBoundsProperty.OverrideDefaultValue<GlassToast>(false);
        }

        public string Text
        {
            get { return GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        public string Icon
        {
            get { return GetValue(IconProperty); }
            set { SetValue(IconProperty, value); }
        }

        /// <summary>제자리에서 아래로 벗어난 거리.</summary>
        internal Spring Offset { get; } = new();

        internal double Age { get; set; }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            e.NameScope.Find<GlassIcon>("PART_Icon")?.Play();
        }
    }
}
