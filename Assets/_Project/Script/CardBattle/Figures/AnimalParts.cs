using UnityEngine;

// What the animals that fight for either side share: the cloth that tells whose they are.
static class AnimalParts
{
    static readonly Color DogCloth = new Color(0.02f, 0.15f, 0.62f), CatCloth = new Color(0.72f, 0.03f, 0.03f);
    internal static Color Cloth(BlockFigure f) => f.ForCats ? CatCloth : DogCloth;
}
