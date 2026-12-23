using UnityEngine;
using UnityEngine.Rendering;

// The sky over a battle's island: Look/BattleSky with its sun, and a few clouds far behind the island. The battle camera
// looks down and never sees it; the ship's arrival and the skills' shots do. The clouds go with the camera, as far things do.
[DefaultExecutionOrder(200)]   // after whatever moves the camera
public sealed class BattleSky : MonoBehaviour
{
    // From the camera, inside its far plane; +z is over the cats' end of the island.
    static readonly (Vector3 at, float size)[] Heaps =
    {
        (new(-60f, 12f, 56f), 8.5f), (new(-6f, 14f, 84f), 3.6f), (new(33f, 10f, 76f), 6f),
    };

    Transform _view;
    Mesh _mesh;

    public static void Open(Transform parent, Camera cam)
    {
        Behind(cam, "Look/BattleSky");
        var piece = new GameObject("Sky") { layer = BattleVisual.Layer };
        piece.transform.SetParent(parent, false);
        piece.AddComponent<BattleSky>().Build(cam.transform);
    }

    // The camera shows this sky where there is nothing else.
    public static void Behind(Camera cam, string sky)
    {
        if (!cam.TryGetComponent(out Skybox box)) box = cam.gameObject.AddComponent<Skybox>();
        box.material = AssetService.Get<Material>(sky);
        cam.clearFlags = CameraClearFlags.Skybox;
    }

    void Build(Transform view)
    {
        _view = view;
        var dice = new System.Random(5);
        var blocks = new BlockMesh("Clouds");
        foreach (var (at, size) in Heaps)
            BlockClouds.Heap(blocks, at, size, (from, to) => Mathf.Lerp(from, to, (float)dice.NextDouble()));
        blocks.Apply();
        _mesh = blocks.Mesh;
        gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
        var renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = BlockClouds.Look;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    void LateUpdate()
    {
        if (_view != null) transform.position = _view.position;
    }

    void OnDestroy() => Destroy(_mesh);
}
