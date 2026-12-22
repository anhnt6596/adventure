using System.Collections.Generic;
using UnityEngine;

// The shards of ice on a frozen body, placed and sized from its own bounds, so a body of any size gets a fitting crust.
// Pooled: Release gives it back.
public sealed class IceCrust
{
    // [x, z across the half width and depth, y up the height, tilt z, tilt x, length as a share of the height]
    static readonly float[,] Layout =
    {
        { .8f, .6f, .3f, -.7f, .2f, .28f }, { -.85f, .5f, .15f, .8f, -.1f, .25f }, { .25f, .97f, -.15f, .2f, -.3f, .33f },
        { -.45f, .92f, .3f, -.4f, .4f, .23f }, { .3f, .45f, -.85f, .2f, -.9f, .27f }, { -.4f, .27f, .8f, -.3f, .8f, .2f },
        { .75f, .1f, .4f, -1f, .3f, .17f }, { -.75f, .08f, -.35f, 1f, -.4f, .18f },
    };

    public static readonly Color Ice = new Color(.32f, .66f, 1f);   // what a frozen body turns; deep, as the battle's light washes a pale one out to white

    static readonly Stack<IceCrust> Free = new Stack<IceCrust>();
    static Material _material;

    readonly Transform _root;
    readonly Transform[] _shards = new Transform[Layout.GetLength(0)];
    readonly Vector3[] _size = new Vector3[Layout.GetLength(0)];
    float _grown;

    IceCrust(int layer)
    {
        if (_material == null) _material = SkillFx.Unlit(SkillFx.Hex(0xe6f7ff, .7f));
        _root = new GameObject("IceCrust") { layer = layer }.transform;
        for (int i = 0; i < _shards.Length; i++) _shards[i] = SkillFx.Piece("Shard", _root, SkillFx.Octahedron, _material);
    }

    // On a body whose bounds, in body's own frame, are given; nothing shows until it grows (Tick).
    public static IceCrust On(Transform body, Bounds bounds)
    {
        IceCrust crust = null;
        while (crust == null && Free.Count > 0)
        {
            crust = Free.Pop();
            if (crust._root == null) crust = null;   // gone with its scene
        }
        crust ??= new IceCrust(body.gameObject.layer);
        crust._root.SetParent(body, false);
        crust._root.gameObject.SetActive(true);
        Vector3 size = bounds.size, mid = bounds.center;
        for (int i = 0; i < crust._shards.Length; i++)
        {
            var t = crust._shards[i];
            t.localPosition = new Vector3(mid.x + Layout[i, 0] * size.x / 2f, bounds.min.y + Layout[i, 1] * size.y, mid.z - Layout[i, 2] * size.z / 2f);
            t.localRotation = Quaternion.Euler(-Layout[i, 4] * Mathf.Rad2Deg, 0f, Layout[i, 3] * Mathf.Rad2Deg);
            crust._size[i] = new Vector3(.1f * size.y, Layout[i, 5] * 1.6f * size.y, .1f * size.y);
        }
        crust.Clear();
        return crust;
    }

    // Shards grow out one after another while frozen and sink back as the ice melts. False once none is left.
    public bool Tick(float dt, bool frozen)
    {
        _grown = frozen ? Mathf.Min(1f, _grown + dt / .3f) : Mathf.Max(0f, _grown - dt / .2f);
        for (int i = 0; i < _shards.Length; i++)
        {
            float u = Mathf.Clamp01((_grown - i * .035f) / .75f);
            float k = u < 1f ? 1f - Mathf.Pow(1f - u, 3f) * (1f - 1.7f * u) : 1f;
            _shards[i].gameObject.SetActive(u > 0f);
            _shards[i].localScale = _size[i] * k;
        }
        return _grown > 0f;
    }

    public void Clear()
    {
        _grown = 0f;
        Tick(0f, false);
    }

    public void Release()
    {
        if (_root == null) return;
        _root.SetParent(null, false);
        _root.gameObject.SetActive(false);
        Free.Push(this);
    }
}
