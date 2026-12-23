using UnityEngine;

// Tù trưởng's skills, presentation only (Docs/design/BATTLE.md, Tù trưởng; ported from Docs/ui-mockups/dragon-palm.js).
// Cast: he stands, lifts the staff, thrusts it at the deck and its skull shoots a stream of magic smoke to each hound's
// place, where the hound appears; what the hounds are and do from then on is the pack's own business. Passive: now and
// then, from his chair, he draws the staff back and thrusts it; a ball of
// magic smoke flies to the densest group of cats and bursts into a low cloud that slows them and takes HP every second.
// Everything is placed in the island's frame (Unity x and z as the mockup's island has them). Timings, sizes and HP
// are demo values.
public interface IHoundPack
{
    // The smoke of hound i of a cast has reached its place (world): it appears there. Answers its body.
    Transform Appear(int i, Vector3 at);
}

[DefaultExecutionOrder(100)]   // its shot over the camera rig's
public sealed class ChiefSkills : MonoBehaviour
{
    [System.Serializable]
    sealed class Hound
    {
        public float start, arrive, x, z;
    }

    [System.Serializable]
    sealed class CastClip : AdmiralCast.Clip
    {
        public float sitAt, castEnd;
        public Hound[] hounds;
    }

    [System.Serializable]
    sealed class CastData
    {
        public float release, rise, stream;
        public CastClip[] casts;
    }

    [System.Serializable]
    sealed class FogClip : AdmiralCast.Clip
    {
        public float release;
    }

    static CastData _data;
    static FogClip _fogClip;

    static readonly Vector3 Deck = new Vector3(40f, 0f, 34.56f);
    static readonly Vector3 Skull = new Vector3(0f, 1.02f, 0f);
    const int PuffsPer = 14;

    AdmiralCast _cast;
    Transform _island, _fx;
    SkillCats _cats;
    CastClip _clip;
    float _t = -1f;
    readonly Vector3[,] _curves = new Vector3[3, 3];
    readonly Transform[] _wisps = new Transform[8];
    readonly Transform[,] _puffs = new Transform[3, PuffsPer];
    readonly Transform[] _orbs = new Transform[3];
    Light _staffLight;

    IHoundPack _hounds;
    readonly Transform[] _called = new Transform[3];

    readonly SkillShot _shot = new SkillShot();
    float _follow, _held;    // how far the camera has gone over to the pack, 0 to 1; seconds since it let the pack run on
    Vector3 _pack;           // the middle of it, the camera's
    public bool Following => _shot.On;

    public bool Busy => _t >= 0f;

    // cats: whom the passive goes for, or null for no passive.
    public void Setup(Transform island, IHoundPack hounds, SkillCats cats = null)
    {
        _island = island;
        _hounds = hounds;
        _cats = cats;
        _data ??= AdmiralCast.Load<CastData>("AdmiralChiefCast");
        _fogClip ??= AdmiralCast.Load<FogClip>("AdmiralChiefFog");
        _cast = new AdmiralCast(GetComponent<AdmiralFigure>(), "Chief");
        _fx = new GameObject("ChiefFx") { layer = island.gameObject.layer }.transform;
        _fx.SetParent(island, false);
        var smoke = new[] { 0x58d8c8, 0xeefff6, 0x1d9aa6 };
        var mats = System.Array.ConvertAll(smoke, c => BlockFigure.Material(SkillFx.Hex(c), false));
        for (int i = 0; i < _wisps.Length; i++) _wisps[i] = Puff(mats[i % 2]);
        for (int s = 0; s < 3; s++)
        {
            for (int j = 0; j < PuffsPer; j++) _puffs[s, j] = Puff(mats[j % 3]);
            _orbs[s] = SkillFx.Piece("Orb", _fx, SkillFx.Cube, BlockFigure.Material(SkillFx.Hex(0xffc94a), false));
            _orbs[s].gameObject.SetActive(false);
        }
        _staffLight = SkillFx.Lamp("StaffLight", _fx, SkillFx.Hex(0x5fe8d6), 3f);
        BuildFog();
    }

    Transform Puff(Material material)
    {
        var t = SkillFx.Piece("Puff", _fx, SkillFx.Sphere, material);
        t.gameObject.SetActive(false);
        return t;
    }

    Vector3 Local(Vector3 world) => _island.InverseTransformPoint(world);
    Vector3 SkullAt => Local(_cast.Actor.PropPiece.TransformPoint(Skull));

