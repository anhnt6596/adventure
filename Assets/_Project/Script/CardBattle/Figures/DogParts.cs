using UnityEngine;

// What the ship's and the court's dogs share: the colours they are dressed in, and the parts of a dog that differ
// between them only in colour and size.
static class DogParts
{
    internal static readonly Color Black = new Color(0.02f, 0.018f, 0.02f), Shine = new Color(1f, 1f, 1f);
    internal static readonly Color White = new Color(0.9f, 0.88f, 0.82f), Cream = new Color(1f, 0.82f, 0.58f);
    internal static readonly Color Red = new Color(0.72f, 0.05f, 0.035f), RedDark = new Color(0.42f, 0.025f, 0.02f);
    internal static readonly Color Brass = new Color(0.9f, 0.52f, 0.1f), Leather = new Color(0.25f, 0.1f, 0.035f);
    internal static readonly Color Paper = new Color(0.93f, 0.76f, 0.46f), PaperDark = new Color(0.66f, 0.43f, 0.19f);
    internal static readonly Color Mouth = new Color(0.36f, 0.03f, 0.04f), Tongue = new Color(0.89f, 0.091f, 0.13f);
    internal static readonly Color Glass = new Color(0.11f, 0.58f, 0.87f), Navy = new Color(0.025f, 0.06f, 0.18f);

    internal static void B(BlockFigure f, Transform on, float x, float y, float z, float w, float h, float d, Color c,
                  float rx = 0f, float ry = 0f, float rz = 0f) =>
        f.Box(on, new Vector3(x, y, z), new Vector3(w, h, d), c, new Vector3(rx, ry, rz), shadow: Mathf.Min(w, Mathf.Min(h, d)) > 0.025f);

    // A painted box: its sides, front and back, top, and its bottom if that is ever seen.
    internal static BlockFigure.AtlasFaces Around(string sides, string front, string back, string top, string bottom = null) =>
        new BlockFigure.AtlasFaces { px = sides, nx = sides, pz = front, nz = back, py = top, ny = bottom };

    internal static readonly int[] Sides = { -1, 1 };

    internal static Transform Head(BlockFigure f, Color fur)
    {
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        B(f, head, 0f, 0.18f, 0.01f, 0.46f, 0.36f, 0.38f, fur);
        return head;
    }

    internal static void Eye(BlockFigure f, Transform head, int side, float y = 0.2f, float w = 0.08f, float h = 0.1f, Color? iris = null)
    {
        B(f, head, side * 0.115f, y, 0.205f, w, h, 0.02f, iris ?? Black);
        if (iris != null) B(f, head, side * 0.11f, y, 0.217f, w * 0.5f, h * 0.7f, 0.01f, Black);
        B(f, head, side * 0.115f - 0.016f, y + h * 0.22f, 0.224f, 0.026f, 0.026f, 0.008f, Shine);
    }

    // The muzzle, wide open: calling out.
    internal static void Calling(BlockFigure f, Transform head, Color fur)
    {
        B(f, head, 0f, 0.115f, 0.25f, 0.22f, 0.09f, 0.11f, fur);
        B(f, head, 0f, 0.145f, 0.31f, 0.08f, 0.05f, 0.03f, Black);
        B(f, head, 0f, 0.035f, 0.225f, 0.15f, 0.06f, 0.06f, Mouth);
        B(f, head, 0f, 0.012f, 0.245f, 0.09f, 0.02f, 0.07f, Tongue);
        B(f, head, 0f, -0.01f, 0.24f, 0.17f, 0.036f, 0.095f, fur);
    }

    internal static void Floppy(BlockFigure f, Transform head, int side, Color c, float length = 0.24f)
    {
        var ear = f.Pivot("Ear", head, new Vector3(side * 0.26f, 0.33f, 0f), new Vector3(0f, 0f, side * 12f));
        B(f, ear, 0f, -length / 2f, 0f, 0.06f, length, 0.16f, c);
    }

    // A head in a hood, a cloth over the muzzle and nothing of the face but the eyes.
    internal static Transform Hooded(BlockFigure f, Color fur, Color hood, Color mask, Color eyes, float ears = 0.2f)
    {
        var head = Head(f, fur);
        B(f, head, 0f, 0.31f, -0.01f, 0.53f, 0.16f, 0.45f, hood);
        B(f, head, 0f, 0.16f, -0.14f, 0.51f, 0.3f, 0.214f, hood);
        B(f, head, 0f, 0.42f, -0.07f, 0.34f, 0.08f, 0.3f, hood);
        B(f, head, 0f, 0.37f, -0.27f, 0.17f, 0.15f, 0.12f, hood, rx: 20f);   // its point, fallen back
        B(f, head, 0f, 0.07f, 0.03f, 0.485f, 0.17f, 0.375f, mask);
        B(f, head, 0f, 0.075f, 0.255f, 0.22f, 0.13f, 0.12f, mask);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.115f, 0.195f, 0.206f, 0.115f, 0.05f, 0.02f, eyes, rz: s * 14f);
            B(f, head, s * 0.29f, 0.24f - ears * 0.5f, 0.05f, 0.055f, ears, 0.15f, fur, rz: s * 12f);
        }
        return head;
    }

    internal static void Tail(BlockFigure f, Color fur, Color tip)
    {
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.08f, -0.13f), new Vector3(40f, 0f, 0f));
        B(f, f.Tail, 0f, 0f, -0.1f, 0.06f, 0.06f, 0.2f, fur);
        B(f, f.Tail, 0f, 0f, -0.2f, 0.074f, 0.074f, 0.045f, tip);
    }

    // Both paws brought together in front, on something held.
    internal static void BothPaws(BlockFigure f, float pitch, float inward)
    {
        f.ArmL.localRotation = Quaternion.Euler(pitch, inward, 0f);
        f.ArmR.localRotation = Quaternion.Euler(pitch, -inward, 0f);
    }
}
