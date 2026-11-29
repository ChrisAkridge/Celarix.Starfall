using Celarix.Starfall.Atria.Elements;
using Celarix.Starfall.Mathematics;
using Celarix.Starfall.Rendering.Models;
using Celarix.Starfall.Rendering.Targets;

namespace Celarix.Starfall.Decks.NutritionFacts.Elements
{
    /// <summary>
    /// A US-style Nutrition Facts panel, drawn centered on <see cref="Center"/> and scaled by
    /// <see cref="Scale"/>. One row at a time can be highlighted; <see cref="HighlightRow"/> is a
    /// double so the highlight can slide between rows. <see cref="RowReveal"/> runs from 0 to 1 as
    /// the rows stagger in from top to bottom, each fading in and landing from a little to the left.
    /// </summary>
    public sealed class NutritionPanelElement : AtriaElement
    {
        public enum RuleWeight { None, Thin, Medium, Heavy }

        /// <param name="Indent">Indent level (0, 1 or 2).</param>
        /// <param name="NameIsBold">Whether the nutrient name is bold, as for top-level nutrients.</param>
        /// <param name="FontScale">Text size relative to an ordinary row.</param>
        /// <param name="RuleAfter">The rule drawn under the row.</param>
        public sealed record Row(string Name, string Amount, string DailyValue, int Indent = 0, bool NameIsBold = true,
            double FontScale = 1d, RuleWeight RuleAfter = RuleWeight.Thin, bool AmountIsBold = false);

        private const double BaseWidth = 560d;
        private const double Padding = 18d;
        private const double RowHeight = 38d;
        private const float BaseFontSize = 24f;
        private const string FontFamily = "Arial";
        private const double RowSlideDistance = 16d;
        private const double RowRevealShare = 0.3d;

        private static readonly SColor _ink = SColor.Black;
        private static readonly SColor _paper = SColor.White;
        private static readonly SColor _highlight = new(255, 214, 64, 255);

        private readonly IReadOnlyList<Row> _rows;
        private readonly double[] _rowTops;
        private readonly double _contentHeight;

        public SPointF Center { get; set; }
        public double Scale { get; set; } = 1d;
        public double HighlightRow { get; set; }
        public double HighlightOpacity { get; set; }
        public double RowReveal { get; set; } = 1d;

        public NutritionPanelElement(string atriaIdString, IReadOnlyList<Row> rows)
        {
            Id = Celarix.Starfall.Atria.AtriaId.Parse(atriaIdString);
            Opacity = 1d;
            _rows = rows;
            _rowTops = new double[rows.Count];
            var y = Padding;
            for (var i = 0; i < rows.Count; i++)
            {
                _rowTops[i] = y;
                y += RowHeight * rows[i].FontScale + RuleThickness(rows[i].RuleAfter);
            }
            _contentHeight = y + Padding;
        }

        public SSizeF BaseSize => new(BaseWidth, _contentHeight);

        /// <summary>Gets the slide position of a row's vertical center, at the current center and scale.</summary>
        public SPointF RowCenter(int row) =>
            new(Center.X, Center.Y + (_rowTops[row] + RowHeight * _rows[row].FontScale / 2d - _contentHeight / 2d) * Scale);