    // False while he is still at his last cast. count: 1 to 3 hounds. follow: a camera to go with them and come back, or null.
    public bool Cast(int count, Camera follow)
    {
        if (Busy || !_cast.Actor.Seated) return false;
        if (_gesture >= 0f) { _gesture = -1f; _cast.Rest(); }
        _clip = _data.casts[Mathf.Clamp(count, 1, 3) - 1];
        // The streams leave the skull where it is at the release.
        _cast.Pose(_clip, _data.release);
        var from = SkullAt;
        for (int i = 0; i < _clip.hounds.Length; i++)
        {
            var h = _clip.hounds[i];
            var to = Deck + new Vector3(h.x, .32f, h.z);
            var mid = Vector3.Lerp(from, to, .5f) + new Vector3((h.x != 0f ? h.x : .2f) * .9f, .7f, 0f);
            _curves[i, 0] = from;
            _curves[i, 1] = mid;
            _curves[i, 2] = to;
        }
        _cast.Pose(_clip, 0f);
        _t = 0f;
        System.Array.Clear(_called, 0, _called.Length);
        _follow = _held = 0f;
        _pack = Deck + Vector3.up * .6f;
        _shot.Begin(follow);
        return true;
    }

    void Update()
    {
        if (_island == null) return;
        float dt = Time.deltaTime;
        if (_t >= 0f) Play(dt);
        if (Following) Watch(dt);
        Fog(dt);
    }

    void Play(float dt)
    {
        float previous = _t;
        _t += dt;
        float t = Mathf.Min(_t, _clip.End);
        if (_t <= _clip.End) _cast.Pose(_clip, t);
        else _cast.Rest();
        float release = _data.release, stream = _data.stream;
        float charge = SkillFx.Smooth(.4f, release - .05f, t) * (1f - SkillFx.Smooth(release, release + .25f, t));
        var tip = _t <= _clip.End && AdmiralCast.StandingAt(_clip, t) ? SkullAt : Local(transform.position);
        for (int i = 0; i < _wisps.Length; i++)
        {
            bool on = charge > 0f && _t <= _clip.End;
            _wisps[i].gameObject.SetActive(on);
            if (!on) continue;
            float a = i * Mathf.PI / 4f + t * 7f, r = .2f - .08f * charge;
            _wisps[i].localPosition = tip + new Vector3(Mathf.Cos(a) * r, .05f * Mathf.Sin(a * 2f + i), Mathf.Sin(a) * r);
            _wisps[i].localScale = Vector3.one * (2f * .055f * charge);
        }
        float flash = SkillFx.Smooth(release - .05f, release + .05f, t) * (1f - SkillFx.Smooth(release + .1f, release + .5f, t));
        _staffLight.transform.localPosition = tip;
        _staffLight.intensity = 1.5f * charge + 6f * flash;
        for (int s = 0; s < 3; s++)
        {
            var h = s < _clip.hounds.Length ? _clip.hounds[s] : null;
            for (int j = 0; j < PuffsPer; j++)
            {
                var puff = _puffs[s, j];
                float age = h == null ? -1f : t - (h.start + stream * j / PuffsPer);
                bool on = age >= 0f && age < .6f;
                puff.gameObject.SetActive(on);
                if (!on) continue;
                float a = j * 1.7f + age * 6f, r = .04f + .16f * age;
                puff.localPosition = Curve(s, (float)j / PuffsPer) + new Vector3(Mathf.Cos(a) * r, .25f * age + Mathf.Sin(a) * r * .6f, -Mathf.Sin(a) * r);
                puff.localScale = Vector3.one * (2f * .06f * (1f + 1.6f * age) * (1f - SkillFx.Smooth(.25f, .6f, age)));
            }
            float u = h == null ? -1f : (t - h.start) / stream;
            bool orb = u >= 0f && u < 1f;
            _orbs[s].gameObject.SetActive(orb);
            if (orb)
            {
                _orbs[s].localPosition = Curve(s, u);
                _orbs[s].localRotation = Quaternion.Euler(t * 9f * Mathf.Rad2Deg, t * 7f * Mathf.Rad2Deg, 0f);
                _orbs[s].localScale = Vector3.one * .08f;
            }
            if (h != null && previous < h.arrive && _t >= h.arrive) _called[s] = _hounds.Appear(s, _island.TransformPoint(Deck + new Vector3(h.x, 0f, h.z)));
        }
        if (_t > _clip.End && !Following) _t = -1f;
    }

    Vector3 Curve(int s, float u) => SkillFx.Bezier(_curves[s, 0], _curves[s, 1], _curves[s, 2], u);

    const float FollowTo = 1.5f;     // units of its run the camera goes with the pack
    const float Longest = 2f;        // seconds it waits at most for the pack to have run them
    const float ShotBack = .6f;      // seconds it then takes back to the battle's view

