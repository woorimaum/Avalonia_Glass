using Avalonia;
using Avalonia.Media;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>
    /// 유리 한 장의 한 프레임. 길이는 DIP, "설계 단위" 라고 적힌 값만 120 단위 높이 렌즈 기준이다.
    /// </summary>
    public sealed record GlassLens
    {
        /// <summary>셰이더가 칠하는 영역. 그림자와 반사가 닿는 여백까지 포함한다.</summary>
        public Rect Bounds { get; init; }

        /// <summary>설계 단위 하나의 DIP 크기.</summary>
        public double Unit { get; init; } = 1;

        public Point Center { get; init; }

        public double HalfWidth { get; init; }

        public double HalfHeight { get; init; }

        public double Radius { get; init; } = 999;

        /// <summary>물방울이 떨어져 나갈 때 몸통이 물러나는 거리.</summary>
        public double BodyOffset { get; init; }

        /// <summary>물방울 중심의 X (Center 기준).</summary>
        public double DropletX { get; init; }

        /// <summary>물방울 반지름. 0 이면 물방울이 없다.</summary>
        public double DropletRadius { get; init; }

        /// <summary>몸통과 물방울을 잇는 다리의 무르기.</summary>
        public double DropletSoftness { get; init; }

        /// <summary>두 번째 몸통의 중심 (DIP). 펼쳐지는 목록처럼 몸통에서 떨어져 나온 면이다.</summary>
        public Point SecondCenter { get; init; }

        /// <summary>두 번째 몸통의 반폭. 0 이면 두 번째 몸통이 없다.</summary>
        public double SecondHalfWidth { get; init; }

        public double SecondHalfHeight { get; init; }

        public double SecondRadius { get; init; }

        /// <summary>두 몸통을 잇는 목의 무르기 (DIP). 둘 사이의 틈보다 크면 목이 이어진다.</summary>
        public double SecondSoftness { get; init; }

        /// <summary>경사면 폭 (설계 단위).</summary>
        public double Bevel { get; init; } = 50;

        /// <summary>각진 유리에서 굴절 띠의 폭 (설계 단위). 0 이면 경사면을 따른다.</summary>
        public double Band { get; init; }

        public double Shadow { get; init; }

        /// <summary>설계 단위.</summary>
        public double ShadowSoftness { get; init; } = 20;

        /// <summary>설계 단위.</summary>
        public double ShadowOffset { get; init; } = 11;

        /// <summary>0 = 빛이 없는 납작한 면, 1 = 완전한 유리.</summary>
        public double Strength { get; init; } = 1;

        public Color Color { get; init; } = Colors.White;

        public Color Surface { get; init; } = Colors.White;

        /// <summary>색유리의 색이 테두리에서 옅어지는 정도.</summary>
        public double EdgeClear { get; init; }

        public Color BorderColor { get; init; } = Colors.White;

        public double BorderAlpha { get; init; }

        public double BorderWidth { get; init; } = 1;

        /// <summary>true 면 뒤 배경을 굴절시킨다.</summary>
        public bool IsClear { get; init; } = true;

        /// <summary>테두리 굴절량 (설계 단위).</summary>
        public double Refraction { get; init; } = 44;

        public double Magnify { get; init; }

        public double Dispersion { get; init; } = 0.12;

        /// <summary>흐린 배경이 섞이는 비율: 가운데.</summary>
        public double SoftCenter { get; init; }

        /// <summary>흐린 배경이 섞이는 비율: 테두리.</summary>
        public double SoftEdge { get; init; } = 0.35;

        /// <summary>흐린 배경의 가우시안 편차 (DIP).</summary>
        public double BlurRadius { get; init; } = 1.2;

        /// <summary>1 = Color 로 완전히 덮임, 0 = 완전히 투명.</summary>
        public double Frost { get; init; }

        /// <summary>0 보다 크면 테두리가 중심 쪽을 비춘다 (카드). 가장자리에서 당기는 거리.</summary>
        public double RadialBend { get; init; }

        public double Saturation { get; init; } = 1;

        public double BendCurve { get; init; } = 1.6;

        public double BendDepth { get; init; } = 1;

        /// <summary>테두리에 비치는 주변 색의 세기.</summary>
        public double Mirror { get; init; }

        /// <summary>커서가 있는 방향 (라디안) 과 그쪽으로 빛이 기우는 정도.</summary>
        public double CursorAngle { get; init; }

        public double CursorMix { get; init; }

        /// <summary>누른 자리에서 번지는 빛 (Center 기준).</summary>
        public Point GlowCenter { get; init; }

        public double GlowRadius { get; init; } = 1;

        public double GlowAmount { get; init; }

        /// <summary>누르고 있는 동안 켜지는 흰 빛.</summary>
        public double LightRadius { get; init; } = 1;

        public double LightAmount { get; init; }

        /// <summary>
        /// 그림자까지 담는 영역을 구한다. body 는 유리 몸통이 차지하는 사각형이다.
        /// </summary>
        public static Rect ExpandForShadow(Rect body, double unit, double shadow, double softness, double offset)
        {
            const double Edge = 14;
            if (shadow <= 0)
            {
                return body.Inflate(Edge);
            }

            double spread = softness * 1.5 * unit;
            double below = offset * 1.6 * unit + spread + Edge;
            return body.Inflate(new Thickness(spread * 0.6 + Edge, spread * 0.3 + Edge, spread * 0.6 + Edge, below));
        }
    }
}