        public override void Render(IRenderTarget target)
        {
            if (Opacity <= 0d || Scale <= 0d) { return; }

            var origin = new SPointF(Center.X - BaseWidth * Scale / 2d, Center.Y - _contentHeight * Scale / 2d);
            target.PushTransform(STransform2D.Identity.Translated(origin).Scaled(Scale));

            target.DrawRectangle(new SRectF(0, 0, BaseWidth, _contentHeight), _paper.WithOpacity(Opacity), SPaintStyle.Fill, SAngle.Zero);
            DrawHighlight(target);

            var innerWidth = BaseWidth - 2 * Padding;
            for (var i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                var appear = RowAppearance(i);
                if (appear <= 0d) { continue; }
                var rowOpacity = Opacity * appear;
                var slide = -(1d - appear) * RowSlideDistance;
                var height = RowHeight * row.FontScale;
                var fontSize = (float)(BaseFontSize * row.FontScale);
                var indent = row.Indent * 26d;
                var bounds = new SRectF(Padding + indent + slide, _rowTops[i], innerWidth - indent, height);

                var nameFont = Font(fontSize, row.NameIsBold);
                var nameWidth = target.MeasureText(row.Name, nameFont).Width;
                target.DrawText(row.Name, nameFont, bounds, _ink.WithOpacity(rowOpacity), SAngle.Zero, Alignment.LeftCenter);
                if (row.Amount.Length > 0)
                {
                    var amountBounds = new SRectF(bounds.X + nameWidth + fontSize * 0.35d, bounds.Y, bounds.Width - nameWidth, height);
                    var alignment = row.AmountIsBold ? Alignment.RightCenter : Alignment.LeftCenter;
                    if (row.AmountIsBold) { amountBounds = bounds; }
                    target.DrawText(row.Amount, Font(fontSize, row.AmountIsBold), amountBounds, _ink.WithOpacity(rowOpacity), SAngle.Zero, alignment);
                }
                if (row.DailyValue.Length > 0)
                {
                    target.DrawText(row.DailyValue, Font(fontSize, bold: true), bounds, _ink.WithOpacity(rowOpacity), SAngle.Zero, Alignment.RightCenter);
                }

                var ruleThickness = RuleThickness(row.RuleAfter);
                if (ruleThickness > 0)
                {
                    // Nested rows' rules start at their indent, as on a printed label.
                    var ruleLeft = row.RuleAfter == RuleWeight.Thin && i + 1 < _rows.Count ? Padding + _rows[i + 1].Indent * 26d : Padding;
                    target.DrawRectangle(new SRectF(ruleLeft + slide, _rowTops[i] + height, BaseWidth - Padding - ruleLeft, ruleThickness),
                        _ink.WithOpacity(rowOpacity), SPaintStyle.Fill, SAngle.Zero);
                }
            }

            // The outer border.
            target.DrawRectangle(new SRectF(0, 0, BaseWidth, _contentHeight), _ink.WithOpacity(Opacity), SPaintStyle.Stroke, SAngle.Zero);
            target.PopTransform();
        }

        private void DrawHighlight(IRenderTarget target)
        {
            if (HighlightOpacity <= 0d || _rows.Count == 0) { return; }

            // Interpolate the band between the two rows on either side of HighlightRow.
            var lower = (int)Math.Clamp(Math.Floor(HighlightRow), 0, _rows.Count - 1);
            var upper = Math.Min(lower + 1, _rows.Count - 1);
            var t = Math.Clamp(HighlightRow - lower, 0d, 1d);
            var top = Lerp(_rowTops[lower], _rowTops[upper], t);
            var height = Lerp(RowHeight * _rows[lower].FontScale, RowHeight * _rows[upper].FontScale, t);
            target.DrawRectangle(new SRectF(4d, top - 2d, BaseWidth - 8d, height + 4d),
                _highlight.WithOpacity(HighlightOpacity * Opacity), SPaintStyle.Fill, SAngle.Zero);
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;

        /// <summary>
        /// How far row <paramref name="index"/> has come in, from 0 to 1, landing-eased. Row n starts
        /// n intervals after the first, and each takes <see cref="RowRevealShare"/> of the reveal.
        /// </summary>
        private double RowAppearance(int index)
        {
            var start = _rows.Count > 1 ? (1d - RowRevealShare) * index / (_rows.Count - 1) : 0d;
            var t = Math.Clamp((RowReveal - start) / RowRevealShare, 0d, 1d);
            return Easings.Land(t);
        }

        private static SFont Font(float size, bool bold) =>
            new SFontFamily(FontFamily, size, bold ? FontWeight.Black : FontWeight.Normal, FontWidth.Normal, FontSlant.Upright);

        private static double RuleThickness(RuleWeight weight) => weight switch
        {
            RuleWeight.Thin => 1.5d,
            RuleWeight.Medium => 6d,
            RuleWeight.Heavy => 14d,
            _ => 0d
        };
    }
}