    // Goes with the pack from when it sets off, over the first stretch of its run only.
    void Watch(float dt)
    {
        int running = 0;
        bool near = false;
        var centre = Vector3.zero;
        for (int i = 0; i < _clip.hounds.Length; i++)
        {
            if (_called[i] == null) continue;
            var at = Local(_called[i].position);
            float run = Vector3.Distance(at, Deck + new Vector3(_clip.hounds[i].x, 0f, _clip.hounds[i].z));
            if (run < .05f) continue;
            running++;
            centre += at;
            near |= run <= FollowTo;
        }
        if (running > 0 || _follow > 0f) _follow = Mathf.Min(1f, _follow + dt * 1.5f);
        bool late = _t > _clip.hounds[^1].arrive + Longest;
        if (running > 0 && near && !late && _held <= 0f)
        {
            _pack = centre / running;
            _pack.y = .6f;
        }
        else if (_follow > 0f || late) _held += dt;
    }

    // As the mockup: just over his seat, then out in front of the ship on the deck where the hounds appear, and along
    // with them as they set off.
    void LateUpdate()
    {
        if (!Following || _t < 0f) return;
        if (_held >= ShotBack) { EndShot(); return; }
        float release = _data.release, f = SkillFx.Smooth(release - .2f, release + .5f, _t);
        var seat = Local(transform.position);
        Vector3 nearOff = new Vector3(.46f, 2.25f, 3.75f), front = new Vector3(2.2f, 2.6f, 5.2f);
        var deck = Vector3.Lerp(Deck, seat, .35f);
        deck.y = .6f;
        var focus = Vector3.Lerp(Vector3.Lerp(seat + new Vector3(0f, .02f, -.04f), deck, f), _pack, Mathf.SmoothStep(0f, 1f, _follow));
        var offset = Vector3.Lerp(nearOff, front, f).normalized * Mathf.Lerp(nearOff.magnitude, front.magnitude, f);
        offset *= Mathf.Max(1f, 1.48f / _shot.Camera.aspect);
        var eye = _island.TransformPoint(focus + offset);
        _shot.Place(eye, Quaternion.LookRotation(_island.TransformPoint(focus) - eye), 34f, SkillFx.Smooth(0f, ShotBack, _held));
    }

    public void EndShot() => _shot.End();

    void OnDisable() => EndShot();

    // ---- Passive: Mây mù ----

    const float Interval = 6f, Flight = .8f, Last = 4f, Radius = 1.5f;
    enum Phase { Wait, Aim, Fly, Cloud }
    Phase _phase;
    float _fogClock, _age, _gesture = -1f;
    Vector3 _at, _arcFrom, _arcMid;
    Transform _ball;
    readonly Transform[] _trail = new Transform[10], _cloud = new Transform[22];
    LineRenderer _edge;
    int _hits;
    bool _fogOn;

    public bool FogAuto
    {
        get => _fogOn;
        set
        {
            if (_fogOn == value) return;
            _fogOn = value;
            ResetFog();
        }
    }

    public string FogInfo => !_fogOn ? "" : _phase == Phase.Cloud ? $"Trúng {_hits} mèo" : _phase == Phase.Wait ? "Đang chờ" : "Thả mây mù";

    void BuildFog()
    {
        var fogMats = System.Array.ConvertAll(new[] { 0x6fe3d2, 0xd9fff6, 0x2a9fa8 }, c => SkillFx.Unlit(SkillFx.Hex(c, .55f)));
        _ball = SkillFx.Piece("FogBall", _fx, SkillFx.Cube, BlockFigure.Material(SkillFx.Hex(0x9ff5e6), false));
        for (int i = 0; i < _trail.Length; i++) _trail[i] = SkillFx.Piece("Trail", _fx, SkillFx.Sphere, fogMats[i % 3]);
        for (int i = 0; i < _cloud.Length; i++) _cloud[i] = SkillFx.Piece("Cloud", _fx, SkillFx.Sphere, fogMats[i % 3]);
        _edge = BattleVisual.Ring(_fx, 1f, SkillFx.Hex(0x55e0cc));
        ResetFog();
    }

    void ResetFog()
    {
        if (_gesture >= 0f) { _gesture = -1f; _cast.Rest(); }
        _fogClock = Interval - 1.5f;
        _phase = Phase.Wait;
        _age = 0f;
        _ball.gameObject.SetActive(false);
        _edge.gameObject.SetActive(false);
        foreach (var m in _trail) m.gameObject.SetActive(false);
        foreach (var m in _cloud) m.gameObject.SetActive(false);
        if (_cats != null) foreach (var c in _cats.All) { c.Slowed = false; c.FogTime = 0f; }
    }

    // The cat with the most others within the cloud's radius; ties go to the one nearest the ship.
    SkillCats.Cat Densest()
    {
        SkillCats.Cat best = null;
        float score = -1f;
        foreach (var c in _cats.All)
        {
            if (!c.Alive) continue;
            float n = -c.Z * 1e-3f;
            foreach (var o in _cats.All)
                if (o.Alive && Mathf.Sqrt((o.X - c.X) * (o.X - c.X) + (o.Z - c.Z) * (o.Z - c.Z)) <= Radius) n++;
            if (n > score) { score = n; best = c; }
        }
        return best;
    }

