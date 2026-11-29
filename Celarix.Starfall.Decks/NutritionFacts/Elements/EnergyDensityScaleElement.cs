using Celarix.Starfall.Atria.Elements;
using Celarix.Starfall.Rendering.Models;
using Celarix.Starfall.Rendering.Targets;

namespace Celarix.Starfall.Decks.NutritionFacts.Elements
{
    /// <summary>
    /// A horizontal energy-density axis from 0 to <see cref="MaximumCaloriesPerGram"/> Cal/g with
    /// labeled reference foods above it. <see cref="Reveal"/> runs from 0 to 1: the axis traces in
    /// over the first part, then the references stagger in left to right.
    /// </summary>
    public sealed class EnergyDensityScaleElement : AtriaElement
    {
        public sealed record Reference(string Name, double CaloriesPerGram);

        public const double MaximumCaloriesPerGram = 9d;

        private const double AxisTraceShare = 0.35d;
        private const double ReferenceFadeShare = 0.2d;
        private static readonly double[] _leaderHeights = [40d, 95d, 150d];

        private static readonly SColor _axisColor = new(200, 205, 215, 255);
        private static readonly SColor _referenceColor = new(150, 200, 255, 255);
        private static readonly SFont _numberFont = new SFontFamily("Cambria Math", 30f);
        private static readonly SFont _unitFont = new SFontFamily("Cambria Math", 32f);
        private static readonly SFont _referenceFont = new SFontFamily("Arial", 26f);

        private readonly IReadOnlyList<Reference> _references;

        /// <summary>Gets or sets the slide position of the axis's 0 end.</summary>
        public SPointF Origin { get; set; }
        public double Length { get; set; } = 1000d;
        public double Reveal { get; set; }

        public EnergyDensityScaleElement(string atriaIdString, IReadOnlyList<Reference> references)
        {
            Id = Celarix.Starfall.Atria.AtriaId.Parse(atriaIdString);
            Opacity = 1d;
            _references = references.OrderBy(r => r.CaloriesPerGram).ToArray();
        }

        public double XFor(double caloriesPerGram) => Origin.X + caloriesPerGram / MaximumCaloriesPerGram * Length;

        public override void Render(IRenderTarget target)
        {
            if (Opacity <= 0d || Reveal <= 0d) { return; }

            var trace = Math.Clamp(Reveal / AxisTraceShare, 0d, 1d);
            var axisColor = _axisColor.WithOpacity(Opacity);
            target.DrawLine(Origin, new SPointF(Origin.X + Length * trace, Origin.Y), axisColor, 4f);

            // Whole-number ticks appear as the trace passes them.
            for (var value = 0; value <= MaximumCaloriesPerGram; value++)
            {
                var x = XFor(value);
                if (x > Origin.X + Length * trace + 0.5d) { break; }
                target.DrawLine(new SPointF(x, Origin.Y - 10), new SPointF(x, Origin.Y + 10), axisColor, 3f);
                target.DrawText(value.ToString(), _numberFont, new SRectF(x - 30, Origin.Y + 16, 60, 40), axisColor, SAngle.Zero);
            }
            if (trace >= 1d)
            {
                target.DrawText("Cal/g", _unitFont, new SRectF(Origin.X + Length + 20, Origin.Y - 22, 120, 44), axisColor,
                    SAngle.Zero, Alignment.LeftCenter);
            }

            // References stagger in after the axis: item n starts n intervals after the first.
            var staggerSpan = 1d - AxisTraceShare - ReferenceFadeShare;
            for (var i = 0; i < _references.Count; i++)
            {
                var start = AxisTraceShare + (_references.Count > 1 ? staggerSpan * i / (_references.Count - 1) : 0d);
                var appear = Math.Clamp((Reveal - start) / ReferenceFadeShare, 0d, 1d);
                if (appear <= 0d) { continue; }

                var reference = _references[i];
                var x = XFor(reference.CaloriesPerGram);
                var leader = _leaderHeights[i % _leaderHeights.Length] * appear;
                var color = _referenceColor.WithOpacity(Opacity * appear);
                target.DrawLine(new SPointF(x, Origin.Y), new SPointF(x, Origin.Y - leader), color, 2f);
                target.DrawEllipse(new SPointF(x, Origin.Y), new SSizeF(12, 12), color, SPaintStyle.Fill);
                target.DrawText(reference.Name, _referenceFont, new SRectF(x - 110, Origin.Y - leader - 36, 220, 32), color, SAngle.Zero);
            }
        }
    }
}
