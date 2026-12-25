using UnityEngine;
using static DogParts;

// The chef: a stout dog with a moustache under a tall hat, a cleaver in each paw. He chops with one, the next time with the
// other; for his skill he goes at it eight times over and brings both down at the end, food flying out as he chops (Troop.Serve).
sealed class ChefDog : TwoBladesDog
{
    static readonly Color Fur = new Color(0.62f, 0.27f, 0.07f), Cloth = new Color(0.95f, 0.94f, 0.9f), Shade = new Color(0.72f, 0.74f, 0.78f);
    static readonly Color Trousers = new Color(0.1f, 0.12f, 0.17f), Steel = new Color(0.68f, 0.74f, 0.8f);

    public static void Build(BlockFigure f) => new ChefDog().Bind(f);

    protected override void Dress(BlockFigure f)
    {
        f.Frame(legs: Trousers, feet: Black, torso: Cloth, sleeves: Cloth, paws: Fur, girth: 1.1f, stature: 0.85f, paw: 1.3f);
        B(f, f.Torso, 0f, f.Neck - 0.03f, 0f, 0.43f, 0.08f, 0.33f, Red);
        B(f, f.Torso, 0f, 0.02f, 0f, 0.42f, 0.09f, 0.31f, Cloth);   // the apron, below the jacket
        foreach (int s in Sides) B(f, f.Torso, s * 0.07f, 0.2f, 0.146f, 0.035f, 0.035f, 0.02f, Black);
        Tail(f, Fur, Fur);
        var head = Head(f, Fur);
        foreach (int s in Sides)
        {
            Eye(f, head, s, 0.17f);
            Floppy(f, head, s, Leather, 0.22f);
            B(f, head, s * 0.115f, 0.25f, 0.21f, 0.12f, 0.04f, 0.03f, Leather, rz: s * 14f);
        }
        B(f, head, 0f, 0.075f, 0.25f, 0.24f, 0.12f, 0.12f, Cream);
        B(f, head, 0f, 0.12f, 0.315f, 0.1f, 0.06f, 0.04f, Black);
        foreach (int s in Sides) B(f, head, s * 0.09f, 0.075f, 0.32f, 0.14f, 0.045f, 0.04f, Black, rz: -s * 14f);   // a moustache
        B(f, head, 0f, 0.36f, 0f, 0.47f, 0.13f, 0.41f, Cloth);
        B(f, head, 0f, 0.49f, 0f, 0.39f, 0.16f, 0.34f, Shade);
        B(f, head, 0f, 0.63f, 0f, 0.54f, 0.17f, 0.48f, Cloth);
        B(f, head, 0.02f, 0.73f, -0.01f, 0.4f, 0.07f, 0.35f, Cloth);
        LeftGrip();
        foreach (var paw in new[] { f.Grip, GripL })
        {
            B(f, paw, 0f, 0.005f, 0f, 0.05f, 0.16f, 0.05f, Leather);
            B(f, paw, 0f, -0.2f, 0.05f, 0.03f, 0.25f, 0.19f, Steel);
            B(f, paw, 0f, -0.2f, 0.15f, 0.016f, 0.245f, 0.03f, White);
        }
    }
}
