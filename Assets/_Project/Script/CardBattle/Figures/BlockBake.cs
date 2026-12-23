using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// The code-built figures as Blender models (Docs/art/MODELS.md). A figure's builder still runs and still makes every
// pivot its animation moves; only its boxes (BlockFigure.Cube) come from Resources/Models/<name>.fbx instead, one
// mesh per pivot hung on that pivot, and one more of the boxes that cast a ground shadow, drawn as the shadow only.
// So a model looks exactly as the code builds it and moves exactly as before.
//
// A builder brackets its figure with Begin and End. The editor's dump (DogvsCat/Models/Dump figures, in the gallery's Play mode)
// builds every figure in boxes and End writes them to Tools/Blender/blocks/<name>.json; Tools/Blender/blocks.py turns
// those into the FBX. Without a model the boxes are built as always. A model is what the code built when it was
// dumped: after changing a figure's code, dump and build again.
public static class BlockBake
{
    // Set by the editor's dump: every figure is built in boxes and written out.
    public static bool Dumping;

    sealed class Frame
    {
        public string Name;
        public Transform Root;
        public Color Side;
        public bool FromModel;
        public readonly List<(Renderer cube, bool shadow)> Cubes = new List<(Renderer, bool)>();
    }

    static readonly Stack<Frame> Frames = new Stack<Frame>();
    static readonly Dictionary<string, bool> HasModel = new Dictionary<string, bool>();
    static readonly HashSet<string> DumpedNow = new HashSet<string>();

    // The side colour a figure is built with, or none (a troop's own colours only).
    public static readonly Color NoSide = new Color(-1f, -1f, -1f, -1f);

    // A figure named name starts being built under root; side is the colour its builder paints the side's parts in.
    public static void Begin(string name, Transform root, Color side)
    {
        bool fromModel = !Dumping && name != null && Exists(name);
        Frames.Push(new Frame { Name = name, Root = root, Side = side, FromModel = fromModel });
    }

    // The figure is built: hangs its model's meshes on its pivots and returns it (null when it has none), or, while
    // dumping, writes its boxes out.
    public static FigureModel End()
    {
        var frame = Frames.Pop();
        if (Dumping && frame.Name != null && frame.Cubes.Count > 0) Write(frame);
        if (!frame.FromModel) return null;
        return FigureModel.Attach(frame.Name, frame.Root, frame.Side == NoSide ? Color.white : frame.Side, key => Find(frame.Root, key));
    }

    // Whether a box under parent should not be built: its figure's model brings it.
    public static bool Skip(Transform parent) =>
        Frames.Count > 0 && Frames.Peek().FromModel && parent.IsChildOf(Frames.Peek().Root);

    // A box was built: noted for the dump if it belongs to the figure being built.
    public static void Built(Renderer cube, bool shadow)
    {
        if (!Dumping || Frames.Count == 0) return;
        var frame = Frames.Peek();
        if (cube.transform.IsChildOf(frame.Root)) frame.Cubes.Add((cube, shadow));
    }

    static bool Exists(string name)
    {
        if (!HasModel.TryGetValue(name, out bool has))
            HasModel[name] = has = AssetService.Get<GameObject>(ModelKey.Of(name)) != null;
        return has;
    }

    // ---------- pivots by path ----------
    // A pivot's path from the root: its names joined by '.', each with ~n when it is the n-th (from 0) of its
    // siblings to share its name. Only same-named siblings count, so the boxes ("Cube") and the model's meshes beside
    // a pivot do not change its path.
    public static string Key(Transform t, Transform root)
    {
        var parts = new List<string>();
        for (; t != null && t != root; t = t.parent)
        {
            int n = 0;
            var parent = t.parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var s = parent.GetChild(i);
                if (s == t) break;
                if (s.name == t.name) n++;
            }
            parts.Add(n > 0 ? $"{t.name}~{n}" : t.name);
        }
        parts.Reverse();
        return string.Join(".", parts);
    }

    public static Transform Find(Transform root, string key)
    {
        if (string.IsNullOrEmpty(key)) return root;
        var t = root;
        foreach (var part in key.Split('.'))
        {
            string name = part;
            int n = 0, at = part.LastIndexOf('~');
            if (at > 0 && int.TryParse(part.Substring(at + 1), out n)) name = part.Substring(0, at);
            Transform next = null;
            for (int i = 0, seen = 0; i < t.childCount; i++)
            {
                var c = t.GetChild(i);
                if (c.name != name) continue;
                if (seen++ == n) { next = c; break; }
            }
            if (next == null) return null;
            t = next;
        }
        return t;
    }

    // ---------- the dump ----------
    static void Write(Frame frame)
    {
#if UNITY_EDITOR
        var json = new StringBuilder();
        json.Append("{\"name\":\"").Append(frame.Name).Append("\",\"cubes\":[");
        bool first = true;
        foreach (var (cube, shadow) in frame.Cubes)
        {
            if (cube == null) continue;
            var t = cube.transform;
            var m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);
            // The colour the builder gave, as the C# Color (sRGB).
            var c = BlockFigure.ColorOf(cube.sharedMaterial);
            float shade = frame.Side != NoSide ? ShadeOf(c, frame.Side) : -1f;
            if (!first) json.Append(',');
            first = false;
            json.Append("{\"key\":\"").Append(Key(t.parent, frame.Root)).Append("\",\"s\":").Append(shadow ? "1" : "0").Append(",\"m\":[");
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++)
                json.Append(row + col > 0 ? "," : "").Append(m[row, col].ToString("R", CultureInfo.InvariantCulture));
            json.Append("],\"c\":[");
            // A box in the side's colour, or a darker shade of it, takes whichever side the figure is built for.
            var rgba = shade > 0f ? new[] { shade, shade, shade, 0f } : new[] { c.r, c.g, c.b, 1f };
            for (int i = 0; i < 4; i++) json.Append(i > 0 ? "," : "").Append(rgba[i].ToString("R", CultureInfo.InvariantCulture));
            json.Append("]}");
        }
        json.Append("]}");

        string text = json.ToString();
        string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Tools", "Blender", "blocks"));
        System.IO.Directory.CreateDirectory(folder);
        string path = System.IO.Path.Combine(folder, frame.Name + ".json");
        if (DumpedNow.Contains(frame.Name))
        {
            if (System.IO.File.ReadAllText(path) != text)
                Debug.LogWarning($"[BlockBake] '{frame.Name}' was built twice with different boxes; kept the first. Give the variants their own names.");
            return;
        }
        DumpedNow.Add(frame.Name);
        System.IO.File.WriteAllText(path, text);
#endif
    }

    // Starts a dump: figures built from now are written out, each name once.
    public static void StartDump()
    {
        Dumping = true;
        DumpedNow.Clear();
        Frames.Clear();
    }

    public static int StopDump()
    {
        Dumping = false;
        return DumpedNow.Count;
    }

    // k when c is the side colour times k (0 < k <= 1), else -1.
    static float ShadeOf(Color c, Color side)
    {
        if (side.r <= 0f || side.g <= 0f || side.b <= 0f) return -1f;
        float k = c.r / side.r;
        if (k <= 0f || k > 1.0001f) return -1f;
        return Mathf.Abs(c.g - side.g * k) < 1e-3f && Mathf.Abs(c.b - side.b * k) < 1e-3f ? Mathf.Min(k, 1f) : -1f;
    }
}
