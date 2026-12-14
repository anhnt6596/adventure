using UnityEngine;

// Ground shadow for a 3D mesh, in the same pipeline as SpriteShadow: a copy of the mesh drawn with the
// GroundShadow shaders, which shear every vertex onto the ground along the global sun (ShadowSun). With a
// ShadowComposite in the scene it only writes stencil, so it merges with every sprite shadow into one flat
// region instead of stacking; without one it draws its own colour.
//
// The copy is a child of the caster with an identity transform, so it follows every move, turn and scale
// the caster makes with nothing to tick.
public static class MeshShadow
{
    static Material _color, _stencil;

    public static void Attach(MeshFilter caster)
    {
        if (caster == null || caster.sharedMesh == null) return;

        var comp = ShadowComposite.Instance;
        bool merge = comp != null;
        var mat = merge ? Auto("Sprite/GroundShadowStencil", ref _stencil) : Auto("Sprite/GroundShadow", ref _color);
        if (mat == null) return;

        var go = new GameObject("Shadow") { layer = caster.gameObject.layer };
        go.transform.SetParent(caster.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = caster.sharedMesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (merge)
        {
            if (!string.IsNullOrEmpty(comp.SortingLayer)) r.sortingLayerName = comp.SortingLayer;
            r.sortingOrder = comp.SortingOrder - 1;   // stencil written before the fill reads it
        }
    }

    static Material Auto(string shader, ref Material cache)
    {
        if (cache != null) return cache;
        var s = Shader.Find(shader);
        if (s == null) { Debug.LogError($"[{nameof(MeshShadow)}] shader '{shader}' not found."); return null; }
        return cache = new Material(s);
    }
}
