using Avalonia;
using Avalonia.Media;

namespace AvaloniaGlass.Features.Rendering
{
    /// <summary>
    /// 컨트롤이 유리를 그릴 때 쓰는 창구. 컨트롤마다 하나씩 들고, Render 안에서 배경을 다 그린 다음 Draw 를 부른다.
    /// </summary>
    public sealed class GlassPainter
    {
        private readonly BackdropCache _backdrop = new();

        public GlassPainter(Visual owner)
        {
            owner.DetachedFromVisualTree += (_, _) => _backdrop.Retire();
        }

        public void Draw(DrawingContext context, GlassLens lens)
        {
            context.Custom(new GlassRenderOperation(lens, _backdrop));
        }
    }
}
