using UnityEngine;

// What swims round the home island (SeaLife), in the lobby only: a scene has the sea to itself.
public sealed partial class DogIsland
{
    // Where it is clear of rock (island.js, SeaLife).
    const float Offing = 56f;
    static readonly SeaLife.Reef[] Reefs =
    {
        new(-4f, -25.5f, 3.4f, 1.6f, new(-14f, -43f), new(6f, -44f), 0xffa21f), new(-41f, -23f, 2f, 4.5f, new(-55f, -16f), new(-54f, -32f), 0xffd23c),
        new(-14f, 27.5f, 3.5f, 2f, new(-24f, 42f), new(-6f, 43f), 0xff6a4a), new(29f, 20f, 4f, 1.6f, new(46f, 22f), new(38f, 36f), 0x7fd6ff),
    };
    static readonly SeaLife.Reef[] TurtleReefs =
    {
        new(-4f, -32.5f, 9f, 2.2f, new(-20f, -46f), new(12f, -48f)), new(-17f, 31.8f, 6f, 2.2f, new(-32f, 44f), new(-4f, 47f)),
    };

    SeaLife _life;

    void Stock(Transform surface, DepthSea.Bed bed)
    {
        if (_eye) _life = SeaLife.Create(transform, transform.InverseTransformPoint(surface.position).y, Offing, bed, Reefs, TurtleReefs);
    }

    void Swim()
    {
        if (!_life) return;
        if (_life.gameObject.activeSelf == _directed)
        {
            _life.Clear();
            _life.gameObject.SetActive(!_directed);
        }
        if (_directed) return;
        _life.Small = Within(IconsFrom) && !GraphicsQuality.PlainSea;   // none is seen under plain water
        _life.Facing = (90f - _yaw) * Mathf.Deg2Rad;
        _life.Step(Mathf.Min(Time.unscaledDeltaTime, .06f));
    }

#if UNITY_EDITOR
    public void DebugCall(SeaLife.Kind kind) => _life.Call(kind);
#endif
}
