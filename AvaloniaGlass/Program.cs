using Avalonia;
using Avalonia.Rendering.Composition;

namespace AvaloniaGlass
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        /// <summary>Avalonia 디자이너(미리보기)도 호출하는 진입점.</summary>
        public static AppBuilder BuildAvaloniaApp()
        {
            return Configure(AppBuilder.Configure<App>().UsePlatformDetect());
        }

        /// <summary>플랫폼과 무관한 공통 설정. 헤드리스 확인에서도 같은 설정을 쓴다.</summary>
        public static AppBuilder Configure(AppBuilder builder)
        {
            // 유리는 클립 사각형으로 "이번에 새로 그려진 부분" 을 판단한다. 여러 조각으로 나뉜 영역 클립을 쓰면
            // 그 바운딩 박스 안에 지난 프레임이 섞여 들어오므로 사각형 하나로만 다시 그리게 한다.
            return builder
                .With(new CompositionOptions
                {
                    UseRegionDirtyRectClipping = false,
                    MaxDirtyRects = 1
                })
                .WithInterFont()
                .LogToTrace();
        }
    }
}
