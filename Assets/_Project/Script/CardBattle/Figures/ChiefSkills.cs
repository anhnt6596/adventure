using UnityEngine;

// Tù trưởng's skills, presentation only (Docs/design/BATTLE.md, Tù trưởng; ported from Docs/ui-mockups/dragon-palm.js).
// Cast: he stands, lifts the staff, thrusts it at the deck and its skull shoots a stream of magic smoke to each hound's
// place; each hound appears in its puff, then lives on its own: it runs over the ramp and the bridge to the cat house,
// bites it once and vanishes. Passive: now and then, from his chair, he draws the staff back and thrusts it; a ball of
// magic smoke flies to the densest group of cats and bursts into a low cloud that slows them and takes HP every second.
// Everything is placed in the island's frame (Unity x and z as the mockup's island has them). Timings, sizes and HP
// are demo values.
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
    static readonly float[] Turns = { .14f, -.28f, .04f };
    static readonly Vector3 Skull = new Vector3(0f, 1.02f, 0f);
    const float HoundScale = .558f, RunSpeed = 2.4f, BiteZ = 12.74f, FollowTo = 4.5f;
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

    // A hound on its own clock: appear, run, bite, vanish, off.
    enum State { Off, Appear, Run, Bite, Vanish }
    readonly HoundFigure[] _dogs = new HoundFigure[3];
    readonly State[] _state = new State[3];
    readonly float[] _clock = new float[3], _run = new float[3], _ran = new float[3], _startZ = new float[3];

    // The camera of the cast, as Dragon Palm's: from him out to the deck, then a short follow of the pack.
    Camera _camera;
    Vector3 _returnEye;
    Quaternion _returnRotation;
    float _returnFov, _follow, _back = -1f;
    Vector3 _pack;
    public bool Following => _camera != null;

    public bool Busy => _t >= 0f;

    public void Setup(Transform island, SkillCats cats)
    {
        _island = island;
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
        for (int i = 0; i < _dogs.Length; i++)
        {
            _dogs[i] = HoundFigure.Create((HoundFigure.Coat)i, _fx, HoundScale);
            _dogs[i].Show(false, false);
        }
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

    // count: 1 to 3 hounds. follow: the camera to take over for the cast's own shot, or null.
    public void Cast(int count, Camera follow)
    {
        if (Busy || !_cast.Actor.Seated) return;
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
        _follow = 0f;
        _back = -1f;
        if (follow != null && _camera == null)
        {
            _camera = follow;
            _returnEye = follow.transform.position;
            _returnRotation = follow.transform.rotation;
            _returnFov = follow.fieldOfView;
        }
    }

    void Update()
    {
        if (_island == null) return;
        float dt = Time.deltaTime;
        if (_t >= 0f) Play(dt);
        Hounds(dt);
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
            if (h != null && previous < h.arrive && _t >= h.arrive) Spawn(s, h);
        }
        bool done = _t > _clip.End && System.Array.TrueForAll(_state, x => x == State.Off);
        if (done && !Following) _t = -1f;
        if (done && Following && _back < 0f) _back = 0f;
    }

    Vector3 Curve(int s, float u) => SkillFx.Bezier(_curves[s, 0], _curves[s, 1], _curves[s, 2], u);

    void Spawn(int i, Hound h)
    {
        var dog = _dogs[i];
        dog.transform.localPosition = Deck + new Vector3(h.x, 0f, h.z);
        dog.transform.localRotation = Quaternion.Euler(0f, -Turns[i] * Mathf.Rad2Deg, 0f);
        dog.Running = false;
        dog.Show(false, false);
        dog.Show(true);
        _state[i] = State.Appear;
        _clock[i] = _run[i] = _ran[i] = 0f;
        _startZ[i] = h.z;
    }

    void Hounds(float dt)
    {
        int running = 0;
        var centre = Vector3.zero;
        bool near = false;
        for (int i = 0; i < _dogs.Length; i++)
        {
            if (_state[i] == State.Off) continue;
            var dog = _dogs[i];
            _clock[i] += dt;
            if (_state[i] == State.Appear && _clock[i] >= .55f) { _state[i] = State.Run; _clock[i] = 0f; dog.Running = true; }
            if (_state[i] == State.Run)
            {
                _run[i] += dt;
                float r = _run[i], s = RunSpeed * (r < .3f ? r * r / .6f : r - .15f);
                _ran[i] = s;
                float z = Mathf.Min(BiteZ, _startZ[i] + s);
                dog.transform.localPosition = new Vector3(dog.transform.localPosition.x, 0f, Deck.z + z);
                dog.transform.localRotation = Quaternion.Euler(0f, -Turns[i] * (1f - SkillFx.Smooth(0f, .35f, r)) * Mathf.Rad2Deg, 0f);
                if (z >= BiteZ) { _state[i] = State.Bite; _clock[i] = 0f; dog.Running = false; dog.Bite(); }
                else
                {
                    running++;
                    centre += dog.transform.localPosition;
                    near |= s <= FollowTo;
                }
            }
            if (_state[i] == State.Bite && _clock[i] >= .75f) { _state[i] = State.Vanish; _clock[i] = 0f; dog.Show(false); }
            if (_state[i] == State.Vanish && _clock[i] >= .7f) _state[i] = State.Off;
        }
        // Follow from the moment the pack starts running, over its first stretch only.
        if (running > 0 && near)
        {
            _follow = Mathf.Min(1f, _follow + dt * 1.5f);
            _pack = centre / running;
            _pack.y = .6f;
        }
    }

    void LateUpdate()
    {
        if (!Following || _clip == null) return;
        float t = Mathf.Max(0f, Mathf.Min(_t, _clip.End)), release = _data.release;
        // As the mockup's closeOn(): just over his seat, the eye behind and above.
        var seat = Local(transform.position);
        Vector3 near = seat + new Vector3(0f, .02f, -.04f), nearOff = new Vector3(.46f, 2.25f, 3.75f), front = new Vector3(2.2f, 2.6f, 5.2f);
        float f = SkillFx.Smooth(release - .2f, release + .5f, t), w = _follow * _follow * (3f - 2f * _follow);
        var deck = Vector3.Lerp(Deck, seat, .35f);
        deck.y = .6f;
        var focus = Vector3.Lerp(Vector3.Lerp(near, deck, f), _pack, w);
        var offset = Vector3.Lerp(nearOff, front, f).normalized * Mathf.Lerp(nearOff.magnitude, front.magnitude, f);
        offset *= Mathf.Max(1f, 1.48f / _camera.aspect);
        var eye = _island.TransformPoint(focus + offset);
        var rotation = Quaternion.LookRotation(_island.TransformPoint(focus) - eye);
        float fov = 34f;
        if (_back >= 0f)
        {
            _back += Time.deltaTime;
            float b = SkillFx.Smooth(0f, .7f, _back);
            eye = Vector3.Lerp(eye, _returnEye, b);
            rotation = Quaternion.Slerp(rotation, _returnRotation, b);
            fov = Mathf.Lerp(fov, _returnFov, b);
            if (_back >= .7f) { EndShot(); _t = -1f; return; }
        }
        _camera.transform.SetPositionAndRotation(eye, rotation);
        _camera.fieldOfView = fov;
    }

    public void EndShot()
    {
        if (!Following) return;
        _camera.transform.SetPositionAndRotation(_returnEye, _returnRotation);
        _camera.fieldOfView = _returnFov;
        _camera = null;
        _back = -1f;
    }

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
