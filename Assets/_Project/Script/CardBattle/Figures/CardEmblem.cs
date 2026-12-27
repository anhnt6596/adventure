using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The picture of a card that puts nothing of its own on the field: a small still life in boxes, built facing the
// portrait camera (it looks along +z) for CardPortrait to shoot. Each answers nothing; the shot frames all it built.
public static class CardEmblem
{
    static readonly Color Gold = BattleColors.Of(ResourceKind.Gold);
    static readonly Color GoldLight = new Color(1f, 0.93f, 0.55f);
    static readonly Color GoldDark = new Color(0.8f, 0.55f, 0.12f);
    static readonly Color Wood = new Color(0.62f, 0.44f, 0.27f);
    static readonly Color WoodDark = new Color(0.42f, 0.28f, 0.16f);
    static readonly Color Feather = new Color(0.96f, 0.96f, 0.94f);
    static readonly Color Venom = new Color(0.45f, 0.9f, 0.25f);
    static readonly Color VenomDark = new Color(0.22f, 0.6f, 0.15f);
    static readonly Color Stone = new Color(0.66f, 0.65f, 0.68f);
    static readonly Color StoneDark = new Color(0.5f, 0.49f, 0.53f);
    static readonly Color Doorway = new Color(0.15f, 0.1f, 0.08f);
    static readonly Color Steel = new Color(0.72f, 0.76f, 0.82f);
    static readonly Color SteelDark = new Color(0.45f, 0.49f, 0.56f);
    static readonly Color Fur = new Color(0.86f, 0.66f, 0.42f);
    static readonly Color Ear = new Color(0.48f, 0.3f, 0.16f);
    static readonly Color Cream = new Color(0.97f, 0.94f, 0.86f);
    static readonly Color Black = new Color(0.08f, 0.07f, 0.07f);
    static readonly Color Wind = new Color(0.9f, 0.97f, 1f);
    static readonly Color WindBlue = new Color(0.62f, 0.85f, 0.98f);
    static readonly Color Leaf = new Color(0.45f, 0.75f, 0.3f);
    static readonly Color Target = new Color(0.9f, 0.15f, 0.12f);

    // Stacks of gold coins, the tallest in the middle, one more coin stood on its edge in front.
    public static void Coins(Transform stage)
    {
        int[] heights = { 3, 5, 2 };
        for (int s = 0; s < heights.Length; s++)
            for (int i = 0; i < heights[s]; i++)
                Coin(stage, new Vector3((s - 1) * 0.36f, 0.04f + i * 0.075f, (s == 1 ? 0.12f : 0f) + (i % 2) * 0.01f),
                    new Vector3(0f, 20f * i + s * 30f, 0f));
        Coin(stage, new Vector3(0.12f, 0.2f, -0.32f), new Vector3(-80f, 0f, 15f));
    }

    // A bone far too big to throw, tilted across the card.
    public static void GiantBone(Transform stage)
    {
        var bone = Pivot(stage, Vector3.zero, new Vector3(0f, 0f, -40f));
        bone.localScale = Vector3.one * 3f;
        BoneProp.Build(bone, Vector3.zero, (p, c, s, col) => Box(p, c, s, col));
    }

    // Gold coins tumbling down from above, for a chest that falls from the sky.
    public static void FallingCoins(Transform stage, float above)
    {
        Coin(stage, new Vector3(-0.3f, above, 0.05f), new Vector3(-60f, 10f, 25f));
        Coin(stage, new Vector3(0.28f, above + 0.2f, -0.05f), new Vector3(-70f, -20f, -30f));
        Coin(stage, new Vector3(0f, above + 0.38f, 0.1f), new Vector3(-50f, 40f, 10f));
    }

