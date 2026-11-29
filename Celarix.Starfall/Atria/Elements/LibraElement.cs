using Celarix.Starfall.Atria;
using Celarix.Starfall.Libra;
using Celarix.Starfall.Libra.Expressions;
using Celarix.Starfall.Libra.Metrics;
using Celarix.Starfall.Libra.Metrics.Symbols;
using Celarix.Starfall.Libra.Renderables;
using Celarix.Starfall.Mathematics;
using Celarix.Starfall.Rendering;
using Celarix.Starfall.Rendering.Models;
using Celarix.Starfall.Rendering.Targets;
using System;
using System.Collections.Generic;
using System.Text;

namespace Celarix.Starfall.Atria.Elements
{
    public sealed class LibraElement : AtriaElement
    {
        private enum ExpressionLayoutState
        {
            // The expression has been laid out, all renderables are up to date, and no animation
            // is currently running.
            Clean,
            // The renderables are not up to date. Lay them out on the next frame and immediately
            // begin rendering them.
            Dirty,
            // We are animating a temporary set of renderables representing a transformation from one
            // expression to another. Once the animation is done, we will lay out the new expression and render it.
            AnimatingTransform
        }

        private IReadOnlyList<LibraRenderable> _renderables;
        private ExpressionLayoutState _state;
        private LibraMetrics _metrics;
        private LibraExpression _root;
        private LibraExpression? _rootAfterTransform;
        private SSizeF _layoutSize;

        public SFont BaseFont { get; set; }
        public double ScaleFactor { get; set; }

        /// <summary>
        /// Gets the expression currently shown. During a transform animation, this is still the
        /// expression being transformed from.
        /// </summary>
        public LibraExpression Expression => _root;

        /// <summary>
        /// Gets whether a transform animation is running.
        /// </summary>
        public bool IsTransforming => _state == ExpressionLayoutState.AnimatingTransform;

        public LibraElement(LibraExpression root, SFont baseFont, string atriaIdString)
        {
            _root = root;
            BaseFont = baseFont;
            ScaleFactor = 1d;
            Opacity = 1d;
            _renderables = Array.Empty<LibraRenderable>();
            _state = ExpressionLayoutState.Dirty;
            _metrics = new LibraMetrics
            {
                BinaryExpressions = new BinaryExpressionMetrics(),
                Fences = new FenceMetrics
                {
                    ParenthesesMetrics = new ParenthesesMetrics(),
                },
                Fractions = new FractionMetrics(),
                Scripts = new ScriptsMetrics()
            };

            if (BaseFont.Size == null)
            {
                BaseFont = BaseFont.WithSize(12f);
            }

            Id = AtriaId.Parse(atriaIdString);
        }

        public override void Update(FrameTime frameTime)
        {
            if (_state == ExpressionLayoutState.Dirty)
            {
                UpdateRenderables(Slide?.MeasurementService ?? throw new InvalidOperationException("Slide must be set before updating renderables."));
            }

            base.Update(frameTime);
        }

        protected override void OnAttached()
        {
            // Lay out right away so Size (and so anchoring and Bounds) is right before the first frame.
            UpdateRenderables(Slide!.MeasurementService);
        }

        public override void Render(IRenderTarget target)
        {
            if (Opacity <= 0d) { return; }

            // Size tracks the scaled layout, so Position is already the top-left corner whatever the anchor.
            Size = _layoutSize * ScaleFactor;
            var offset = Position;

            foreach (var renderable in _renderables)
            {
                var scaledPosition = (renderable.Position * ScaleFactor) + offset;
                renderable.RenderAt(target, scaledPosition, ScaleFactor, Opacity);
            }
        }

        /// <summary>
        /// Shows a new expression immediately, finishing any transform animation first.
        /// </summary>
        public void SetExpression(LibraExpression root)
        {
            if (_state == ExpressionLayoutState.AnimatingTransform)
            {
                Animations.ForceFinishAll();
            }
            _root = root;
            _state = ExpressionLayoutState.Dirty;
            if (Slide != null)
            {
                UpdateRenderables(Slide.MeasurementService);
            }
        }

