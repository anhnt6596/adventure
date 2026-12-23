using UnityEngine;

// A big building coming down: it shudders as bits burst off it here and there, then drops into the ground, leaning, in
// a cloud of dust, and leaves rubble where it stood. Takes the body off whatever is dying, so it outlives it.
public sealed class Collapse : MonoBehaviour
{
    public const float Crumble = 1.1f, Sink = .9f;    // seconds: it shudders, then goes down
    const float BurstEvery = .1f;
    static readonly Color Dust = new Color(.76f, .68f, .55f), DustPale = new Color(.88f, .83f, .73f);

    Transform _body;
    Vector3 _from;
    Quaternion _turn;
    float _width, _height, _t, _burst;
    bool _down, _part;
    Color[] _bits;

    // width and height: the building's, in the world. bits: the colours of what flies off it.
    public static void Go(Vector3 at, float width, float height, Transform body, params Color[] bits)
    {
        body.SetParent(null, true);
        Begin(at, width, height, body, bits);
    }

    // As above for a part of something that stays: it goes down where it hangs, and is hidden once gone.
    public static void GoPart(Vector3 at, float width, float height, Transform part, params Color[] bits) =>
        Begin(at, width, height, part, bits)._part = true;

    static Collapse Begin(Vector3 at, float width, float height, Transform body, Color[] bits)
    {
        var c = new GameObject("Collapse") { layer = BattleVisual.Layer }.AddComponent<Collapse>();
        c.transform.position = new Vector3(at.x, 0f, at.z);
        c._width = width;
        c._height = height;
        c._bits = bits;
        c._body = body;
        (c._from, c._turn) = (body.position, body.rotation);
        return c;
    }

    void Update()
    {
        _t += Time.deltaTime;
        if (_t < Crumble)
        {
            float k = _t / Crumble;
            if (_body != null) _body.position = _from + Vector3.Scale(Random.insideUnitSphere, new Vector3(1f, .3f, 1f)) * (.012f * _width * (.4f + k));
            for (_burst += Time.deltaTime; _burst >= BurstEvery; _burst -= BurstEvery) Burst();
            return;
        }
        if (!_down) Fall();
        if (_body == null) { enabled = false; return; }
        float s = Mathf.Clamp01((_t - Crumble) / Sink);
        s *= s;   // gathers speed as it goes
        _body.SetPositionAndRotation(_from + Vector3.down * (1.15f * _height * s), Quaternion.Euler(7f * s, 0f, -9f * s) * _turn);
        if (s < 1f) return;
        if (_part) _body.gameObject.SetActive(false);
        else Destroy(_body.gameObject);
        enabled = false;
    }

    // A piece of it bursts off somewhere on its outside.
    void Burst()
    {
        float a = Random.value * 2f * Mathf.PI;
        var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        var at = transform.position + way * (.45f * _width) + Vector3.up * (_height * Random.Range(.1f, .8f));
        var puff = Spray.Create(.6f, -1f);
        for (int i = 0; i < 4; i++)
            puff.Add(at + Random.insideUnitSphere * (.08f * _width), way * .8f + Random.insideUnitSphere * .5f, _width * Random.Range(.08f, .14f), i % 2 == 0 ? Dust : DustPale);
        var chips = Spray.Create(.9f, 9f);
        for (int i = 0; i < 4; i++)
            chips.Add(at, way * Random.Range(1f, 2.6f) + Vector3.up * Random.Range(1f, 3f), _width * Random.Range(.03f, .06f), Bit(i));
    }

    void Fall()
    {
        _down = true;
        BlastMark.Show(transform.position, .8f * _width, Dust);
        // Dust rolling out along the ground all round, and a column of it where the building stands.
        var ring = Spray.Create(1.5f, -.3f);
        for (int i = 0; i < 28; i++)
        {
            float a = (i + Random.value) / 28f * 2f * Mathf.PI;
            var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            ring.Add(transform.position + way * (.4f * _width) + Vector3.up * (.06f * _width), way * (_width * Random.Range(.25f, .55f)),
                _width * Random.Range(.16f, .28f), i % 2 == 0 ? Dust : DustPale);
        }
        var column = Spray.Create(1.7f, -.8f);
        for (int i = 0; i < 20; i++)
        {
            var off = Random.insideUnitSphere * (.4f * _width);
            column.Add(transform.position + new Vector3(off.x, _height * Random.Range(.05f, .6f), off.z), off * .6f + Vector3.up * .5f,
                _width * Random.Range(.18f, .32f), i % 2 == 0 ? Dust : DustPale);
        }
        var chips = Spray.Create(1.2f, 9f);
        for (int i = 0; i < 24; i++)
        {
            var way = Random.onUnitSphere;
            chips.Add(transform.position + Vector3.up * (.4f * _height), new Vector3(way.x * 3f, 2f + 3f * Random.value, way.z * 3f),
                _width * Random.Range(.04f, .09f), Bit(i));
        }
        if (_body == null) return;
        for (int i = 0; i < 18; i++)
        {
            float a = i * 2.4f, r = .42f * _width * Mathf.Sqrt((i + .5f) / 18f);
            var size = _width * new Vector3(Random.Range(.07f, .15f), Random.Range(.04f, .1f), Random.Range(.07f, .13f));
            BlockFigure.Cube(transform, new Vector3(Mathf.Cos(a) * r, .35f * size.y, Mathf.Sin(a) * r), size, Bit(i),
                new Vector3(Random.Range(-18f, 18f), Random.value * 360f, Random.Range(-18f, 18f)), solo: true);
        }
    }

    Color Bit(int i) => _bits[i % _bits.Length];
}
