using System.Collections.Generic;
using UnityEngine;

// A place a picked card can go into, shown while it is picked: a bright pad with a rim on the floor and an arrow
// bobbing over it, facing the camera, so a rail in front of the pad does not hide the place. Red and without the arrow
// when there is no room; larger and brighter under the finger.
public sealed class SlotMark : MonoBehaviour
{
    const float Rim = 0.06f, Lift = 0.04f;                 // Lift: clear of the deck's plank lines
    const float Bob = 0.06f, BobRate = 5f, Aimed = 1.18f;
    static readonly Color Edge = new(1f, 1f, 1f, 0.95f), Open = new(0.18f, 0.82f, 0.27f, 0.95f);
    static readonly Color Under = new(0.43f, 1f, 0.35f, 0.95f), Shut = new(0.9f, 0.2f, 0.16f, 0.85f);
    static readonly Color Arrow = new(0.13f, 0.71f, 0.23f, 1f);
    // The arrow's blocks, from its shaft down to its point: middle, width and height.
    static readonly Vector3[] Steps = { new(0.17f, 0.2f, 0.26f), new(0.02f, 0.5f, 0.1f), new(-0.07f, 0.34f, 0.1f), new(-0.16f, 0.18f, 0.1f) };

    static readonly Dictionary<(Vector2, Color), Mesh> Pads = new();
    static Mesh _arrowMesh;

    Transform _view, _arrow;
    MeshFilter _pad;
    Vector2 _size;
    float _height, _fill;

    // size: the pad's, across and along the ground. height: the arrow's middle over it, clear of who may stand there.
    // fill: how solid the pad is, for a wide one that would hide its floor.
    public static SlotMark Create(Transform parent, Vector2 size, float height, Transform view, float fill = 0.95f)
    {
        var mark = new GameObject("SlotMark") { layer = BattleVisual.Layer }.AddComponent<SlotMark>();
        mark.transform.SetParent(parent, false);
        (mark._size, mark._height, mark._view, mark._fill) = (size, height, view, fill);
        mark._pad = mark.Piece("Pad", 5);
        var arrow = mark.Piece("Arrow", 6);
        arrow.sharedMesh = ArrowMesh();
        mark._arrow = arrow.transform;
        return mark;
    }

    public void Show(Vector3 at, bool open, bool aimed, bool arrow = true)
    {
        gameObject.SetActive(true);
        transform.position = at + Vector3.up * Lift;
        transform.localScale = Vector3.one * (aimed ? Aimed : 1f);
        Color fill = !open ? Shut : aimed ? Under : Open;
        fill.a = Mathf.Min(fill.a, _fill);
        _pad.sharedMesh = PadMesh(_size, fill);
        _arrow.gameObject.SetActive(open && arrow);
    }

    public void Hide() => gameObject.SetActive(false);

    // On the real clock: a guide may have the world stand still while the player finds the place.
    void LateUpdate()
    {
        _arrow.localPosition = Vector3.up * (_height + Bob * Mathf.Sin(Time.unscaledTime * BobRate));
        if (_view != null) _arrow.rotation = _view.rotation;
    }

    MeshFilter Piece(string label, int order)
    {
        var go = new GameObject(label) { layer = gameObject.layer };
        go.transform.SetParent(transform, false);
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = BattleVisual.LineMaterial;   // flat vertex colours, each block drawn over the one before
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.sortingOrder = order;
        return go.AddComponent<MeshFilter>();
    }

    static Mesh PadMesh(Vector2 size, Color fill)
    {
        if (Pads.TryGetValue((size, fill), out var mesh) && mesh != null) return mesh;
        var blocks = new BlockMesh("Slot pad");
        for (int side = -1; side <= 1; side += 2)
        {
            blocks.Add(new Vector3(side * (size.x - Rim) / 2f, 0f, 0f), new Vector3(Rim, 0f, size.y), Quaternion.identity, Edge.linear);
            blocks.Add(new Vector3(0f, 0f, side * (size.y - Rim) / 2f), new Vector3(size.x - 2f * Rim, 0f, Rim), Quaternion.identity, Edge.linear);
        }
        blocks.Add(Vector3.zero, new Vector3(size.x - 2f * Rim, 0f, size.y - 2f * Rim), Quaternion.identity, fill.linear);
        blocks.Apply();
        return Pads[(size, fill)] = blocks.Mesh;
    }

    static Mesh ArrowMesh()
    {
        if (_arrowMesh != null) return _arrowMesh;
        var blocks = new BlockMesh("Slot arrow");
        foreach (float edge in new[] { 0.1f, 0f })
            foreach (var step in Steps)
                blocks.Add(Vector3.up * step.x, new Vector3(step.y + edge, step.z + edge, 0f), Quaternion.identity, (edge > 0f ? Edge : Arrow).linear);
        blocks.Apply();
        return _arrowMesh = blocks.Mesh;
    }
}
