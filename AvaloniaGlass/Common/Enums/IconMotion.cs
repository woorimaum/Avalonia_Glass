namespace AvaloniaGlass.Common.Enums
{
    /// <summary>아이콘을 재생할 때의 움직임.</summary>
    public enum IconMotion
    {
        /// <summary>획이 처음부터 다시 그려진다.</summary>
        Draw,

        /// <summary>한 바퀴 돈다.</summary>
        Spin,

        /// <summary>위쪽을 축으로 종처럼 흔들린다.</summary>
        Swing,

        /// <summary>커졌다가 돌아온다.</summary>
        Pop,

        /// <summary>오른쪽으로 빠져나갔다가 왼쪽에서 들어온다.</summary>
        SlideRight,

        /// <summary>왼쪽으로 빠져나갔다가 오른쪽에서 들어온다.</summary>
        SlideLeft,

        /// <summary>아래로 빠져나갔다가 위에서 들어온다.</summary>
        SlideDown
    }
}
