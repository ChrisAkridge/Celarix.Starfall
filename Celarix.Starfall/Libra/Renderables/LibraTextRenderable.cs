using Celarix.Starfall.Rendering.Models;
using Celarix.Starfall.Rendering.Targets;

namespace Celarix.Starfall.Libra.Renderables
{
    public sealed class LibraTextRenderable : LibraFontRenderable
    {
        public string Text { get; set; }

        public LibraTextRenderable(LibraRenderableKey key, string text, SFont font, SColor foregroundColor, SColor backgroundColor)
            : base(key, font, foregroundColor, backgroundColor)
        {
            Text = text;
        }

        public override LibraRenderable Clone()
        {
            return new LibraTextRenderable(Key, Text, Font, ForegroundColor, BackgroundColor)
            {
                Position = Position,
                Size = Size,
                Opacity = Opacity
            };
        }

        public override void RenderAt(IRenderTarget target, SPointF position, double scaleFactor, double opacity = 1d)
        {
            var newBounds = new SRectF(position, Size * scaleFactor);
            var effectiveOpacity = Opacity * opacity;
            target.DrawRectangle(newBounds, BackgroundColor.WithOpacity(effectiveOpacity), SPaintStyle.Fill, SAngle.Zero);
            target.DrawTextDirectly(Text, Font.WithSize((Font.Size ?? 12f) * (float)scaleFactor), newBounds, ForegroundColor.WithOpacity(effectiveOpacity), SAngle.Zero);
        }
    }
}
