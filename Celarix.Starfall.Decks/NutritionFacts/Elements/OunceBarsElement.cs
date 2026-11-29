using Celarix.Starfall.Atria.Elements;
using Celarix.Starfall.Mathematics;
using Celarix.Starfall.Rendering.Models;
using Celarix.Starfall.Rendering.Targets;

namespace Celarix.Starfall.Decks.NutritionFacts.Elements
{
    /// <summary>
    /// Horizontal bars on a shared scale that starts at zero, each with a label above it and its
    /// value at its end. <see cref="Grow"/> runs from 0 to 1 as the bars grow in from the left, top
    /// bar first.
    /// </summary>
    public sealed class OunceBarsElement : AtriaElement
    {
        public sealed record Bar(string Label, double Grams, SColor Color);

        private const double BarHeight = 36d;
        private const double LabelHeight = 34d;
        private const double RowGap = 18d;
        private const double GrowShare = 0.7d;

        private static readonly SFont _labelFont = new SFontFamily("Arial", 26f);
        private static readonly SFont _valueFont = new SFontFamily("Cambria Math", 28f);
        private static readonly SColor _textColor = SColor.White;

        private readonly IReadOnlyList<Bar> _bars;

        /// <summary>Gets or sets the slide position of the top bar's label's top-left corner.</summary>
        public SPointF Origin { get; set; }
        public double Length { get; set; } = 800d;
        public double MaximumGrams { get; set; }
        public double Grow { get; set; }

        public OunceBarsElement(string atriaIdString, IReadOnlyList<Bar> bars)
        {
            Id = Celarix.Starfall.Atria.AtriaId.Parse(atriaIdString);
            Opacity = 1d;
            _bars = bars;
            MaximumGrams = bars.Max(b => b.Grams);
        }

        public override void Render(IRenderTarget target)
        {
            if (Opacity <= 0d || Grow <= 0d) { return; }

            var y = Origin.Y;
            for (var i = 0; i < _bars.Count; i++)
            {
                var bar = _bars[i];
                var start = _bars.Count > 1 ? (1d - GrowShare) * i / (_bars.Count - 1) : 0d;
                var grow = Easings.Smoothstep(Math.Clamp((Grow - start) / GrowShare, 0d, 1d));

                target.DrawText(bar.Label, _labelFont, new SRectF(Origin.X, y, Length, LabelHeight),
                    _textColor.WithOpacity(Opacity * Math.Min(1d, grow * 3d)), SAngle.Zero, Alignment.LeftCenter);
                y += LabelHeight;

                var width = bar.Grams / MaximumGrams * Length * grow;
                target.DrawRectangle(new SRectF(Origin.X, y, width, BarHeight), bar.Color.WithOpacity(Opacity), SPaintStyle.Fill, SAngle.Zero);
                if (grow >= 1d)
                {
                    target.DrawText($"{bar.Grams:0.####} g", _valueFont, new SRectF(Origin.X + width + 14, y, 200, BarHeight),
                        _textColor.WithOpacity(Opacity), SAngle.Zero, Alignment.LeftCenter);
                }
                y += BarHeight + RowGap;
            }
        }
    }
}
