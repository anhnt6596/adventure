using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Blocks that move in parts, drawn as one mesh: each part hangs on a joint of its own, which whoever made it turns and
// moves. For still blocks, or a part alone, BlockMesh.
public sealed class JointedBlocks
{
    // A block by its middle, its size and its colour as picked (0xrrggbb).
    public readonly struct Block
    {
        public readonly Vector3 At, Size;
        public readonly Color32 Color;
        public Block(float x, float y, float z, float w, float h, float d, int rgb)
        {
            At = new Vector3(x, y, z);
            Size = new Vector3(w, h, d);
            Color = Hex(rgb);
        }
    }

    public static Color32 Hex(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

    static readonly Vector3[] Ways = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

    readonly List<Vector3> _points = new(), _normals = new();
    readonly List<Color> _colors = new();
    readonly List<int> _triangles = new();
    readonly List<BoneWeight> _weights = new();
    readonly List<Transform> _joints = new();
    readonly string _name;
    Mesh _mesh;

    public readonly Transform Root;
    public SkinnedMeshRenderer Skin { get; private set; }

    public JointedBlocks(string name, Transform parent)
    {
        _name = name;
        Root = Child(name, parent);
    }

    static Transform Child(string name, Transform parent)
    {
        var t = new GameObject(name) { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        return t;
    }

    // The blocks are in the joint's own frame.
    public Transform Joint(Transform under, Vector3 at, params Block[] blocks)
    {
        var joint = Child("Joint", under);
        joint.localPosition = at;
        var weight = new BoneWeight { boneIndex0 = _joints.Count, weight0 = 1f };
        _joints.Add(joint);
        foreach (var block in blocks)
            foreach (var n in Ways)
            {
                // Its own normal to each face: a skinned mesh cannot have its corners joined (FlatMesh).
                Vector3 u = new(n.y, n.z, n.x), v = Vector3.Cross(n, u);
                int first = _points.Count;
                for (int i = 0; i < 4; i++)
                {
                    _points.Add(block.At + Vector3.Scale(block.Size, n + u * (i is 0 or 3 ? -1f : 1f) + v * (i < 2 ? -1f : 1f)) * .5f);
                    _normals.Add(n);
                    _colors.Add(((Color)block.Color).linear);
                    _weights.Add(weight);
                }
                foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) _triangles.Add(first + k);
            }
        return joint;
    }

    // All its parts are there.
    public JointedBlocks Done(Material look, Bounds bounds)
    {
        _mesh = new Mesh { name = _name };
        _mesh.SetVertices(_points);
        _mesh.SetNormals(_normals);
        _mesh.SetColors(_colors);
        _mesh.SetTriangles(_triangles, 0);
        _mesh.boneWeights = _weights.ToArray();
        var rest = new Matrix4x4[_joints.Count];
        System.Array.Fill(rest, Matrix4x4.identity);
        _mesh.bindposes = rest;
        Skin = Root.gameObject.AddComponent<SkinnedMeshRenderer>();
        Skin.quality = SkinQuality.Bone1;
        Skin.rootBone = Root;
        Skin.bones = _joints.ToArray();
        Skin.sharedMesh = _mesh;
        Skin.localBounds = bounds;
        Skin.sharedMaterial = look;
        Skin.shadowCastingMode = ShadowCastingMode.Off;   // they live in the sea
        Skin.receiveShadows = false;
        Skin.lightProbeUsage = LightProbeUsage.Off;
        Skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return this;
    }

    // tint: by joint, over the colours its blocks were given.
    public void Paint(System.Func<int, Color> tint)
    {
        var painted = new Color[_colors.Count];
        for (int i = 0; i < painted.Length; i++) painted[i] = _colors[i] * tint(_weights[i].boneIndex0);
        _mesh.SetColors(painted);
    }

    public void Destroy() => Object.Destroy(_mesh);
}
