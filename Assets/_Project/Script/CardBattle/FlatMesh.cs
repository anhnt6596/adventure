using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Joins the corners a flat-faced mesh holds once per face, only to give each face its own normal: a block needs 8
// vertices, not 24. A joined corner's one normal holds those of its two or three faces, which stand square to each other
// (Pack), and is longer than any plain one, by which GameLit.hlsl knows it: the lit pass takes the face's normal from the
// pixel, the shadow pass unpacks the faces' own for its bias. So only a mesh drawn by the Game/ shaders, or by one that
// reads no normals, may be joined. Left as they are: corners whose colour or picture place differs, faces not square to
// each other, and every face whose stored normal is not its own (rounded shading, a sheet lit alike on both sides).
// Not for a skinned mesh: skinning may bring its normals back to length 1.
public static class FlatMesh
{
    const float Same = 1e-6f;       // squared, between two normals held to be one
    const float Square = 1e-3f;     // how near 0 two normals must meet to stand square
    const float Flat = 0.9999f;     // a stored normal this near its face's is the face's

    // Any way no block is likely to lean; GameLit.hlsl's GameJoinFrom is the same.
    static readonly Vector3 From = new(0.3713907f, 0.5570860f, 0.7427814f);

    // Two or three normals square to each other as one: it points along their sum, and the rest is in its length. From 2 to
    // 3: three normals, the part above 2 being how far they stand turned round it, of the third of a turn that brings them
    // onto each other; from 4 to 5: two, of half a turn. GameLit.hlsl's GameShadowInset unpacks it.
    public static Vector3 Pack(Vector3 a, Vector3 b, Vector3? c = null)
    {
        Vector3 way = (a + b + (c ?? Vector3.zero)).normalized, across = Vector3.Cross(way, From).normalized, along = Vector3.Cross(way, across);
        float turn = Mathf.Atan2(Vector3.Dot(a, along), Vector3.Dot(a, across)) / (2f * Mathf.PI);
        return way * (c.HasValue ? 2f + Mathf.Repeat(turn * 3f, 1f) : 4f + Mathf.Repeat(turn * 2f, 1f));
    }

    readonly struct Corner : IEquatable<Corner>
    {
        readonly int _x, _y, _z;
        readonly Color _colour;
        readonly Vector2 _uv;

        public Corner(Vector3 at, Color colour, Vector2 uv)
        {
            // To a ten-thousandth; the odd offset keeps round numbers off the edge between two steps.
            _x = Mathf.FloorToInt(at.x * 10000f + 0.37f);
            _y = Mathf.FloorToInt(at.y * 10000f + 0.37f);
            _z = Mathf.FloorToInt(at.z * 10000f + 0.37f);
            _colour = colour;
            _uv = uv;
        }

        public bool Equals(Corner o) => _x == o._x && _y == o._y && _z == o._z && _colour.Equals(o._colour) && _uv.Equals(o._uv);
        public override bool Equals(object o) => o is Corner c && Equals(c);
        public override int GetHashCode() => HashCode.Combine(_x, _y, _z, _colour, _uv);
    }

    // One vertex of the joined mesh: its faces' normals so far, and the next vertex at its corner.
    struct Joined
    {
        Vector3 _a, _b, _c;
        int _count;
        public int Next;

        public Joined(Vector3 normal, int next)
        {
            _a = normal;
            _b = _c = default;
            _count = 1;
            Next = next;
        }

        public readonly Vector3 Normal => _count switch { 1 => _a, 2 => Pack(_a, _b), _ => Pack(_a, _b, _c) };

        public bool Take(Vector3 n)
        {
            if ((n - _a).sqrMagnitude < Same || _count > 1 && (n - _b).sqrMagnitude < Same || _count > 2 && (n - _c).sqrMagnitude < Same) return true;
            if (_count == 3 || Mathf.Abs(Vector3.Dot(n, _a)) > Square || _count == 2 && Mathf.Abs(Vector3.Dot(n, _b)) > Square) return false;
            if (_count++ == 1) _b = n;
            else _c = n;
            return true;
        }
    }

    public static void Weld(Mesh mesh)
    {
        var points = mesh.vertices;
        var normals = mesh.normals;
        if (normals.Length != points.Length) return;
        var colours = mesh.colors;
        var uvs = mesh.uv;
        bool bytes = colours.Length > 0 && mesh.GetVertexAttributeFormat(VertexAttribute.Color) == VertexAttributeFormat.UNorm8;
        var triangles = new int[mesh.subMeshCount][];
        for (int i = 0; i < triangles.Length; i++) triangles[i] = mesh.GetTriangles(i);
        var bounds = mesh.bounds;
        var indexFormat = mesh.indexFormat;

        var from = Weld(points, ref normals, colours, uvs, triangles);
        if (from.Count == points.Length) return;
        mesh.Clear(false);
        mesh.indexFormat = indexFormat;
        mesh.SetVertices(Pick(points, from));
        mesh.SetNormals(normals);
        if (bytes) mesh.SetColors(Array.ConvertAll(Pick(colours, from), c => (Color32)c));
        else if (colours.Length > 0) mesh.SetColors(Pick(colours, from));
        if (uvs.Length > 0) mesh.SetUVs(0, Pick(uvs, from));
        mesh.subMeshCount = triangles.Length;
        for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i, false);
        mesh.bounds = bounds;
    }

    // The same on bare arrays: colours and uvs may be empty. The triangles are renumbered and the normals replaced; gives
    // back which old vertex each new one is.
    public static List<int> Weld(Vector3[] points, ref Vector3[] normals, Color[] colours, Vector2[] uvs, int[][] triangles)
    {
        var rounded = new bool[points.Length];
        foreach (var list in triangles)
            for (int i = 0; i < list.Length; i += 3)
            {
                int a = list[i], b = list[i + 1], c = list[i + 2];
                var face = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                float size = Mathf.Sqrt(face.sqrMagnitude);
                if (size < 1e-12f) continue;
                float least = Mathf.Min(Vector3.Dot(face, normals[a]), Mathf.Min(Vector3.Dot(face, normals[b]), Vector3.Dot(face, normals[c])));
                if (least < Flat * size) rounded[a] = rounded[b] = rounded[c] = true;
            }

        var from = new List<int>(points.Length / 2);
        var joined = new Joined[points.Length];
        var first = new Dictionary<Corner, int>(points.Length / 2);
        var now = new int[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            int at = -1;
            if (!rounded[i])
            {
                var corner = new Corner(points[i], colours.Length > 0 ? colours[i] : default, uvs.Length > 0 ? uvs[i] : default);
                int head = first.TryGetValue(corner, out int known) ? known : -1;
                for (at = head; at >= 0 && !joined[at].Take(normals[i]); ) at = joined[at].Next;
                if (at < 0)
                {
                    first[corner] = from.Count;
                    joined[from.Count] = new Joined(normals[i], head);
                }
            }
            if (at < 0)
            {
                at = from.Count;
                if (rounded[i]) joined[at] = new Joined(normals[i], -1);
                from.Add(i);
            }
            now[i] = at;
        }
        normals = new Vector3[from.Count];
        for (int i = 0; i < normals.Length; i++) normals[i] = joined[i].Normal;
        foreach (var list in triangles)
            for (int i = 0; i < list.Length; i++) list[i] = now[list[i]];
        return from;
    }

    static T[] Pick<T>(T[] all, List<int> which)
    {
        var picked = new T[which.Count];
        for (int i = 0; i < picked.Length; i++) picked[i] = all[which[i]];
        return picked;
    }
}
