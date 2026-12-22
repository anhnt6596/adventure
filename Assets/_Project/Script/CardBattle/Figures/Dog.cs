using System;
using UnityEngine;

// The player's dogs, no clothes. The melee dog is an ordinary floppy-eared dog swinging a bone like a club; the
// ranged dog is a fox-red hound, a little leaner and taller, that throws them; the guardian is a russet bulldog
// built like a gorilla, that rears back and drives both great fists into the ground; the archer-hut dogs are the ordinary
// dog again, levelling crossbows; the mob is a Dalmatian puppy, all head, that pounces with both paws; the bomber
// wears the cats' bomb for a head.
public static class Dog
{
    static readonly Color BrownFur = new Color(0.86f, 0.66f, 0.42f);
    static readonly Color BrownEar = new Color(0.48f, 0.3f, 0.16f);
    static readonly Color BlueFur = new Color(0.62f, 0.8f, 0.95f);
    static readonly Color BlueEar = new Color(0.36f, 0.55f, 0.8f);
    static readonly Color Cream = new Color(0.97f, 0.94f, 0.86f);
    static readonly Color NoseBlack = new Color(0.08f, 0.07f, 0.07f);
    static readonly Color EyeShine = new Color(1f, 1f, 1f);
    static readonly Color Stock = new Color(0.55f, 0.36f, 0.2f);
    static readonly Color Limbs = new Color(0.35f, 0.22f, 0.12f);

    static readonly Color Tooth = new Color(1f, 1f, 0.95f);
    static readonly Color MouthRed = new Color(0.62f, 0.12f, 0.14f);
    static readonly Color Throat = new Color(0.25f, 0.04f, 0.06f);
    static readonly Color Tongue = new Color(0.95f, 0.45f, 0.5f);

    const float BulldogGirth = 1.35f;
    // Leaner than the melee dog and half a head taller, no more.
    const float ThrowerGirth = 0.82f;
    const float ThrowerStature = 1.12f;

    // The melee dog is a chibi: a bigger head on a shorter body, as tall over all as the ordinary dog.
    const float MeleeStature = 0.91f;
    const float MeleeHead = 1.14f;
    const float MeleePaw = 1.15f;
    const float MeleeBone = 1.65f;
    const float ThrownBone = 1.2f;

    // What an ordinary dog's body and head are coloured.
    struct Coat { public Color Fur, Ear, Face, Paw; }
    static readonly Coat MuttCoat = new Coat { Fur = BrownFur, Ear = BrownEar, Face = Cream, Paw = Cream };
    // The melee dog as its card paints it: orange all over to the paws, red-brown ears, a warm cream muzzle and chest.
    static readonly Coat MeleeCoat = new Coat
    {
        Fur = new Color(1f, 0.44f, 0.08f), Ear = new Color(0.2f, 0.055f, 0.025f),
        Face = new Color(1f, 0.82f, 0.56f), Paw = new Color(1f, 0.44f, 0.08f),
    };
    // The thrower as its card paints it: fox red, near-black brown ears, cream from the muzzle to the chest and paws.
    static readonly Color FoxFur = new Color(0.8f, 0.17f, 0.045f);
    static readonly Color FoxEar = new Color(0.13f, 0.035f, 0.02f);
    static readonly Color FoxCream = new Color(1f, 0.82f, 0.58f);
    static readonly Color BoneCream = new Color(1f, 0.95f, 0.8f);

    static Action<Transform, Vector3, Vector3, Color> Boxes(BlockFigure f) => (p, c, s, col) => f.Box(p, c, s, col);

    public static void BuildMelee(BlockFigure f)
    {
        MuttBody(f, MeleeCoat, MeleeStature, MeleePaw);
        MuttHead(f, MeleeCoat);
        Brows(f, f.Head, 0.11f, 0.275f, 0.205f, MeleeCoat.Ear);
        f.Head.localScale = Vector3.one * MeleeHead;
        // A bone nearly as long as its body and head, held by the shaft just above the lower knob and swung like a bat.
        f.Holding = BlockFigure.Hold.Bat;
        BoneProp.Build(f.Grip, new Vector3(0f, -0.11f * MeleeBone, 0f), Boxes(f), MeleeBone, BoneCream);
    }

    // Held out from the right paw along the arm, so it lies level when the arm is raised to aim; the bow across
    // the far end.
    public static void BuildCrossbow(BlockFigure f)
    {
        Mutt(f);
        f.Holding = BlockFigure.Hold.Crossbow;
        var bow = f.Pivot("Crossbow", f.ArmR, new Vector3(0f, -0.2f, 0f));
        f.Box(bow, new Vector3(0f, -0.15f, 0f), new Vector3(0.09f, 0.42f, 0.12f), Stock);
        f.Box(bow, new Vector3(0f, -0.33f, 0f), new Vector3(0.5f, 0.06f, 0.07f), Limbs);
        f.Muzzle = f.Pivot("Muzzle", bow, new Vector3(0f, -0.37f, 0f));
    }

    public static void BuildPlain(BlockFigure f) => Mutt(f);

    // The melee dog in armor.
    public static void BuildArmoredMelee(BlockFigure f)
    {
        BuildMelee(f);
        f.Armor(1f, plateFront: 0.13f, headWidth: 0.46f, headTop: 0.36f, headDepth: 0.38f);
    }

    // The bulldog in armor, the breastplate standing out over his belly.
    public static void BuildArmoredGuardian(BlockFigure f)
    {
        BuildGuardian(f);
        f.Armor(BulldogGirth, plateFront: 0.21f, headWidth: 0.52f, headTop: 0.35f, headDepth: 0.38f);
    }

    static readonly Color PupWhite = new Color(0.97f, 0.97f, 0.95f);
    static readonly Color PupSpot = new Color(0.12f, 0.12f, 0.12f);