        private void UpdateRenderables(MeasurementService measurementService)
        {
            if (_state != ExpressionLayoutState.Dirty)
            {
                return;
            }

            var layout = _root.Layout(CreateRenderingContext(measurementService));
            _renderables = layout.Renderables;
            _layoutSize = layout.Bounds.Size;
            Size = _layoutSize * ScaleFactor;
            LibraExpression.IdsAreUniqueOrThrow(_root);
            _state = ExpressionLayoutState.Clean;
        }


        // Transforms and Animations
        private LibraRenderingContext CreateRenderingContext(MeasurementService measurementService) =>
            // Static layout and transform animations must use the same fence mode, or fences jump
            // between two different shapes when a transform finishes.
            new(measurementService, BaseFont, _metrics, FenceRenderingMode.Procedural);

        /// <summary>
        /// Animates from the current expression to a new one. Renderables that belong to the same
        /// expression nodes in both trees move and resize; the rest fade out or in. A transform that
        /// starts while another is running finishes the running one first.
        /// </summary>
        public void TransformAnimate(LibraExpression newRoot, double duration, Action? onCompleted = null) =>
            TransformAnimate(_ => newRoot, duration, onCompleted);

        public void TransformAnimate(Func<LibraExpression, LibraExpression> transform, double duration, Action? onCompleted = null)
        {
            if (_state == ExpressionLayoutState.AnimatingTransform)
            {
                Animations.ForceFinishAll();
            }
            if (_state == ExpressionLayoutState.Dirty)
            {
                UpdateRenderables(Slide?.MeasurementService
                    ?? throw new InvalidOperationException("Slide must be set before transforming."));
            }

            _state = ExpressionLayoutState.AnimatingTransform;
            _rootAfterTransform = transform(_root);

            var durationInFrames = Math.Max(1, AnimationContext.SecondsToFrames(duration));
            var renderingContext = CreateRenderingContext(Slide?.MeasurementService
                ?? throw new InvalidOperationException("Slide must be set before transforming."));

            LibraLayoutResult oldLayout = _root.Layout(renderingContext);
            LibraLayoutResult newLayout = _rootAfterTransform.Layout(renderingContext);
            var oldLayoutSize = oldLayout.Bounds.Size;
            var newLayoutSize = newLayout.Bounds.Size;

            var oldRenderables = oldLayout
                .Renderables
                .ToDictionary(r => r.Key, r => r);
            var newRenderables = newLayout
                .Renderables
                .ToDictionary(r => r.Key, r => r);

            // Determine which renderables are entering (new), exiting (old), and persisting (new and old).
            var enteringRenderables = newRenderables
                .Where(kvp => !oldRenderables.ContainsKey(kvp.Key))
                .Select(kvp => kvp.Value)
                .ToList();
            var exitingRenderables = oldRenderables
                .Where(kvp => !newRenderables.ContainsKey(kvp.Key))
                .Select(kvp => kvp.Value)
                .ToList();
            var persistingRenderables = newRenderables
                .Where(kvp => oldRenderables.ContainsKey(kvp.Key))
                .Select(kvp => (Old: oldRenderables[kvp.Key], New: kvp.Value))
                .ToList();

            // Change the renderables to the intermediate set immediately.
            foreach (var enteringRenderable in enteringRenderables)
            {
                InitializeEnteringRenderable(enteringRenderable);
            }
            _renderables = [.. enteringRenderables, .. exitingRenderables, .. persistingRenderables.Select(pair => pair.Old)];

            var enteringAnimations = enteringRenderables
                .Select(BuildEnteringAnimation)
                .ToList();
            var exitingAnimations = exitingRenderables
                .Select(BuildExitingAnimation)
                .ToList();
            var persistingAnimations = persistingRenderables
                .Select(pair => BuildPersistingAnimation(pair.Old, pair.New))
                .ToList();

            // Group all animations into a single animation and schedule it.
            _layoutSize = oldLayoutSize; // Start with the old layout size for the animation.
            var allAnimations = enteringAnimations
                .Concat(exitingAnimations)
                .Concat(persistingAnimations)
                .Append(BuildLayoutSizeAnimation(oldLayoutSize, newLayoutSize))
                .ToArray();
            var fixedDurationAnimation = new FixedDurationAnimation(
                Animations.CurrentFrameNumber,
                durationInFrames,
                BuildCompositeAnimation(allAnimations),
                () =>
                {
                    OnCompleted(newLayoutSize);
                    onCompleted?.Invoke();
                });
            Animations.ScheduleAnimation(fixedDurationAnimation);
        }

