using System.Collections.Generic;
using UnityEngine;

// How much of the ship's room is taken ("2/4"), painted large and faint on the deck in the middle of its squares, under whoever
// stands there. It eases from one look to the next; refusing a card it turns red, trembles where it is and is gone.
public sealed class DeckCount : MonoBehaviour
{
    const float Em = 1.9f, Apart = 0.063f;    // a letter's size, in squares, and the room between two, in letters
    const float Lift = 0.042f;                // just over the squares
    const float Ease = 0.4f;                  // seconds from one look to the next
    const float Refusal = 0.7f, Tremble = 0.35f, Swing = 0.08f, Swings = 3f;   // seconds; how far, in squares, and how many times
    const string Signs = "0123456789/";       // as they stand in the picture, one to a cell
    static readonly float[] Widths = { 0.727f, 0.601f, 0.639f, 0.637f, 0.709f, 0.647f, 0.693f, 0.627f, 0.711f, 0.693f, 0.347f };
    static readonly Color Refused = new Color32(255, 59, 47, 230);

    MeshRenderer _renderer;
    Mesh _mesh;
    Material _ink;
    string _text;
    Vector3 _middle, _across;
    float _side, _refusing = -1f;
    Color _color, _goal;

    // middle: of the squares. ahead: the way the letters stand up. side: one square's.
    public static DeckCount Create(Transform parent, Vector3 middle, Vector3 ahead, float side)
    {
        var go = new GameObject("DeckCount") { layer = BattleVisual.Layer };
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.LookRotation(ahead);
        var count = go.AddComponent<DeckCount>();
        (count._middle, count._across, count._side) = (middle + Vector3.up * Lift, go.transform.right, side);
        go.transform.position = count._middle;
        go.transform.localScale = Vector3.one * side;
        count._mesh = new Mesh { name = "Deck count" };
        go.AddComponent<MeshFilter>().sharedMesh = count._mesh;
        count._renderer = go.AddComponent<MeshRenderer>();
        count._ink = new Material(BattleVisual.LineMaterial) { mainTexture = AssetService.Get<Texture2D>("Textures/Digits") };
        count._renderer.sharedMaterial = count._ink;
        count._renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        count._renderer.sortingOrder = 6;
        count.Paint();
        return count;
    }

    public void Show(string text, Color color)
    {
        if (text != _text) Write(_text = text);
        if (color.a <= 0f) color = new Color(_color.r, _color.g, _color.b, 0f);   // it goes as it is
        else if (_color.a <= 0f) _color = new Color(color.r, color.g, color.b, 0f);
        _goal = color;
    }

    public void Refuse() => _refusing = 0f;

    void Update()
    {
        float dt = Time.unscaledDeltaTime, aside = 0f;
        if (_refusing >= 0f)
        {
            _refusing += dt;
            float left = Mathf.Clamp01(1f - _refusing / Tremble);
            aside = Mathf.Sin(_refusing / Tremble * Swings * 2f * Mathf.PI) * Swing * _side * left;
            _color = Refused;
            _color.a *= Mathf.Clamp01((Refusal - _refusing) / (Refusal - Tremble));
            if (_refusing >= Refusal) _refusing = -1f;
        }
        else _color = Vector4.MoveTowards(_color, _goal, dt / Ease);
        transform.position = _middle + _across * aside;
        Paint();
    }

    void Paint()
    {
        _renderer.enabled = _color.a > 0.004f;
        _ink.color = _color;
    }

    void Write(string text)
    {
        float width = -Apart;
        foreach (char sign in text) width += Widths[Signs.IndexOf(sign)] + Apart;
        var points = new List<Vector3>();
        var places = new List<Vector2>();
        var colors = new List<Color>();
        var faces = new List<int>();
        float x = -width / 2f;
        foreach (char sign in text)
        {
            int cell = Signs.IndexOf(sign), first = points.Count;
            float middle = x + Widths[cell] / 2f;
            foreach (var (h, v) in new[] { (0, 0), (0, 1), (1, 1), (1, 0) })
            {
                points.Add(new Vector3(middle + h - 0.5f, 0f, v - 0.5f) * Em);
                places.Add(new Vector2((cell + h) / (float)Signs.Length, v));
                colors.Add(Color.white);
            }
            faces.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            x += Widths[cell] + Apart;
        }
        _mesh.Clear();
        _mesh.SetVertices(points);
        _mesh.SetUVs(0, places);
        _mesh.SetColors(colors);
        _mesh.SetTriangles(faces, 0);
        _mesh.RecalculateBounds();
    }

    void OnDestroy()
    {
        Destroy(_mesh);
        Destroy(_ink);
    }
}