    // A crossbow bolt with its head dipped in poison: a green tip dripping, green bubbles over it.
    public static void PoisonBolt(Transform stage)
    {
        var bolt = Pivot(stage, Vector3.zero, new Vector3(0f, 0f, 35f));
        Box(bolt, Vector3.zero, new Vector3(0.9f, 0.05f, 0.05f), Wood);
        Box(bolt, new Vector3(0.47f, 0f, 0f), new Vector3(0.08f, 0.08f, 0.08f), WoodDark);
        Box(bolt, new Vector3(0.56f, 0f, 0f), new Vector3(0.13f, 0.13f, 0.06f), Venom, new Vector3(0f, 0f, 45f));
        Box(bolt, new Vector3(0.62f, 0f, 0f), new Vector3(0.07f, 0.07f, 0.065f), VenomDark, new Vector3(0f, 0f, 45f));
        for (int side = -1; side <= 1; side += 2)
        {
            Box(bolt, new Vector3(-0.38f, side * 0.06f, 0f), new Vector3(0.18f, 0.08f, 0.015f), Feather,
                new Vector3(0f, 0f, side * -12f));
            Box(bolt, new Vector3(-0.38f, 0f, side * 0.06f), new Vector3(0.18f, 0.015f, 0.08f), Feather);
        }
        // Drips falling straight down from the tip, and bubbles rising.
        Vector3 tip = bolt.TransformPoint(new Vector3(0.56f, 0f, 0f)) - stage.position;
        Box(stage, tip + new Vector3(0f, -0.13f, 0f), new Vector3(0.04f, 0.07f, 0.04f), Venom);
        Box(stage, tip + new Vector3(0.02f, -0.26f, 0f), new Vector3(0.035f, 0.05f, 0.035f), Venom);
        Box(stage, tip + new Vector3(-0.06f, 0.2f, 0f), new Vector3(0.06f, 0.06f, 0.06f), Venom, new Vector3(0f, 0f, 45f));
        Box(stage, tip + new Vector3(0.08f, 0.32f, 0f), new Vector3(0.04f, 0.04f, 0.04f), VenomDark, new Vector3(0f, 0f, 45f));
    }

