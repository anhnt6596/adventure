using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Many small models that each move by themselves, drawn as one skinned mesh: every part hangs on a transform of its own, which
// whoever made it moves. One draw and one shadow, however many stand there. Its models are exported with crowd=True
// (Tools/Blender/lib.py), their corners apart; all of it is drawn in the look of its first part.
public sealed class ModelCrowd
{
    readonly List<Vector3> _points = new(), _normals = new();
    readonly List<Color> _colors = new();
    readonly List<int> _triangles = new();
    readonly List<BoneWeight> _weights = new();
    readonly List<Transform> _joints = new();
    readonly List<Matrix4x4> _rest = new();
    Material _look;

    // A part of a model as the model has it, its pivot on the joint. side: the colour as picked, for the faces that take one.
    public void Add(MeshFilter part, Transform joint, Color side)
    {
        var mesh = part.sharedMesh;
        int first = _points.Count;
        var weight = new BoneWeight { boneIndex0 = _joints.Count, weight0 = 1f };
        _points.AddRange(mesh.vertices);
        _normals.AddRange(mesh.normals);
        side = side.linear;
        foreach (var own in mesh.colors)
        {
            var color = own.a < .5f ? own * side : own;
            color.a = 1f;
            _colors.Add(color);
            _weights.Add(weight);
        }
        foreach (int corner in mesh.triangles) _triangles.Add(first + corner);

        var turned = part.transform.root.worldToLocalMatrix * part.transform.localToWorldMatrix;
        turned.SetColumn(3, new Vector4(0f, 0f, 0f, 1f));
        _joints.Add(joint);
        _rest.Add(turned);
        if (!_look) _look = part.GetComponent<MeshRenderer>().sharedMaterial;
    }

    // All of them are there. bounds: where they ever go, in under's frame. The mesh is its caller's to destroy.
    public SkinnedMeshRenderer Done(string name, Transform under, Bounds bounds, bool casts)
    {
        var mesh = new Mesh { name = name, indexFormat = _points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(_points);
        mesh.SetNormals(_normals);
        mesh.SetColors(_colors);
        mesh.SetTriangles(_triangles, 0);
        mesh.boneWeights = _weights.ToArray();
        mesh.bindposes = _rest.ToArray();

        var at = new GameObject(name) { layer = under.gameObject.layer }.transform;
        at.SetParent(under, false);
        var skin = at.gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.quality = SkinQuality.Bone1;
        skin.rootBone = at;
        skin.bones = _joints.ToArray();
        skin.sharedMesh = mesh;
        skin.sharedMaterial = _look;
        skin.localBounds = bounds;
        skin.shadowCastingMode = casts ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;   // blocks lack the face they stand on
        skin.lightProbeUsage = LightProbeUsage.Off;
        skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return skin;
    }
}
