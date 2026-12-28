using UnityEngine;
using static DogParts;

// The old salt with a wooden leg: an anchor for a weapon, and not much left to lose.
sealed class PegDog : LastStandDog
{
    public static void Build(BlockFigure f) => new PegDog().Bind(f);

    protected override void Dress(BlockFigure f)
    {
        Color fur = new Color(0.42f, 0.4f, 0.4f), beard = new Color(0.9f, 0.9f, 0.87f), stripe = new Color(0.03f, 0.11f, 0.4f), iron = new Color(0.1f, 0.11f, 0.13f), wood = new Color(0.42f, 0.2f, 0.07f);
        f.Frame(legs: Black, feet: Black, torso: White, sleeves: fur, paws: fur, girth: 1.2f, stature: 1f, paw: 1.3f);
        f.Gale = MunCat.Cleave;
        for (int i = 0; i < 3; i++) B(f, f.Torso, 0f, 0.07f + i * 0.095f, 0f, 0.445f, 0.045f, 0.325f, stripe);
        B(f, f.Torso, 0f, 0.0f, 0f, 0.455f, 0.07f, 0.335f, Black);
        B(f, f.Torso, 0f, 0.0f, 0.165f, 0.1f, 0.085f, 0.025f, Brass);
        foreach (Transform old in f.LegR) old.gameObject.SetActive(false);
        B(f, f.LegR, 0f, -0.045f, 0f, 0.17f, 0.09f, 0.19f, Black);
        B(f, f.LegR, 0f, -0.16f, 0f, 0.09f, 0.2f, 0.09f, new Color(0.72f, 0.42f, 0.16f));
        Tail(f, fur, beard);
        var head = Head(f, fur);
        foreach (int s in Sides) Floppy(f, head, s, iron, 0.22f);
        Eye(f, head, 1, 0.18f);
        B(f, head, -0.115f, 0.18f, 0.206f, 0.14f, 0.13f, 0.03f, Black);
        B(f, head, 0f, 0.225f, 0.005f, 0.475f, 0.03f, 0.402f, Black, rz: -12f);   // the patch's string
        B(f, head, 0.12f, 0.255f, 0.215f, 0.15f, 0.05f, 0.05f, beard, rz: 14f);
        B(f, head, 0f, 0.08f, 0.25f, 0.26f, 0.12f, 0.12f, beard);
        B(f, head, 0f, 0.125f, 0.32f, 0.1f, 0.06f, 0.04f, Black);
        B(f, head, 0f, -0.03f, 0.235f, 0.36f, 0.13f, 0.09f, beard);
        B(f, head, 0f, -0.12f, 0.24f, 0.2f, 0.09f, 0.07f, beard);
        B(f, head, 0f, 0.34f, 0f, 0.5f, 0.12f, 0.43f, Red);
        B(f, head, 0f, 0.42f, -0.01f, 0.4f, 0.05f, 0.34f, Red);
        B(f, head, -0.26f, 0.28f, -0.14f, 0.07f, 0.2f, 0.1f, Red, rz: -24f);

        B(f, f.Grip, 0f, -0.24f, 0f, 0.076f, 0.76f, 0.076f, iron);
        B(f, f.Grip, 0f, -0.02f, 0f, 0.1f, 0.16f, 0.1f, Leather);
        B(f, f.Grip, 0f, 0.15f, 0f, 0.17f, 0.05f, 0.05f, iron);
        B(f, f.Grip, 0f, -0.17f, 0f, 0.36f, 0.06f, 0.06f, wood);
        foreach (int s in Sides)   // the arms lie in the plane of the swing, so that a fluke lands first
        {
            B(f, f.Grip, 0f, -0.6f, s * 0.1f, 0.082f, 0.09f, 0.21f, iron, rx: s * 14f);
            B(f, f.Grip, 0f, -0.53f, s * 0.24f, 0.078f, 0.09f, 0.18f, iron, rx: s * 48f);
            B(f, f.Grip, 0f, -0.46f, s * 0.285f, 0.18f, 0.15f, 0.05f, iron, rx: -s * 24f);
        }
    }
}
