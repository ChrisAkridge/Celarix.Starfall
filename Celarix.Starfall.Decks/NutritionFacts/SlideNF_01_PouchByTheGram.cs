using Celarix.Starfall.Atria;
using Celarix.Starfall.Atria.Elements;
using Celarix.Starfall.Decks.NutritionFacts.Elements;
using Celarix.Starfall.Libra.Expressions;
using Celarix.Starfall.Mathematics;
using Celarix.Starfall.Rendering.Models;
using static Celarix.Starfall.Decks.NutritionFacts.Elements.NutritionPanelElement;
using static Celarix.Starfall.Libra.LibraExpressions;

namespace Celarix.Starfall.Decks.NutritionFacts
{
    /// <summary>
    /// A snack pouch drops in and its Nutrition Facts panel lifts off. The serving size becomes a
    /// readout, a balance and a pair of bars compare the food labeling ounce (28 g) with the
    /// avoirdupois ounce (28.3495 g), and the calories divide into an energy density of 5 Cal/g,
    /// which is then marked on an energy-density scale.
    /// Every beat is a snapshot of the whole scene, so Advance animates from one snapshot to the next
    /// and Rewind jumps straight back to the previous one.
    /// </summary>
    public sealed class SlideNF_01_PouchByTheGram : AtriaSlide
    {
        private enum Beat
        {
            EmptyStage = 1,
            PouchDropsIn,
            PanelLiftsOff,
            ServingSize,
            OneOunce,
            RoughlyOneOunce,
            BalanceAppears,
            TrueOunceTips,
            OunceBars,
            BalanceCollapses,
            CaloriesGlow,
            CaloriesJoin,
            CaloriesPerGramFraction,
            FiveCaloriesPerGram,
            EnergyDensityScale,
            DensityMarked
        }

        /// <summary>Everything about the scene that changes between beats, as plain numbers to interpolate.</summary>
        private sealed record SceneState(
            SPointF PouchCenter, double PouchScale, double PouchOpacity,
            SPointF PanelCenter, double PanelScale, double PanelOpacity, double PanelRowReveal,
            double HighlightRow, double HighlightOpacity,
            double ReadoutY, double ReadoutScale, double ReadoutOpacity,
            double BalanceScale, double BalanceOpacity, double BalanceTilt, double BalanceReveal,
            double CalloutOpacity,
            double BarsGrow, double BarsOpacity,
            double ScaleReveal, double MarkerProgress)
        {
            public static SceneState Lerp(SceneState a, SceneState b, double t) => new(
                L(a.PouchCenter, b.PouchCenter, t), L(a.PouchScale, b.PouchScale, t), L(a.PouchOpacity, b.PouchOpacity, t),
                L(a.PanelCenter, b.PanelCenter, t), L(a.PanelScale, b.PanelScale, t), L(a.PanelOpacity, b.PanelOpacity, t),
                L(a.PanelRowReveal, b.PanelRowReveal, t),
                L(a.HighlightRow, b.HighlightRow, t), L(a.HighlightOpacity, b.HighlightOpacity, t),
                L(a.ReadoutY, b.ReadoutY, t), L(a.ReadoutScale, b.ReadoutScale, t), L(a.ReadoutOpacity, b.ReadoutOpacity, t),
                L(a.BalanceScale, b.BalanceScale, t), L(a.BalanceOpacity, b.BalanceOpacity, t),
                L(a.BalanceTilt, b.BalanceTilt, t), L(a.BalanceReveal, b.BalanceReveal, t),
                L(a.CalloutOpacity, b.CalloutOpacity, t),
                L(a.BarsGrow, b.BarsGrow, t), L(a.BarsOpacity, b.BarsOpacity, t),
                L(a.ScaleReveal, b.ScaleReveal, t), L(a.MarkerProgress, b.MarkerProgress, t));

            private static double L(double a, double b, double t) => a + (b - a) * t;
            private static SPointF L(SPointF a, SPointF b, double t) => new(L(a.X, b.X, t), L(a.Y, b.Y, t));
        }

        private const int ServingSizeRow = 1;
        private const int CaloriesRow = 3;
        private const double BalanceTiltDegrees = 5d;

