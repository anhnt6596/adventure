using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The Blender figures under Resources/Models (Docs/art/MODELS.md) all import the same way: geometry, vertex colours, the
// named transforms, and each material slot on the Look material it is named for (Figure, FigureNoShadows,
// ClothNoShadows...), so a model comes out of import with its final materials, shadow taking included, and the corners
// of its flat faces joined (FlatMesh). Marks at the end of a part's
// name (Tools/Blender/lib.py): ~ it casts no shadow; + it is drawn as one with the other such parts (Join); ^ its
// corners are left apart, for a skinned mesh made of many (ModelCrowd).
public class ModelImport : AssetPostprocessor
{
    const string Folder = "Assets/_Project/Resources/Models/";
    const string Look = "Assets/_Project/Rendering/Materials/Resources/Look/";

    public override uint GetVersion() => 8;

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var importer = (ModelImporter)assetImporter;
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.bakeAxisConversion = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importAnimation = false;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importVisibility = false;
        importer.preserveHierarchy = true;
        importer.isReadable = true;    // else Unity refuses the joined corners: it takes no new vertices for a closed mesh
        importer.addCollider = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.None;   // no Game/ shader reads them
        importer.meshCompression = ModelImporterMeshCompression.Off;
    }

    void OnPostprocessModel(GameObject model)
    {
        if (!assetPath.StartsWith(Folder)) return;
        var joined = new List<MeshRenderer>();
        var seen = new HashSet<Mesh>();   // joined already, or not to be
        foreach (var part in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            // A model whose root has no shape of its own would else draw an empty one.
            var filter = part.GetComponent<MeshFilter>();
            if (!filter.sharedMesh || filter.sharedMesh.vertexCount == 0)
            {
                Object.DestroyImmediate(part);
                Object.DestroyImmediate(filter);
                continue;
            }
            string name = part.name.TrimEnd('+', '~', '^'), marks = part.name.Substring(name.Length);
            part.name = name;
            if (marks.Contains("~")) part.shadowCastingMode = ShadowCastingMode.Off;
            if (marks.Contains("+")) joined.Add(part);
            if (marks.Contains("^")) seen.Add(filter.sharedMesh);
        }
        if (joined.Count > 0) Join(model.transform, joined);
        foreach (var one in model.GetComponentsInChildren<MeshFilter>(true))
            if (one.sharedMesh != null && seen.Add(one.sharedMesh)) FlatMesh.Weld(one.sharedMesh);
    }

    // Rigid parts that move, as one skinned mesh: each part's transform stays where it is, under its name, and is the bone its
    // corners hang on. One draw for each material, however many parts. Its corners are not joined (FlatMesh).
    void Join(Transform model, List<MeshRenderer> parts)
    {
        List<Vector3> points = new(), normals = new();
        List<Color> colours = new();
        List<Vector2> uv = new();
        List<BoneWeight> weights = new();
        List<Transform> bones = new();
        List<Matrix4x4> rest = new();
        List<Material> looks = new();
        List<List<int>> triangles = new();
        bool casts = false;
        foreach (var part in parts)
        {
            var mesh = part.GetComponent<MeshFilter>().sharedMesh;
            Matrix4x4 to = model.worldToLocalMatrix * part.transform.localToWorldMatrix, turn = to.inverse.transpose;
            int first = points.Count;
            foreach (var p in mesh.vertices) points.Add(to.MultiplyPoint3x4(p));
            foreach (var n in mesh.normals) normals.Add(turn.MultiplyVector(n).normalized);
            var own = mesh.colors;
            var places = mesh.uv;
            for (int i = first; i < points.Count; i++)
            {
                colours.Add(own.Length > 0 ? own[i - first] : Color.white);
                uv.Add(places.Length > 0 ? places[i - first] : Vector2.zero);
                weights.Add(new BoneWeight { boneIndex0 = bones.Count, weight0 = 1f });
            }
            for (int k = 0; k < mesh.subMeshCount; k++)
            {
                int look = looks.IndexOf(part.sharedMaterials[k]);
                if (look < 0)
                {
                    look = looks.Count;
                    looks.Add(part.sharedMaterials[k]);
                    triangles.Add(new List<int>());
                }
                foreach (int i in mesh.GetTriangles(k)) triangles[look].Add(first + i);
            }
            bones.Add(part.transform);
            rest.Add(to.inverse);
            casts |= part.shadowCastingMode != ShadowCastingMode.Off;
            Object.DestroyImmediate(part.GetComponent<MeshFilter>());
            Object.DestroyImmediate(part);
            Object.DestroyImmediate(mesh, true);
        }

        var all = new Mesh { name = "Joined" };
        all.SetVertices(points);
        all.SetNormals(normals);
        all.SetColors(colours);
        all.SetUVs(0, uv);
        all.boneWeights = weights.ToArray();
        all.bindposes = rest.ToArray();
        all.subMeshCount = looks.Count;
        for (int k = 0; k < looks.Count; k++) all.SetTriangles(triangles[k], k);
        all.RecalculateBounds();
        context.AddObjectToAsset("Joined", all);

        var at = new GameObject("Joined").transform;
        at.SetParent(model, false);
        var skin = at.gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.quality = SkinQuality.Bone1;
        skin.rootBone = at;
        skin.bones = bones.ToArray();
        skin.sharedMesh = all;
        skin.sharedMaterials = looks.ToArray();
        skin.localBounds = all.bounds;
        skin.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
    }

    Material OnAssignMaterialModel(Material material, Renderer renderer)
    {
        if (!assetPath.StartsWith(Folder)) return null;
        string path = Look + material.name + ".mat";
        context.DependsOnSourceAsset(path);
        var look = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (look == null) Debug.LogError($"[ModelImport] {assetPath}: no Look material '{material.name}' for {renderer.name}.");
        return look;
    }
}
