using UnityEngine;

// The ground flash of a blast: a hot disc that swells out to the blast's edge in a blink, with a ring on that edge,
// then both are gone, to rest for the next one. Sized to the blast itself, so the area it hurt is the area it shows.
public class BlastMark : MonoBehaviour
{
    const float GrowTime = 0.1f, HoldTime = 0.25f;

    static readonly LoosePool<BlastMark> Pool = new LoosePool<BlastMark>("BlastMark");

    Transform _swell;    // scaled as a whole, the disc inside keeps its own size
    GameObject _disc;
    LineRenderer _ring;
    float _t;

    public static void Show(Vector3 at, float radius, Color color)
    {
        Color fill = new Color(color.r, color.g, color.b, 0.45f), edge = new Color(color.r, color.g, color.b, 0.9f);
        var mark = Pool.Take(out bool fresh);
        mark.transform.position = new Vector3(at.x, 0.03f, at.z);
        if (fresh)
        {
            mark._swell = new GameObject("Swell").transform;
            mark._swell.SetParent(mark.transform, false);
            mark._disc = BattleVisual.Disc(mark._swell, radius, fill);
            mark._ring = BattleVisual.Ring(mark.transform, radius, edge);
        }
        else
        {
            BattleVisual.SetDisc(mark._disc, radius, fill);
            BattleVisual.SetRing(mark._ring, radius, edge);
        }
        mark._swell.localScale = new Vector3(0f, 1f, 0f);
        mark._t = 0f;
    }

    void Update()
    {
        _t += Time.deltaTime;
        float k = Mathf.Clamp01(_t / GrowTime);
        float s = 1f - (1f - k) * (1f - k);
        _swell.localScale = new Vector3(s, 1f, s);
        if (_t >= GrowTime + HoldTime) Pool.Rest(this);
    }
}
