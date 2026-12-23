using UnityEngine;
using UnityEngine.Rendering;

// The island's sky, there only while a scene has the camera: the player's looks down and never sees it.
public sealed partial class DogIsland
{
    const float CloudTurn = .12f;   // degrees a second, round the island
    static readonly int FoggedId = Shader.PropertyToID("_Fogged");

    // Few and high, so that no picture has more than two or three.
    static readonly (Vector3 at, float size)[] Round =
    {
        (new(-320, 66, 135), 33), (new(-345, 92, -70), 17), (new(190, 75, 230), 28), (new(-40, 80, -330), 30),
    };

    Transform _clouds;

    void OpenSky(bool open)
    {
        if (!_light) return;
        _light.Sky = open;
        if (open && !_clouds) _clouds = Clouds();
        if (_clouds) _clouds.gameObject.SetActive(open);
    }

    void TurnClouds(float dt)
    {
        if (_clouds && _directed) _clouds.Rotate(0f, CloudTurn * dt, 0f);
    }

    Transform Clouds()
    {
        var dice = new System.Random(5);
        var blocks = new BlockMesh("Clouds");
        foreach (var (at, size) in Round)
            BlockClouds.Heap(blocks, at, size, (from, to) => Mathf.Lerp(from, to, (float)dice.NextDouble()));
        blocks.Apply();
        var piece = Child(transform, "Clouds");
        piece.gameObject.AddComponent<MeshFilter>().sharedMesh = Own(blocks.Mesh);
        var renderer = piece.gameObject.AddComponent<MeshRenderer>();
        var hazy = Own(new Material(BlockClouds.Look));
        hazy.SetFloat(FoggedId, .25f);
        renderer.sharedMaterial = hazy;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return piece;
    }
}
