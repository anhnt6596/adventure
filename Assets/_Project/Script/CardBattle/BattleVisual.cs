using System.Collections.Generic;
using UnityEngine;

// Placeholder look for a battle entity: one coloured primitive, lit and casting a shadow,
// that flashes when hit.
// Kept in one place so swapping in real art later touches nothing else.
public class BattleVisual : MonoBehaviour, ISwingView
{
    const float FlashTime = 0.08f;

    const float LeanBack = 0.07f;     // wind-up pull-back, fraction of the body's width
    const float Lunge = 0.15f;        // strike thrust, fraction of the body's width
    const float LungeTime = 0.15f;
    const float RingWidth = 0.05f;

    Renderer _renderer;
    Transform _mesh;
    Vector3 _rest, _restScale;
    Color _color;
    float _flash;

    Vector3 _swingDir;
    float _windUp, _windUpTime, _strike;

    static Material _lineMaterial;

    static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();

    // A new effect or shot that belongs to nobody on the field: all of them stand under one object, not loose in the scene.
    static Transform _effects;
    public static GameObject Loose(string name)
    {
        if (_effects == null) _effects = new GameObject("Effects").transform;   // it goes with its scene
        var go = new GameObject(name) { layer = Layer };
        go.transform.SetParent(_effects, false);
        return go;
    }

    public static BattleVisual Attach(GameObject owner, PrimitiveType shape, Vector3 size, Color color)
    {
        var mesh = Model(owner.transform, shape, size, color);

        var visual = owner.AddComponent<BattleVisual>();
        visual._renderer = mesh.GetComponent<Renderer>();
        visual._mesh = mesh.transform;
        visual._rest = mesh.transform.localPosition;
        visual._restScale = mesh.transform.localScale;
        visual._color = color;
        return visual;
    }

    // A primitive of the given size standing on its parent's ground: a body, or a placement ghost of one.
    public static GameObject Model(Transform parent, PrimitiveType shape, Vector3 size, Color color)
    {
        var mesh = Primitive(shape, parent, color);
        mesh.transform.localScale = size;
        // Unity's capsule and cylinder are two units tall, cube and sphere one: sit each on the ground.
        float halfHeight = shape == PrimitiveType.Capsule || shape == PrimitiveType.Cylinder ? size.y : size.y * 0.5f;
        mesh.transform.localPosition = new Vector3(0f, halfHeight, 0f);
        return mesh;
    }

    // A flat square on the ground.
    public static GameObject Plate(Transform parent, Vector2 size, Color color)
    {
        var plate = Primitive(PrimitiveType.Cube, parent, color);
        plate.transform.localScale = new Vector3(size.x, 0.01f, size.y);
        plate.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        return plate;
    }

    // A flat disc on the ground: placement previews, range rings, node pads.
    public static GameObject Disc(Transform parent, float radius, Color color)
    {
        var disc = Primitive(PrimitiveType.Cylinder, parent, color);
        disc.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        SetDisc(disc, radius, color);
        return disc;
    }

    public static void SetDisc(GameObject disc, float radius, Color color)
    {
        disc.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
        Recolor(disc, color);
    }

    public static void Recolor(GameObject go, Color color) => go.GetComponent<Renderer>().sharedMaterial = Material(color);

    public void Flash()
    {
        if (_renderer == null) return;
        _flash = FlashTime;
        _renderer.sharedMaterial = Material(Color.white);
    }

    // A melee blow: lean back over the wind-up, then thrust toward the target when it lands.
    public void WindUp(Vector3 direction, float duration)
    {
        _swingDir = direction;
        _windUpTime = Mathf.Max(0.01f, duration);
        _windUp = 0f;
        _strike = 0f;
    }

    public void Strike(Vector3 direction)
    {
        _swingDir = direction;
        _windUpTime = 0f;
        _strike = LungeTime;
    }

    // A thin circle on the ground: reach of a tower, a sight radius.
    public static LineRenderer Ring(Transform parent, float radius, Color color)
    {
        var go = new GameObject("Ring") { layer = Layer };
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = LineMaterial;
        line.useWorldSpace = false;
        line.loop = true;
        line.startWidth = line.endWidth = RingWidth;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        SetRing(line, radius, color);
        return line;
    }

    public static void SetRing(LineRenderer line, float radius, Color color)
    {
        const int Segments = 72;
        line.positionCount = Segments;
        line.startColor = line.endColor = color;
        for (int i = 0; i < Segments; i++)
        {
            float a = Mathf.PI * 2f * i / Segments;
            line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
        }
    }

    public static Material LineMaterial
    {
        get
        {
            if (_lineMaterial == null) _lineMaterial = new Material(Shader.Find("Sprites/Default"));
            return _lineMaterial;
        }
    }

    void Update()
    {
        if (_flash > 0f)
        {
            _flash -= Time.deltaTime;
            if (_flash <= 0f && _renderer != null) _renderer.sharedMaterial = Material(_color);
        }
        if (_mesh == null) return;

        float body = _restScale.x;
        Vector3 offset = Vector3.zero;
        if (_windUpTime > 0f)
        {
            _windUp = Mathf.Min(_windUp + Time.deltaTime, _windUpTime);
            offset = -_swingDir * (LeanBack * body * Mathf.SmoothStep(0f, 1f, _windUp / _windUpTime));
        }
        else if (_strike > 0f)
        {
            _strike -= Time.deltaTime;
            offset = _swingDir * (Lunge * body * Mathf.Max(0f, _strike) / LungeTime);
        }
        _mesh.position = transform.TransformPoint(_rest) + offset;
    }

    // Taller by a factor, still standing on the ground.
    public void StretchUp(float factor)
    {
        _restScale.y *= factor;
        _rest.y *= factor;
        _mesh.localScale = new Vector3(_mesh.localScale.x, _restScale.y, _mesh.localScale.z);
        _mesh.position = transform.TransformPoint(_rest);
    }

    // The game camera renders only this layer; anything drawn on another one is invisible.
    public static int Layer => LayerMask.NameToLayer("World");

    static GameObject Primitive(PrimitiveType shape, Transform parent, Color color)
    {
        var go = GameObject.CreatePrimitive(shape);
        Destroy(go.GetComponent<Collider>());
        go.layer = Layer;
        go.transform.SetParent(parent, false);
        go.GetComponent<Renderer>().sharedMaterial = Material(color);
        return go;
    }

    // A shared alpha-blended material whose colour is set per renderer through a MaterialPropertyBlock,
    // for things that fade without minting a material per alpha step.
    public static Material Blended => Material(new Color(1f, 1f, 1f, 0.999f));

    static Material Material(Color color)
    {
        if (Materials.TryGetValue(color, out var m) && m != null) return m;

        // Solid pieces are lit like models; see-through ones (pads, previews, overlays) stay flat.
        var shader = color.a >= 1f ? Shader.Find("Battle/BandedLit") : null;
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        m = new Material(shader);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        m.color = color;
        if (color.a < 1f && m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        Materials[color] = m;
        return m;
    }
}
