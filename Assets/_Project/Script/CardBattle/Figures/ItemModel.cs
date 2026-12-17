using UnityEngine;

// The gear items as little models in boxes, for their icons (CardPortrait.ItemIcon) and the gallery: each a shape
// that reads on its own at a glance, about one unit across, its face toward -z where the camera looks from.
public static class ItemModel
{
    static readonly Color BoneColor = new Color(0.96f, 0.93f, 0.84f);
    static readonly Color BoneShade = new Color(0.84f, 0.79f, 0.68f);
    static readonly Color Biscuit = new Color(0.78f, 0.52f, 0.28f);
    static readonly Color BiscuitDark = new Color(0.58f, 0.36f, 0.18f);
    static readonly Color Tennis = new Color(0.82f, 0.95f, 0.25f);
    static readonly Color White = new Color(0.97f, 0.97f, 0.95f);
    static readonly Color Pink = new Color(1f, 0.62f, 0.72f);
    static readonly Color PinkDark = new Color(0.82f, 0.42f, 0.52f);
    static readonly Color Red = new Color(0.85f, 0.18f, 0.16f);
    static readonly Color RedDark = new Color(0.58f, 0.1f, 0.1f);
    static readonly Color Blue = new Color(0.2f, 0.45f, 0.9f);
    static readonly Color BlueDark = new Color(0.12f, 0.26f, 0.6f);
    static readonly Color Sky = new Color(0.55f, 0.85f, 1f);
    static readonly Color Yellow = new Color(1f, 0.84f, 0.15f);
    static readonly Color YellowDark = new Color(0.82f, 0.62f, 0.08f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.22f);
    static readonly Color GoldLight = new Color(1f, 0.93f, 0.55f);
    static readonly Color GoldDark = new Color(0.78f, 0.52f, 0.1f);
    static readonly Color Bronze = new Color(0.8f, 0.5f, 0.25f);
    static readonly Color BronzeDark = new Color(0.55f, 0.32f, 0.14f);
    static readonly Color Wood = new Color(0.66f, 0.46f, 0.27f);
    static readonly Color WoodLight = new Color(0.82f, 0.64f, 0.4f);
    static readonly Color WoodDark = new Color(0.42f, 0.27f, 0.15f);
    static readonly Color Leaf = new Color(0.4f, 0.75f, 0.3f);
    static readonly Color Leather = new Color(0.55f, 0.32f, 0.17f);
    static readonly Color LeatherDark = new Color(0.36f, 0.2f, 0.1f);
    static readonly Color Steel = new Color(0.74f, 0.77f, 0.83f);
    static readonly Color SteelLight = new Color(0.92f, 0.94f, 0.97f);
    static readonly Color SteelDark = new Color(0.44f, 0.47f, 0.54f);
    static readonly Color Black = new Color(0.1f, 0.09f, 0.09f);
    static readonly Color Paper = new Color(0.95f, 0.88f, 0.68f);
    static readonly Color PaperDark = new Color(0.78f, 0.66f, 0.44f);
    static readonly Color Purple = new Color(0.5f, 0.25f, 0.75f);
    static readonly Color PurpleDark = new Color(0.32f, 0.14f, 0.5f);
    static readonly Color Violet = new Color(0.78f, 0.55f, 1f);
    static readonly Color Cyan = new Color(0.45f, 0.95f, 1f);
    static readonly Color Meat = new Color(0.78f, 0.32f, 0.24f);
    static readonly Color MeatDark = new Color(0.55f, 0.2f, 0.15f);
    static readonly Color Green = new Color(0.25f, 0.7f, 0.35f);

    // What builds the item's model on a stage; null for an id it has no model for.
    public static System.Action<Transform> For(string id)
    {
        switch (id)
        {
            case "bone": return s => Bone(s, BoneColor, BoneShade, 1f);
            case "ball": return s => Ball(s);
            case "slipper": return s => Slipper(s);
            case "bowl": return s => Bowl(s);
            case "biscuit": return s => Treat(s);
            case "bell": return s => Bell(s);
            case "leash": return s => Leash(s);
            case "stick": return s => Stick(s);
            case "frisbee": return s => Frisbee(s);
            case "goggles": return s => Goggles(s);
            case "boots": return s => Boots(s);
            case "whistle": return s => Whistle(s);
            case "torch": return s => Torch(s);
            case "compass": return s => Compass(s);
            case "sausage": return s => Sausage(s);
            case "cap": return s => Cap(s);
            case "shield": return s => WoodShield(s);
            case "helmet": return s => IronHelmet(s);
            case "gloves": return s => Gloves(s);
            case "sword": return s => Sword(s, WoodLight, Wood, WoodDark, WoodDark, Wood);
            case "potion": return s => Potion(s);
            case "map": return s => Map(s);
            case "key": return s => Key(s);
            case "horn": return s => Horn(s);
            case "goldbone": return s => GoldBone(s);
            case "crown": return s => Crown(s);
            case "cup": return s => Cup(s);
            case "medal": return s => Medal(s);
            case "dragonshield": return s => DragonShield(s);
            case "gem": return s => Gem(s);
            case "silversword": return s => Sword(s, SteelLight, Steel, Gold, Blue, Cyan);
            case "spellbook": return s => Book(s);
            default: return null;
        }
    }

