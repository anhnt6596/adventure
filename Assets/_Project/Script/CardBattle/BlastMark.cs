using UnityEngine;

// The ground flash of a blast: a hot disc that swells out to the blast's edge in a blink, with a ring on that edge,
// then both are gone. Sized to the blast itself, so the area it hurt is the area it shows.
public class BlastMark : MonoBehaviour
{
    const float GrowTime = 0.1f, HoldTime = 0.25f;

    Transform _disc;
    float _t;

    public static void Show(Vector3 at, float radius, Color color)
    {
        var go = new GameObject("BlastMark") { layer = BattleVisual.Layer };
        go.transform.position = new Vector3(at.x, 0.03f, at.z);
        var mark = go.AddComponent<BlastMark>();
        mark._disc = new GameObject("Swell").transform;   // scaled as a whole, the disc inside keeps its own size
        mark._disc.SetParent(go.transform, false);
        mark._disc.localScale = new Vector3(0f, 1f, 0f);
        BattleVisual.Disc(mark._disc, radius, new Color(color.r, color.g, color.b, 0.45f));
        BattleVisual.Ring(go.transform, radius, new Color(color.r, color.g, color.b, 0.9f));
    }

    void Update()
    {
        _t += Time.deltaTime;
        float k = Mathf.Clamp01(_t / GrowTime);
        float s = 1f - (1f - k) * (1f - k);
        _disc.localScale = new Vector3(s, 1f, s);
        if (_t >= GrowTime + HoldTime) Destroy(gameObject);
    }
}