    // Short in the body so the head is most of it.
    public static void BuildPuppy(BlockFigure f)
    {
        f.Frame(legs: PupWhite, feet: PupWhite, torso: PupWhite, sleeves: PupWhite, paws: PupWhite, stature: 0.7f);
        f.Holding = BlockFigure.Hold.Slam;
        f.Box(f.Torso, new Vector3(0.08f, f.Neck * 0.6f, 0.131f), new Vector3(0.07f, 0.06f, 0.01f), PupSpot, shadow: false);
        f.Box(f.Torso, new Vector3(-0.181f, f.Neck * 0.4f, 0f), new Vector3(0.01f, 0.07f, 0.08f), PupSpot, shadow: false);
        f.Box(f.Torso, new Vector3(-0.05f, f.Neck * 0.7f, -0.131f), new Vector3(0.08f, 0.07f, 0.01f), PupSpot, shadow: false);
        f.Box(f.LegR, new Vector3(0.066f, -0.08f, 0f), new Vector3(0.01f, 0.05f, 0.06f), PupSpot, shadow: false);

        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.06f, -0.13f), new Vector3(50f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.06f), new Vector3(0.05f, 0.05f, 0.12f), PupWhite);
        f.Box(f.Tail, new Vector3(0f, 0f, -0.13f), new Vector3(0.055f, 0.055f, 0.03f), PupSpot);

        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.2f, 0.01f), new Vector3(0.52f, 0.42f, 0.44f), PupWhite);
        f.Box(head, new Vector3(0.12f, 0.3f, 0.231f), new Vector3(0.12f, 0.1f, 0.01f), PupSpot, shadow: false);
        Eyes(f, head, 0.12f, 0.22f, 0.235f);
        f.Box(head, new Vector3(0f, 0.1f, 0.27f), new Vector3(0.2f, 0.12f, 0.1f), PupWhite);
        f.Box(head, new Vector3(0f, 0.14f, 0.325f), new Vector3(0.08f, 0.05f, 0.02f), NoseBlack, shadow: false);
        for (int side = -1; side <= 1; side += 2)
        {
            var ear = f.Pivot("Ear", head, new Vector3(side * 0.29f, 0.36f, 0f), new Vector3(0f, 0f, side * 15f));
            f.Box(ear, new Vector3(0f, -0.11f, 0f), new Vector3(0.06f, 0.22f, 0.16f), PupSpot);
        }
    }

    // The ground-slammer as its card paints it: russet, near-black brown ears and brows, cream jowls, belly and fists.
    static readonly Color Russet = new Color(0.62f, 0.17f, 0.05f);
    static readonly Color RussetDark = new Color(0.15f, 0.045f, 0.025f);
    static readonly Color BruteCream = new Color(1f, 0.8f, 0.55f);
    static readonly Color BruteTan = new Color(0.86f, 0.55f, 0.3f);   // what lies under the jowls, so they stand out
    static readonly Color Groove = new Color(0.55f, 0.34f, 0.18f);

    public static void BuildGuardian(BlockFigure f)
    {
        f.BruteFrame(Russet, BruteTan, BruteCream, Groove);
        f.Holding = BlockFigure.Hold.Pound;

        // A stub of a tail.
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.07f, -0.16f), new Vector3(30f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.04f), new Vector3(0.08f, 0.08f, 0.09f), Russet);

        // A bulldog's head: a blaze down the brow, the muzzle nearly as broad as the head with its jowls hanging past
        // the jaw, and the lower jaw thrust out with two fangs standing up over the lip.
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, BlockFigure.BruteHeadAhead));
        f.Box(head, new Vector3(0f, 0.17f, 0f), new Vector3(0.52f, 0.36f, 0.38f), Russet);
        f.Box(head, new Vector3(0f, 0.28f, 0.193f), new Vector3(0.065f, 0.145f, 0.01f), BruteCream, shadow: false);
        f.Box(head, new Vector3(0f, 0.352f, 0.05f), new Vector3(0.065f, 0.012f, 0.296f), BruteCream, shadow: false);
        Eyes(f, head, 0.135f, 0.235f, 0.195f);
        Brows(f, head, 0.14f, 0.3f, 0.2f, RussetDark, 1.5f);
        f.Box(head, new Vector3(0f, 0.12f, 0.235f), new Vector3(0.3f, 0.14f, 0.13f), BruteCream);
        f.Box(head, new Vector3(0f, 0.015f, 0.24f), new Vector3(0.21f, 0.1f, 0.14f), BruteTan);
        f.Box(head, new Vector3(0f, 0.055f, 0.306f), new Vector3(0.21f, 0.014f, 0.016f), Groove, shadow: false);
        f.Box(head, new Vector3(0f, 0.195f, 0.3f), new Vector3(0.12f, 0.07f, 0.06f), NoseBlack, shadow: false);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * 0.17f, 0.05f, 0.215f), new Vector3(0.13f, 0.21f, 0.15f), BruteCream);
            f.Box(head, new Vector3(side * 0.075f, 0.082f, 0.307f), new Vector3(0.04f, 0.065f, 0.025f), Tooth, shadow: false);
            // Folded over: out from the corner of the head, then down.
            var ear = f.Pivot("Ear", head, new Vector3(side * 0.23f, 0.34f, 0.02f), new Vector3(0f, 0f, side * 12f));
            f.Box(ear, new Vector3(side * 0.045f, 0.01f, 0f), new Vector3(0.15f, 0.055f, 0.17f), RussetDark);
            f.Box(ear, new Vector3(side * 0.095f, -0.06f, 0.003f), new Vector3(0.056f, 0.13f, 0.17f), RussetDark);
        }
    }

    // A pot belly standing out in front of the torso, in body heights; girth as the frame's.
    internal static void Belly(BlockFigure f, float girth, Color color)
    {
        f.Box(f.Torso, new Vector3(0f, f.Neck * 0.38f, 0.13f * girth + 0.04f), new Vector3(0.3f * girth, f.Neck * 0.62f, 0.12f),
            color);
    }

    // The ordinary floppy-eared dog, empty-handed.
    static void Mutt(BlockFigure f)
    {
        MuttBody(f);
        MuttHead(f);
    }

    static readonly Color SailorWhite = new Color(0.95f, 0.95f, 0.92f);
    static readonly Color SailorNavy = new Color(0.15f, 0.2f, 0.42f);
    static readonly Color SailorRed = new Color(0.85f, 0.15f, 0.12f);
    static readonly Color BootBlack = new Color(0.1f, 0.08f, 0.08f);
    const float SailorStature = 1.25f;

    // The ship's helmsman: the ordinary dog, tall, in a sailor's striped shirt with a navy collar and a red
    // neckerchief, navy trousers, boots, and a white cap with a navy band and a red bobble.
    public static void BuildHelmsman(BlockFigure f)
    {
        f.Frame(legs: SailorNavy, feet: BootBlack, torso: SailorWhite, sleeves: SailorWhite, paws: Cream, stature: SailorStature);
        f.Holding = BlockFigure.Hold.Slam;
        for (int i = 1; i <= 3; i++)
            f.Box(f.Torso, new Vector3(0f, f.Neck * i * 0.25f, 0f), new Vector3(0.365f, 0.03f, 0.265f), SailorNavy, shadow: false);
        f.Box(f.Torso, new Vector3(0f, f.Neck - 0.07f, -0.135f), new Vector3(0.28f, 0.14f, 0.01f), SailorNavy, shadow: false);
        f.Box(f.Torso, new Vector3(0f, f.Neck - 0.06f, 0.135f), new Vector3(0.08f, 0.06f, 0.02f), SailorRed, shadow: false);
        MuttHead(f);
        f.Box(f.Head, new Vector3(0f, 0.4f, 0.01f), new Vector3(0.4f, 0.08f, 0.34f), SailorWhite);
        f.Box(f.Head, new Vector3(0f, 0.37f, 0.01f), new Vector3(0.42f, 0.03f, 0.36f), SailorNavy, shadow: false);
        f.Box(f.Head, new Vector3(0f, 0.46f, 0.01f), new Vector3(0.06f, 0.04f, 0.06f), SailorRed, shadow: false);
    }

    // The ordinary dog's head, on the torso's neck.
    static void MuttHead(BlockFigure f) => MuttHead(f, MuttCoat);

    static void MuttHead(BlockFigure f, Coat coat)
    {
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.18f, 0.01f), new Vector3(0.46f, 0.36f, 0.38f), coat.Fur);
        Eyes(f, head, 0.11f, 0.21f, 0.205f);
        f.Box(head, new Vector3(0f, 0.09f, 0.26f), new Vector3(0.22f, 0.13f, 0.14f), coat.Face);
        f.Box(head, new Vector3(0f, 0.135f, 0.335f), new Vector3(0.08f, 0.05f, 0.03f), NoseBlack, shadow: false);
        FloppyEars(f, head, coat.Ear);
    }

    // The ordinary dog with its jaw hinged at the back of the head and hanging wide open, a red mouth and throat
    // inside and teeth along both jaws: the gatling's gunner. Muzzle is the middle of the opening; answers the jaw,
    // which its owner opens wider on each shot (positive pitch opens it).
    public static Transform BuildGaper(BlockFigure f)
    {
        MuttBody(f);
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        // The skull is the head's top half; its underside is the roof of the mouth.
        f.Box(head, new Vector3(0f, 0.27f, 0.01f), new Vector3(0.46f, 0.2f, 0.38f), BrownFur);
        f.Box(head, new Vector3(0f, 0.23f, 0.27f), new Vector3(0.26f, 0.12f, 0.16f), Cream);
        f.Box(head, new Vector3(0f, 0.3f, 0.355f), new Vector3(0.08f, 0.05f, 0.03f), NoseBlack, shadow: false);
        f.Box(head, new Vector3(0f, 0.165f, 0.07f), new Vector3(0.4f, 0.02f, 0.4f), MouthRed, shadow: false);
        f.Box(head, new Vector3(0f, 0.11f, -0.16f), new Vector3(0.46f, 0.12f, 0.06f), BrownFur);
        f.Box(head, new Vector3(0f, 0.12f, -0.12f), new Vector3(0.4f, 0.1f, 0.02f), Throat, shadow: false);
        for (int i = -1; i <= 1; i += 2)
            f.Box(head, new Vector3(i * 0.09f, 0.155f, 0.33f), new Vector3(0.05f, 0.05f, 0.03f), Tooth, shadow: false);
        Eyes(f, head, 0.11f, 0.325f, 0.205f);
        FloppyEars(f, head);

        var jaw = f.Pivot("Jaw", head, new Vector3(0f, 0.12f, -0.14f));
        f.Box(jaw, new Vector3(0f, -0.04f, 0.2f), new Vector3(0.44f, 0.08f, 0.46f), BrownFur);
        f.Box(jaw, new Vector3(0f, -0.07f, 0.31f), new Vector3(0.28f, 0.05f, 0.22f), Cream);
        f.Box(jaw, new Vector3(0f, 0.005f, 0.18f), new Vector3(0.3f, 0.01f, 0.34f), MouthRed, shadow: false);
        f.Box(jaw, new Vector3(0f, 0.015f, 0.12f), new Vector3(0.18f, 0.012f, 0.22f), Tongue, shadow: false);
        for (int i = -1; i <= 1; i += 2)
            f.Box(jaw, new Vector3(i * 0.12f, 0.02f, 0.4f), new Vector3(0.05f, 0.05f, 0.03f), Tooth, shadow: false);

        f.Muzzle = f.Pivot("Muzzle", head, new Vector3(0f, 0.1f, 0.3f));
        return jaw;
    }

    static void MuttBody(BlockFigure f) => MuttBody(f, MuttCoat, 1f, 1f);

    static void MuttBody(BlockFigure f, Coat coat, float stature, float paw)
    {
        f.Frame(legs: coat.Fur, feet: coat.Paw, torso: coat.Fur, sleeves: coat.Fur, paws: coat.Paw,
            stature: stature, paw: paw);
        float front = 0.13f;
        f.Box(f.Torso, new Vector3(0f, 0.15f * stature, front + 0.005f), new Vector3(0.22f, 0.22f * stature, 0.01f), coat.Face, shadow: false);

        // Carried up and back, as a happy dog does.
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.08f, -front), new Vector3(40f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.09f), new Vector3(0.06f, 0.06f, 0.18f), coat.Fur);
        f.Box(f.Tail, new Vector3(0f, 0f, -0.19f), new Vector3(0.065f, 0.065f, 0.04f), coat.Face);
    }

    // Hanging from the top of the head down past the cheek, splayed a little outward.
    static void FloppyEars(BlockFigure f, Transform head) => FloppyEars(f, head, BrownEar);

    static void FloppyEars(BlockFigure f, Transform head, Color color)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var ear = f.Pivot("Ear", head, new Vector3(side * 0.26f, 0.33f, 0f), new Vector3(0f, 0f, side * 12f));
            f.Box(ear, new Vector3(0f, -0.12f, 0f), new Vector3(0.06f, 0.24f, 0.16f), color);
        }
    }

    static readonly Color Straw = new Color(0.95f, 0.8f, 0.45f);
    // The fisher as his card paints him: golden all over to the paws, dark brown ears and brows, a cream muzzle and chest.
    static readonly Coat FisherCoat = new Coat
    {
        Fur = new Color(0.96f, 0.58f, 0.18f), Ear = new Color(0.45f, 0.24f, 0.12f),
        Face = Cream, Paw = new Color(0.96f, 0.58f, 0.18f),
    };
    static readonly Color FisherVest = new Color(0.33f, 0.43f, 0.2f);
    static readonly Color VestPocket = new Color(0.25f, 0.34f, 0.15f);
    static readonly Color Brass = new Color(0.88f, 0.68f, 0.26f);
    static readonly Color HatBand = new Color(0.86f, 0.16f, 0.13f);
    static readonly Color Bamboo = new Color(0.8f, 0.62f, 0.3f);
    static readonly Color BambooNode = new Color(0.55f, 0.38f, 0.17f);
    static readonly Color Grip = new Color(0.3f, 0.18f, 0.1f);
    static readonly Color Reel = new Color(0.24f, 0.25f, 0.28f);
    static readonly Color ReelSilver = new Color(0.78f, 0.8f, 0.84f);
    static readonly Color BucketWood = new Color(0.52f, 0.32f, 0.17f);
    static readonly Color BucketDark = new Color(0.3f, 0.18f, 0.1f);
    static readonly Color BucketWater = new Color(0.3f, 0.55f, 0.8f);
    static readonly Color FishBack = new Color(0.45f, 0.65f, 0.82f);
    static readonly Color FishBelly = new Color(0.9f, 0.92f, 0.95f);
    static readonly Color FishTail = new Color(0.22f, 0.45f, 0.85f);
    static readonly Color FisherPants = new Color(0.35f, 0.35f, 0.5f);
    public const float RodLength = 2.4f;
    // The top of the fisher's seat crate, and where his Body sits for his hips to rest on it (sat on the deck, Body
    // was 0.195 down).
    public const float FisherSeat = 0.2f;
    public const float FisherBodyY = FisherSeat - 0.195f;

    // The ship's fisher, as his card's picture has him: the ordinary dog in golden fur with dark brown ears and brows,
    // an open olive vest over his cream chest with two pocket flaps and brass buttons, a straw hat with a red band tied
    // in a bow at his left, sitting on a little crate,
    // knees bent and boots on the deck, holding his rod (pivot Rod, its tip RodTip, pointing along z from his paws);
    // the crate and, beside him on his left and a little behind, his bucket (pivot Bucket) come and go with him; apart
    // from him, the fish he lands (pivot Fish, nose along -z, hidden till a catch). As the fisher's kit in the mockup
    // (Docs/ui-mockups/ship-model.js, fisherDog and fishSlots). Posed with Body at FisherBodyY (DogShip).
    public static void BuildFisher(BlockFigure f)
    {
        MuttBody(f, FisherCoat, 1f, 1f);
        MuttHead(f, FisherCoat);
        Brows(f, f.Head, 0.11f, 0.275f, 0.205f, FisherCoat.Ear);
        // The crate, on the deck under him (Body is FisherBodyY up), and his legs bent over its front in place of the
        // frame's straight ones: thighs along the seat, shins down, boots on the deck.
        float deck = -FisherBodyY;
        // One crate, its plank lines and dark rim painted on (the props' atlas), no bottom. FisherCrateBoxes is the
        // old flat-coloured one, no longer used.
        var crate = new BlockFigure.AtlasFaces { px = "crateSide", nx = "crateSide", py = "crateTop", pz = "crateSide", nz = "crateSide" };
        f.AtlasBox(f.Body, new Vector3(0f, deck + FisherSeat / 2f, -0.03f), new Vector3(0.3f, FisherSeat, 0.26f), crate);
        // Hidden rather than destroyed: the figure is still being built (and maybe dumped, BlockBake).
        f.LegL.gameObject.SetActive(false);
        f.LegR.gameObject.SetActive(false);
        for (int x = -1; x <= 1; x += 2)
        {
            f.Box(f.Body, new Vector3(x * 0.1f, deck + FisherSeat + 0.06f, 0.08f), new Vector3(0.12f, 0.12f, 0.3f), FisherPants);
            f.Box(f.Body, new Vector3(x * 0.1f, deck + (FisherSeat + 0.06f) / 2f, 0.21f), new Vector3(0.11f, FisherSeat + 0.06f, 0.11f), FisherPants);
            f.Box(f.Body, new Vector3(x * 0.1f, deck + 0.03f, 0.24f), new Vector3(0.13f, 0.06f, 0.17f), BootBlack);
        }
        // Deep enough to cover the belly patch (front 0.14), its front clear of it, not flush.
        f.Box(f.Torso, new Vector3(0f, f.Neck * 0.42f, 0f), new Vector3(0.38f, f.Neck * 0.78f, 0.3f), FisherVest);
        // Open down the front to his chest's fur; a pocket flap with a button on each side below.
        float vestFront = 0.15f, vestTop = f.Neck * 0.81f;
        f.Box(f.Torso, new Vector3(0f, vestTop - 0.085f, vestFront + 0.008f), new Vector3(0.1f, 0.17f, 0.01f), Cream, shadow: false);
        for (int x = -1; x <= 1; x += 2)
        {
            f.Box(f.Torso, new Vector3(x * 0.1f, f.Neck * 0.34f, vestFront + 0.008f), new Vector3(0.1f, 0.035f, 0.01f), VestPocket, shadow: false);
            f.Box(f.Torso, new Vector3(x * 0.1f, f.Neck * 0.34f, vestFront + 0.015f), new Vector3(0.025f, 0.025f, 0.006f), Brass, shadow: false);
        }
        f.Box(f.Head, new Vector3(0f, 0.37f, 0.01f), new Vector3(0.66f, 0.025f, 0.6f), Straw);
        f.Box(f.Head, new Vector3(0f, 0.44f, 0.01f), new Vector3(0.38f, 0.12f, 0.34f), Straw);
        f.Box(f.Head, new Vector3(0f, 0.395f, 0.01f), new Vector3(0.39f, 0.03f, 0.35f), HatBand, shadow: false);
        // The band's bow on his left side: a knot and two loops.
        f.Box(f.Head, new Vector3(-0.21f, 0.4f, 0.06f), new Vector3(0.02f, 0.045f, 0.04f), HatBand, shadow: false);
        for (int z = -1; z <= 1; z += 2)
            f.Box(f.Head, new Vector3(-0.21f, 0.41f, 0.06f + z * 0.05f), new Vector3(0.016f, 0.06f, 0.06f), HatBand,
                new Vector3(z * 35f, 0f, 0f), shadow: false);
        var rod = f.Pivot("Rod", f.Body, new Vector3(0f, 0.5f, 0.25f));
        f.Box(rod, new Vector3(0f, 0f, RodLength * 0.5f - 0.25f), new Vector3(0.035f, 0.035f, RodLength), Bamboo);
        f.Box(rod, new Vector3(0f, 0f, -0.2f), new Vector3(0.05f, 0.05f, 0.14f), Grip);
        // Bamboo, a darker ring at each node; a silver reel with a brass crank.
        for (int i = 1; i <= 4; i++)
            f.Box(rod, new Vector3(0f, 0f, -0.25f + RodLength * i / 5f), new Vector3(0.047f, 0.047f, 0.025f), BambooNode, shadow: false);
        f.Box(rod, new Vector3(0.05f, -0.02f, 0.05f), new Vector3(0.06f, 0.06f, 0.04f), ReelSilver);
        f.Box(rod, new Vector3(0.087f, -0.02f, 0.05f), new Vector3(0.014f, 0.02f, 0.02f), Brass, shadow: false);
        f.Pivot("RodTip", rod, new Vector3(0f, 0f, RodLength - 0.25f));
        FisherBucket(f);
        var fish = f.Pivot("Fish", null, Vector3.zero);
        f.Box(fish, Vector3.zero, new Vector3(0.084f, 0.132f, 0.3f), FishBack);
        f.Box(fish, new Vector3(0f, -0.036f, 0f), new Vector3(0.072f, 0.06f, 0.252f), FishBelly, shadow: false);
        f.Box(fish, new Vector3(0f, 0f, 0.192f), new Vector3(0.03f, 0.156f, 0.108f), FishTail);
        f.Box(fish, new Vector3(0f, 0.024f, -0.096f), new Vector3(0.096f, 0.036f, 0.036f), NoseBlack, shadow: false);
    }

    // The old seat: a flat-coloured crate with a dark top slab. No longer used (BuildFisher builds the textured one).
    static void FisherCrateBoxes(BlockFigure f)
    {
        float deck = -FisherBodyY;
        f.Box(f.Body, new Vector3(0f, deck + FisherSeat / 2f, -0.03f), new Vector3(0.3f, FisherSeat, 0.26f), BucketWood);
        f.Box(f.Body, new Vector3(0f, deck + FisherSeat - 0.01f, -0.03f), new Vector3(0.32f, 0.02f, 0.28f), BucketDark);
    }

    // One box, no bottom: its staves and iron hoops painted on the sides, the water and the rim on its top (the props'
    // atlas). The lid off, stood on edge leaning back against its front, its grip painted on. Built in the ship's hold
    // widths (the fisher's height is a sixth of one). It stands where the mockup's slot has it, (-0.08, 0, -0.09) hold
    // widths from his seat: inboard of him and a little toward the bow.
    static void FisherBucket(BlockFigure f)
    {
        var b = f.Pivot("Bucket", null, new Vector3(-0.08f, 0f, -0.09f) * 6f);
        b.localScale = Vector3.one * 6f;
        const float B = 0.07f;
        f.AtlasBox(b, new Vector3(0f, B / 2f, 0f), new Vector3(B, B, B), new BlockFigure.AtlasFaces
            { px = "bucketSide", nx = "bucketSide", py = "bucketTop", pz = "bucketFront", nz = "bucketBack" });
        f.AtlasBox(b, new Vector3(0f, 0.038f, 0.056f), new Vector3(0.078f, 0.076f, 0.008f), new BlockFigure.AtlasFaces
            { px = "lidEdge", nx = "lidEdge", py = "lidEdge", pz = "lidFace", nz = "lidEdge" }, new Vector3(-15f, 0f, 0f));
    }

    // The old bucket: a bottom, four staves, two iron hoops, water a little way down, and the lid off, stood on edge
    // leaning against its outer side (away from him), all flat-coloured boxes. No longer used (FisherBucket).
    static void FisherBucketBoxes(BlockFigure f)
    {
        var b = f.Pivot("Bucket", null, new Vector3(-0.08f, 0f, -0.09f) * 6f);
        b.localScale = Vector3.one * 6f;
        const float B = 0.07f, wall = 0.008f;
        f.Box(b, new Vector3(0f, 0.004f, 0f), new Vector3(B, 0.008f, B), BucketDark);
        for (int e = -1; e <= 1; e += 2)
        {
            f.Box(b, new Vector3(e * (B - wall) / 2f, B / 2f, 0f), new Vector3(wall, B, B), BucketWood);
            f.Box(b, new Vector3(0f, B / 2f, e * (B - wall) / 2f), new Vector3(B - 2f * wall, B, wall), BucketWood);
            foreach (float y in new[] { 0.015f, 0.055f })
            {
                f.Box(b, new Vector3(e * (B / 2f + 0.001f), y, 0f), new Vector3(0.004f, 0.008f, B + 0.006f), Reel, shadow: false);
                f.Box(b, new Vector3(0f, y, e * (B / 2f + 0.001f)), new Vector3(B + 0.006f, 0.008f, 0.004f), Reel, shadow: false);
            }
        }
        f.Box(b, new Vector3(0f, 0.04f, 0f), new Vector3(B - 2f * wall, 0.004f, B - 2f * wall), BucketWater, shadow: false);
        f.Box(b, new Vector3(-0.056f, 0.038f, 0f), new Vector3(0.008f, 0.076f, 0.078f), BucketDark, new Vector3(0f, 0f, -15f));
        f.Box(b, new Vector3(-0.062f, 0.042f, 0f), new Vector3(0.008f, 0.01f, 0.04f), BucketWood, new Vector3(0f, 0f, -15f), shadow: false);
    }

    public static void BuildThrower(BlockFigure f)
    {
        f.Frame(legs: FoxFur, feet: FoxCream, torso: FoxFur, sleeves: FoxFur, paws: FoxCream,
            girth: ThrowerGirth, stature: ThrowerStature, paw: 1.25f);
        float front = 0.13f * ThrowerGirth;
        f.Box(f.Torso, new Vector3(0f, f.Neck * 0.56f, front + 0.005f), new Vector3(0.17f, f.Neck * 0.84f, 0.01f), FoxCream, shadow: false);

        // Held by the middle, ready to let go.
        BoneProp.Build(f.Grip, Vector3.zero, Boxes(f), ThrownBone, BoneCream);
        f.Thrown = root => BoneProp.Build(root, Vector3.zero, (p, c, s, col) => BlockFigure.Cube(p, c, s, col), ThrownBone, BoneCream);
        f.ThrowsBones = true;

        // Long and thin, hanging low with a lift at the end.
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.08f, -front), new Vector3(-20f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.1f), new Vector3(0.05f, 0.05f, 0.2f), FoxFur);
        f.Box(f.Tail, new Vector3(0f, 0.03f, -0.215f), new Vector3(0.055f, 0.1f, 0.05f), FoxCream);

        // A narrow head drawn out into a long muzzle, a cream blaze running up from it between the eyes.
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.17f, 0f), new Vector3(0.38f, 0.34f, 0.36f), FoxFur);
        Eyes(f, head, 0.105f, 0.21f, 0.185f);
        Brows(f, head, 0.105f, 0.275f, 0.185f, FoxEar);
        f.Box(head, new Vector3(0f, 0.09f, 0.275f), new Vector3(0.18f, 0.13f, 0.2f), FoxCream);
        f.Box(head, new Vector3(0f, 0.13f, 0.385f), new Vector3(0.08f, 0.055f, 0.03f), NoseBlack, shadow: false);
        f.Box(head, new Vector3(0f, 0.25f, 0.183f), new Vector3(0.055f, 0.19f, 0.01f), FoxCream, shadow: false);
        f.Box(head, new Vector3(0f, 0.343f, 0.09f), new Vector3(0.055f, 0.01f, 0.19f), FoxCream, shadow: false);

        // Long ears streaming back, as if always at a run.
        for (int side = -1; side <= 1; side += 2)
        {
            var ear = f.Pivot("Ear", head, new Vector3(side * 0.2f, 0.29f, -0.02f), new Vector3(-14f, side * -16f, 0f));
            f.Box(ear, new Vector3(0f, 0f, -0.14f), new Vector3(0.06f, 0.14f, 0.28f), FoxEar);
            f.Box(ear, new Vector3(0f, 0.02f, -0.32f), new Vector3(0.05f, 0.08f, 0.08f), FoxEar);
        }
    }

    static readonly Color BomberVest = new Color(0.22f, 0.4f, 0.78f);

    // The cats' bomber in dog's clothes: a short brown dog in a blue vest whose head is the same lit bomb, eyes set
    // higher to make room for a snout, floppy ears hanging off its sides.
    public static void BuildBomber(BlockFigure f)
    {
        f.Frame(legs: BrownFur, feet: Cream, torso: BomberVest, sleeves: BrownFur, paws: Cream, stature: Cat.BomberStature);
        f.Holding = BlockFigure.Hold.Slap;

        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.08f, -0.13f), new Vector3(40f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.09f), new Vector3(0.06f, 0.06f, 0.18f), BrownFur);
        f.Box(f.Tail, new Vector3(0f, 0f, -0.19f), new Vector3(0.065f, 0.065f, 0.04f), Cream);

        var bomb = Cat.BombHead(f, eyeHeight: 0.07f);
        f.GlowBox(bomb, new Vector3(0f, -0.06f, 0.265f), new Vector3(0.18f, 0.11f, 0.08f), Cat.BombBlack);
        for (int side = -1; side <= 1; side += 2)
        {
            var ear = f.Pivot("Ear", bomb, new Vector3(side * 0.24f, 0.15f, 0f), new Vector3(0f, 0f, side * 12f));
            f.GlowBox(ear, new Vector3(0f, -0.11f, 0f), new Vector3(0.06f, 0.22f, 0.15f), Cat.BombBlack);
        }
    }

    static readonly Color Apricot = new Color(0.98f, 0.84f, 0.7f);
    static readonly Color ApricotEar = new Color(0.9f, 0.66f, 0.55f);
    static readonly Color Lavender = new Color(0.78f, 0.72f, 0.95f);
    static readonly Color BowPink = new Color(1f, 0.55f, 0.72f);
    static readonly Color Blush = new Color(1f, 0.68f, 0.74f);
    static readonly Color Headset = new Color(0.95f, 0.95f, 0.97f);
    static readonly Color MicGrey = new Color(0.32f, 0.32f, 0.36f);
    static readonly Color EarTip = new Color(0.78f, 0.52f, 0.42f);
    static readonly Color BowDeep = new Color(0.88f, 0.36f, 0.55f);
    static readonly Color Badge = new Color(1f, 0.82f, 0.3f);
    static readonly Color OnAir = new Color(1f, 0.25f, 0.25f);

    // The Dog Kingdom's radio announcer, who talks the player through the game and never fights: a soft apricot
    // girl dog in a lavender top with a pink scarf and a gold badge, long lashes, pink cheeks and a little smile, a
    // pink bow at her left ear and a white headset over her head with its microphone curving round to her mouth
    // from the right. Only ever shown as a still portrait, never in a battle, so she carries far more detail than a
    // troop does.
    public static void BuildAnnouncer(BlockFigure f)
    {
        f.Frame(legs: Apricot, feet: Cream, torso: Lavender, sleeves: Lavender, paws: Cream);
        f.Box(f.Torso, new Vector3(0f, 0.02f, 0f), new Vector3(0.37f, 0.04f, 0.27f), Headset);
        f.Box(f.Torso, new Vector3(-0.08f, f.Neck * 0.5f, 0.135f), new Vector3(0.05f, 0.05f, 0.01f), Badge,
            new Vector3(0f, 0f, 45f), shadow: false);
        // The scarf round her neck, knotted at the front with one end hanging.
        f.Box(f.Torso, new Vector3(0f, f.Neck - 0.03f, 0f), new Vector3(0.39f, 0.07f, 0.29f), BowPink);
        f.Box(f.Torso, new Vector3(0.07f, f.Neck - 0.07f, 0.15f), new Vector3(0.08f, 0.07f, 0.04f), BowDeep);
        f.Box(f.Torso, new Vector3(0.1f, f.Neck - 0.16f, 0.148f), new Vector3(0.06f, 0.13f, 0.025f), BowPink,
            new Vector3(0f, 0f, 12f));
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.08f, -0.13f), new Vector3(40f, 0f, 0f));
        f.Box(f.Tail, new Vector3(0f, 0f, -0.09f), new Vector3(0.06f, 0.06f, 0.18f), Apricot);
        f.Box(f.Tail, new Vector3(0f, 0f, -0.19f), new Vector3(0.065f, 0.065f, 0.04f), Cream);

        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.18f, 0.01f), new Vector3(0.46f, 0.36f, 0.38f), Apricot);
        f.Box(head, new Vector3(0f, 0.09f, 0.25f), new Vector3(0.2f, 0.11f, 0.1f), Cream);
        f.Box(head, new Vector3(0f, 0.13f, 0.31f), new Vector3(0.07f, 0.045f, 0.03f), NoseBlack, shadow: false);
        f.Box(head, new Vector3(-0.015f, 0.145f, 0.327f), new Vector3(0.02f, 0.012f, 0.006f), EyeShine, shadow: false);
        // A little smile under the nose, the tip of her tongue showing.
        f.Box(head, new Vector3(0f, 0.09f, 0.302f), new Vector3(0.012f, 0.04f, 0.006f), NoseBlack, shadow: false);
        f.Box(head, new Vector3(0f, 0.055f, 0.303f), new Vector3(0.035f, 0.025f, 0.006f), Tongue, shadow: false);
        // A cream blaze up the forehead, a darker patch round her left eye.
        f.Box(head, new Vector3(0f, 0.32f, 0.201f), new Vector3(0.08f, 0.07f, 0.01f), Cream, shadow: false);
        f.Box(head, new Vector3(-0.11f, 0.21f, 0.2025f), new Vector3(0.13f, 0.13f, 0.005f), ApricotEar, shadow: false);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * 0.03f, 0.065f, 0.302f), new Vector3(0.05f, 0.012f, 0.006f), NoseBlack,
                new Vector3(0f, 0f, side * 20f), shadow: false);
            // Big eyes, a shine in each, lashes flicking up and out from the top; a blush under each.
            f.Box(head, new Vector3(side * 0.11f, 0.21f, 0.205f), new Vector3(0.08f, 0.09f, 0.02f), NoseBlack, shadow: false);
            f.Box(head, new Vector3(side * 0.11f - 0.017f, 0.228f, 0.216f), new Vector3(0.028f, 0.028f, 0.01f), EyeShine,
                shadow: false);
            f.Box(head, new Vector3(side * 0.11f, 0.26f, 0.21f), new Vector3(0.09f, 0.014f, 0.012f), NoseBlack, shadow: false);
            f.Box(head, new Vector3(side * 0.165f, 0.27f, 0.21f), new Vector3(0.045f, 0.014f, 0.012f), NoseBlack,
                new Vector3(0f, 0f, side * 35f), shadow: false);
            f.Box(head, new Vector3(side * 0.17f, 0.12f, 0.205f), new Vector3(0.06f, 0.035f, 0.01f), Blush, shadow: false);

            var ear = f.Pivot("Ear", head, new Vector3(side * 0.26f, 0.33f, 0f), new Vector3(0f, 0f, side * 12f));
            f.Box(ear, new Vector3(0f, -0.12f, 0f), new Vector3(0.06f, 0.24f, 0.16f), ApricotEar);
            f.Box(ear, new Vector3(0f, -0.235f, 0f), new Vector3(0.065f, 0.03f, 0.165f), EarTip);
        }

        // The bow, at the root of her left ear.
        var bow = f.Pivot("Bow", head, new Vector3(-0.19f, 0.375f, 0.06f));
        f.Box(bow, Vector3.zero, new Vector3(0.05f, 0.05f, 0.05f), BowDeep);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(bow, new Vector3(side * 0.06f, 0f, 0f), new Vector3(0.08f, 0.08f, 0.035f), BowPink,
                new Vector3(0f, 0f, side * 15f));
            f.Box(bow, new Vector3(side * 0.06f, 0f, 0.02f), new Vector3(0.035f, 0.035f, 0.01f), BowDeep,
                new Vector3(0f, 0f, side * 15f), shadow: false);
            f.Box(bow, new Vector3(side * 0.025f, -0.05f, 0.01f), new Vector3(0.025f, 0.06f, 0.02f), BowPink,
                new Vector3(0f, 0f, side * 20f));
        }

        // The headset: a band over the top of the head behind the bow, a cup outside the right ear, the boom from it
        // to the microphone by her mouth.
        f.Box(head, new Vector3(0f, 0.375f, -0.05f), new Vector3(0.52f, 0.03f, 0.06f), Headset);
        f.Box(head, new Vector3(0.3f, 0.29f, -0.05f), new Vector3(0.03f, 0.17f, 0.06f), Headset);
        f.Box(head, new Vector3(0.315f, 0.2f, 0f), new Vector3(0.05f, 0.11f, 0.11f), Headset);
        f.Box(head, new Vector3(0.23f, 0.145f, 0.15f), new Vector3(0.02f, 0.02f, 0.36f), MicGrey, new Vector3(18f, -28f, 0f));
        f.Box(head, new Vector3(0.14f, 0.09f, 0.3f), new Vector3(0.05f, 0.05f, 0.05f), MicGrey);
        f.Box(head, new Vector3(0.14f, 0.09f, 0.3f), new Vector3(0.056f, 0.015f, 0.056f), Headset);
        f.Box(head, new Vector3(-0.3f, 0.29f, -0.05f), new Vector3(0.03f, 0.17f, 0.06f), Headset);
        f.Box(head, new Vector3(-0.315f, 0.2f, 0f), new Vector3(0.05f, 0.11f, 0.11f), Headset);
        for (int side = -1; side <= 1; side += 2)
            f.Box(head, new Vector3(side * 0.342f, 0.2f, 0f), new Vector3(0.006f, 0.06f, 0.06f), BowPink, shadow: false);
        f.Box(head, new Vector3(0.342f, 0.24f, 0.04f), new Vector3(0.006f, 0.02f, 0.02f), OnAir, shadow: false);
    }

    // The wizard, as its card paints it: a puppy, honey yellow with long floppy ears, in a purple pointed hat with a
    // gold band, and a wand in the right paw, slammed down to cast. Muzzle is the glowing tip of the wand.
    static readonly Coat WizardCoat = new Coat
    {
        Fur = new Color(1f, 0.63f, 0.07f), Ear = new Color(1f, 0.44f, 0.035f),
        Face = new Color(1f, 0.82f, 0.54f), Paw = new Color(1f, 0.82f, 0.54f),
    };
    static readonly Color WizardFelt = new Color(0.3f, 0.06f, 0.62f);
    static readonly Color WizardTrim = new Color(1f, 0.62f, 0.08f);
    const float WizardStature = 0.9f;
    const float WizardHead = 1.1f;

    public static void BuildWizard(BlockFigure f)
    {
        MuttBody(f, WizardCoat, WizardStature, 1.2f);
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.18f, 0.01f), new Vector3(0.46f, 0.36f, 0.38f), WizardCoat.Fur);
        Eyes(f, head, 0.115f, 0.215f, 0.205f);
        f.Box(head, new Vector3(0f, 0.09f, 0.25f), new Vector3(0.28f, 0.14f, 0.12f), WizardCoat.Face);
        f.Box(head, new Vector3(0f, 0.14f, 0.32f), new Vector3(0.09f, 0.055f, 0.03f), NoseBlack, shadow: false);
        for (int side = -1; side <= 1; side += 2)
        {
            var ear = f.Pivot("Ear", head, new Vector3(side * 0.25f, 0.33f, -0.01f), new Vector3(0f, 0f, side * 14f));
            f.Box(ear, new Vector3(0f, -0.17f, 0f), new Vector3(0.1f, 0.34f, 0.2f), WizardCoat.Ear);
        }
        head.localScale = Vector3.one * WizardHead;
        // A plain pointed hat: brim, band, crown and a bent tip.
        f.Box(head, new Vector3(0f, 0.38f, 0f), new Vector3(0.6f, 0.04f, 0.52f), WizardFelt);
        f.Box(head, new Vector3(0f, 0.425f, 0f), new Vector3(0.36f, 0.05f, 0.34f), WizardTrim);
        f.Box(head, new Vector3(0f, 0.515f, -0.005f), new Vector3(0.29f, 0.13f, 0.27f), WizardFelt);
        var tip = f.Pivot("HatTip", head, new Vector3(0f, 0.56f, -0.01f), new Vector3(-24f, 0f, 0f));
        f.Box(tip, new Vector3(0f, 0.11f, 0f), new Vector3(0.14f, 0.22f, 0.13f), WizardFelt);
        f.Wand(length: 0.24f);
        f.Holding = BlockFigure.Hold.Cast;
    }

    static readonly Color PotClay = new Color(0.78f, 0.42f, 0.26f);
    static readonly Color PotRim = new Color(0.66f, 0.33f, 0.2f);
    static readonly Color Soil = new Color(0.3f, 0.2f, 0.12f);
    static readonly Color PodGreen = new Color(0.42f, 0.72f, 0.26f);
    static readonly Color PodDark = new Color(0.27f, 0.52f, 0.17f);
    static readonly Color Bore = new Color(0.1f, 0.16f, 0.06f);

    // The pea shooter's dog: the ordinary dog sitting up in a clay pot, legs hidden in the soil and paws on the rim,
    // a ruff of leaves round its neck, a sprout on its head and its snout grown into a green pod with a bore at the
    // end. Muzzle is the mouth of the bore.
    public static void BuildPeaDog(BlockFigure f)
    {
        MuttBody(f);
        f.Box(f.Body, new Vector3(0f, 0.14f, 0f), new Vector3(0.5f, 0.28f, 0.44f), PotClay);
        f.Box(f.Body, new Vector3(0f, 0.3f, 0f), new Vector3(0.58f, 0.07f, 0.52f), PotRim);
        f.Box(f.Body, new Vector3(0f, 0.336f, 0f), new Vector3(0.5f, 0.01f, 0.44f), Soil, shadow: false);

        for (int i = 0; i < 4; i++)
        {
            float yaw = 45f + 90f * i;
            var leaf = f.Pivot("Leaf", f.Torso, new Vector3(0f, f.Neck - 0.02f, 0f), new Vector3(0f, yaw, 0f));
            f.Box(leaf, new Vector3(0f, 0f, 0.2f), new Vector3(0.16f, 0.03f, 0.16f), PodGreen, new Vector3(-15f, 0f, 0f));
        }

        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        f.Box(head, new Vector3(0f, 0.18f, 0.01f), new Vector3(0.46f, 0.36f, 0.38f), BrownFur);
        Eyes(f, head, 0.11f, 0.24f, 0.205f);
        FloppyEars(f, head);

        f.Box(head, new Vector3(0f, 0.12f, 0.28f), new Vector3(0.18f, 0.16f, 0.18f), PodGreen);
        f.Box(head, new Vector3(0f, 0.12f, 0.39f), new Vector3(0.26f, 0.24f, 0.06f), PodDark);
        f.Box(head, new Vector3(0f, 0.12f, 0.421f), new Vector3(0.14f, 0.14f, 0.01f), Bore, shadow: false);
        f.Box(head, new Vector3(0f, 0.215f, 0.34f), new Vector3(0.07f, 0.04f, 0.04f), NoseBlack, shadow: false);
        f.Muzzle = f.Pivot("Muzzle", head, new Vector3(0f, 0.12f, 0.43f));

        var sprout = f.Pivot("Sprout", head, new Vector3(0f, 0.36f, -0.02f), new Vector3(-10f, 0f, 0f));
        f.Box(sprout, new Vector3(0f, 0.05f, 0f), new Vector3(0.03f, 0.1f, 0.03f), PodDark);
        f.Box(sprout, new Vector3(0.05f, 0.1f, 0f), new Vector3(0.1f, 0.02f, 0.06f), PodGreen, new Vector3(0f, 0f, 20f));
    }

    // Thick brows drawn down to the nose.
    static void Brows(BlockFigure f, Transform head, float apart, float height, float face, Color color, float size = 1f)
    {
        for (int side = -1; side <= 1; side += 2)
            f.Box(head, new Vector3(side * apart, height, face), new Vector3(0.115f * size, 0.035f * size, 0.03f), color,
                new Vector3(0f, 0f, side * 14f), shadow: false);
    }

    static void Eyes(BlockFigure f, Transform head, float apart, float height, float face)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(head, new Vector3(side * apart, height, face), new Vector3(0.07f, 0.08f, 0.02f), NoseBlack, shadow: false);
            f.Box(head, new Vector3(side * apart - 0.015f, height + 0.015f, face + 0.011f), new Vector3(0.025f, 0.025f, 0.01f),
                EyeShine, shadow: false);
        }
    }
}