    // A bone tilted across: a shaft and two knuckles at each end.
    static Transform Bone(Transform stage, Color color, Color shade, float scale)
    {
        var bone = Pivot(stage, Vector3.zero, new Vector3(0f, 0f, 30f));
        bone.localScale = Vector3.one * scale;
        Box(bone, Vector3.zero, new Vector3(0.62f, 0.13f, 0.13f), color);
        for (int end = -1; end <= 1; end += 2)
            for (int k = -1; k <= 1; k += 2)
            {
                Box(bone, new Vector3(end * 0.36f, k * 0.08f, 0f), new Vector3(0.17f, 0.17f, 0.17f), color);
                Box(bone, new Vector3(end * 0.4f, k * 0.08f, -0.06f), new Vector3(0.08f, 0.1f, 0.06f), shade);
            }
        return bone;
    }

    static void Ball(Transform stage)
    {
        Round(stage, Vector3.zero, 0.6f, Tennis);
        // The seam curling round it.
        for (int side = -1; side <= 1; side += 2)
        {
            Box(stage, new Vector3(side * 0.12f, 0f, -0.3f), new Vector3(0.04f, 0.34f, 0.04f), White);
            Box(stage, new Vector3(side * 0.2f, side * 0.18f, -0.27f), new Vector3(0.16f, 0.04f, 0.04f), White);
            Box(stage, new Vector3(-side * 0.04f, side * 0.2f, -0.29f), new Vector3(0.18f, 0.04f, 0.04f), White);
        }
    }

    // A fluffy slipper, its toe chewed ragged.
    static void Slipper(Transform stage)
    {
        var s = Pivot(stage, Vector3.zero, new Vector3(-25f, 30f, 0f));
        Box(s, new Vector3(0f, -0.08f, 0f), new Vector3(0.38f, 0.07f, 0.85f), PinkDark);
        Box(s, new Vector3(0f, 0.02f, -0.16f), new Vector3(0.4f, 0.16f, 0.42f), Pink);
        Box(s, new Vector3(0f, 0.1f, -0.06f), new Vector3(0.34f, 0.06f, 0.12f), White);
        Box(s, new Vector3(0f, -0.02f, 0.26f), new Vector3(0.36f, 0.06f, 0.3f), Pink);
        for (int i = 0; i < 4; i++)
            Box(s, new Vector3(-0.15f + i * 0.1f, 0.05f, -0.39f + (i % 2) * 0.04f), new Vector3(0.05f, 0.07f, 0.05f), White,
                new Vector3(0f, i * 25f, 30f));
        Box(s, new Vector3(0.1f, 0.11f, -0.3f), new Vector3(0.1f, 0.03f, 0.08f), PinkDark);
    }

