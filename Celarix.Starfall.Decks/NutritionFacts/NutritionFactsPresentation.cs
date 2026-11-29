using Celarix.Starfall.Atria;

namespace Celarix.Starfall.Decks.NutritionFacts
{
    /// <summary>
    /// A short explainer built around one snack pouch's Nutrition Facts panel.
    /// </summary>
    public static class NutritionFactsPresentation
    {
        public static PresentationDefinition Create() => new()
        {
            Name = "Nutrition Facts, Visualized",
            Folder = "Testing",
            Description = "One snack pouch's Nutrition Facts panel, unpacked: serving size, calories and energy density.",
            Slides =
            [
                new("Pouch by the Gram", runtime => new SlideNF_01_PouchByTheGram(runtime, runtime.ViewportSize))
                {
                    Description = "A 28 g pouch, the food-labeling ounce, and 5 Calories per gram on an energy-density scale."
                }
            ]
        };
    }
}