        private static readonly SColor _background = new(16, 20, 38, 255);
        private static readonly SColor _accent = new(255, 214, 64, 255);
        private static readonly SColor _avoirdupoisBar = new(150, 200, 255, 255);
        private static readonly SColor _labelingBar = new(255, 214, 64, 255);

        /// <summary>The avoirdupois ounce, exactly.</summary>
        private const double GramsPerOunce = 28.349523125d;

        /// <summary>The readout's scale while it spells out the labeling ounce, so the long line fits.</summary>
        private const double DefinitionReadoutScale = 0.6d;
        private static readonly SFont _readoutFont = new SFontFamily("Cambria Math", 96f);
        private static readonly SFont _calloutFont = new SFontFamily("Cambria Math", 44f);

        // US Nutrition Facts panel for one 28 g pouch. %DV values are computed from the FDA's 2016
        // Daily Values (fat 78 g, saturated fat 20 g, cholesterol 300 mg, sodium 2,300 mg,
        // carbohydrate 275 g, added sugars 50 g, vitamin D 20 mcg, calcium 1,300 mg, iron 18 mg,
        // potassium 4,700 mg) and rounded as labels round them. Fiber's %DV is left off because
        // "<1g" doesn't say how much there is.
        private static readonly IReadOnlyList<Row> _panelRows =
        [
            new("Nutrition Facts", "", "", FontScale: 2d, RuleAfter: RuleWeight.Thin),
            new("Serving size", "1 pouch (28g)", "", FontScale: 1.15d, RuleAfter: RuleWeight.Heavy, AmountIsBold: true),
            new("Amount per serving", "", "", FontScale: 0.75d, RuleAfter: RuleWeight.None),
            new("Calories", "140", "", FontScale: 1.7d, RuleAfter: RuleWeight.Medium, AmountIsBold: true),
            new("", "", "% Daily Value*", FontScale: 0.75d),
            new("Total Fat", "7g", "9%"),
            new("Saturated Fat", "4g", "20%", Indent: 1, NameIsBold: false),
            new("Trans Fat", "0g", "", Indent: 1, NameIsBold: false),
            new("Cholesterol", "0mg", "0%"),
            new("Sodium", "95mg", "4%"),
            new("Total Carbohydrate", "19g", "7%"),
            new("Dietary Fiber", "<1g", "", Indent: 1, NameIsBold: false),
            new("Total Sugars", "9g", "", Indent: 1, NameIsBold: false),
            new("Includes 9g Added Sugars", "", "18%", Indent: 2, NameIsBold: false),
            new("Protein", "1g", "", RuleAfter: RuleWeight.Heavy),
            new("Vitamin D", "0mcg", "0%", NameIsBold: false),
            new("Calcium", "10mg", "0%", NameIsBold: false),
            new("Iron", "0.7mg", "4%", NameIsBold: false),
            new("Potassium", "60mg", "0%", NameIsBold: false, RuleAfter: RuleWeight.None),
        ];

        // Energy density of reference foods, in Calories per gram (kcal per 100 g ÷ 100), approximately as
        // listed in USDA SR Legacy. Water has none.
        private static readonly IReadOnlyList<EnergyDensityScaleElement.Reference> _references =
        [
            new("water", 0d),
            new("cucumber", 0.15d),
            new("apple", 0.52d),
            new("white bread", 2.66d),
            new("sugar", 3.87d),
            new("butter", 7.17d),
            new("olive oil", 8.84d),
        ];

        // Readout expressions. Shared nodes keep their identity across beats, so a Libra transform
        // moves them instead of fading them out and back in.
        private readonly TextExpression _grams = Text("28 g", "grams");
        private readonly TextExpression _ounce = Text("1 oz", "ounce");
        private readonly TextExpression _labelingOunce = Text("1 US food labeling ounce", "labelingOunce");
        private readonly TextExpression _calories = Text("140 Cal", "calories");
        private readonly TextExpression _density = Text("5 Cal/g", SColor.White, SColor.Transparent, "density");
        private readonly LibraExpression _gramsIsOunce;
        private readonly LibraExpression _gramsNearOunce;
        private readonly LibraExpression _gramsDefineLabelingOunce;
        private readonly LibraExpression _gramsAndCalories;
        private readonly LibraExpression _perGram;
        private readonly LibraExpression _perGramIsDensity;

