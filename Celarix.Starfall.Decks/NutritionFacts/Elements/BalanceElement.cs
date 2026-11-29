using Celarix.Starfall.Atria.Elements;
using Celarix.Starfall.Rendering.Models;
using Celarix.Starfall.Rendering.Models.Path;
using Celarix.Starfall.Rendering.Targets;

namespace Celarix.Starfall.Decks.NutritionFacts.Elements
{
    /// <summary>
    /// A two-pan balance. The beam pivots on <see cref="Pivot"/> by <see cref="TiltDegrees"/>
    /// (positive tips the right pan down), and each pan hangs straight down from its end of the beam
    /// with a label on it. The right pan's label crossfades from <see cref="RightLabel"/> to
    /// <see cref="RightRevealedLabel"/> as <see cref="RightReveal"/> goes from 0 to 1.
    /// </summary>
    public sealed class BalanceElement : AtriaElement
    {
        private const double BeamHalfLength = 300d;
        private const double HangLength = 120d;
        private const double PanWidth = 230d;
        private const double PostHeight = 170d;

        private static readonly SColor _metal = new(200, 205, 215, 255);
        private static readonly SColor _panFill = new(60, 66, 84, 255);
        private static readonly SColor _labelColor = SColor.White;
        private static readonly SColor _revealColor = new(255, 214, 64, 255);
        private static readonly SFont _labelFont = new SFontFamily("Cambria Math", 32f);

        public SPointF Pivot { get; set; }
        public double Scale { get; set; } = 1d;
        public double TiltDegrees { get; set; }
        public string LeftLabel { get; set; } = string.Empty;
        public string RightLabel { get; set; } = string.Empty;
        public string RightRevealedLabel { get; set; } = string.Empty;
        public double RightReveal { get; set; }

        public BalanceElement(string atriaIdString)
        {
            Id = Celarix.Starfall.Atria.AtriaId.Parse(atriaIdString);
            Opacity = 1d;
        }

        /// <summary>Gets the slide position of the right pan's center, at the current tilt and scale.</summary>
        public SPointF RightPanCenter => PanCenter(right: true);

        public override void Render(IRenderTarget target)
        {
            if (Opacity <= 0d || Scale <= 0d) { return; }

            var metal = _metal.WithOpacity(Opacity);
            var (leftEnd, rightEnd) = BeamEnds();

            // Post and base.
            var baseY = Pivot.Y + PostHeight * Scale;
            target.DrawLine(Pivot, new SPointF(Pivot.X, baseY), metal, (float)(10 * Scale));
            target.DrawRectangle(new SRectF(Pivot.X - 90 * Scale, baseY, 180 * Scale, 14 * Scale), metal, SPaintStyle.Fill, SAngle.Zero);

            target.DrawLine(leftEnd, rightEnd, metal, (float)(10 * Scale));
            target.DrawEllipse(Pivot, new SSizeF(26 * Scale, 26 * Scale), metal, SPaintStyle.Fill);

            DrawPan(target, leftEnd, LeftLabel, null, 0d);
            DrawPan(target, rightEnd, RightLabel, RightRevealedLabel, RightReveal);
        }

        private (SPointF Left, SPointF Right) BeamEnds()
        {
            var radians = TiltDegrees * Math.PI / 180d;
            var dx = Math.Cos(radians) * BeamHalfLength * Scale;
            var dy = Math.Sin(radians) * BeamHalfLength * Scale;
            return (new SPointF(Pivot.X - dx, Pivot.Y - dy), new SPointF(Pivot.X + dx, Pivot.Y + dy));
        }

        private SPointF PanCenter(bool right)
        {
            var (leftEnd, rightEnd) = BeamEnds();
            var end = right ? rightEnd : leftEnd;
            return new SPointF(end.X, end.Y + HangLength * Scale);
        }

        private void DrawPan(IRenderTarget target, SPointF beamEnd, string label, string? revealedLabel, double reveal)
        {
            var metal = _metal.WithOpacity(Opacity);
            var panY = beamEnd.Y + HangLength * Scale;
            var halfWidth = PanWidth / 2d * Scale;

            // Two strings down to the rim, then a shallow bowl.
            target.DrawLine(beamEnd, new SPointF(beamEnd.X - halfWidth, panY), metal, (float)(3 * Scale));
            target.DrawLine(beamEnd, new SPointF(beamEnd.X + halfWidth, panY), metal, (float)(3 * Scale));
            var bowl = new List<SPathCommand>
            {
                new SMoveTo(beamEnd.X - halfWidth, panY),
                new SQuadraticTo(beamEnd.X, panY + 70 * Scale, beamEnd.X + halfWidth, panY),
                new SClosePath()
            };
            target.DrawPath(bowl, new SPathStyle(_panFill.WithOpacity(Opacity), metal, 4 * Scale, SStrokeCap.Round, SStrokeJoin.Round));

            // The label sits just above the rim, as if it were the thing being weighed.
            var font = _labelFont.WithSize((float)(32 * Scale));
            var labelBounds = new SRectF(beamEnd.X - halfWidth * 1.4d, panY - 56 * Scale, halfWidth * 2.8d, 50 * Scale);
            if (reveal < 1d)
            {
                target.DrawText(label, font, labelBounds, _labelColor.WithOpacity(Opacity * (1d - reveal)), SAngle.Zero);
            }
            if (revealedLabel != null && reveal > 0d)
            {
                target.DrawText(revealedLabel, font, labelBounds, _revealColor.WithOpacity(Opacity * reveal), SAngle.Zero);
            }
        }
    }
}
