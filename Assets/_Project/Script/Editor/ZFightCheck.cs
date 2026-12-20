using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Finds z-fighting in the code-built figures: two boxes of one figure with faces in the same plane, facing the same
// way and overlapping. Builds every figure as the game does (FigureDump.BuildAll), in Play in the gallery, and writes
// what it finds to Logs/zfights.txt (and the console). The rule it checks is Docs/art/MODELS.md's.
static class ZFightCheck
{
    const string OutPath = "Logs/zfights.txt";
    const float Parallel = 0.9999f;

    struct Face
    {
        public Vector3 Center, Normal, U, V;
        public float HalfU, HalfV;
    }

    [MenuItem("DogvsCat/Models/Find z-fighting")]
    static void Find()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Find z-fighting", "Open DogvsCat/Gallery and press Play first.", "OK");
            return;
        }
        var stage = FigureDump.Stage("ZFightCheck");
        var report = new StringBuilder();
        int found = 0;
        try
        {
            FigureDump.BuildAll(stage);
            for (int i = 0; i < stage.childCount; i++)
                found += Check(stage.GetChild(i), i, report);
        }
        finally
        {
            Object.Destroy(stage.gameObject);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
        File.WriteAllText(OutPath, report.ToString());
        Debug.Log(found == 0 ? "[ZFightCheck] no z-fighting found."
                             : $"[ZFightCheck] {found} pairs of faces fight, listed in {OutPath}:\n{report}");
    }

    static int Check(Transform figure, int index, StringBuilder report)
    {
        var cubes = new List<MeshRenderer>();
        foreach (var r in figure.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("Cube")) cubes.Add(r);
        }
        // How close two planes must be to fight: a tiny share of the figure's size.
        var all = new Bounds(figure.position, Vector3.zero);
        foreach (var c in cubes) all.Encapsulate(c.bounds);
        float tol = Mathf.Max(1e-5f, all.size.magnitude * 2e-4f);

        int found = 0;
        var faces = new List<Face[]>();
        foreach (var c in cubes) faces.Add(Faces(c.transform));
        for (int a = 0; a < cubes.Count; a++)
        for (int b = a + 1; b < cubes.Count; b++)
        {
            var ba = cubes[a].bounds;
            ba.Expand(tol * 2f);
            if (!ba.Intersects(cubes[b].bounds)) continue;
            foreach (var fa in faces[a])
            foreach (var fb in faces[b])
            {
                if (Vector3.Dot(fa.Normal, fb.Normal) < Parallel) continue;
                if (Mathf.Abs(Vector3.Dot(fb.Center - fa.Center, fa.Normal)) > tol) continue;
                if (!Overlap(fa, fb, tol)) continue;
                found++;
                report.Append('#').Append(index).Append(' ').Append(Name(figure)).Append(": ").Append(PathOf(cubes[a].transform, figure)).Append("  x  ")
                      .Append(PathOf(cubes[b].transform, figure)).Append("  (faces toward ")
                      .Append(figure.InverseTransformDirection(fa.Normal).ToString("F2")).Append(")\n");
            }
        }
        return found;
    }

    static Face[] Faces(Transform cube)
    {
        var axes = new[] { cube.TransformVector(Vector3.right), cube.TransformVector(Vector3.up), cube.TransformVector(Vector3.forward) };
        var faces = new Face[6];
        for (int k = 0; k < 3; k++)
        {
            Vector3 n = axes[k].normalized, u = axes[(k + 1) % 3], v = axes[(k + 2) % 3];
            for (int s = 0; s < 2; s++)
            {
                float sign = s == 0 ? 1f : -1f;
                faces[k * 2 + s] = new Face
                {
                    Center = cube.position + axes[k] * (0.5f * sign), Normal = n * sign,
                    U = u.normalized, V = v.normalized, HalfU = u.magnitude * 0.5f, HalfV = v.magnitude * 0.5f,
                };
            }
        }
        return faces;
    }

    // Two rectangles in (nearly) one plane overlap by more than a sliver: separating axes along their edges.
    static bool Overlap(Face a, Face b, float tol)
    {
        Vector3 d = b.Center - a.Center;
        foreach (var axis in new[] { a.U, a.V, b.U, b.V })
        {
            float ra = Mathf.Abs(Vector3.Dot(a.U, axis)) * a.HalfU + Mathf.Abs(Vector3.Dot(a.V, axis)) * a.HalfV;
            float rb = Mathf.Abs(Vector3.Dot(b.U, axis)) * b.HalfU + Mathf.Abs(Vector3.Dot(b.V, axis)) * b.HalfV;
            if (Mathf.Abs(Vector3.Dot(d, axis)) >= ra + rb - tol) return false;
        }
        return true;
    }

    // A figure's name: its first named part under the spot (a structure's own name, or a troop's "Figure"), the
    // index telling troops apart in FigureDump.BuildAll's order.
    static string Name(Transform spot) => spot.childCount > 0 ? spot.GetChild(0).name : spot.name;

    static string PathOf(Transform t, Transform under)
    {
        var parts = new List<string>();
        for (var p = t.parent; p != null && p != under; p = p.parent) parts.Insert(0, p.name);
        return string.Join("/", parts) + $" [{t.localPosition.ToString("F3")} {t.localScale.ToString("F3")}]";
    }
}