        private Beat _beat = Beat.EmptyStage;
        private SceneState _scene = null!;

        private SnackPouchElement _pouch = null!;
        private NutritionPanelElement _panel = null!;
        private BalanceElement _balance = null!;
        private EnergyDensityScaleElement _scale = null!;
        private OunceBarsElement _bars = null!;
        private LibraElement _readout = null!;
        private LibraElement _callout = null!;
        private BasisPoint _readoutAnchor = null!;
        private BasisPoint _calloutAnchor = null!;

        public SlideNF_01_PouchByTheGram(AtriaRuntime runtime, SSizeF size) : base(runtime, size)
        {
            _gramsIsOunce = Equal(_grams, _ounce, "gramsIsOunce");
            _gramsNearOunce = Approx(_grams, _ounce, "gramsNearOunce");
            _gramsDefineLabelingOunce = EqualByDef(_grams, _labelingOunce, "gramsDefineLabelingOunce");
            _gramsAndCalories = Concat("gramsAndCalories", 1d, _grams, _calories);
            _perGram = Frac(_calories, _grams, "perGram");
            _perGramIsDensity = Equal(_perGram, _density, "perGramIsDensity");
        }

        public override string CurrentBeat => $"{(int)_beat}. {_beat}";

        public override string Notes =>
            "Advance plays each beat; Rewind jumps back a beat. Beats: empty stage, pouch drops in, panel lifts off, "
            + "serving size, = 1 oz, ≈ 1 oz, balance, the avoirdupois ounce tips the balance and 28 g ≝ 1 US food "
            + "labeling ounce, ounce bars, balance collapses, calories, 140 Cal joins, 140 Cal / 28 g, = 5 Cal/g, "
            + "energy-density scale, 5 Cal/g marked on it.";

        public override void Initialize()
        {
            BackgroundColor = _background;

            _pouch = new SnackPouchElement("#pouch");
            _panel = new NutritionPanelElement("#panel", _panelRows);
            _balance = new BalanceElement("#balance")
            {
                Pivot = new SPointF(Size.Width * 0.66d, Size.Height * 0.52d),
                LeftLabel = "28 g",
                RightLabel = "1 oz",
                RightRevealedLabel = "28.3495 g"
            };
            _scale = new EnergyDensityScaleElement("#energyDensityScale", _references)
            {
                Origin = new SPointF(Size.Width * 0.42d, Size.Height * 0.8d),
                Length = Size.Width * 0.46d,
                MarkerValue = 140d / 28d,
                // The marker starts just under the readout's equals sign; the readout is centered on 0.22H here.
                MarkerTopY = Size.Height * 0.22d + 60d
            };

            _bars = new OunceBarsElement("#ounceBars",
            [
                new("1 ounce", GramsPerOunce, _avoirdupoisBar),
                new("1 US food labeling ounce", 28d, _labelingBar),
            ])
            {
                Origin = new SPointF(Size.Width * 0.42d, Size.Height * 0.72d),
                Length = Size.Width * 0.38d
            };

            _readoutAnchor = new BasisPoint(new SPointF(Size.Width * 0.66d, Size.Height * 0.3d), "#readoutAnchor");
            _readout = new LibraElement(_grams, _readoutFont, "#readout");
            _readout.AnchorCenterTo(_readoutAnchor);

            _calloutAnchor = new BasisPoint(new SPointF(Size.Width * 0.66d, Size.Height * 0.86d), "#calloutAnchor");
            var difference = new BinaryExpression("≈",
                Equal(Text("Δ"), Text("0.3495 g")),
                Text("1.2%"),
                _accent, SColor.Transparent);
            _callout = new LibraElement(difference, _calloutFont, "#callout");
            _callout.AnchorCenterTo(_calloutAnchor);

            // Draw order: the pouch sits behind the panel.
            Add([_pouch, _panel, _balance, _bars, _scale, _readoutAnchor, _readout, _calloutAnchor, _callout]);
            JumpTo(Beat.EmptyStage);
        }

