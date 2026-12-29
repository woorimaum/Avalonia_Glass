using Avalonia.Media;

using AvaloniaGlass.Common.Enums;

namespace AvaloniaGlass.Models
{
    /// <summary>
    /// 24 × 24 격자에 획으로 그리는 아이콘 하나.
    /// </summary>
    /// <param name="Name">코드와 검색에서 쓰는 이름.</param>
    /// <param name="Label">화면에 보이는 한국어 이름.</param>
    /// <param name="PathData">SVG 경로.</param>
    /// <param name="Motion">재생할 때의 움직임.</param>
    /// <param name="IsFilled">획 대신 면으로 칠한다.</param>
    public sealed record IconInfo(string Name, string Label, string PathData, IconMotion Motion, bool IsFilled = false)
    {
        private Geometry? _geometry;

        public Geometry Geometry
        {
            get { return _geometry ??= Geometry.Parse(PathData); }
        }
    }
}
