using UnityEngine;
using static DogParts;

// The one from the kitchen: a ginger cat behind a cupboard door with a cat flap in it, a pot over his head that squashes his
// ears out to the sides, a rolling pin in his paw.
sealed class ShieldWoodCat : ShieldBearer
{
    static readonly Color Fur = new Color(0.88f, 0.4f, 0.09f), White = new Color(0.93f, 0.91f, 0.86f), Pink = new Color(1f, 0.45f, 0.5f), Eye = new Color(0.75f, 0.95f, 0.2f);
    static readonly Color Vest = new Color(0.08f, 0.2f, 0.36f), Iron = new Color(0.17f, 0.2f, 0.25f), IronLight = new Color(0.3f, 0.35f, 0.42f);
    static readonly Color Wood = new Color(0.5f, 0.23f, 0.075f), WoodDark = new Color(0.25f, 0.1f, 0.03f), Flap = new Color(0.8f, 0.5f, 0.2f), Pin = new Color(0.85f, 0.58f, 0.3f);
    static readonly Color Brass = new Color(0.95f, 0.58f, 0.1f);

    public static void Build(BlockFigure f) => new ShieldWoodCat().Bind(f);

    protected override void Dress(BlockFigure f)
    {
        f.Frame(legs: Fur, feet: White, torso: Vest, sleeves: Fur, paws: White, paw: 1.36f);
        f.Tail = f.Pivot("Tail", f.Torso, V(0f, 0.06f, -0.14f));
        B(f, f.Tail, 0f, 0f, -0.09f, 0.08f, 0.08f, 0.19f, Fur);
        B(f, f.Tail, 0f, 0.13f, -0.15f, 0.065f, 0.23f, 0.065f, Fur);

        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, f.Neck));
        B(f, head, 0f, 0.18f, 0.01f, 0.48f, 0.36f, 0.4f, Fur);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.115f, 0.205f, 0.215f, 0.1f, 0.1f, 0.03f, Eye);
            B(f, head, s * 0.112f, 0.205f, 0.226f, 0.036f, 0.085f, 0.03f, Black);
            var ear = f.Pivot("Ear", head, V(s * 0.235f, 0.31f, -0.02f), V(0f, 0f, -s * 68f));
            B(f, ear, 0f, 0.045f, 0f, 0.13f, 0.1f, 0.09f, Fur);
            B(f, ear, 0f, 0.12f, 0f, 0.065f, 0.07f, 0.065f, Fur);
        }
        B(f, head, 0f, 0.095f, 0.23f, 0.2f, 0.1f, 0.06f, White);
        B(f, head, 0f, 0.135f, 0.26f, 0.065f, 0.04f, 0.03f, Pink);

        // The pot, its mouth down over his head and its handle out behind.
        var pot = f.Pivot("Pot", head, V(0f, 0.36f, 0f), V(-7f, 0f, 5f));
        f.Octagon(pot, V(0f, 0.02f), 0.54f, 0.05f, IronLight);
        f.Octagon(pot, V(0f, 0.13f), 0.46f, 0.2f, Iron);
        B(f, pot, 0f, 0.12f, -0.36f, 0.065f, 0.045f, 0.32f, WoodDark);

        // The door: a frame standing out round its two panels, the lower one a flap that hangs a little open.
        var shield = Shield();
        B(f, shield, 0f, -0.01f, -0.01f, 0.46f, 0.68f, 0.03f, WoodDark);
        foreach (int s in Sides) B(f, shield, s * 0.205f, -0.01f, 0f, 0.1f, 0.73f, 0.076f, Wood);
        foreach (float y in new[] { -0.32f, 0.03f, 0.3f }) B(f, shield, 0f, y, 0f, 0.312f, 0.1f, 0.066f, Wood);
        B(f, shield, 0f, 0.165f, 0.005f, 0.2f, 0.11f, 0.05f, Wood);
        var flap = f.Pivot("Flap", shield, V(0f, -0.03f, 0.03f), V(-13f));
        B(f, flap, 0f, -0.115f, 0f, 0.25f, 0.22f, 0.036f, Flap);
        B(f, shield, 0.2f, 0.03f, 0.065f, 0.075f, 0.075f, 0.08f, Brass);
        foreach (float y in new[] { -0.22f, 0.2f }) B(f, shield, -0.26f, y, 0f, 0.05f, 0.1f, 0.1f, Brass);   // its hinges

        B(f, f.Grip, 0f, 0.01f, 0f, 0.055f, 0.16f, 0.055f, WoodDark);   // the rolling pin
        B(f, f.Grip, 0f, -0.22f, 0f, 0.13f, 0.32f, 0.13f, Pin);
        B(f, f.Grip, 0f, -0.42f, 0f, 0.055f, 0.1f, 0.055f, WoodDark);
    }
}