        public override SlideAdvanceResult Advance()
        {
            if (_beat == Beat.DensityMarked) { return SlideAdvanceResult.CanAdvance; }
            PlayTo(_beat + 1);
            return SlideAdvanceResult.InternalStateChanged;
        }

        public override SlideAdvanceResult Rewind()
        {
            if (_beat == Beat.EmptyStage) { return SlideAdvanceResult.CanRewind; }
            JumpTo(_beat - 1);
            return SlideAdvanceResult.InternalStateChanged;
        }

        private void JumpTo(Beat beat)
        {
            Animations.ForceFinishAll();
            _beat = beat;
            _scene = SceneFor(beat);
            _readout.SetExpression(ReadoutFor(beat));
            Apply(_scene);
        }

        private void PlayTo(Beat beat)
        {
            // Finish whatever the last beat was still doing, so this beat starts from its end state.
            Animations.ForceFinishAll();
            var from = _scene;
            var to = SceneFor(beat);
            _beat = beat;

            var (seconds, easing) = beat switch
            {
                Beat.PouchDropsIn => (0.9d, (Easing)(t => Easings.BackOut(t))),
                Beat.PanelLiftsOff => (1.1d, Easings.Smoothstep),
                Beat.TrueOunceTips => (1.2d, Easings.Smoothstep),
                Beat.BalanceCollapses => (0.6d, Easings.LiftOff),
                _ => (0.8d, Easings.Smoothstep)
            };

            // Staggered reveals run on their own, slower clocks; the main tween leaves them alone.
            Tween(seconds, easing, t =>
            {
                var next = SceneState.Lerp(from, to, t) with
                {
                    PanelRowReveal = _scene.PanelRowReveal,
                    BarsGrow = _scene.BarsGrow,
                    ScaleReveal = _scene.ScaleReveal,
                    MarkerProgress = _scene.MarkerProgress
                };
                Apply(_scene = next);
            });
            if (from.PanelRowReveal != to.PanelRowReveal)
            {
                // The rows start sliding in as the panel is about to land.
                Tween(1.8d, Easings.Linear, t => Apply(_scene = _scene with
                {
                    PanelRowReveal = Lerp(from.PanelRowReveal, to.PanelRowReveal, t)
                }), delay: seconds * 0.6d);
            }
            if (from.BarsGrow != to.BarsGrow)
            {
                Tween(1.4d, Easings.Linear, t => Apply(_scene = _scene with { BarsGrow = Lerp(from.BarsGrow, to.BarsGrow, t) }));
            }
            if (from.ScaleReveal != to.ScaleReveal)
            {
                Tween(3.2d, Easings.Linear, t => Apply(_scene = _scene with { ScaleReveal = Lerp(from.ScaleReveal, to.ScaleReveal, t) }));
            }
            if (from.MarkerProgress != to.MarkerProgress)
            {
                Tween(0.9d, Easings.Smoothstep, t => Apply(_scene = _scene with
                {
                    MarkerProgress = Lerp(from.MarkerProgress, to.MarkerProgress, t)
                }));
            }

            var readout = ReadoutFor(beat);
            if (!ReferenceEquals(readout, _readout.Expression))
            {
                _readout.TransformAnimate(readout, 0.9d);
            }
        }

