using UnityEngine;
using static DogParts;

// The small quick assassin: a red hood, a cloth over his muzzle and nothing of his face but the eyes, a dagger in each paw.
sealed class DaggerDog : TwoBladesDog
{
    static readonly Color Fur = new Color(0.78f, 0.45f, 0.16f), Hood = new Color(0.55f, 0.02f, 0.025f), Night = new Color(0.035f, 0.035f, 0.05f);
    static readonly Color Steel = new Color(0.68f, 0.74f, 0.8f);
    const float Blade = 0.24f;

    public static void Build(BlockFigure f) => new DaggerDog().Bind(f);

    protected override void Dress(BlockFigure f)
    {
        f.Frame(legs: Night, feet: Fur, torso: Night, sleeves: Night, paws: Fur, girth: 0.95f, stature: 0.85f, paw: 1.32f);
        B(f, f.Torso, 0f, 0.05f, 0f, 0.37f, 0.06f, 0.27f, Hood);
        Tail(f, Fur, White);

        Hooded(f, Fur, Hood, Night, White);

        LeftGrip();
        foreach (var paw in new[] { f.Grip, GripL })
        {
            B(f, paw, 0f, 0.005f, 0f, 0.045f, 0.13f, 0.045f, Night);
            B(f, paw, 0f, -0.065f, 0f, 0.13f, 0.03f, 0.062f, Brass);
            B(f, paw, 0f, -0.08f - Blade * 0.5f, 0f, 0.06f, Blade, 0.024f, Steel);
            B(f, paw, 0f, -0.09f - Blade, 0f, 0.035f, 0.04f, 0.02f, Steel);
        }
    }
}
