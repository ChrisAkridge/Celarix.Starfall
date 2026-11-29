using Celarix.Starfall.Atria.Elements;
using Celarix.Starfall.Rendering.Models;
using Celarix.Starfall.Rendering.Models.Path;
using Celarix.Starfall.Rendering.Targets;

namespace Celarix.Starfall.Decks.NutritionFacts.Elements
{
    /// <summary>
    /// A plain, unbranded snack pouch: a foil body with crimped seals at the top and bottom and a
    /// small striped cookie on the front. Draws centered on <see cref="Center"/>, scaled by <see cref="Scale"/>.
    /// </summary>
    public sealed class SnackPouchElement : AtriaElement
    {
        private static readonly SColor _foil = new(70, 120, 190, 255);
        private static readonly SColor _foilShade = new(50, 92, 155, 255);
        private static readonly SColor _seal = new(150, 180, 220, 255);
        private static readonly SColor _cookie = new(196, 140, 82, 255);
        private static readonly SColor _fudge = new(74, 42, 24, 255);

        /// <summary>The pouch's unscaled width and height.</summary>
        public static readonly SSizeF BaseSize = new(300d, 400d);

        public SPointF Center { get; set; }
        public double Scale { get; set; } = 1d;

        public SnackPouchElement(string atriaIdString)
        {
            Id = Celarix.Starfall.Atria.AtriaId.Parse(atriaIdString);
            Opacity = 1d;
        }

        public override void Render(IRenderTarget target)
        {
            if (Opacity <= 0d || Scale <= 0d) { return; }

            var width = BaseSize.Width * Scale;
            var height = BaseSize.Height * Scale;
            var left = Center.X - width / 2d;
            var top = Center.Y - height / 2d;
            var sealHeight = height * 0.08d;

            // Body, with a darker band down the right side for a little depth.
            target.DrawRectangle(new SRectF(left, top + sealHeight, width, height - 2 * sealHeight), _foil.WithOpacity(Opacity),
                SPaintStyle.Fill, SAngle.Zero);
            target.DrawRectangle(new SRectF(left + width * 0.78d, top + sealHeight, width * 0.22d, height - 2 * sealHeight),
                _foilShade.WithOpacity(Opacity), SPaintStyle.Fill, SAngle.Zero);

            DrawSeal(target, left, top, width, sealHeight, pointsDown: true);
            DrawSeal(target, left, top + height - sealHeight, width, sealHeight, pointsDown: false);

            // A round cookie with fudge stripes across it.
            var cookieCenter = new SPointF(Center.X, Center.Y + height * 0.04d);
            var cookieRadius = width * 0.3d;
            target.DrawEllipse(cookieCenter, new SSizeF(cookieRadius * 2, cookieRadius * 2), _cookie.WithOpacity(Opacity), SPaintStyle.Fill);
            for (var i = -2; i <= 2; i++)
            {
                var y = cookieCenter.Y + i * cookieRadius * 0.32d;
                var halfChord = Math.Sqrt(Math.Max(0d, cookieRadius * cookieRadius - Math.Pow(y - cookieCenter.Y, 2))) * 0.92d;
                target.DrawLine(new SPointF(cookieCenter.X - halfChord, y), new SPointF(cookieCenter.X + halfChord, y),
                    _fudge.WithOpacity(Opacity), (float)(cookieRadius * 0.11d));
            }
        }

        private void DrawSeal(IRenderTarget target, double left, double top, double width, double height, bool pointsDown)
        {
            // A heat-sealed strip with a zigzag outer edge.
            const int teeth = 14;
            var toothWidth = width / teeth;
            var outerY = pointsDown ? top : top + height;
            var innerY = pointsDown ? top + height : top;
            var commands = new List<SPathCommand> { new SMoveTo(left, innerY) };
            for (var i = 0; i < teeth; i++)
            {
                var x = left + i * toothWidth;
                commands.Add(new SLineTo(x + toothWidth / 2d, outerY + (pointsDown ? height * 0.25d : -height * 0.25d)));
                commands.Add(new SLineTo(x + toothWidth, outerY));
            }
            commands.Add(new SLineTo(left + width, innerY));
            commands.Add(new SClosePath());
            target.DrawPath(commands, new SPathStyle(_seal.WithOpacity(Opacity), null, 0d, SStrokeCap.Butt, SStrokeJoin.Miter));
        }
    }
}
