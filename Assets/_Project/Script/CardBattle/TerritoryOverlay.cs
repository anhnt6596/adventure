using System.Collections.Generic;
using UnityEngine;

// A flat tint over every cell of one terrain region, so a "you may not place here" area follows the coastline
// exactly instead of a circle drawn over it.
public static class TerritoryOverlay
{
    const float Lift = 0.03f;
    static readonly int ColorId = Shader.PropertyToID("_BaseColor");

    public static GameObject Build(TerrainGrid terrain, int region, Color color, Transform parent)
    {
        var cells = new List<Vector3>();
        for (int y = 0; y < terrain.Height; y++)
        for (int x = 0; x < terrain.Width; x++)
            if (terrain.RegionOf(x, y) == region) cells.Add(terrain.CellToWorld(x, y));
        return Cells(cells, terrain.CellSize * terrain.transform.lossyScale.x, color, parent);
    }

    // A square of the given side flat on the ground at each point, all in one mesh.
    public static GameObject Cells(List<Vector3> centres, float side, Color color, Transform parent)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        float h = side * 0.5f;

        foreach (var centre in centres)
        {
            Vector3 c = centre + Vector3.up * Lift;
            int i = verts.Count;
            verts.Add(c + new Vector3(-h, 0f, -h));
            verts.Add(c + new Vector3(-h, 0f, h));
            verts.Add(c + new Vector3(h, 0f, h));
            verts.Add(c + new Vector3(h, 0f, -h));
            tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        var mesh = new Mesh { name = "Territory", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        var go = new GameObject("Territory") { layer = BattleVisual.Layer };
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = BattleVisual.Blended;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var block = new MaterialPropertyBlock();
        block.SetColor(ColorId, color);
        r.SetPropertyBlock(block);
        return go;
    }
}
