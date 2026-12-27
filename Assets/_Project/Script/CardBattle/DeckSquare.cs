using System.Collections.Generic;
using UnityEngine;

// A square of the deck, seen only while a troop is held: a see-through rounded tile laid on the planks. Those of the row the
// troop's kind does best in are a step brighter; the one a drop would go to is solid gold and breathes.
public sealed class DeckSquare : MonoBehaviour
{
    public enum Look { Open, Best, Aimed }

    const float Side = 0.88f, Corner = 0.2f;              // shares of the square
    const float Lift = 0.04f;                             // clear of the deck's plank lines
    const float Small = 1.1f, Big = 1.18f, Breath = 0.5f; // the aimed one's sizes, and seconds from one to the other
    const int Arc = 7;                                    // corners cut into so many

    // rim and glow: how wide, as shares of the square.
    static readonly (Color fill, Color edge, float rim, Color glow, float reach)[] Looks =
    {
        (Tint(0xfff6d8, 0.19f), Tint(0xfff6d8, 0.56f), 0.04f, default, 0f),
        (Tint(0xfff3c8, 0.46f), Tint(0xfffae6, 1f), 0.04f, Tint(0xffedaa, 0.3f), 0.1f),
        (Tint(0xffb80f, 0.94f), Tint(0xfff0b0, 1f), 0.07f, Tint(0xffb80f, 0.75f), 0.34f),
    };
    static readonly Dictionary<Look, Mesh> Meshes = new();

    MeshFilter _shape;
    Look _look;
    float _side;

    public static DeckSquare Create(Transform parent, float side)
    {
        var go = new GameObject("DeckSquare") { layer = BattleVisual.Layer };
        go.transform.SetParent(parent, false);
        var square = go.AddComponent<DeckSquare>();
        square._side = side;
        square._shape = go.AddComponent<MeshFilter>();
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = BattleVisual.LineMaterial;   // flat vertex colours
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.sortingOrder = 5;
        return square;
    }

    public void Show(Vector3 at, Look look)
    {
        gameObject.SetActive(true);
        transform.position = at + Vector3.up * Lift;
        _look = look;
        _shape.sharedMesh = MeshOf(look);
        Size();
    }

    public void Hide() => gameObject.SetActive(false);

    void Update() => Size();

    // On the real clock: a guide may have the world stand still while the player finds the place.
    void Size()
    {
        float size = _look == Look.Aimed ? Mathf.Lerp(Small, Big, Mathf.SmoothStep(0f, 1f, Mathf.PingPong(Time.unscaledTime / Breath, 1f))) : 1f;
        transform.localScale = Vector3.one * (_side * size);
    }

    static Color Tint(int rgb, float alpha) =>
        new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)Mathf.RoundToInt(alpha * 255f));

    static Mesh MeshOf(Look look)
    {
        if (Meshes.TryGetValue(look, out var mesh) && mesh != null) return mesh;
        var (fill, edge, rim, glow, reach) = Looks[(int)look];
        var points = new List<Vector3>();
        var colors = new List<Color>();
        var faces = new List<int>();

        // A rounded outline, so far out from the tile's own edge. Answers where its points begin.
        int Ring(float outward, Color color)
        {
            int first = points.Count;
            float straight = Side / 2f - Corner, round = Corner + outward;
            for (int corner = 0; corner < 4; corner++)
                for (int i = 0; i <= Arc; i++)
                {
                    float turn = (corner + i / (float)Arc) * Mathf.PI / 2f;
                    float x = corner is 0 or 3 ? straight : -straight, z = corner < 2 ? straight : -straight;
                    points.Add(new Vector3(x + round * Mathf.Cos(turn), 0f, z + round * Mathf.Sin(turn)));
                    colors.Add(color.linear);
                }
            return first;
        }
        const int Round = 4 * (Arc + 1);
        void Band(int inner, int outer)
        {
            for (int i = 0; i < Round; i++)
            {
                int next = (i + 1) % Round;
                faces.AddRange(new[] { inner + i, outer + next, outer + i, inner + i, inner + next, outer + next });
            }
        }

        int body = Ring(-rim, fill);
        points.Add(Vector3.zero);
        colors.Add(fill.linear);
        for (int i = 0; i < Round; i++) faces.AddRange(new[] { points.Count - 1, body + (i + 1) % Round, body + i });
        Band(Ring(-rim, edge), Ring(0f, edge));
        if (reach > 0f)
        {
            Color half = glow, none = glow;
            half.a *= 0.3f;
            none.a = 0f;
            int middle = Ring(reach * 0.4f, half);
            Band(Ring(0f, glow), middle);
            Band(middle, Ring(reach, none));
        }

        mesh = new Mesh { name = "Deck square " + look, hideFlags = HideFlags.DontSave };
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateBounds();
        return Meshes[look] = mesh;
    }
}
