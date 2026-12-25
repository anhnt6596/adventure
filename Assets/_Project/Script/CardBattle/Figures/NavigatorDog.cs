using UnityEngine;
using static DogParts;

// The ship's navigator, who calls the weather and the sea to all aboard: an apricot girl dog in a yellow oilskin and
// red boots, flying goggles on her brow, an ear blown inside out and a red scarf streaming, a chart on her back and
// field glasses held the wrong way round. A scene that moves her arms itself builds her with holding false: the glasses
// hang at her neck, and only the scarf is posed here.
public static class NavigatorDog
{
    public static void Build(BlockFigure f, bool holding = true)
    {
        Color fur = new Color(0.87f, 0.35f, 0.084f), dark = new Color(0.55f, 0.2f, 0.07f);
        Color coat = new Color(1f, 0.6f, 0.02f), fold = new Color(0.78f, 0.38f, 0.01f), pink = new Color(0.91f, 0.25f, 0.25f);
        f.Frame(legs: fur, feet: Red, torso: coat, sleeves: coat, paws: Cream);
        foreach (var leg in new[] { f.LegL, f.LegR }) B(f, leg, 0f, -0.17f, 0.005f, 0.15f, 0.09f, 0.172f, Red);
        B(f, f.Torso, 0f, 0.03f, 0f, 0.43f, 0.12f, 0.33f, coat);
        B(f, f.Torso, 0f, -0.025f, 0f, 0.44f, 0.025f, 0.34f, fold);
        B(f, f.Torso, 0f, 0.19f, 0.135f, 0.05f, 0.2f, 0.014f, fold);
        for (int i = 0; i < 2; i++) B(f, f.Torso, 0f, 0.15f + i * 0.08f, 0.147f, 0.03f, 0.03f, 0.012f, Brass);
        foreach (var arm in new[] { f.ArmL, f.ArmR }) B(f, arm, 0f, -0.163f, 0f, 0.125f, 0.045f, 0.145f, fold);

        B(f, f.Torso, 0f, f.Neck - 0.03f, 0f, 0.41f, 0.085f, 0.31f, Red);
        var ends = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            ends[i] = f.Pivot("Scarf", f.Torso, new Vector3(-0.05f - i * 0.09f, f.Neck - 0.03f, -0.15f));
            B(f, ends[i], 0f, 0f, -0.13f - i * 0.03f, 0.08f, 0.03f, 0.26f + i * 0.06f, i == 0 ? Red : RedDark);
        }
        var chart = f.Pivot("Chart", f.Torso, new Vector3(0.02f, 0.17f, -0.19f), new Vector3(0f, 0f, 40f));
        B(f, chart, 0f, 0f, 0f, 0.5f, 0.08f, 0.08f, Paper);
        B(f, chart, 0f, 0f, 0f, 0.06f, 0.09f, 0.09f, Leather);
        foreach (int s in Sides) B(f, chart, s * 0.25f, 0f, 0f, 0.012f, 0.05f, 0.05f, PaperDark);
        Tail(f, fur, Cream);

        var head = Head(f, fur);
        Calling(f, head, Cream);
        B(f, head, -0.115f, 0.195f, 0.2025f, 0.14f, 0.15f, 0.008f, dark);
        foreach (int s in Sides)
        {
            Eye(f, head, s, 0.195f, 0.085f, 0.105f);
            B(f, head, s * 0.172f, 0.228f, 0.21f, 0.035f, 0.014f, 0.014f, Black, rz: s * 20f);
            B(f, head, s * 0.18f, 0.1f, 0.203f, 0.06f, 0.035f, 0.01f, pink);
            B(f, head, s * 0.1f, 0.325f, 0.215f, 0.15f, 0.1f, 0.045f, Brass);
            B(f, head, s * 0.1f, 0.325f, 0.24f, 0.105f, 0.06f, 0.012f, Glass);
        }
        B(f, head, 0f, 0.325f, 0.01f, 0.476f, 0.05f, 0.396f, Leather);
        Floppy(f, head, 1, dark);
        var blown = f.Pivot("Ear", head, new Vector3(-0.22f, 0.35f, 0f), new Vector3(0f, 0f, 38f));
        B(f, blown, 0f, 0.11f, 0f, 0.06f, 0.24f, 0.16f, dark);
        B(f, blown, -0.032f, 0.11f, 0f, 0.01f, 0.18f, 0.1f, pink);

        var glasses = f.Pivot("Glasses", f.Torso, holding ? new Vector3(0f, 0.2f, 0.27f) : new Vector3(0f, 0.15f, 0.24f),
            new Vector3(holding ? -8f : 80f, 0f, 0f));
        if (!holding) foreach (int s in Sides) B(f, f.Torso, s * 0.065f, 0.24f, 0.18f, 0.02f, 0.13f, 0.014f, Leather);
        foreach (int s in Sides)
        {
            B(f, glasses, s * 0.065f, 0f, 0.04f, 0.085f, 0.085f, 0.16f, Navy);
            B(f, glasses, s * 0.065f, 0f, -0.05f, 0.115f, 0.115f, 0.05f, Brass);
            B(f, glasses, s * 0.065f, 0f, 0.13f, 0.06f, 0.06f, 0.04f, Brass);
        }
        B(f, glasses, 0f, 0f, 0.03f, 0.06f, 0.04f, 0.05f, Leather);
        f.Posing = fig =>
        {
            if (holding) BothPaws(fig, -68f, 26f);
            for (int i = 0; i < 2; i++)
                ends[i].localRotation = Quaternion.Euler(12f + Mathf.Sin(Time.time * 7f + i * 1.7f) * 14f, 14f - i * 6f, 0f);
        };
    }
}
