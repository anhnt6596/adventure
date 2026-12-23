using UnityEngine;

// The enemy's cats. Melee: a scarred grey tabby in a torn
// shirt, shouldering a scratching post it has wrenched off its stand, board and all. Ranged: a tall, thin Siamese,
// cream with dark points, throwing fish bones. Guardian: a big fat ginger tom, bare-handed, slapping in from both
// sides at once. Bomber: a black cat in a red vest whose head is a round black bomb with its fuse alight; killed,
// it stands where it is while the bomb heats up, then goes off. Flyer: a blue-grey cat in a leather flying cap and
// goggles on a pair of white feathered wings, hovering, legs dangling, throwing fish bones.
public static class Cat
{
    static readonly Color Fur = new Color(0.58f, 0.58f, 0.62f);
    static readonly Color Shirt = new Color(0.4f, 0.42f, 0.46f);
    static readonly Color White = new Color(0.95f, 0.94f, 0.9f);
    static readonly Color EarPink = new Color(0.95f, 0.6f, 0.65f);
    static readonly Color Nose = new Color(1f, 0.55f, 0.62f);
    static readonly Color Eye = new Color(1f, 0.85f, 0.2f);
    static readonly Color Pupil = new Color(0.05f, 0.05f, 0.05f);
    static readonly Color Wood = new Color(0.55f, 0.36f, 0.2f);

    static readonly Color Cream = new Color(0.93f, 0.86f, 0.72f);
    static readonly Color Point = new Color(0.36f, 0.26f, 0.2f);
    static readonly Color BlueEye = new Color(0.35f, 0.7f, 1f);
    static readonly Color Ginger = new Color(0.95f, 0.6f, 0.25f);
    static readonly Color GingerStripe = new Color(0.78f, 0.4f, 0.14f);
    static readonly Color BellyCream = new Color(0.98f, 0.9f, 0.76f);
    static readonly Color GreenEye = new Color(0.55f, 0.9f, 0.3f);
    const float TomGirth = 1.35f;
    static readonly Color Black = new Color(0.16f, 0.16f, 0.19f);
    internal static readonly Color BombBlack = new Color(0.03f, 0.03f, 0.035f);
    const float BombSize = 1.2f;       // the bomb against an ordinary cat's head
    internal const float BomberStature = 0.75f; // short enough that with the big bomb on top it stands an ordinary cat's height
    static readonly Color BlueGrey = new Color(0.55f, 0.6f, 0.7f);
    static readonly Color Leather = new Color(0.5f, 0.32f, 0.18f);
    static readonly Color Lens = new Color(0.55f, 0.85f, 0.95f);
    static readonly Color Feather = new Color(0.97f, 0.97f, 0.95f);
    static readonly Color FeatherTip = new Color(0.82f, 0.84f, 0.88f);
    const float WingBeat = 14f;        // radians a second
    const float WingSweep = 35f;
    const float Hover = 0.04f;         // up and down with the beat, in body heights
    static readonly Color Vest = new Color(0.8f, 0.2f, 0.18f);
    static readonly Color FuseCap = new Color(0.45f, 0.46f, 0.5f);
    static readonly Color FuseCord = new Color(0.8f, 0.68f, 0.45f);
    static readonly Color FlameOuter = new Color(1f, 0.5f, 0.1f);
    static readonly Color FlameInner = new Color(1f, 0.92f, 0.4f);
    const float SiameseGirth = 0.75f;
    const float SiameseStature = 1.7f;

    static readonly Color Slate = new Color(0.23f, 0.25f, 0.31f);
    static readonly Color SlateStripe = new Color(0.055f, 0.06f, 0.085f);
    static readonly Color TornShirt = new Color(0.1f, 0.1f, 0.125f);
    static readonly Color Amber = new Color(1f, 0.68f, 0.05f);
    static readonly Color Scar = new Color(0.7f, 0.3f, 0.3f);
    static readonly Color Sisal = new Color(0.8f, 0.58f, 0.3f);
    static readonly Color SisalGroove = new Color(0.42f, 0.25f, 0.1f);
    static readonly Color Board = new Color(0.34f, 0.15f, 0.06f);
    const float ThugGirth = 1.12f;
    static readonly Vector3 ThugHead = new Vector3(0.5f, 0.36f, 0.4f);

