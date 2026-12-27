using UnityEngine;
using static DogParts;

// The village puppy: black with a cow's white patches, all head, one ear flopped and the other half up, its tongue out and
// a bell on its collar. It pounces with both paws.
static class PuppyDog
{
    static readonly Color Black = new Color(0.05f, 0.045f, 0.06f), White = new Color(0.93f, 0.9f, 0.83f);
    const float Hip = 0.15f, Neck = 0.22f;

    public static void Build(BlockFigure f)
    {
        f.Neck = Neck;
        f.Holding = BlockFigure.Hold.Slam;
        f.Body = f.Pivot("Body", null, Vector3.zero);
        f.LegL = f.Pivot("LegL", f.Body, new Vector3(-0.095f, Hip, 0f));
        f.LegR = f.Pivot("LegR", f.Body, new Vector3(0.095f, Hip, 0f));
        foreach (var leg in new[] { f.LegL, f.LegR })
        {
            B(f, leg, 0f, -0.05f, 0f, 0.14f, 0.12f, 0.16f, Black);
            B(f, leg, 0f, 0.03f - Hip, 0.032f, 0.16f, 0.06f, 0.2f, White);
        }

        f.Torso = f.Pivot("Torso", f.Body, new Vector3(0f, Hip, 0f));
        f.AtlasBox(f.Torso, new Vector3(0f, Neck / 2f, 0f), new Vector3(0.36f, Neck, 0.27f), Around("pupFlank", "pupChest", "pupRump", null, "pupFur"));
        B(f, f.Torso, 0f, Neck - 0.035f, 0f, 0.435f, 0.05f, 0.345f, Red);
        B(f, f.Torso, 0f, Neck - 0.075f, 0.185f, 0.08f, 0.075f, 0.06f, Brass);

        f.ArmL = f.Pivot("ArmL", f.Torso, new Vector3(-0.235f, Neck - 0.05f, 0f));
        f.ArmR = f.Pivot("ArmR", f.Torso, new Vector3(0.235f, Neck - 0.05f, 0f));
        foreach (var arm in new[] { f.ArmL, f.ArmR })
        {
            B(f, arm, 0f, -0.05f, 0f, 0.105f, 0.12f, 0.13f, Black);
            B(f, arm, 0f, -0.135f, 0f, 0.125f, 0.09f, 0.145f, White);
        }
        f.Grip = f.Pivot("Grip", f.ArmR, new Vector3(0f, -0.14f, 0f), new Vector3(-50f, 0f, 0f));

        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.09f, -0.13f), new Vector3(48f, 0f, 0f));
        B(f, f.Tail, 0f, 0f, -0.07f, 0.075f, 0.075f, 0.14f, Black);
        B(f, f.Tail, 0f, 0f, -0.176f, 0.07f, 0.07f, 0.07f, White);
        Face(f);
    }

    static void Face(BlockFigure f)
    {
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, Neck, 0f));
        f.AtlasBox(head, new Vector3(0f, 0.22f, 0.01f), new Vector3(0.56f, 0.44f, 0.46f), Around("pupSide", "pupFace", "pupBack", "pupTop", "pupFur"));
        foreach (int s in Sides)   // their amber is painted round them
        {
            B(f, head, s * 0.135f, 0.2f, 0.245f, 0.09f, 0.115f, 0.02f, DogParts.Black);
            B(f, head, s * 0.135f - 0.018f, 0.226f, 0.259f, 0.034f, 0.034f, 0.01f, Shine);
        }
        B(f, head, 0f, 0.095f, 0.28f, 0.23f, 0.13f, 0.12f, White);
        B(f, head, 0f, 0.15f, 0.34f, 0.09f, 0.06f, 0.04f, DogParts.Black);
        B(f, head, 0.03f, 0.035f, 0.345f, 0.075f, 0.09f, 0.03f, Tongue);

        var flopped = f.Pivot("Ear", head, new Vector3(-0.3f, 0.41f, 0f), new Vector3(0f, 0f, -14f));
        B(f, flopped, 0f, -0.13f, 0f, 0.07f, 0.28f, 0.2f, Black);
        var perked = f.Pivot("Ear", head, new Vector3(0.2f, 0.42f, 0f), new Vector3(0f, 0f, -14f));
        B(f, perked, 0f, 0.07f, 0f, 0.18f, 0.16f, 0.07f, Black);
        B(f, perked, 0f, 0.115f, 0.06f, 0.165f, 0.11f, 0.045f, White, rx: -22f);   // its tip, fallen forward
    }
}