        private void InitializeEnteringRenderable(LibraRenderable renderable)
        {
            // For entering renderables, we can start them with opacity 0.
            renderable.Opacity = 0;
        }

        private Action<double> BuildEnteringAnimation(LibraRenderable renderable)
        {
            return (progress) =>
            {
                // For entering renderables, we can animate their opacity from 0 to 1.
                renderable.Opacity = progress;
            };
        }

        private Action<double> BuildExitingAnimation(LibraRenderable renderable)
        {
            var startOpacity = renderable.Opacity;

            return (progress) =>
            {
                // For exiting renderables, we can animate their opacity from 1 to 0.
                renderable.Opacity = startOpacity * (1 - progress);
            };
        }

        private Action<double> BuildPersistingAnimation(LibraRenderable oldRenderable, LibraRenderable newRenderable)
        {
            var startPosition = oldRenderable.Position;
            var endPosition = newRenderable.Position;

            var startSize = oldRenderable.Size;
            var endSize = newRenderable.Size;

            var startForegroundColor = oldRenderable.ForegroundColor;
            var endForegroundColor = newRenderable.ForegroundColor;

            var startBackgroundColor = oldRenderable.BackgroundColor;
            var endBackgroundColor = newRenderable.BackgroundColor;

            // Text is drawn at its font size, not its bounds, so the font has to animate too or the
            // glyphs keep their old size and then snap when the transform finishes.
            var fontRenderable = oldRenderable as LibraFontRenderable;
            var startFontSize = fontRenderable?.Font.Size;
            var endFontSize = (newRenderable as LibraFontRenderable)?.Font.Size;

            return (progress) =>
            {
                oldRenderable.Position = MathHelpers.Ease(
                    startPosition,
                    endPosition,
                    progress,
                    Easings.Land);

                oldRenderable.Size = MathHelpers.Ease(
                    startSize,
                    endSize,
                    progress,
                    Easings.Land);

                oldRenderable.ForegroundColor = MathHelpers.InterpolateColor(
                    startForegroundColor,
                    endForegroundColor,
                    progress);

                oldRenderable.BackgroundColor = MathHelpers.InterpolateColor(
                    startBackgroundColor,
                    endBackgroundColor,
                    progress);

                if (fontRenderable != null && startFontSize is { } from && endFontSize is { } to && from != to)
                {
                    var eased = Easings.Land(progress);
                    fontRenderable.Font = fontRenderable.Font.WithSize((float)(from + (to - from) * eased));
                }
            };
        }

        private Action<double> BuildLayoutSizeAnimation(SSizeF oldSize, SSizeF newSize)
        {
            return (progress) =>
            {
                _layoutSize = MathHelpers.Ease(
                    oldSize,
                    newSize,
                    progress,
                    Easings.Land);
            };
        }

        private Action<double> BuildCompositeAnimation(IReadOnlyList<Action<double>> animations)
        {
            return (progress) =>
            {
                foreach (var animation in animations)
                {
                    animation(progress);
                }
            };
        }

        private void OnCompleted(SSizeF newLayoutSize)
        {
            // Once the animation is complete, we finalize the state and update the renderables to the new expression.
            _root = _rootAfterTransform ?? throw new InvalidOperationException("Root after transform should not be null when completing animation.");
            _rootAfterTransform = null;
            _layoutSize = newLayoutSize;
            _state = ExpressionLayoutState.Dirty;
            if (Slide != null)
            {
                UpdateRenderables(Slide.MeasurementService);
            }
        }
    }
}
