using UnityEngine;
using static DogParts;

// The bandaged one: a torn black hood, red eyes, and a cleaver bigger than he is.
sealed class DesperateDog : LastStandDog
{
    static readonly Color Fur = new Color(0.16f, 0.14f, 0.15f), Night = new Color(0.035f, 0.035f, 0.05f), Steel = new Color(0.68f, 0.74f, 0.8f);
    static readonly Color Bandage = new Color(0.88f, 0.82f, 0.68f), Blood = new Color(0.5f, 0.02f, 0.015f), Eyes = new Color(1f, 0.08f, 0.02f);

    public static void Build(BlockFigure f) => new DesperateDog().Bind(f);

    protected override void Dress(BlockFigure f)
    {
        f.Frame(legs: Night, feet: Fur, torso: Bandage, sleeves: Fur, paws: Bandage, girth: 1.15f, stature: 1.05f, paw: 1.35f);
        B(f, f.Torso, 0f, 0.2f, 0f, 0.434f, 0.04f, 0.32f, PaperDark, rz: 14f);
        B(f, f.Torso, 0f, 0.1f, 0f, 0.428f, 0.035f, 0.314f, PaperDark, rz: -10f);
        B(f, f.Torso, 0.09f, 0.23f, 0.157f, 0.12f, 0.09f, 0.022f, Blood);
        B(f, f.ArmL, 0f, -0.1f, 0f, 0.145f, 0.09f, 0.172f, Bandage);
        Tail(f, Fur, Bandage);
        var head = Hooded(f, Fur, Night, Bandage, Eyes);
        B(f, head, 0.13f, 0.4f, 0.17f, 0.12f, 0.1f, 0.12f, Fur, rz: 20f);   // a tear in the hood

        B(f, f.Grip, 0f, 0.02f, 0f, 0.055f, 0.34f, 0.055f, Leather);
        B(f, f.Grip, 0f, -0.17f, 0f, 0.13f, 0.04f, 0.125f, Night);
        B(f, f.Grip, 0f, -0.5f, 0.07f, 0.045f, 0.64f, 0.24f, Steel);
        B(f, f.Grip, 0f, -0.5f, 0.2f, 0.022f, 0.63f, 0.05f, White);
        B(f, f.Grip, 0f, -0.7f, 0f, 0.062f, 0.09f, 0.062f, Night);
    }
}