    void Fog(float dt)
    {
        if (!_fogOn || _cats == null) return;
        _fogClock += dt;
        _age += dt;
        float release = _fogClip.release;
        if (_phase == Phase.Wait && _fogClock >= Interval)
        {
            var target = Densest();
            if (target != null)
            {
                _at = new Vector3(target.X, .05f, target.Z);
                // Only from his chair at rest; while the cast has him standing the ball just leaves the skull.
                bool seated = _cast.Actor.Seated && !_cast.Active && _t < 0f;
                _gesture = seated ? 0f : -1f;
                _phase = Phase.Aim;
                _age = seated ? 0f : release;
                _fogClock = 0f;
            }
        }
        if (_gesture >= 0f)
        {
            _gesture += dt;
            if (_gesture >= _fogClip.End) { _gesture = -1f; _cast.Rest(); }
            else _cast.Pose(_fogClip, _gesture);
        }
        if (_phase == Phase.Aim && _age >= release)
        {
            _arcFrom = SkullAt;
            _arcMid = Vector3.Lerp(_arcFrom, _at, .5f) + Vector3.up * 2.6f;
            _phase = Phase.Fly;
            _age = 0f;
        }
        // The cloud bursts open just before the ball touches down, swallowing it.
        if (_phase == Phase.Fly && _age >= Flight - .12f) { _phase = Phase.Cloud; _age = 0f; _hits = 0; }
        if (_phase == Phase.Cloud && _age >= Last) { _phase = Phase.Wait; _age = 0f; }
        foreach (var c in _cats.All)
        {
            bool inside = _phase == Phase.Cloud && c.Alive &&
                          Mathf.Sqrt((c.X - _at.x) * (c.X - _at.x) + (c.Z - _at.z) * (c.Z - _at.z)) <= Radius;
            c.Slowed = inside;
            if (!inside) { c.FogTime = 0f; continue; }
            if (c.FogTime == 0f) _hits++;
            // HP goes once per whole second spent inside.
            c.FogTime += dt;
            while (c.FogTime >= 1f && c.Hp > 0) { c.FogTime -= 1f; c.Hp--; }
            if (c.Hp <= 0) { c.Dead = 2f; c.Slowed = false; }
        }
        _ball.gameObject.SetActive(_phase == Phase.Fly);
        for (int i = 0; i < _trail.Length; i++)
        {
            float u = _age / Flight - i * .035f;
            bool on = _phase == Phase.Fly && u > 0f;
            _trail[i].gameObject.SetActive(on);
            if (!on) continue;
            _trail[i].localPosition = SkillFx.Bezier(_arcFrom, _arcMid, _at, Mathf.Min(1f, u));
            _trail[i].localScale = Vector3.one * (2f * (.09f * (1f - (float)i / _trail.Length) + .03f));
        }
        if (_ball.gameObject.activeSelf)
        {
            _ball.localPosition = SkillFx.Bezier(_arcFrom, _arcMid, _at, Mathf.Min(1f, _age / Flight));
            _ball.localRotation = Quaternion.Euler(_age * 9f * Mathf.Rad2Deg, _age * 7f * Mathf.Rad2Deg, 0f);
            _ball.localScale = Vector3.one * .16f;
        }
        bool show = _phase == Phase.Cloud;
        float grow = 1f - Mathf.Pow(1f - Mathf.Min(1f, _age / .22f), 3f), fade = 1f - SkillFx.Smooth(Last - .6f, Last, _age);
        _edge.gameObject.SetActive(show);
        if (show)
        {
            _edge.transform.localPosition = _at;
            _edge.transform.localScale = Vector3.one * (Radius * grow);
            var edge = SkillFx.Hex(0x55e0cc, .9f * fade);
            _edge.startColor = _edge.endColor = edge;
        }
        for (int i = 0; i < _cloud.Length; i++)
        {
            _cloud[i].gameObject.SetActive(show);
            if (!show) continue;
            float a = i * 2.4f + _age * .6f * (i % 2 == 1 ? 1f : -1f), r = Radius * (.2f + .7f * ((i * 7) % 11) / 10f) * grow;
            _cloud[i].localPosition = new Vector3(_at.x + Mathf.Cos(a) * r, .18f + .22f * ((i * 5) % 3) / 2f + .05f * Mathf.Sin(_age * 2f + i),
                _at.z - Mathf.Sin(a) * r);
            _cloud[i].localScale = Vector3.one * (2f * (.32f + .14f * ((i * 3) % 4) / 3f) * grow * fade);
        }
    }
}