    public static void BuildMelee(BlockFigure f)
    {
        f.Frame(legs: Slate, feet: White, torso: TornShirt, sleeves: Slate, paws: White, girth: ThugGirth, paw: 1.3f);
        f.Holding = BlockFigure.Hold.Bat;
        ScratchingPost(f);

        // The shirt's torn sleeves, a stripe round each arm, and its hem in tatters.
        foreach (var arm in new[] { f.ArmL, f.ArmR })
        {
            f.Box(arm, new Vector3(0f, -0.018f, 0f), new Vector3(0.15f, 0.065f, 0.174f), TornShirt);
            f.Box(arm, new Vector3(0f, -0.115f, 0f), new Vector3(0.14f, 0.03f, 0.162f), SlateStripe, shadow: false);
        }
        foreach (var leg in new[] { f.LegL, f.LegR })
            f.Box(leg, new Vector3(0f, -0.221f, 0.02f), new Vector3(0.172f, 0.066f, 0.235f), White);
        for (int i = 0; i < 3; i++)
            f.Box(f.Torso, new Vector3((i - 1) * 0.13f, -0.015f, 0f), new Vector3(0.075f, 0.05f, 0.303f), TornShirt, shadow: false);

        // Held high, bent once where it was broken.
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.14f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.09f), new Vector3(0.075f, 0.075f, 0.19f), Slate);
        f.Box(f.Tail, new Vector3(0f, 0.11f, -0.155f), new Vector3(0.07f, 0.2f, 0.07f), Slate);
        f.Box(f.Tail, new Vector3(0f, 0.12f, -0.155f), new Vector3(0.082f, 0.04f, 0.082f), SlateStripe, shadow: false);
        f.Box(f.Tail, new Vector3(0.035f, 0.245f, -0.155f), new Vector3(0.056f, 0.12f, 0.056f), SlateStripe, new Vector3(0f, 0f, -38f));

        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.18f, 0.01f), ThugHead, Slate);
        const float face = 0.21f;
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * 0.12f, 0.19f, face + 0.005f), new Vector3(0.115f, 0.1f, 0.02f), Amber, shadow: false);
            f.Box(head, new Vector3(side * 0.112f, 0.192f, face + 0.0135f), new Vector3(0.032f, 0.08f, 0.017f), Pupil, shadow: false);
            // A heavy brow down over the eye's inner corner.
            f.Box(head, new Vector3(side * 0.12f, 0.24f, face + 0.012f), new Vector3(0.165f, 0.05f, 0.036f), SlateStripe,
                new Vector3(0f, 0f, side * 20f), shadow: false);
            // Tabby stripes on the brow and round the cheeks.
            f.Box(head, new Vector3(side * 0.07f, 0.334f, 0.093f), new Vector3(0.04f, 0.07f, 0.25f), SlateStripe, shadow: false);
            for (int i = 0; i < 2; i++)
                f.Box(head, new Vector3(side * 0.247f, 0.13f + i * 0.09f, -0.03f), new Vector3(0.018f, 0.035f, 0.2f), SlateStripe, shadow: false);
            f.Box(head, new Vector3(side * 0.25f, 0.105f, face + 0.012f), new Vector3(0.15f, 0.012f, 0.01f), White,
                new Vector3(0f, 0f, side * 8f), shadow: false);
            f.Box(head, new Vector3(side * 0.25f, 0.065f, face + 0.012f), new Vector3(0.15f, 0.012f, 0.01f), White,
                new Vector3(0f, 0f, -side * 6f), shadow: false);
        }
        f.Box(head, new Vector3(0f, 0.085f, face + 0.02f), new Vector3(0.21f, 0.11f, 0.06f), White, shadow: false);
        f.Box(head, new Vector3(0f, 0.135f, face + 0.05f), new Vector3(0.07f, 0.04f, 0.025f), Nose, shadow: false);
        // A crooked sneer, one fang out over the lip.
        f.Box(head, new Vector3(0.015f, 0.07f, face + 0.051f), new Vector3(0.12f, 0.016f, 0.01f), Pupil, new Vector3(0f, 0f, 9f), shadow: false);
        f.Box(head, new Vector3(0.055f, 0.03f, face + 0.056f), new Vector3(0.026f, 0.06f, 0.016f), Feather, shadow: false);
        // The old scar, over its left eye and on down the cheek.
        f.Box(head, new Vector3(-0.137f, 0.275f, face + 0.024f), new Vector3(0.018f, 0.075f, 0.024f), Scar, new Vector3(0f, 0f, 10f), shadow: false);
        f.Box(head, new Vector3(-0.155f, 0.115f, face + 0.006f), new Vector3(0.018f, 0.06f, 0.024f), Scar, new Vector3(0f, 0f, 10f), shadow: false);

        // One ear whole, the other bitten off short.
        var ear = f.Pivot("Ear", head, new Vector3(0.155f, 0.35f, -0.02f), new Vector3(0f, 0f, -8f));
        f.Box(ear, new Vector3(0f, 0.045f, 0f), new Vector3(0.14f, 0.1f, 0.08f), Slate);
        f.Box(ear, new Vector3(0f, 0.12f, 0f), new Vector3(0.07f, 0.07f, 0.068f), Slate);
        f.Box(ear, new Vector3(0f, 0.052f, 0.041f), new Vector3(0.07f, 0.07f, 0.01f), EarPink, shadow: false);
        var torn = f.Pivot("Ear", head, new Vector3(-0.155f, 0.35f, -0.02f), new Vector3(0f, 0f, 12f));
        f.Box(torn, new Vector3(0f, 0.03f, 0f), new Vector3(0.14f, 0.07f, 0.08f), Slate);
        f.Box(torn, new Vector3(-0.045f, 0.08f, 0f), new Vector3(0.045f, 0.05f, 0.068f), Slate);
        f.Box(torn, new Vector3(0f, 0.032f, 0.041f), new Vector3(0.07f, 0.04f, 0.01f), EarPink, shadow: false);

        // It rolls its shoulders as it walks.
        f.Posing = fig =>
        {
            float step = Mathf.DeltaAngle(fig.LegR.localEulerAngles.x, fig.LegL.localEulerAngles.x) / 80f;
            float roll = step * Swagger;
            fig.Torso.localRotation *= Quaternion.Euler(0f, 0f, roll);
            fig.Head.localRotation *= Quaternion.Euler(0f, 0f, -roll * 0.7f);
        };
    }

    const float Swagger = 7f;   // degrees to each side

    // A scratching post held by its bare end: rope wound round the pole, the board it stood on still at the far end.
    static void ScratchingPost(BlockFigure f)
    {
        f.Box(f.Grip, new Vector3(0f, -0.05f, 0f), new Vector3(0.055f, 0.24f, 0.055f), Wood);
        f.Box(f.Grip, new Vector3(0f, -0.34f, 0f), new Vector3(0.11f, 0.36f, 0.11f), Sisal);
        for (int i = 0; i < 4; i++)
            f.Box(f.Grip, new Vector3(0f, -0.2f - i * 0.085f, 0f), new Vector3(0.122f, 0.022f, 0.122f), SisalGroove, shadow: false);
        f.Box(f.Grip, new Vector3(0f, -0.54f, 0f), new Vector3(0.27f, 0.055f, 0.27f), Board);
    }

    static readonly Color Milk = new Color(0.97f, 0.95f, 0.9f);
    static readonly Color Scarf = new Color(0.82f, 0.2f, 0.16f);
    static readonly Color Ink = new Color(0.03f, 0.013f, 0.037f);
    static readonly Color NoseBrown = new Color(0.3f, 0.12f, 0.14f);

    // The opening's gunner (OceanStage.BuildKitten), block for block, facing +z. It has no limbs, only their empty
    // joints for the figure's own moves: it fights with its head, eyes shut.
    public static void BuildReckless(BlockFigure f)
    {
        const float chin = 0.405f;
        f.Body = f.Pivot("Body", null, Vector3.zero);
        f.LegL = f.Pivot("LegL", f.Body, Vector3.zero);
        f.LegR = f.Pivot("LegR", f.Body, Vector3.zero);
        f.Torso = f.Pivot("Torso", f.Body, Vector3.zero);
        f.Neck = chin;
        f.ArmL = f.Pivot("ArmL", f.Torso, new Vector3(-0.2f, 0.34f, 0f));
        f.ArmR = f.Pivot("ArmR", f.Torso, new Vector3(0.2f, 0.34f, 0f));
        f.Grip = f.Pivot("Grip", f.ArmR, Vector3.zero);
        f.Box(f.Torso, new Vector3(0f, 0.23f, 0f), new Vector3(0.38f, 0.46f, 0.33f), Milk);
        f.Box(f.Torso, new Vector3(0f, 0.39f, 0f), new Vector3(0.41f, 0.1f, 0.35f), Scarf);

        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, chin, 0f));
        f.Box(head, new Vector3(0f, 0.63f - chin, 0f), new Vector3(0.62f, 0.45f, 0.51f), Milk);
        var open = f.EyesOpen = f.Pivot("EyesOpen", head, new Vector3(0f, 0.65f - chin, 0f));
        var shut = f.EyesShut = f.Pivot("EyesShut", head, new Vector3(0f, 0.64f - chin, 0f));
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * 0.21f, 0.9f - chin, 0f), new Vector3(0.17f, 0.2f, 0.23f), Milk, new Vector3(0f, 0f, side * 14f));
            f.Box(open, new Vector3(side * 0.146f, 0f, 0.266f), new Vector3(0.065f, 0.11f, 0.035f), Ink, shadow: false);
            f.Box(shut, new Vector3(side * 0.146f, 0f, 0.262f), new Vector3(0.13f, 0.03f, 0.03f), Ink, new Vector3(0f, 0f, side * 16f), shadow: false);
        }
        f.Box(head, new Vector3(0f, 0.56f - chin, 0.27f), new Vector3(0.084f, 0.057f, 0.05f), NoseBrown, shadow: false);
        f.Holding = BlockFigure.Hold.Butt;
        shut.gameObject.SetActive(false);
        f.LieLift = 0.18f;   // its head, deeper than its body, a little into the ground
    }

    static readonly Color Stock = new Color(0.55f, 0.36f, 0.2f);
    static readonly Color Limbs = new Color(0.35f, 0.22f, 0.12f);

    // The melee cat with a crossbow levelled in its right paw in place of the stick, as the crossbow dog holds one.
    public static void BuildCrossbow(BlockFigure f)
    {
        f.Frame(legs: Fur, feet: White, torso: Shirt, sleeves: Shirt, paws: White);
        f.Holding = BlockFigure.Hold.Crossbow;
        var bow = f.Pivot("Crossbow", f.ArmR, new Vector3(0f, -0.2f, 0f));
        f.Box(bow, new Vector3(0f, -0.15f, 0f), new Vector3(0.09f, 0.42f, 0.12f), Stock);
        f.Box(bow, new Vector3(0f, -0.33f, 0f), new Vector3(0.5f, 0.06f, 0.07f), Limbs);
        f.Muzzle = f.Pivot("Muzzle", bow, new Vector3(0f, -0.37f, 0f));

        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.08f), new Vector3(0.06f, 0.06f, 0.16f), Fur);
        f.Box(f.Tail, new Vector3(0f, 0.1f, -0.15f), new Vector3(0.06f, 0.2f, 0.06f), Fur);

        f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(f.Head, new Vector3(0f, 0.18f, 0.01f), new Vector3(0.46f, 0.36f, 0.38f), Fur);
        Face(f, f.Head, Eye, White);
        Ear(f, f.Head, -1f, Fur);
        Ear(f, f.Head, 1f, Fur);
    }

    public static void BuildThrower(BlockFigure f)
    {
        f.Frame(legs: Cream, feet: Point, torso: Cream, sleeves: Cream, paws: Point,
            girth: SiameseGirth, stature: SiameseStature);
        // Held by the middle, ready to let go.
        FishBone.Build(f.Grip, Vector3.zero, (p, c, s, col) => f.Box(p, c, s, col));
        f.Thrown = root => FishBone.Build(root, Vector3.zero, (p, c, s, col) => BlockFigure.Cube(p, c, s, col));

        // Long and thin, dark all along, curling up at the end.
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f * SiameseGirth));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.1f), new Vector3(0.045f, 0.045f, 0.2f), Point);
        f.Box(f.Tail, new Vector3(0f, 0.12f, -0.18f), new Vector3(0.045f, 0.24f, 0.045f), Point);

        // A narrower head than the melee cat's, the dark mask over the muzzle.
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.17f, 0.01f), new Vector3(0.4f, 0.34f, 0.36f), Cream);
        Face(f, head, BlueEye, Point, apart: 0.1f, face: 0.19f);
        Ear(f, head, -1f, Point, 0.12f);
        Ear(f, head, 1f, Point, 0.12f);
    }

    public static void BuildGuardian(BlockFigure f)
    {
        f.Frame(legs: Ginger, feet: BellyCream, torso: Ginger, sleeves: Ginger, paws: BellyCream, girth: TomGirth);
        f.Holding = BlockFigure.Hold.Slap;
        Dog.Belly(f, TomGirth, BellyCream);
        // Stripes round the arms and across the back.
        foreach (var arm in new[] { f.ArmL, f.ArmR })
            f.Box(arm, new Vector3(0f, -0.09f, 0f), new Vector3(0.12f * TomGirth, 0.035f, 0.14f * TomGirth), GingerStripe, shadow: false);
        for (int i = 0; i < 2; i++)
            f.Box(f.Torso, new Vector3(0f, f.Neck * (0.45f + i * 0.3f), -0.13f * TomGirth), new Vector3(0.3f * TomGirth, 0.04f, 0.02f),
                GingerStripe, shadow: false);

        // Thick and held low, a dark ring near the tip.
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f * TomGirth), new Vector3(-20f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.11f), new Vector3(0.08f, 0.08f, 0.22f), Ginger);
        f.Box(f.Tail, new Vector3(0f, 0f, -0.17f), new Vector3(0.085f, 0.085f, 0.04f), GingerStripe);

        // A broad round face, three stripes on the brow.
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.17f, 0.01f), new Vector3(0.52f, 0.34f, 0.4f), Ginger);
        for (int i = -1; i <= 1; i++)
            f.Box(head, new Vector3(i * 0.07f, 0.31f, 0.2f), new Vector3(0.035f, 0.08f, 0.02f), GingerStripe, shadow: false);
        Face(f, head, GreenEye, BellyCream, apart: 0.12f, face: 0.21f);
        Ear(f, head, -1f, Ginger, 0.17f);
        Ear(f, head, 1f, Ginger, 0.17f);
    }

    // The melee cat in armor: a helmet with a crest, a breastplate and shoulder plates.
    public static void BuildArmoredMelee(BlockFigure f)
    {
        BuildMelee(f);
        f.Armor(ThugGirth, plateFront: 0.13f * ThugGirth, headWidth: ThugHead.x, headTop: ThugHead.y, headDepth: ThugHead.z + 0.01f);
    }

    // The tom in armor, the breastplate standing out over his belly.
    public static void BuildArmoredGuardian(BlockFigure f)
    {
        BuildGuardian(f);
        f.Armor(TomGirth, plateFront: 0.13f * TomGirth + 0.1f, headWidth: 0.52f, headTop: 0.34f, headDepth: 0.4f);
    }

    static readonly Color Robe = new Color(0.3f, 0.2f, 0.5f);
    static readonly Color BroomStick = new Color(0.45f, 0.3f, 0.16f);
    static readonly Color Straw = new Color(0.9f, 0.75f, 0.4f);
    static readonly Color StrawBand = new Color(0.55f, 0.2f, 0.2f);
    const float BroomBob = 2.5f;       // radians a second

    // The witch: a black cat in a purple robe, the wizard's hat and a wand.
    public static void BuildWizard(BlockFigure f)
    {
        WitchCat(f);
    }

    // The witch on a broomstick: sitting astride it, legs forward, bobbing gently up and down.
    public static void BuildBroomWizard(BlockFigure f)
    {
        WitchCat(f);
        f.Box(f.Body, new Vector3(0f, 0.2f, 0.08f), new Vector3(0.05f, 0.05f, 0.95f), BroomStick);
        f.Box(f.Body, new Vector3(0f, 0.2f, -0.43f), new Vector3(0.09f, 0.09f, 0.05f), StrawBand);
        f.Box(f.Body, new Vector3(0f, 0.2f, -0.56f), new Vector3(0.18f, 0.16f, 0.22f), Straw);
        float seed = Random.value * 10f;
        f.Posing = fig =>
        {
            fig.Body.localPosition = Vector3.up * (Mathf.Sin((Time.time + seed) * BroomBob) * Hover);
            fig.LegL.localRotation = Quaternion.Euler(-75f, 0f, -20f);
            fig.LegR.localRotation = Quaternion.Euler(-75f, 0f, 20f);
        };
    }

    static void WitchCat(BlockFigure f)
    {
        f.Frame(legs: Black, feet: Black, torso: Robe, sleeves: Robe, paws: Black);
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.08f), new Vector3(0.06f, 0.06f, 0.16f), Black);
        f.Box(f.Tail, new Vector3(0f, 0.1f, -0.15f), new Vector3(0.06f, 0.2f, 0.06f), Black);

        f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(f.Head, new Vector3(0f, 0.18f, 0.01f), new Vector3(0.46f, 0.36f, 0.38f), Black);
        Face(f, f.Head, GreenEye, Black);
        Ear(f, f.Head, -1f, Black);
        Ear(f, f.Head, 1f, Black);
        f.WizardHat(headTop: 0.36f);
        f.Wand();
    }

    public static void BuildFlyer(BlockFigure f)
    {
        f.Frame(legs: BlueGrey, feet: White, torso: BlueGrey, sleeves: BlueGrey, paws: White);
        FishBone.Build(f.Grip, Vector3.zero, (p, c, s, col) => f.Box(p, c, s, col));
        f.Thrown = root => FishBone.Build(root, Vector3.zero, (p, c, s, col) => BlockFigure.Cube(p, c, s, col));
        f.Box(f.Torso, new Vector3(0f, f.Neck * 0.45f, 0.131f), new Vector3(0.2f, f.Neck * 0.6f, 0.01f), White, shadow: false);

        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f), new Vector3(-30f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.1f), new Vector3(0.05f, 0.05f, 0.2f), BlueGrey);

        // Each wing a stack of feathers stepping out and down from the shoulder blade.
        var wings = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            var wing = wings[i] = f.Pivot("Wing", f.Torso, new Vector3(side * 0.08f, f.Neck * 0.8f, -0.14f));
            f.Box(wing, new Vector3(side * 0.16f, 0f, 0f), new Vector3(0.3f, 0.05f, 0.16f), Feather);
            f.Box(wing, new Vector3(side * 0.34f, -0.03f, -0.01f), new Vector3(0.18f, 0.04f, 0.13f), Feather);
            f.Box(wing, new Vector3(side * 0.47f, -0.06f, -0.02f), new Vector3(0.1f, 0.035f, 0.1f), FeatherTip);
        }

        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.18f, 0.01f), new Vector3(0.46f, 0.36f, 0.38f), BlueGrey);
        Face(f, head, Eye, White);
        Ear(f, head, -1f, BlueGrey);
        Ear(f, head, 1f, BlueGrey);
        // The flying cap over the crown and down the cheeks, the goggles pushed up on its brow.
        f.Box(head, new Vector3(0f, 0.34f, -0.01f), new Vector3(0.48f, 0.06f, 0.38f), Leather);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * 0.235f, 0.2f, -0.02f), new Vector3(0.02f, 0.24f, 0.16f), Leather);
            f.Box(head, new Vector3(side * 0.1f, 0.33f, 0.2f), new Vector3(0.11f, 0.08f, 0.03f), Lens, shadow: false);
        }
        f.Box(head, new Vector3(0f, 0.33f, 0.195f), new Vector3(0.36f, 0.03f, 0.02f), Leather, shadow: false);

        float seed = Random.value * 10f;
        f.Posing = fig =>
        {
            float beat = Mathf.Sin((Time.time + seed) * WingBeat);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                wings[i].localRotation = Quaternion.Euler(0f, side * 15f, side * (15f + beat * WingSweep));
            }
            // Bobbing with the beat, legs hanging slack and swaying, not walking.
            fig.Body.localPosition = Vector3.up * (beat * Hover);
            float sway = Mathf.Sin((Time.time + seed) * 3f) * 8f;
            fig.LegL.localRotation = Quaternion.Euler(12f + sway, 0f, 0f);
            fig.LegR.localRotation = Quaternion.Euler(18f - sway, 0f, 0f);
        };
    }

    public static void BuildBomber(BlockFigure f)
    {
        f.Frame(legs: Black, feet: White, torso: Vest, sleeves: Black, paws: White, stature: BomberStature);
        f.Holding = BlockFigure.Hold.Slap;

        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.08f), new Vector3(0.05f, 0.05f, 0.16f), Black);
        f.Box(f.Tail, new Vector3(0f, 0.1f, -0.15f), new Vector3(0.05f, 0.2f, 0.05f), Black);

        // Cat's ears on top of the bomb.
        var bomb = BombHead(f);
        for (int side = -1; side <= 1; side += 2)
        {
            var ear = f.Pivot("Ear", bomb, new Vector3(side * 0.14f, 0.17f, -0.02f));
            f.GlowBox(ear, new Vector3(0f, 0.04f, 0f), new Vector3(0.1f, 0.08f, 0.06f), BombBlack);
            f.GlowBox(ear, new Vector3(0f, 0.1f, 0f), new Vector3(0.05f, 0.05f, 0.05f), BombBlack);
        }
    }

    // A bomb for a head, shared by both sides' bombers: three boxes crossed into a ball, big white eyes at the given
    // height, a metal cap with the cord in it and the flame at the cord's end. Returns the ball, in its own scale.
    internal static Transform BombHead(BlockFigure f, float eyeHeight = 0.02f)
    {
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        var bomb = f.Pivot("Bomb", head, new Vector3(0f, 0.21f * BombSize, 0f));
        bomb.localScale = Vector3.one * BombSize;
        f.GlowBox(bomb, Vector3.zero, new Vector3(0.46f, 0.34f, 0.34f), BombBlack);
        f.GlowBox(bomb, Vector3.zero, new Vector3(0.34f, 0.34f, 0.46f), BombBlack);
        f.GlowBox(bomb, Vector3.zero, new Vector3(0.38f, 0.44f, 0.38f), BombBlack);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(bomb, new Vector3(side * 0.1f, eyeHeight, 0.235f), new Vector3(0.09f, 0.1f, 0.02f), White, shadow: false);
            f.Box(bomb, new Vector3(side * 0.09f, eyeHeight - 0.01f, 0.245f), new Vector3(0.035f, 0.07f, 0.01f), Pupil, shadow: false);
        }
        f.Box(bomb, new Vector3(0f, 0.235f, 0f), new Vector3(0.12f, 0.05f, 0.12f), FuseCap);
        var cord = f.Pivot("Fuse", bomb, new Vector3(0f, 0.25f, 0f), new Vector3(0f, 0f, -25f));
        f.Box(cord, new Vector3(0f, 0.06f, 0f), new Vector3(0.03f, 0.12f, 0.03f), FuseCord, shadow: false);
        f.Flame = f.Pivot("Flame", cord, new Vector3(0f, 0.13f, 0f));
        f.Box(f.Flame, Vector3.zero, new Vector3(0.07f, 0.07f, 0.07f), FlameOuter, new Vector3(45f, 45f, 0f), shadow: false);
        f.Box(f.Flame, new Vector3(0f, 0.02f, 0f), new Vector3(0.035f, 0.11f, 0.035f), FlameInner, shadow: false);
        return bomb;
    }

    static readonly Color Silk = new Color(0.97f, 0.95f, 0.91f);
    static readonly Color SilkShade = new Color(0.88f, 0.84f, 0.79f);
    static readonly Color Copper = new Color(1f, 0.58f, 0.15f);
    static readonly Color Brow = new Color(0.45f, 0.42f, 0.42f);
    static readonly Color CrownGold = new Color(1f, 0.8f, 0.2f);
    static readonly Color Ruby = new Color(0.9f, 0.1f, 0.2f);
    static readonly Color Sapphire = new Color(0.2f, 0.4f, 0.95f);
    static readonly Color Velvet = new Color(0.45f, 0.16f, 0.55f);
    static readonly Color Ermine = new Color(0.98f, 0.98f, 0.96f);
    const float PersianGirth = 1.5f;
    const float PersianStature = 0.85f;

    // The boss: a Persian, all long cream fluff and round as a cushion, with a flat face, heavy-lidded copper eyes
    // under a scowl, and a small gold crown on its head; a purple velvet cape trimmed in ermine down its back. It sits
    // with its legs out in front, too grand to stand.
    public static void BuildPersian(BlockFigure f)
    {
        f.Frame(legs: Silk, feet: Silk, torso: Silk, sleeves: Silk, paws: Silk, girth: PersianGirth, stature: PersianStature);
        f.Holding = BlockFigure.Hold.Slap;
        float hip = 0.26f * PersianStature;
        f.Posing = figure =>
        {
            figure.Body.localPosition = Vector3.down * (hip - 0.065f);
            figure.LegL.localRotation = Quaternion.Euler(-85f, -8f, 0f);
            figure.LegR.localRotation = Quaternion.Euler(-85f, 8f, 0f);
        };
        Dog.Belly(f, PersianGirth, Ermine);
        float back = -0.13f * PersianGirth;

        // The ruff: fluff standing out all round the neck and down the chest.
        f.Box(f.Torso, new Vector3(0f, f.Neck - 0.02f, 0.02f), new Vector3(0.64f, 0.15f, 0.47f), Silk);
        f.Box(f.Torso, new Vector3(0f, f.Neck - 0.1f, 0.22f), new Vector3(0.44f, 0.14f, 0.08f), SilkShade);
        foreach (var arm in new[] { f.ArmL, f.ArmR })
            f.Box(arm, new Vector3(0f, -0.04f, 0f), new Vector3(0.2f, 0.1f, 0.22f), Silk);

        // The cape down the back, the ermine along its foot.
        f.Box(f.Torso, new Vector3(0f, f.Neck * 0.5f, back - 0.03f), new Vector3(0.6f, f.Neck * 0.95f, 0.04f), Velvet);
        f.Box(f.Torso, new Vector3(0f, 0.03f, back - 0.04f), new Vector3(0.62f, 0.07f, 0.06f), Ermine);
        for (int i = -2; i <= 2; i++)
            f.Box(f.Torso, new Vector3(i * 0.12f, 0.03f, back - 0.072f), new Vector3(0.025f, 0.04f, 0.01f), Pupil, shadow: false);

        // A great plume of a tail, curled up behind.
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, back), new Vector3(-30f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.12f), new Vector3(0.16f, 0.16f, 0.26f), Silk);
        f.Box(f.Tail, new Vector3(0f, 0.04f, -0.28f), new Vector3(0.2f, 0.2f, 0.16f), SilkShade);
        f.Box(f.Tail, new Vector3(0f, 0.1f, -0.38f), new Vector3(0.14f, 0.14f, 0.1f), Silk);

        // A round head, crossed boxes for the roundness, the cheeks fluffed out either side.
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.19f, 0f), new Vector3(0.56f, 0.4f, 0.44f), Silk);
        f.Box(head, new Vector3(0f, 0.17f, 0f), new Vector3(0.64f, 0.28f, 0.4f), Silk);
        f.Box(head, new Vector3(0f, 0.21f, 0f), new Vector3(0.48f, 0.46f, 0.38f), Silk);
        const float face = 0.22f;
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * 0.33f, 0.09f, 0.04f), new Vector3(0.1f, 0.16f, 0.26f), SilkShade);
            f.Box(head, new Vector3(side * 0.37f, 0.05f, 0.06f), new Vector3(0.06f, 0.08f, 0.14f), Silk);

            // Copper eyes half hidden under heavy lids, a scowling brow over each.
            f.Box(head, new Vector3(side * 0.12f, 0.2f, face + 0.005f), new Vector3(0.11f, 0.09f, 0.02f), Copper, shadow: false);
            f.Box(head, new Vector3(side * 0.12f, 0.19f, face + 0.015f), new Vector3(0.03f, 0.06f, 0.01f), Pupil, shadow: false);
            f.Box(head, new Vector3(side * 0.12f, 0.232f, face + 0.02f), new Vector3(0.12f, 0.045f, 0.02f), SilkShade, shadow: false);
            f.Box(head, new Vector3(side * 0.12f, 0.27f, face + 0.025f), new Vector3(0.12f, 0.022f, 0.012f), Brow,
                new Vector3(0f, 0f, side * 15f), shadow: false);

            // Small ears, set low and wide, half lost in the fluff.
            var ear = f.Pivot("Ear", head, new Vector3(side * 0.2f, 0.4f, -0.04f), new Vector3(0f, 0f, side * -25f));
            f.Box(ear, new Vector3(0f, 0.03f, 0f), new Vector3(0.1f, 0.06f, 0.06f), Silk);
            f.Box(ear, new Vector3(0f, 0.07f, 0f), new Vector3(0.05f, 0.04f, 0.05f), Silk);
            f.Box(ear, new Vector3(0f, 0.035f, 0.031f), new Vector3(0.05f, 0.04f, 0.005f), EarPink, shadow: false);

            // A sulky mouth turned down at both corners, whiskers drooping.
            f.Box(head, new Vector3(side * 0.03f, 0.068f, face + 0.012f), new Vector3(0.045f, 0.012f, 0.006f), Pupil,
                new Vector3(0f, 0f, side * -20f), shadow: false);
            f.Box(head, new Vector3(side * 0.2f, 0.1f, face + 0.015f), new Vector3(0.16f, 0.01f, 0.01f), White,
                new Vector3(0f, 0f, side * -10f), shadow: false);
        }
        // A face so flat the nose sits right on it.
        f.Box(head, new Vector3(0f, 0.105f, face + 0.005f), new Vector3(0.16f, 0.07f, 0.02f), SilkShade, shadow: false);
        f.Box(head, new Vector3(0f, 0.13f, face + 0.017f), new Vector3(0.05f, 0.03f, 0.01f), Nose, shadow: false);

        // The crown, a little askew: a band, five points, a ruby in front and sapphires either side.
        var crown = f.Pivot("Crown", head, new Vector3(0.04f, 0.43f, 0f), new Vector3(0f, 0f, -8f));
        f.Box(crown, Vector3.zero, new Vector3(0.28f, 0.07f, 0.24f), CrownGold);
        for (int i = -2; i <= 2; i++)
            f.Box(crown, new Vector3(i * 0.065f, 0.06f, 0.11f), new Vector3(0.04f, i == 0 ? 0.08f : 0.06f, 0.025f), CrownGold);
        for (int side = -1; side <= 1; side += 2)
            f.Box(crown, new Vector3(side * 0.13f, 0.055f, 0f), new Vector3(0.025f, 0.05f, 0.2f), CrownGold);
        f.Box(crown, new Vector3(0f, 0f, 0.122f), new Vector3(0.045f, 0.04f, 0.01f), Ruby, shadow: false);
        for (int side = -1; side <= 1; side += 2)
            f.Box(crown, new Vector3(side * 0.141f, 0f, 0f), new Vector3(0.01f, 0.035f, 0.035f), Sapphire, shadow: false);
    }

    // Eyes with slit pupils, white whiskers, a muzzle and a pink nose, on the head's front at z face.
    internal static void Face(BlockFigure f, Transform head, Color eye, Color muzzle, float apart = 0.11f, float face = 0.2f)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * apart, 0.19f, face + 0.005f), new Vector3(0.08f, 0.08f, 0.02f), eye, shadow: false);
            f.Box(head, new Vector3(side * apart, 0.19f, face + 0.015f), new Vector3(0.025f, 0.07f, 0.01f), Pupil, shadow: false);
            f.Box(head, new Vector3(side * (apart + 0.13f), 0.11f, face + 0.015f), new Vector3(0.16f, 0.01f, 0.01f), White,
                new Vector3(0f, 0f, side * 8f), shadow: false);
            f.Box(head, new Vector3(side * (apart + 0.13f), 0.075f, face + 0.015f), new Vector3(0.16f, 0.01f, 0.01f), White,
                new Vector3(0f, 0f, -side * 6f), shadow: false);
        }
        f.Box(head, new Vector3(0f, 0.09f, face + 0.01f), new Vector3(0.2f, 0.1f, 0.04f), muzzle, shadow: false);
        f.Box(head, new Vector3(0f, 0.135f, face + 0.035f), new Vector3(0.06f, 0.035f, 0.02f), Nose, shadow: false);
    }

    // A stepped point standing on the top of the head, sunk into it a little. side: -1 left, 1 right.
    internal static void Ear(BlockFigure f, Transform head, float side, Color fur, float apart = 0.14f)
    {
        var ear = f.Pivot("Ear", head, new Vector3(side * apart, 0.35f, -0.02f));
        f.Box(ear, new Vector3(0f, 0.045f, 0f), new Vector3(0.12f, 0.09f, 0.07f), fur);
        f.Box(ear, new Vector3(0f, 0.115f, 0f), new Vector3(0.06f, 0.06f, 0.06f), fur);
        f.Box(ear, new Vector3(0f, 0.05f, 0.036f), new Vector3(0.06f, 0.06f, 0.01f), EarPink, shadow: false);
    }
}
