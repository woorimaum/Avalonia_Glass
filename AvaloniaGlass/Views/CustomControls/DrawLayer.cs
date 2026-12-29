using Avalonia.Controls;
using Avalonia.Media;

namespace AvaloniaGlass.Views.CustomControls
{
    /// <summary>주인이 정한 그리기를 대신 하는 층. Render 를 재정의할 수 없는 패널이 맨 아래에 깔아 쓴다.</summary>
    internal sealed class DrawLayer : Control
    {
        private readonly Action<DrawingContext> _draw;

        public DrawLayer(Action<DrawingContext> draw)
        {
            _draw = draw;
            IsHitTestVisible = false;
        }

        public override void Render(DrawingContext context)
        {
            _draw(context);
        }
    }
}
