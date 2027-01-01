using System.Collections.Generic;
using UnityEngine;

// A Blender figure (ModelKey, see Docs/art/MODELS.md) put into the world on the Look materials it
// imported with (ModelImport), its side colour, hit flash and fade set per renderer through a property block.
public class FigureModel : MonoBehaviour
{
    static readonly int SideId = Shader.PropertyToID("_SideColor");
    static readonly int FlashId = Shader.PropertyToID("_Flash");
    static readonly int HitId = Shader.PropertyToID("_Hit");
    static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
    static readonly int FadeId = Shader.PropertyToID("_Fade");

    Renderer[] _renderers;
    readonly List<Renderer> _casters = new List<Renderer>();
    MaterialPropertyBlock _block, _still;
    Color _side;
    float _flash, _fade = 1f;

    public static FigureModel Spawn(string name, Transform parent, Color side)
    {
        var go = Place(name, parent);
        if (go == null) return null;
        var model = go.AddComponent<FigureModel>();
        model._renderers = go.GetComponentsInChildren<Renderer>(true);
        model._block = new MaterialPropertyBlock();
        model._side = side;
        model.Apply();
        return model;
    }

    // The bare model, its parts under their parents: for what never changes colour, flashes or fades (scenery).
    public static GameObject Place(string name, Transform parent)
    {
        var source = AssetService.Get<GameObject>(ModelKey.Of(name));
        if (source == null)
        {
            Debug.LogError($"[FigureModel] no model '{ModelKey.Of(name)}'.");
            return null;
        }

        var go = Instantiate(source, parent, false);
        go.name = name;
        Nest(go.transform);
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = parent != null ? parent.gameObject.layer : BattleVisual.Layer;
        return go;
    }

    // The FBX hangs every part on its root (Tools/Blender/lib.py): one named <part><<parent> goes back under its
    // parent, where it stays, and takes its own name back.
    static void Nest(Transform model)
    {
        var all = model.GetComponentsInChildren<Transform>(true);
        var byName = new Dictionary<string, Transform>();
        foreach (var t in all) byName[t.name.Split('<')[0]] = t;
        foreach (var t in all)
        {
            int cut = t.name.IndexOf('<');
            if (cut < 0) continue;
            string parent = t.name.Substring(cut + 1);
            t.name = t.name.Substring(0, cut);
            if (byName.TryGetValue(parent, out var p)) t.SetParent(p, true);
            else Debug.LogWarning($"[FigureModel] '{t.name}' is under '{parent}', which the model has not.");
        }
    }

    // A code-built figure's model (BlockBake), hung on the pivots its code built under root: each mesh "@<path>" on
    // the pivot at that path (find gives it), each "#<path>" (those of its boxes that cast a shadow) there as the
    // shadow only. The shown meshes cast none of their own: the "#" ones are the shadow's shape.
    public static FigureModel Attach(string name, Transform root, Color side, System.Func<string, Transform> find)
    {
        var model = Spawn(name, root, side);
        if (model == null) return null;
        var shown = new List<Renderer>();
        foreach (var r in model._renderers)
        {
            string n = r.name;
            if (n.Length == 0 || (n[0] != '@' && n[0] != '#')) continue;
            var t = r.transform;
            var pivot = find(n.Substring(1));
            if (pivot == null)
            {
                Debug.LogWarning($"[FigureModel] '{name}' has no pivot '{n.Substring(1)}': its code changed since it was dumped.");
                r.enabled = false;
                continue;
            }
            // The mesh is in its pivot's frame: it sits on the pivot as it sat on the root, import's axes and scale kept.
            Matrix4x4 rel = root.worldToLocalMatrix * t.localToWorldMatrix;
            t.SetParent(pivot, false);
            t.localPosition = rel.GetColumn(3);
            t.localRotation = rel.rotation;
            t.localScale = rel.lossyScale;
            if (n[0] == '@')
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                shown.Add(r);
                continue;
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            model._casters.Add(r);
        }
        model._renderers = shown.ToArray();
        model.Apply();
        return model;
    }

    // A named part or attach point anywhere under the model, or null.
    public Transform Part(string name)
    {
        foreach (var t in GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    public Color Side
    {
        get => _side;
        set { _side = value; Apply(); }
    }

    // When set, only the renderers under it flash; the rest of the model stays its colours.
    public Transform FlashOnly
    {
        get => _flashOnly;
        set { _flashOnly = value; Apply(); }
    }
    Transform _flashOnly;

    // What Flash paints it: white unless set.
    public Color FlashColor
    {
        get => _flashColor;
        set { _flashColor = value; Apply(); }
    }
    Color _flashColor = Color.white;

    // 0 shows the model's own colours, 1 paints it over with the flash colour.
    public float Flash
    {
        get => _flash;
        set { _flash = value; Apply(); }
    }

    // How white a blow has just left it, over its light and shade.
    public float Hit
    {
        set { _hit = value; Apply(); }
    }
    float _hit;

    // 1 solid, 0 gone, dithered between.
    public float Fade
    {
        get => _fade;
        set { _fade = value; Apply(); }
    }

    void Apply()
    {
        _block.SetColor(SideId, _side);
        _block.SetFloat(FlashId, _flash);
        _block.SetFloat(HitId, _hit);
        _block.SetColor(FlashColorId, _flashColor);
        _block.SetFloat(FadeId, _fade);
        if (_flashOnly != null)
        {
            if (_still == null) _still = new MaterialPropertyBlock();
            _still.SetColor(SideId, _side);
            _still.SetFloat(FlashId, 0f);
            _still.SetFloat(FadeId, _fade);
        }
        foreach (var r in _renderers)
            if (r != null) r.SetPropertyBlock(_flashOnly == null || r.transform.IsChildOf(_flashOnly) ? _block : _still);
        foreach (var r in _casters)
            if (r != null) r.SetPropertyBlock(_block);
    }
}
