namespace AvaloniaGlass.Features.Motion
{
    /// <summary>
    /// 앱 전체가 공유하는 스프링. 값은 원본(liquid-glass)의 것이다.
    /// 가로와 세로의 hover 스프링이 서로 다른 속도로 튀어 물방울처럼 출렁인다.
    /// </summary>
    public static class Springs
    {
        public static readonly SpringSpec Press = new(16, 0.6);
        public static readonly SpringSpec HoverX = new(17, 0.42);
        public static readonly SpringSpec HoverY = new(12, 0.34);
        public static readonly SpringSpec DropletOut = new(5, 0.72);
        public static readonly SpringSpec DropletIn = new(13, 0.7);
        public static readonly SpringSpec Slide = new(14, 0.75);
        public static readonly SpringSpec Drag = new(40, 1);
        public static readonly SpringSpec Home = new(22, 0.75);
        public static readonly SpringSpec Smooth = new(20, 1);
    }
}