        private void Tween(double seconds, Easing easing, Action<double> step, double delay = 0d)
        {
            var frames = Math.Max(1, AnimationContext.SecondsToFrames(seconds));
            var delayFrames = Math.Max(0, AnimationContext.SecondsToFrames(delay));
            Animations.ScheduleAnimation(Animations.StartIn(delayFrames, frames, p => step(easing(p))));
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;

        private LibraExpression ReadoutFor(Beat beat) => beat switch
        {
            <= Beat.ServingSize => _grams,
            Beat.OneOunce => _gramsIsOunce,
            <= Beat.BalanceAppears => _gramsNearOunce,
            <= Beat.OunceBars => _gramsDefineLabelingOunce,
            <= Beat.CaloriesGlow => _grams,
            Beat.CaloriesJoin => _gramsAndCalories,
            Beat.CaloriesPerGramFraction => _perGram,
            _ => _perGramIsDensity
        };

        private SceneState SceneFor(Beat beat)
        {
            var landedPouch = Center;
            var hiddenPouch = new SPointF(Center.X, -SnackPouchElement.BaseSize.Height);
            var restingPouch = new SPointF(Size.Width * 0.25d, Size.Height * 0.54d);
            var panelHome = new SPointF(Size.Width * 0.2d, Size.Height * 0.5d);
            var panelScale = Size.Height * 0.9d / _panel.BaseSize.Height;

            var panelOut = beat >= Beat.PanelLiftsOff;
            var balanceShown = beat is Beat.BalanceAppears or Beat.TrueOunceTips or Beat.OunceBars;
            var tipped = beat is Beat.TrueOunceTips or Beat.OunceBars;
            var defining = beat is Beat.TrueOunceTips or Beat.OunceBars;

            return new SceneState(
                PouchCenter: beat == Beat.EmptyStage ? hiddenPouch : panelOut ? restingPouch : landedPouch,
                PouchScale: panelOut ? 1.15d : 1.4d,
                PouchOpacity: panelOut ? 0.22d : 1d,
                // Until it lifts off, the panel waits, small and invisible, on the front of the pouch.
                PanelCenter: panelOut ? panelHome : landedPouch,
                PanelScale: panelOut ? panelScale : panelScale * 0.3d,
                PanelOpacity: panelOut ? 1d : 0d,
                PanelRowReveal: panelOut ? 1d : 0d,
                HighlightRow: beat >= Beat.CaloriesGlow ? CaloriesRow : ServingSizeRow,
                HighlightOpacity: beat >= Beat.ServingSize ? 0.9d : 0d,
                ReadoutY: beat >= Beat.EnergyDensityScale ? Size.Height * 0.22d : Size.Height * 0.3d,
                ReadoutScale: defining ? DefinitionReadoutScale : 1d,
                ReadoutOpacity: beat >= Beat.ServingSize ? 1d : 0d,
                BalanceScale: balanceShown ? 1d : beat == Beat.BalanceCollapses ? 0.2d : 0.85d,
                BalanceOpacity: balanceShown ? 1d : 0d,
                BalanceTilt: tipped ? BalanceTiltDegrees : 0d,
                BalanceReveal: tipped ? 1d : 0d,
                CalloutOpacity: beat == Beat.TrueOunceTips ? 1d : 0d,
                BarsGrow: beat == Beat.OunceBars ? 1d : 0d,
                BarsOpacity: beat == Beat.OunceBars ? 1d : 0d,
                ScaleReveal: beat >= Beat.EnergyDensityScale ? 1d : 0d,
                MarkerProgress: beat == Beat.DensityMarked ? 1d : 0d);
        }

        private void Apply(SceneState scene)
        {
            _pouch.Center = scene.PouchCenter;
            _pouch.Scale = scene.PouchScale;
            _pouch.Opacity = scene.PouchOpacity;

            _panel.Center = scene.PanelCenter;
            _panel.Scale = scene.PanelScale;
            _panel.Opacity = scene.PanelOpacity;
            _panel.HighlightRow = scene.HighlightRow;
            _panel.HighlightOpacity = scene.HighlightOpacity;
            _panel.RowReveal = scene.PanelRowReveal;

            _readoutAnchor.Point = new SPointF(_readoutAnchor.Point.X, scene.ReadoutY);
            _readout.Opacity = scene.ReadoutOpacity;
            _readout.ScaleFactor = scene.ReadoutScale;

            _balance.Scale = scene.BalanceScale;
            _balance.Opacity = scene.BalanceOpacity;
            _balance.TiltDegrees = scene.BalanceTilt;
            _balance.RightReveal = scene.BalanceReveal;
            _callout.Opacity = scene.CalloutOpacity;

            _bars.Grow = scene.BarsGrow;
            _bars.Opacity = scene.BarsOpacity;

            _scale.Reveal = scene.ScaleReveal;
            _scale.MarkerProgress = scene.MarkerProgress;
        }
    }
}
