using System.Collections.Generic;
using UnityEngine;

// Many blocks in one mesh, each its own colour, its corners joined (FlatMesh).
public sealed class BlockMesh
{
    // A block's corners by number (1: right, 2: up, 4: forward), three to a triangle.
    static readonly int[] Faces =
    {
        1, 3, 7, 1, 7, 5, 4, 6, 2, 4, 2, 0, 2, 6, 7, 2, 7, 3, 0, 1, 5, 0, 5, 4, 5, 7, 6, 5, 6, 4, 0, 2, 3, 0, 3, 1,
    };
    readonly List<Vector3> _points = new(), _normals = new();
    readonly List<Color> _colors = new();
    readonly List<int> _triangles = new();
    public readonly Mesh Mesh;

    public BlockMesh(string name) => Mesh = new Mesh { name = name };

    public void Clear()
    {
        _points.Clear();
        _normals.Clear();
        _colors.Clear();
        _triangles.Clear();
    }

    // The colour is linear, as the block materials take it.
    public void Add(Vector3 at, Vector3 size, Quaternion turn, Color color)
    {
        Vector3 x = turn * Vector3.right, y = turn * Vector3.up, z = turn * Vector3.forward;
        int first = _points.Count;
        for (int i = 0; i < 8; i++)
        {
            Vector3 a = (i & 1) == 0 ? -x : x, b = (i & 2) == 0 ? -y : y, c = (i & 4) == 0 ? -z : z;
            _points.Add(at + (a * size.x + b * size.y + c * size.z) * .5f);
            _normals.Add(FlatMesh.Pack(a, b, c));
            _colors.Add(color);
        }
        foreach (int corner in Faces) _triangles.Add(first + corner);
    }

    public void Apply()
    {
        Mesh.Clear();
        Mesh.SetVertices(_points);
        Mesh.SetNormals(_normals);
        Mesh.SetColors(_colors);
        Mesh.SetTriangles(_triangles, 0);
    }
}