    // A red bowl heaped with kibble, a bone painted on its side.
    static void Bowl(Transform stage)
    {
        Box(stage, new Vector3(0f, -0.12f, 0f), new Vector3(0.62f, 0.06f, 0.62f), RedDark);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(stage, new Vector3(side * 0.36f, 0.02f, 0f), new Vector3(0.08f, 0.26f, 0.8f), Red, new Vector3(0f, 0f, side * 15f));
            Box(stage, new Vector3(0f, 0.02f, side * 0.36f), new Vector3(0.8f, 0.26f, 0.08f), Red, new Vector3(-side * 15f, 0f, 0f));
        }
        for (int i = 0; i < 9; i++)
            Box(stage, new Vector3(((i % 3) - 1) * 0.16f, 0.13f + (i == 4 ? 0.06f : 0f), (i / 3 - 1) * 0.16f),
                new Vector3(0.12f, 0.1f, 0.12f), i % 2 == 0 ? Biscuit : BiscuitDark, new Vector3(0f, i * 20f, 0f));
        var mark = Pivot(stage, new Vector3(0f, 0.02f, -0.42f), new Vector3(-15f, 0f, 0f));
        Box(mark, Vector3.zero, new Vector3(0.2f, 0.05f, 0.02f), White);
        for (int end = -1; end <= 1; end += 2)
            Box(mark, new Vector3(end * 0.11f, 0f, 0f), new Vector3(0.05f, 0.1f, 0.02f), White);
    }

    // A bone-shaped biscuit, baked brown, dotted.
    static void Treat(Transform stage)
    {
        var bone = Bone(stage, Biscuit, BiscuitDark, 1f);
        bone.localScale = new Vector3(1f, 1f, 0.5f);
        for (int i = -1; i <= 1; i++)
            Box(bone, new Vector3(i * 0.16f, 0f, -0.07f), new Vector3(0.04f, 0.04f, 0.02f), BiscuitDark);
    }

    static void Bell(Transform stage)
    {
        float[] widths = { 0.24f, 0.36f, 0.46f, 0.6f };
        for (int i = 0; i < widths.Length; i++)
            Box(stage, new Vector3(0f, 0.2f - i * 0.13f, 0f), new Vector3(widths[i], 0.14f, widths[i]), i == 3 ? GoldDark : Gold);
        Box(stage, new Vector3(0f, -0.15f, -0.31f), new Vector3(0.3f, 0.04f, 0.02f), Black);
        Box(stage, new Vector3(0f, -0.2f, 0f), new Vector3(0.12f, 0.12f, 0.12f), GoldDark);
        Box(stage, new Vector3(-0.08f, 0.12f, -0.19f), new Vector3(0.06f, 0.14f, 0.02f), GoldLight);
        Ring(stage, new Vector3(0f, 0.36f, 0f), 0.16f, 0.04f, GoldDark);
        // A red ribbon tied above it.
        for (int side = -1; side <= 1; side += 2)
            Box(stage, new Vector3(side * 0.14f, 0.32f, -0.04f), new Vector3(0.2f, 0.1f, 0.04f), Red, new Vector3(0f, 0f, side * 20f));
        Box(stage, new Vector3(0f, 0.32f, -0.06f), new Vector3(0.08f, 0.08f, 0.05f), RedDark);
    }

    // A loop of handle, the lead hanging from it in a curve, a steel clip at its end.
    static void Leash(Transform stage)
    {
        Ring(stage, new Vector3(-0.2f, 0.3f, 0f), 0.34f, 0.07f, Red);
        Vector3 prev = new Vector3(-0.2f, 0.12f, 0f);
        for (int i = 1; i <= 6; i++)
        {
            float u = i / 6f;
            var at = new Vector3(-0.2f + u * 0.55f, 0.12f - Mathf.Sin(u * Mathf.PI) * 0.45f + u * 0.05f, 0f);
            Link(stage, prev, at, 0.07f, i % 2 == 0 ? Red : RedDark);
            prev = at;
        }
        Box(stage, prev + new Vector3(0.04f, 0.06f, 0f), new Vector3(0.08f, 0.16f, 0.08f), Steel);
        Ring(stage, prev + new Vector3(0.04f, 0.2f, 0f), 0.12f, 0.03f, SteelDark);
    }

    static void Stick(Transform stage)
    {
        var s = Pivot(stage, Vector3.zero, new Vector3(0f, 0f, 25f));
        Box(s, Vector3.zero, new Vector3(1f, 0.1f, 0.1f), Wood);
        Box(s, new Vector3(-0.2f, 0f, -0.051f), new Vector3(0.3f, 0.03f, 0.01f), WoodDark);
        Box(s, new Vector3(0.52f, 0f, 0f), new Vector3(0.05f, 0.08f, 0.08f), WoodLight);
        var twig = Pivot(s, new Vector3(0.12f, 0.04f, 0f), new Vector3(0f, 0f, 45f));
        Box(twig, new Vector3(0.14f, 0f, 0f), new Vector3(0.28f, 0.06f, 0.06f), Wood);
        Box(twig, new Vector3(0.3f, 0.04f, 0f), new Vector3(0.14f, 0.08f, 0.03f), Leaf, new Vector3(0f, 0f, 30f));
        Box(s, new Vector3(-0.3f, 0.07f, 0f), new Vector3(0.12f, 0.07f, 0.03f), Leaf, new Vector3(0f, 0f, -20f));
    }

    // A flying disc, tipped toward the camera, a ring raised round its rim.
    static void Frisbee(Transform stage)
    {
        var d = Pivot(stage, Vector3.zero, new Vector3(-55f, 0f, 12f));
        Round(d, Vector3.zero, 0.9f, Blue, 0.08f);
        Round(d, new Vector3(0f, 0.02f, 0f), 0.62f, Sky, 0.08f);
        Round(d, new Vector3(0f, 0.04f, 0f), 0.46f, Blue, 0.08f);
        Box(d, new Vector3(0f, 0.08f, 0f), new Vector3(0.2f, 0.02f, 0.06f), White);
    }

    static void Goggles(Transform stage)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Ring(stage, new Vector3(side * 0.22f, 0f, 0f), 0.36f, 0.07f, BlueDark, flat: false);
            Box(stage, new Vector3(side * 0.22f, 0f, 0f), new Vector3(0.24f, 0.24f, 0.04f), Sky);
            Box(stage, new Vector3(side * 0.22f - 0.06f, 0.06f, -0.025f), new Vector3(0.05f, 0.08f, 0.01f), White);
            // The strap, round behind.
            Box(stage, new Vector3(side * 0.48f, 0f, 0.12f), new Vector3(0.18f, 0.1f, 0.04f), Black, new Vector3(0f, side * 50f, 0f));
        }
        Box(stage, new Vector3(0f, 0.02f, 0f), new Vector3(0.1f, 0.05f, 0.05f), BlueDark);
        Box(stage, new Vector3(0f, 0f, 0.3f), new Vector3(0.7f, 0.1f, 0.04f), Black);
    }

    // A pair of yellow rain boots, one standing, one leaning on it.
    static void Boots(Transform stage)
    {
        for (int i = 0; i < 2; i++)
        {
            var b = Pivot(stage, new Vector3(i == 0 ? -0.18f : 0.2f, 0f, i * 0.12f), new Vector3(0f, -70f, i == 0 ? 0f : -10f));
            Box(b, new Vector3(0f, 0.12f, 0f), new Vector3(0.22f, 0.5f, 0.22f), Yellow);
            Box(b, new Vector3(0f, -0.16f, -0.1f), new Vector3(0.23f, 0.12f, 0.44f), Yellow);
            Box(b, new Vector3(0f, -0.24f, -0.1f), new Vector3(0.24f, 0.04f, 0.46f), Black);
            Box(b, new Vector3(0f, 0.38f, 0f), new Vector3(0.25f, 0.04f, 0.25f), YellowDark);
        }
    }

    static void Whistle(Transform stage)
    {
        var w = Pivot(stage, Vector3.zero, new Vector3(0f, 25f, -10f));
        Box(w, Vector3.zero, new Vector3(0.36f, 0.26f, 0.26f), Steel);
        Box(w, new Vector3(0.04f, 0.04f, -0.135f), new Vector3(0.2f, 0.06f, 0.01f), SteelLight);
        Box(w, new Vector3(-0.28f, 0.07f, 0f), new Vector3(0.28f, 0.1f, 0.18f), Steel);
        Box(w, new Vector3(-0.08f, 0.135f, 0f), new Vector3(0.08f, 0.02f, 0.14f), Black);
        Ring(w, new Vector3(0.2f, 0.1f, 0f), 0.12f, 0.03f, SteelDark);
        for (int i = 0; i < 4; i++)
            Box(stage, new Vector3(0.32f + i * 0.06f, -0.15f - i * 0.1f, 0f), new Vector3(0.05f, 0.12f, 0.05f), Red,
                new Vector3(0f, 0f, 20f));
    }

    // A flashlight pointing up and away, its beam a pale wedge.
    static void Torch(Transform stage)
    {
        var t = Pivot(stage, new Vector3(-0.15f, -0.15f, 0f), new Vector3(0f, 0f, -45f));
        Box(t, new Vector3(0f, 0f, 0f), new Vector3(0.14f, 0.5f, 0.14f), Black);
        Box(t, new Vector3(0f, 0.05f, -0.075f), new Vector3(0.05f, 0.08f, 0.02f), Red);
        Box(t, new Vector3(0f, 0.3f, 0f), new Vector3(0.22f, 0.14f, 0.22f), SteelDark);
        Box(t, new Vector3(0f, 0.375f, 0f), new Vector3(0.18f, 0.02f, 0.18f), GoldLight);
        for (int i = 0; i < 3; i++)
            Box(t, new Vector3(0f, 0.5f + i * 0.14f, 0f), new Vector3(0.2f + i * 0.08f, 0.12f, 0.04f), new Color(1f, 0.97f, 0.7f));
    }

    // A brass compass standing up, its needle red to the north.
    static void Compass(Transform stage)
    {
        var c = Pivot(stage, Vector3.zero, new Vector3(-90f, 0f, 0f));
        Round(c, Vector3.zero, 0.72f, Bronze, 0.1f);
        Round(c, new Vector3(0f, 0.02f, 0f), 0.56f, Paper, 0.1f);
        var needle = Pivot(c, new Vector3(0f, 0.06f, 0f), new Vector3(0f, 30f, 0f));
        Box(needle, new Vector3(0f, 0f, 0.12f), new Vector3(0.06f, 0.02f, 0.24f), Red);
        Box(needle, new Vector3(0f, 0f, -0.12f), new Vector3(0.06f, 0.02f, 0.24f), SteelDark);
        Box(c, new Vector3(0f, 0.08f, 0f), new Vector3(0.05f, 0.02f, 0.05f), GoldDark);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f;
            Box(c, new Vector3(Mathf.Cos(a) * 0.22f, 0.06f, Mathf.Sin(a) * 0.22f), new Vector3(0.03f, 0.01f, 0.03f), BronzeDark);
        }
        Ring(stage, new Vector3(0f, 0.42f, 0f), 0.12f, 0.035f, BronzeDark);
    }

    // A sausage bent in a curve, tied off at each end.
    static void Sausage(Transform stage)
    {
        const int Count = 6;
        for (int i = 0; i < Count; i++)
        {
            float a = Mathf.Lerp(-60f, 60f, i / (Count - 1f)) * Mathf.Deg2Rad;
            Box(stage, new Vector3(Mathf.Sin(a) * 0.45f, Mathf.Cos(a) * 0.3f - 0.15f, 0f), new Vector3(0.2f, 0.2f, 0.2f), Meat,
                new Vector3(0f, 0f, -a * Mathf.Rad2Deg));
            Box(stage, new Vector3(Mathf.Sin(a) * 0.45f, Mathf.Cos(a) * 0.3f - 0.1f, -0.09f), new Vector3(0.08f, 0.03f, 0.03f),
                new Color(1f, 0.6f, 0.5f), new Vector3(0f, 0f, -a * Mathf.Rad2Deg));
        }
        for (int side = -1; side <= 1; side += 2)
            Box(stage, new Vector3(side * 0.47f, -0.11f, 0f), new Vector3(0.06f, 0.08f, 0.06f), MeatDark,
                new Vector3(0f, 0f, -side * 60f));
    }

    // A baseball cap, peak to the camera's left.
    static void Cap(Transform stage)
    {
        var c = Pivot(stage, Vector3.zero, new Vector3(0f, 40f, 0f));
        Box(c, Vector3.zero, new Vector3(0.6f, 0.26f, 0.6f), Blue);
        Box(c, new Vector3(0f, 0.17f, 0f), new Vector3(0.44f, 0.1f, 0.44f), Blue);
        Box(c, new Vector3(0f, 0.24f, 0f), new Vector3(0.08f, 0.04f, 0.08f), White);
        Box(c, new Vector3(0f, -0.11f, -0.46f), new Vector3(0.52f, 0.04f, 0.36f), BlueDark);
        Box(c, new Vector3(0f, 0.04f, -0.305f), new Vector3(0.16f, 0.14f, 0.01f), White);
        Box(c, new Vector3(0f, -0.12f, 0f), new Vector3(0.62f, 0.02f, 0.62f), BlueDark);
    }

    // A round wooden shield, planks and an iron rim and boss.
    static void WoodShield(Transform stage)
    {
        var s = Pivot(stage, Vector3.zero, new Vector3(-90f, 0f, 0f));
        Round(s, Vector3.zero, 0.92f, SteelDark, 0.06f);
        Round(s, new Vector3(0f, -0.01f, 0f), 0.82f, Wood, 0.08f);
        for (int i = -2; i <= 2; i++)
            Box(s, new Vector3(i * 0.16f, -0.05f, 0f), new Vector3(0.012f, 0.01f, 0.74f - Mathf.Abs(i) * 0.12f), WoodDark);
        Round(s, new Vector3(0f, -0.07f, 0f), 0.24f, Steel, 0.08f);
        Box(s, new Vector3(0f, -0.11f, 0f), new Vector3(0.08f, 0.02f, 0.08f), SteelLight);
    }

    // An iron helmet with a nose guard and cheek plates.
    static void IronHelmet(Transform stage)
    {
        Box(stage, Vector3.zero, new Vector3(0.62f, 0.3f, 0.56f), Steel);
        Box(stage, new Vector3(0f, 0.2f, 0f), new Vector3(0.48f, 0.14f, 0.44f), Steel);
        Box(stage, new Vector3(0f, 0.3f, 0f), new Vector3(0.08f, 0.1f, 0.5f), SteelDark);
        Box(stage, new Vector3(0f, -0.14f, 0f), new Vector3(0.66f, 0.04f, 0.6f), SteelDark);
        Box(stage, new Vector3(0f, -0.25f, -0.29f), new Vector3(0.07f, 0.24f, 0.04f), SteelDark);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(stage, new Vector3(side * 0.27f, -0.25f, -0.12f), new Vector3(0.06f, 0.24f, 0.26f), Steel);
            for (int i = -1; i <= 1; i++)
                Box(stage, new Vector3(i * 0.15f, -0.14f, -0.31f), new Vector3(0.04f, 0.04f, 0.02f), SteelLight);
        }
        Box(stage, new Vector3(-0.15f, 0.08f, -0.281f), new Vector3(0.08f, 0.16f, 0.01f), SteelLight);
    }

    // A pair of leather gloves, one over the other, fingers spread.
    static void Gloves(Transform stage)
    {
        for (int i = 0; i < 2; i++)
        {
            var g = Pivot(stage, new Vector3(i == 0 ? -0.15f : 0.15f, i * 0.05f, i * -0.05f), new Vector3(0f, 0f, i == 0 ? 15f : -15f));
            var color = i == 0 ? LeatherDark : Leather;
            Box(g, Vector3.zero, new Vector3(0.32f, 0.3f, 0.12f), color);
            for (int f = 0; f < 4; f++)
                Box(g, new Vector3(-0.115f + f * 0.077f, 0.24f - Mathf.Abs(f - 1.5f) * 0.03f, 0f), new Vector3(0.065f, 0.2f, 0.1f), color);
            Box(g, new Vector3((i == 0 ? 1f : -1f) * 0.2f, 0.06f, 0f), new Vector3(0.08f, 0.18f, 0.1f), color,
                new Vector3(0f, 0f, (i == 0 ? -1f : 1f) * 35f));
            Box(g, new Vector3(0f, -0.2f, 0f), new Vector3(0.36f, 0.12f, 0.14f), i == 0 ? Leather : LeatherDark);
        }
    }

    // A sword pointing up and right: blade, crossguard, grip, pommel.
    static void Sword(Transform stage, Color blade, Color bladeShade, Color guard, Color grip, Color pommel)
    {
        var s = Pivot(stage, Vector3.zero, new Vector3(0f, 0f, -40f));
        Box(s, new Vector3(0f, 0.18f, 0f), new Vector3(0.14f, 0.74f, 0.05f), blade);
        Box(s, new Vector3(0.035f, 0.18f, -0.026f), new Vector3(0.03f, 0.7f, 0.01f), bladeShade);
        Box(s, new Vector3(0f, 0.6f, 0f), new Vector3(0.09f, 0.1f, 0.05f), blade, new Vector3(0f, 0f, 45f));
        Box(s, new Vector3(0f, -0.22f, 0f), new Vector3(0.4f, 0.07f, 0.1f), guard);
        Box(s, new Vector3(0f, -0.36f, 0f), new Vector3(0.08f, 0.22f, 0.08f), grip);
        Box(s, new Vector3(0f, -0.5f, 0f), new Vector3(0.12f, 0.1f, 0.12f), pommel);
    }

    // A round flask of red potion, a cork in its neck.
    static void Potion(Transform stage)
    {
        Round(stage, new Vector3(0f, -0.12f, 0f), 0.56f, new Color(0.85f, 0.95f, 1f), 0.5f, flat: false);
        Round(stage, new Vector3(0f, -0.16f, 0f), 0.5f, Red, 0.4f, flat: false);
        Box(stage, new Vector3(0f, 0.07f, -0.2f), new Vector3(0.5f, 0.02f, 0.1f), new Color(1f, 0.45f, 0.4f));
        Box(stage, new Vector3(-0.14f, 0f, -0.25f), new Vector3(0.06f, 0.16f, 0.02f), White);
        Box(stage, new Vector3(0f, 0.22f, 0f), new Vector3(0.16f, 0.2f, 0.16f), new Color(0.85f, 0.95f, 1f));
        Box(stage, new Vector3(0f, 0.36f, 0f), new Vector3(0.14f, 0.1f, 0.14f), Wood);
        Box(stage, new Vector3(0f, 0.18f, 0f), new Vector3(0.2f, 0.04f, 0.2f), GoldDark);
    }

    // An unrolled map, its ends curled, a dotted path to a red cross.
    static void Map(Transform stage)
    {
        var m = Pivot(stage, Vector3.zero, new Vector3(-70f, 0f, 8f));
        Box(m, Vector3.zero, new Vector3(0.84f, 0.02f, 0.6f), Paper);
        for (int side = -1; side <= 1; side += 2)
            Box(m, new Vector3(side * 0.44f, 0.04f, 0f), new Vector3(0.1f, 0.1f, 0.64f), PaperDark);
        Vector3[] path = { new Vector3(-0.3f, 0f, -0.18f), new Vector3(-0.18f, 0f, -0.05f), new Vector3(-0.05f, 0f, -0.12f),
            new Vector3(0.06f, 0f, 0.02f), new Vector3(0.12f, 0f, 0.12f) };
        foreach (var p in path) Box(m, p + Vector3.up * 0.015f, new Vector3(0.04f, 0.01f, 0.04f), BronzeDark);
        Box(m, new Vector3(0.24f, 0.015f, 0.14f), new Vector3(0.18f, 0.01f, 0.05f), Red, new Vector3(0f, 45f, 0f));
        Box(m, new Vector3(0.24f, 0.015f, 0.14f), new Vector3(0.18f, 0.01f, 0.05f), Red, new Vector3(0f, -45f, 0f));
        Box(m, new Vector3(-0.22f, 0.015f, 0.16f), new Vector3(0.14f, 0.01f, 0.1f), Green);
    }

    // An old key: a ring of a bow, a long shaft, teeth at its end.
    static void Key(Transform stage)
    {
        var k = Pivot(stage, Vector3.zero, new Vector3(0f, 0f, -35f));
        Ring(k, new Vector3(-0.32f, 0f, 0f), 0.34f, 0.08f, Bronze, flat: false);
        Box(k, new Vector3(0.12f, 0f, 0f), new Vector3(0.6f, 0.08f, 0.08f), Bronze);
        Box(k, new Vector3(0.33f, -0.09f, 0f), new Vector3(0.07f, 0.12f, 0.07f), BronzeDark);
        Box(k, new Vector3(0.22f, -0.07f, 0f), new Vector3(0.06f, 0.08f, 0.07f), BronzeDark);
        Box(k, new Vector3(-0.1f, 0f, 0f), new Vector3(0.06f, 0.12f, 0.1f), BronzeDark);
    }

    // A hunting horn curling up, widening to its bell, gold bands on it.
    static void Horn(Transform stage)
    {
        const int Count = 8;
        for (int i = 0; i < Count; i++)
        {
            float u = i / (Count - 1f);
            float a = Mathf.Lerp(200f, 20f, u) * Mathf.Deg2Rad;
            float size = Mathf.Lerp(0.07f, 0.24f, u * u);
            Box(stage, new Vector3(Mathf.Cos(a) * 0.36f, Mathf.Sin(a) * 0.3f, 0f), Vector3.one * size,
                i == 3 || i == Count - 1 ? Gold : WoodLight, new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f));
        }
        Box(stage, new Vector3(0.36f, 0.13f, 0f), new Vector3(0.3f, 0.06f, 0.3f), GoldDark, new Vector3(0f, 0f, 20f));
        Box(stage, new Vector3(0f, -0.08f, 0.02f), new Vector3(0.6f, 0.04f, 0.03f), Leather, new Vector3(0f, 0f, 8f));
    }

    static void GoldBone(Transform stage)
    {
        Bone(stage, Gold, GoldDark, 1f);
        Sparkle(stage, new Vector3(-0.3f, 0.32f, -0.1f), 0.16f);
        Sparkle(stage, new Vector3(0.38f, -0.12f, -0.1f), 0.12f);
    }

    static void Crown(Transform stage)
    {
        var c = Pivot(stage, Vector3.zero, new Vector3(0f, 20f, 0f));
        for (int side = -1; side <= 1; side += 2)
        {
            Box(c, new Vector3(0f, 0f, side * 0.26f), new Vector3(0.6f, 0.22f, 0.06f), Gold);
            Box(c, new Vector3(side * 0.27f, 0f, 0f), new Vector3(0.06f, 0.22f, 0.58f), Gold);
        }
        for (int i = -1; i <= 1; i++)
        {
            Box(c, new Vector3(i * 0.22f, 0.18f + (i == 0 ? 0.04f : 0f), -0.26f), new Vector3(0.1f, 0.16f, 0.06f), Gold, new Vector3(0f, 0f, 45f));
            Box(c, new Vector3(i * 0.22f, 0.28f + (i == 0 ? 0.04f : 0f), -0.26f), new Vector3(0.06f, 0.06f, 0.06f), GoldLight);
            Box(c, new Vector3(i * 0.18f, 0f, -0.295f), new Vector3(0.08f, 0.08f, 0.02f), i == 0 ? Red : Blue);
            Box(c, new Vector3(i * 0.22f, 0.18f, 0.26f), new Vector3(0.1f, 0.16f, 0.06f), GoldDark, new Vector3(0f, 0f, 45f));
        }
        Box(c, new Vector3(0f, -0.1f, 0f), new Vector3(0.62f, 0.04f, 0.62f), GoldDark);
    }

    // A trophy: a wide bowl with two handles on a stem and a stepped base.
    static void Cup(Transform stage)
    {
        Box(stage, new Vector3(0f, -0.42f, 0f), new Vector3(0.44f, 0.08f, 0.3f), GoldDark);
        Box(stage, new Vector3(0f, -0.34f, 0f), new Vector3(0.3f, 0.08f, 0.22f), Gold);
        Box(stage, new Vector3(0f, -0.2f, 0f), new Vector3(0.08f, 0.22f, 0.08f), Gold);
        Box(stage, new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0.22f, 0.26f), Gold);
        Box(stage, new Vector3(0f, 0.2f, 0f), new Vector3(0.48f, 0.18f, 0.36f), Gold);
        Box(stage, new Vector3(0f, 0.3f, 0f), new Vector3(0.52f, 0.03f, 0.4f), GoldLight);
        Box(stage, new Vector3(-0.12f, 0.14f, -0.185f), new Vector3(0.06f, 0.16f, 0.01f), GoldLight);
        for (int side = -1; side <= 1; side += 2)
            Ring(stage, new Vector3(side * 0.31f, 0.14f, 0f), 0.2f, 0.05f, GoldDark, flat: false);
        Box(stage, new Vector3(0f, -0.34f, -0.115f), new Vector3(0.16f, 0.04f, 0.01f), Black);
    }

    // A gold medal hanging from a two-colour ribbon, a star on its face.
    static void Medal(Transform stage)
    {
        for (int side = -1; side <= 1; side += 2)
            Box(stage, new Vector3(side * 0.1f, 0.25f, 0.02f), new Vector3(0.16f, 0.44f, 0.03f), side < 0 ? Red : Blue,
                new Vector3(0f, 0f, side * 22f));
        var m = Pivot(stage, new Vector3(0f, -0.15f, 0f), new Vector3(-90f, 0f, 0f));
        Round(m, Vector3.zero, 0.46f, GoldDark, 0.07f);
        Round(m, new Vector3(0f, -0.01f, 0f), 0.38f, Gold, 0.07f);
        for (int i = 0; i < 5; i++)
            Box(m, new Vector3(0f, -0.05f, 0f), new Vector3(0.04f, 0.02f, 0.24f), GoldLight, new Vector3(0f, i * 72f, 0f));
    }

    // A tall shield narrowing to a point, red, a gold dragon's wings and head across it.
    static void DragonShield(Transform stage)
    {
        float[] widths = { 0.7f, 0.7f, 0.66f, 0.56f, 0.42f, 0.24f };
        for (int i = 0; i < widths.Length; i++)
        {
            float y = 0.35f - i * 0.15f;
            Box(stage, new Vector3(0f, y, 0.02f), new Vector3(widths[i] + 0.08f, 0.16f, 0.06f), GoldDark);
            Box(stage, new Vector3(0f, y, 0f), new Vector3(widths[i], 0.16f, 0.07f), Red);
        }
        // The dragon: a head with horns, wings swept out, a tail down the point.
        Box(stage, new Vector3(0f, 0.22f, -0.04f), new Vector3(0.12f, 0.14f, 0.02f), Gold);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(stage, new Vector3(side * 0.05f, 0.32f, -0.04f), new Vector3(0.03f, 0.08f, 0.02f), Gold, new Vector3(0f, 0f, -side * 25f));
            Box(stage, new Vector3(side * 0.16f, 0.12f, -0.04f), new Vector3(0.22f, 0.05f, 0.02f), Gold, new Vector3(0f, 0f, side * 30f));
            Box(stage, new Vector3(side * 0.17f, 0.04f, -0.04f), new Vector3(0.18f, 0.04f, 0.02f), Gold, new Vector3(0f, 0f, side * 15f));
        }
        Box(stage, new Vector3(0f, 0.04f, -0.04f), new Vector3(0.08f, 0.22f, 0.02f), Gold);
        Box(stage, new Vector3(0.03f, -0.18f, -0.04f), new Vector3(0.04f, 0.22f, 0.02f), Gold, new Vector3(0f, 0f, 15f));
        Box(stage, new Vector3(0f, 0.22f, -0.052f), new Vector3(0.03f, 0.03f, 0.01f), Red);
    }

    // A crystal standing on its point, its facets in two tones, light sparking off it.
    static void Gem(Transform stage)
    {
        var g = Pivot(stage, Vector3.zero, new Vector3(0f, 45f, 0f));
        float[] widths = { 0.12f, 0.3f, 0.44f, 0.5f, 0.38f, 0.2f };
        for (int i = 0; i < widths.Length; i++)
            Box(g, new Vector3(0f, -0.34f + i * 0.13f, 0f), new Vector3(widths[i], 0.13f, widths[i]), i % 2 == 0 ? Cyan : Violet);
        Box(g, new Vector3(0f, 0.33f, 0f), new Vector3(0.1f, 0.06f, 0.1f), White);
        Sparkle(stage, new Vector3(-0.32f, 0.3f, -0.1f), 0.16f);
        Sparkle(stage, new Vector3(0.3f, -0.1f, -0.1f), 0.11f);
    }

    // A thick book, purple bound, gold at its corners and a star on its cover.
    static void Book(Transform stage)
    {
        var b = Pivot(stage, Vector3.zero, new Vector3(-20f, 25f, 8f));
        Box(b, Vector3.zero, new Vector3(0.6f, 0.76f, 0.22f), Purple);
        Box(b, new Vector3(0.025f, 0f, 0f), new Vector3(0.58f, 0.72f, 0.16f), Paper);
        Box(b, new Vector3(-0.3f, 0f, 0f), new Vector3(0.06f, 0.78f, 0.24f), PurpleDark);
        Box(b, new Vector3(0f, 0f, -0.112f), new Vector3(0.6f, 0.76f, 0.01f), Purple);
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                Box(b, new Vector3(x * 0.27f, y * 0.35f, -0.115f), new Vector3(0.08f, 0.08f, 0.02f), Gold);
        for (int i = 0; i < 2; i++)
            Box(b, new Vector3(0f, 0.02f, -0.12f), new Vector3(0.26f, 0.07f, 0.01f), GoldLight, new Vector3(0f, 0f, i * 90f + 45f));
        Box(b, new Vector3(0f, 0.02f, -0.125f), new Vector3(0.1f, 0.1f, 0.01f), Cyan, new Vector3(0f, 0f, 45f));
        Box(b, new Vector3(0.3f, 0f, -0.05f), new Vector3(0.04f, 0.12f, 0.14f), Gold);
    }

    // A rounded disc in boxes: two crossed slabs and a square between, flat on its xz plane (or standing in xy).
    static void Round(Transform parent, Vector3 at, float size, Color color, float thick = 0f, bool flat = true)
    {
        if (thick <= 0f) thick = size;
        Vector3 Slab(float a, float b) => flat ? new Vector3(a, thick, b) : new Vector3(a, b, thick);
        Box(parent, at, Slab(size, size * 0.62f), color);
        Box(parent, at, Slab(size * 0.62f, size), color);
        Box(parent, at, Slab(size * 0.88f, size * 0.88f), color);
        if (!flat || thick < size) return;
        // A ball: rounded in its third direction too.
        Box(parent, at, new Vector3(size * 0.62f, size, size * 0.62f), color);
        Box(parent, at, new Vector3(size * 0.88f, size * 0.88f, size * 0.62f), color);
    }

    // A square ring standing in the xy plane (flat: lying in xz), its bars bar thick.
    static void Ring(Transform parent, Vector3 at, float size, float bar, Color color, bool flat = false)
    {
        float h = (size - bar) * 0.5f;
        for (int side = -1; side <= 1; side += 2)
        {
            Box(parent, at + new Vector3(side * h, 0f, 0f), flat ? new Vector3(bar, bar, size) : new Vector3(bar, size, bar), color);
            Box(parent, at + (flat ? new Vector3(0f, 0f, side * h) : new Vector3(0f, side * h, 0f)), new Vector3(size, bar, bar), color);
        }
    }

    // A bar from a to b in the xy plane.
    static void Link(Transform parent, Vector3 a, Vector3 b, float bar, Color color)
    {
        Vector3 d = b - a;
        Box(parent, (a + b) * 0.5f, new Vector3(d.magnitude + bar, bar, bar), color,
            new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
    }

    static void Sparkle(Transform parent, Vector3 at, float size)
    {
        Box(parent, at, new Vector3(size, size * 0.25f, 0.02f), White);
        Box(parent, at, new Vector3(size * 0.25f, size, 0.02f), White);
    }

    static Transform Pivot(Transform parent, Vector3 at, Vector3 euler)
    {
        var t = new GameObject("Part") { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(euler);
        return t;
    }

    static void Box(Transform parent, Vector3 center, Vector3 size, Color color, Vector3 euler = default) =>
        BlockFigure.Cube(parent, center, size, color, euler, false);
}