    // A stone gate standing open, a dark doorway inside, for the troops a base calls out.
    public static void Gate(Transform stage)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Box(stage, new Vector3(side * 0.62f, 0.45f, 0.35f), new Vector3(0.28f, 0.9f, 0.3f), Stone);
            Box(stage, new Vector3(side * 0.62f, 0.95f, 0.35f), new Vector3(0.34f, 0.1f, 0.36f), StoneDark);
        }
        Box(stage, new Vector3(0f, 0.85f, 0.35f), new Vector3(1f, 0.2f, 0.3f), Stone);
        for (int i = -1; i <= 1; i++)
            Box(stage, new Vector3(i * 0.4f, 1.02f, 0.35f), new Vector3(0.16f, 0.14f, 0.3f), StoneDark);
        Box(stage, new Vector3(0f, 0.375f, 0.45f), new Vector3(0.96f, 0.75f, 0.1f), Doorway);
    }

    // A crenellated stone parapet across the front, for a guard standing behind it.
    public static void Parapet(Transform stage, Color side)
    {
        Box(stage, new Vector3(0f, 0.2f, -0.28f), new Vector3(0.9f, 0.4f, 0.16f), Stone);
        Box(stage, new Vector3(0f, 0.06f, -0.37f), new Vector3(0.9f, 0.04f, 0.01f), side, shadow: false);
        for (int i = -1; i <= 1; i++)
            Box(stage, new Vector3(i * 0.33f, 0.47f, -0.28f), new Vector3(0.18f, 0.14f, 0.16f), StoneDark);
    }

    // A dog's head with a steel helmet held up over it in both paws, about to go on.
    public static void Helmet(Transform stage)
    {
        var head = Pivot(stage, Vector3.zero, new Vector3(0f, 180f, 0f));
        Box(head, new Vector3(0f, 0.18f, 0.01f), new Vector3(0.46f, 0.36f, 0.38f), Fur);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(head, new Vector3(side * 0.11f, 0.21f, 0.205f), new Vector3(0.07f, 0.08f, 0.02f), Black);
            Box(head, new Vector3(side * 0.11f - 0.015f, 0.226f, 0.216f), new Vector3(0.025f, 0.025f, 0.01f), Color.white);
            var ear = Pivot(head, new Vector3(side * 0.26f, 0.33f, 0f), new Vector3(0f, 0f, side * 12f));
            Box(ear, new Vector3(0f, -0.12f, 0f), new Vector3(0.06f, 0.24f, 0.16f), Ear);
        }
        Box(head, new Vector3(0f, 0.09f, 0.26f), new Vector3(0.22f, 0.13f, 0.14f), Cream);
        Box(head, new Vector3(0f, 0.135f, 0.335f), new Vector3(0.08f, 0.05f, 0.03f), Black);

        // The helmet, lifted clear of the head: a dome with a crest, a rim round its foot, a guard down the nose.
        var helmet = Pivot(stage, new Vector3(0f, 0.6f, 0f), new Vector3(0f, 0f, -6f));
        Box(helmet, Vector3.zero, new Vector3(0.52f, 0.16f, 0.44f), Steel);
        Box(helmet, new Vector3(0f, 0.11f, 0f), new Vector3(0.4f, 0.08f, 0.34f), Steel);
        Box(helmet, new Vector3(0f, 0.19f, 0f), new Vector3(0.06f, 0.1f, 0.38f), SteelDark);
        Box(helmet, new Vector3(0f, -0.085f, 0f), new Vector3(0.56f, 0.03f, 0.48f), SteelDark);
        Box(helmet, new Vector3(0f, -0.15f, -0.225f), new Vector3(0.06f, 0.12f, 0.03f), SteelDark);
        // Both paws under its rim, the arms reaching up past the ears.
        for (int side = -1; side <= 1; side += 2)
        {
            Box(stage, new Vector3(side * 0.37f, 0.27f, -0.02f), new Vector3(0.11f, 0.36f, 0.13f), Fur,
                new Vector3(0f, 0f, side * 10f));
            Box(stage, new Vector3(side * 0.33f, 0.5f, -0.02f), new Vector3(0.12f, 0.1f, 0.14f), Cream);
        }
    }

    // A black shell dropping nose first onto a red ring on the ground, streaks above it where it fell through.
    public static void Shell(Transform stage)
    {
        const int Count = 16;
        for (int i = 0; i < Count; i++)
        {
            float a = i * Mathf.PI * 2f / Count;
            Box(stage, new Vector3(Mathf.Cos(a) * 0.42f, 0.01f, Mathf.Sin(a) * 0.42f), new Vector3(0.09f, 0.02f, 0.18f),
                Target, new Vector3(0f, -a * Mathf.Rad2Deg, 0f));
        }
        Box(stage, new Vector3(0f, 0.01f, 0f), new Vector3(0.14f, 0.02f, 0.14f), Target);
        for (int i = 0; i < 2; i++)
            Box(stage, new Vector3(0f, 0.01f, 0f), new Vector3(0.6f, 0.015f, 0.04f), Target, new Vector3(0f, i * 90f, 0f));

        var shell = Pivot(stage, new Vector3(0f, 0.75f, 0f), new Vector3(0f, 0f, 8f));
        Box(shell, Vector3.zero, new Vector3(0.24f, 0.36f, 0.24f), Black);
        Box(shell, new Vector3(0f, -0.22f, 0f), new Vector3(0.18f, 0.1f, 0.18f), Black);
        Box(shell, new Vector3(0f, -0.3f, 0f), new Vector3(0.1f, 0.07f, 0.1f), Black);
        Box(shell, new Vector3(0f, 0.1f, 0f), new Vector3(0.25f, 0.04f, 0.25f), SteelDark);
        Box(shell, new Vector3(-0.06f, -0.02f, -0.121f), new Vector3(0.04f, 0.2f, 0.01f), SteelDark);
        for (int i = 0; i < 2; i++)
            Box(shell, new Vector3(0f, 0.26f, 0f), new Vector3(0.34f, 0.14f, 0.03f), SteelDark, new Vector3(0f, 45f + i * 90f, 0f));
        for (int i = -1; i <= 1; i++)
            Box(stage, new Vector3(i * 0.12f + 0.06f, 1.25f + Mathf.Abs(i) * 0.08f, 0f), new Vector3(0.03f, 0.3f - Mathf.Abs(i) * 0.1f, 0.03f),
                Wind, new Vector3(0f, 0f, 8f));
    }

    // Gusts of wind curling round, a leaf caught in them.
    public static void Gust(Transform stage)
    {
        Swirl(stage, new Vector3(-0.15f, 0.55f, 0f), 0.3f, Wind);
        Swirl(stage, new Vector3(0.25f, 0.2f, 0f), 0.22f, WindBlue);
        for (int i = 0; i < 6; i++)
            Box(stage, new Vector3(-0.65f + i * 0.1f, 0.05f, 0f), new Vector3(0.09f, 0.035f, 0.035f), Wind);
        Box(stage, new Vector3(0.45f, 0.6f, -0.05f), new Vector3(0.12f, 0.02f, 0.07f), Leaf, new Vector3(20f, 30f, 40f));
        Box(stage, new Vector3(-0.5f, 0.25f, -0.05f), new Vector3(0.1f, 0.02f, 0.06f), Leaf, new Vector3(-30f, 10f, -25f));
    }

    // A stream of small boxes curling in toward its centre, a long tail streaming off to the left.
    static void Swirl(Transform stage, Vector3 center, float radius, Color color)
    {
        const int Bits = 16;
        for (int i = 0; i < Bits; i++)
        {
            float k = i / (float)(Bits - 1);
            float a = Mathf.PI * (0.5f + 1.7f * k);
            float r = radius * (1f - 0.6f * k);
            var at = center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            Box(stage, at, new Vector3(0.08f, 0.045f, 0.045f) * (1f - 0.4f * k), color,
                new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f));
        }
        for (int i = 1; i <= 4; i++)
            Box(stage, center + new Vector3(-i * 0.09f, radius, 0f), new Vector3(0.08f, 0.045f, 0.045f), color);
    }

    // The lucky wheel as it stands on the home island (island.js, landmark 'wheel'), its numbers and colours, a fifth as big; its face to the camera.
    public static void LuckyWheel(Transform stage)
    {
        Color red = Hex(0xf45434), gold = Hex(0xffbc32), blue = Hex(0x267cea), cream = Hex(0xffedc0), navy = Hex(0x203f74), wood = Hex(0x98502d);
        const float up = 3.35f;
        var whole = Pivot(stage, Vector3.zero, Vector3.zero);
        whole.localScale = Vector3.one * .2f;

        var stand = new BlockMesh("Wheel stand");
        stand.Add(new Vector3(0f, .2f, 0f), new Vector3(4.7f, .4f, 2.15f), Quaternion.identity, wood);
        stand.Add(new Vector3(0f, 2f, .56f), new Vector3(.77f, 3.2f, .5f), Quaternion.identity, red);
        stand.Apply();
        Show(whole, stand.Mesh);

        var disc = Pivot(whole, new Vector3(0f, up, 0f), Vector3.zero);
        disc.gameObject.AddComponent<LuckyDisc>();
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        var colors = new List<Color>();
        var triangles = new List<int>();
        void Quad(Color color, Vector3 normal, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int first = points.Count;
            points.AddRange(new[] { a, b, c, d });
            bool turned = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f;   // clockwise from outside, as Unity draws them
            for (int i = 0; i < 4; i++) { normals.Add(normal); colors.Add(color); }
            foreach (int i in turned ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) triangles.Add(first + i);
        }
        const int parts = 16;
        const float hub = .32f, face = 2.34f, rim = 2.72f, thin = .195f, thick = .29f;
        for (int i = 0; i < parts; i++)
        {
            float from = i * 2f * Mathf.PI / parts, to = (i + 1) * 2f * Mathf.PI / parts, half = (from + to) / 2f;
            Vector3 At(float angle, float radius, float z) => new Vector3(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius, z);
            var color = (i % 4) switch { 0 => red, 1 => gold, 2 => blue, _ => cream };
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 ahead = Vector3.forward * side;
                Quad(color, ahead, At(from, hub, side * thin), At(from, face, side * thin), At(to, face, side * thin), At(to, hub, side * thin));
                Quad(gold, ahead, At(from, face, side * thick), At(from, rim, side * thick), At(to, rim, side * thick), At(to, face, side * thick));
                Quad(gold, -At(half, 1f, 0f), At(from, face, side * thin), At(from, face, side * thick), At(to, face, side * thick), At(to, face, side * thin));
            }
            Quad(gold, At(half, 1f, 0f), At(from, rim, -thick), At(from, rim, thick), At(to, rim, thick), At(to, rim, -thick));
        }
        var ring = new Mesh { name = "Wheel" };
        ring.SetVertices(points);
        ring.SetNormals(normals);
        ring.SetColors(colors);
        ring.SetTriangles(triangles, 0);
        FlatMesh.Weld(ring);
        Show(disc, ring);
        var middle = new BlockMesh("Wheel hub");
        middle.Add(Vector3.zero, new Vector3(1.16f, 1.16f, .84f), Quaternion.Euler(0f, 0f, 45f), navy);
        middle.Add(new Vector3(0f, 0f, -.54f), new Vector3(.72f, .72f, .28f), Quaternion.identity, gold);
        middle.Apply();
        Show(disc, middle.Mesh);

        static Color Hex(int rgb) => ((Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255)).linear;
        static void Show(Transform on, Mesh mesh)
        {
            var part = Pivot(on, Vector3.zero, Vector3.zero).gameObject;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = AssetService.Get<Material>("Look/FigureNoShadows");
            part.AddComponent<OwnMesh>();
        }
    }

    // One coin: a rounded gold disc in boxes, a lighter face on top, a mark struck in it.
    static void Coin(Transform parent, Vector3 at, Vector3 euler)
    {
        var coin = Pivot(parent, at, euler);
        Box(coin, Vector3.zero, new Vector3(0.32f, 0.06f, 0.32f), GoldDark);
        Box(coin, Vector3.zero, new Vector3(0.38f, 0.06f, 0.22f), GoldDark);
        Box(coin, Vector3.zero, new Vector3(0.22f, 0.06f, 0.38f), GoldDark);
        Box(coin, new Vector3(0f, 0.005f, 0f), new Vector3(0.28f, 0.06f, 0.28f), Gold);
        Box(coin, new Vector3(0f, 0.01f, 0f), new Vector3(0.2f, 0.06f, 0.2f), GoldLight);
        Box(coin, new Vector3(0f, 0.015f, 0f), new Vector3(0.05f, 0.06f, 0.12f), GoldDark);
    }

    static Transform Pivot(Transform parent, Vector3 at, Vector3 euler)
    {
        var t = new GameObject("Part") { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(euler);
        return t;
    }

    static void Box(Transform parent, Vector3 center, Vector3 size, Color color, Vector3 euler = default,
                    bool shadow = false) =>
        BlockFigure.Cube(parent, center, size, color, euler, shadow);
}

// The part of the lucky wheel that turns: off fast, and running down.
public sealed class LuckyDisc : MonoBehaviour
{
    const float Seconds = 2.8f, Turns = 4f;

    public IEnumerator Spin()
    {
        float from = transform.localEulerAngles.z, far = -360f * Turns - Random.Range(0f, 360f);
        for (float t = 0f; t < Seconds; t += Time.unscaledDeltaTime)
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, from + far * (1f - Mathf.Pow(1f - t / Seconds, 3f)));
            yield return null;
        }
    }
}

// A mesh made for this one alone goes with it.
public sealed class OwnMesh : MonoBehaviour
{
    void OnDestroy()
    {
        if (TryGetComponent(out MeshFilter filter)) Destroy(filter.sharedMesh);
    }
}
