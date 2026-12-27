using UnityEngine;
using UnityEngine.Rendering;

// Blocks of smoke that burst round a figure, hide it while it is shown or taken away, and drift off.
// Keep the effect outside the visual so the last puffs survive a dismissal.
// Pass a presentation object rooted at its feet, never the gameplay controller.
public sealed class SmokeBomb : MonoBehaviour
{
    const float Side = 1.6f;   // a block's, to its puff's reach: enough to hide who stands inside
    readonly Transform[] _puffs = new Transform[24];
    GameObject _visual;
    bool _show;
    float _age;

    public static SmokeBomb Attach(GameObject visual, float worldHeight)
    {
        var fx = new GameObject("SmokeBomb").AddComponent<SmokeBomb>();
        fx._visual = visual;
        fx.transform.localScale = Vector3.one * worldHeight;
        fx.transform.SetParent(visual.transform.parent, true);
        var block = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        for (int i = 0; i < fx._puffs.Length; i++)
        {
            var puff = new GameObject("Puff") { layer = visual.layer };
            puff.transform.SetParent(fx.transform, false);
            puff.AddComponent<MeshFilter>().sharedMesh = block;
            var renderer = puff.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Color32 color = i < 8 ? new Color32(182, 189, 199, 255)
                : i < 16 ? new Color32(237, 234, 225, 255) : new Color32(255, 243, 212, 255);
            renderer.sharedMaterial = BlockFigure.Material(color, false);
            fx._puffs[i] = puff.transform;
        }
        fx.gameObject.SetActive(false);
        return fx;
    }

    public void Show(bool visible)
    {
        _show = visible;
        _age = 0f;
        transform.position = _visual.transform.position;
        foreach (var puff in _puffs) puff.localScale = Vector3.zero;
        gameObject.SetActive(true);
    }

    void LateUpdate()
    {
        if (!_visual) { Destroy(gameObject); return; }
        _age += Time.deltaTime;
        if (_age >= .12f && _visual.activeSelf != _show) _visual.SetActive(_show);
        if (_age >= .68f) { gameObject.SetActive(false); return; }

        float pop = 1f - Mathf.Pow(1f - Mathf.Clamp01(_age / .14f), 3f);
        for (int i = 0; i < _puffs.Length; i++)
        {
            int band = i / 8, k = i % 8;
            float a = k * Mathf.PI / 4f + band * .42f;
            float u = Mathf.Clamp01(_age / (.68f - .033f * (i * 5 % 7)));
            float fade = Mathf.SmoothStep(1f, 0f, (u - .29f) / .71f);
            float r = band == 0 ? .29f * pop + .34f * u : band == 1 ? .2f * pop + .26f * u : .51f * pop + .66f * u;
            float radius = band == 0 ? .32f : band == 1 ? .36f : .083f;
            float y = (band == 0 ? .19f : band == 1 ? .56f : .08f) + .105f * (k % 2);
            _puffs[i].localPosition = new Vector3(r * Mathf.Cos(a), y * pop + u * u * (band == 2 ? .23f : .82f), r * Mathf.Sin(a));
            _puffs[i].localScale = Vector3.one * (Side * radius * pop * fade);
        }
    }
}
