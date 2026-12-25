using UnityEngine;
using static DogParts;

// The knight: a white cat in steel behind a tower shield as tall as he is to the chin.
sealed class ShieldSteelCat : ShieldBearer
{
    static readonly Color Fur = new Color(0.93f, 0.91f, 0.86f), Pink = new Color(1f, 0.45f, 0.5f), Eye = new Color(0.2f, 0.65f, 1f);
    static readonly Color Steel = new Color(0.62f, 0.69f, 0.78f), SteelDark = new Color(0.27f, 0.32f, 0.4f), Blue = new Color(0.03f, 0.12f, 0.5f);
    static readonly Color Boss = new Color(0.95f, 0.58f, 0.1f);

    public static void Build(BlockFigure f) => new ShieldSteelCat().Bind(f);

    protected override void Dress(BlockFigure f)
    {
        f.Frame(legs: SteelDark, feet: Fur, torso: Steel, sleeves: SteelDark, paws: Fur, girth: 1.12f, paw: 1.32f);
        f.Tail = f.Pivot("Tail", f.Torso, V(0f, 0.06f, -0.14f));
        B(f, f.Tail, 0f, 0f, -0.09f, 0.07f, 0.07f, 0.19f, Fur);
        B(f, f.Tail, 0f, 0.13f, -0.15f, 0.065f, 0.23f, 0.065f, Fur);

        var head = f.Head = f.Pivot("Head", f.Torso, V(0f, f.Neck));
        B(f, head, 0f, 0.18f, 0.01f, 0.48f, 0.36f, 0.4f, Fur);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.115f, 0.215f, 0.215f, 0.1f, 0.1f, 0.02f, Eye);
            B(f, head, s * 0.112f, 0.215f, 0.224f, 0.036f, 0.085f, 0.018f, Black);
            var ear = f.Pivot("Ear", head, V(s * 0.155f, 0.35f, -0.02f));
            B(f, ear, 0f, 0.045f, 0f, 0.13f, 0.1f, 0.09f, Fur);
            B(f, ear, 0f, 0.12f, 0f, 0.065f, 0.07f, 0.065f, Fur);
        }
        B(f, head, 0f, 0.1f, 0.23f, 0.2f, 0.1f, 0.06f, Fur);
        B(f, head, 0f, 0.14f, 0.26f, 0.065f, 0.04f, 0.025f, Pink);
        B(f, head, 0f, 0.33f, -0.005f, 0.52f, 0.13f, 0.45f, Steel);   // the helm, open at the face
        B(f, head, 0f, 0.13f, -0.09f, 0.515f, 0.32f, 0.27f, Steel);
        B(f, head, 0f, 0.44f, -0.06f, 0.08f, 0.13f, 0.4f, Blue);
        foreach (var arm in new[] { f.ArmL, f.ArmR }) B(f, arm, 0f, 0.005f, 0f, 0.18f, 0.09f, 0.21f, Steel);

        var shield = Shield();
        B(f, shield, 0f, 0f, 0f, 0.5f, 0.68f, 0.05f, Steel);
        B(f, shield, 0f, 0.365f, 0f, 0.32f, 0.07f, 0.048f, Steel);
        B(f, shield, 0f, 0.01f, 0.018f, 0.39f, 0.57f, 0.03f, Blue);
        B(f, shield, 0f, 0.01f, 0.026f, 0.07f, 0.59f, 0.04f, Steel);
        B(f, shield, 0f, 0.09f, 0.028f, 0.41f, 0.07f, 0.044f, Steel);
        B(f, shield, 0f, 0.09f, 0.05f, 0.13f, 0.13f, 0.04f, Boss);
        foreach (int s in Sides) B(f, shield, s * 0.16f, -0.345f, 0f, 0.05f, 0.06f, 0.04f, SteelDark);

        B(f, f.Grip, 0f, 0.01f, 0f, 0.05f, 0.14f, 0.05f, Blue);
        B(f, f.Grip, 0f, -0.075f, 0f, 0.19f, 0.035f, 0.06f, Boss);
        B(f, f.Grip, 0f, -0.28f, 0f, 0.075f, 0.38f, 0.026f, Steel);
    }
}
