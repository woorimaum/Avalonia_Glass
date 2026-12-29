using Avalonia;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>화면을 넘기는 물결의 한 순간. 길이는 DIP, 시간은 초.</summary>
    internal sealed record WaveFrame
    {
        public Size Size { get; init; }

        public Point Origin { get; init; }

        public double Radius { get; init; }

        public double Time { get; init; }

        /// <summary>렌즈와 흐림의 세기 (0–1).</summary>
        public double Energy { get; init; }

        /// <summary>고리가 찌그러지는 정도.</summary>
        public double Swell { get; init; }

        /// <summary>출발 전에 화면을 원점 쪽으로 당기는 거리.</summary>
        public double Gravity { get; init; }

        public double Glow { get; init; }

        /// <summary>물결이 닿은 창 테두리에 남는 빛.</summary>
        public double Rim { get; init; }

        public bool IsDark { get; init; }
    }
}
