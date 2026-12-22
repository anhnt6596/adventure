using UnityEngine;

// Lady Frost's skills, presentation only (Docs/design/BATTLE.md, Bà Sương; ported from Docs/ui-mockups/dragon-palm.js).
// Cast, Mưa băng: she tosses her umbrella up as she stands; it opens out huge and glides to the cat house, a sleet of
// ice needles and snow falling under it, a cold light in its canopy, glitter behind it and frost on the ground; every
// cat the rain touches freezes for the upgrade's seconds. Over the cat house it shrinks away, pops back into her paw
// and she sits. Passive, Tia băng: now and then, from her chair, she levels the umbrella like a lance and a beam of ice
// from its tip freezes the cat nearest the bridge. Everything is placed in the island's frame (Unity x and z as the
// mockup's island has them). Timings and sizes are demo values. Who stands in the rain or the beam, and what the ice does
// to them, is the targets' own business.
public interface IFrostTargets
{
    // The rain is falling here now (world), within this radius; cast tells one rain from the next.
    void Rained(Vector3 at, float radius, int cast);
    // Whom the beam goes for now, or null.
    Transform BeamTarget();
    // Where on it the beam strikes (world).
    Vector3 Chest(Transform target);
    void Beamed(Transform target);
}

[DefaultExecutionOrder(100)]   // its shot over the camera rig's
public sealed class FrostSkills : MonoBehaviour
{
    [System.Serializable]
    sealed class CastClip : AdmiralCast.Clip
    {
        public float toss, apex, glideEnd, gone, back, frostEnd;
    }

    [System.Serializable]
    sealed class BeamClip : AdmiralCast.Clip
    {
        public float charge, shot;
    }

    static CastClip _clip;
    static BeamClip _beamClip;

    // The rain's front edge stops at the face of the cat house (z 48.2).
    const float SkyY = 4.6f, CanopyR = 2.6f, RainFall = .45f, GlideTo = 48.2f - CanopyR, Wind = .35f;
    static readonly Vector3 Tip = new Vector3(0f, 1.08f, 0f);

    AdmiralCast _cast;
    Transform _island, _fx, _flyer, _glow, _frost;
    LineRenderer _frostEdge;
    Light _coldLight, _pawLight;
    Material _glowMat, _frostMat;
    SkillFx.Batch _drops, _burst, _trail, _flakes, _patches;
    IFrostTargets _targets;
    float _t = -1f, _flyerBase = 1f, _flyerTop = 1f;
    Vector3 _thrownFrom;
    int _castId;

    public bool Busy => _t >= 0f;

    readonly SkillShot _shot = new SkillShot();
    public bool Following => _shot.On;

    public void Setup(Transform island, IFrostTargets targets)
    {
        _island = island;
        _targets = targets;
        _clip ??= AdmiralCast.Load<CastClip>("AdmiralFrostCast");
        _beamClip ??= AdmiralCast.Load<BeamClip>("AdmiralFrostBeam");
        _cast = new AdmiralCast(GetComponent<AdmiralFigure>(), "Frost");
        _fx = new GameObject("FrostFx") { layer = island.gameObject.layer }.transform;
        _fx.SetParent(island, false);

        // The umbrella in flight: a copy of the one in her paw, measured at its own size.
        _flyer = new GameObject("Umbrella") { layer = _fx.gameObject.layer }.transform;
        _flyer.SetParent(_fx, false);
        AdmiralFigure.Model("AdmiralFrostProp", _flyer);
        var bounds = new Bounds(_flyer.position, Vector3.zero);
        foreach (var r in _flyer.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
        _flyerBase = Mathf.Max(bounds.size.x, bounds.size.z) / 2f;
        _flyerTop = bounds.max.y - _flyer.position.y;
        _flyer.gameObject.SetActive(false);

        _coldLight = SkillFx.Lamp("ColdLight", _fx, SkillFx.Hex(0x9fe0ff), 10f);
        _pawLight = SkillFx.Lamp("PawLight", _fx, SkillFx.Hex(0xc8f0ff), 4f);
        _glowMat = SkillFx.Unlit(Color.white, true, SkillFx.Glow);
        _glow = SkillFx.Piece("Glow", _fx, SkillFx.Quad, _glowMat);
        var spark = SkillFx.Unlit(SkillFx.Hex(0xdff6ff), true);
        _drops = new SkillFx.Batch(SkillFx.Octahedron, SkillFx.Unlit(SkillFx.Hex(0xe4f7ff, .9f), true), 320, _island);
        _burst = new SkillFx.Batch(SkillFx.Octahedron, spark, 26, _island);
        _trail = new SkillFx.Batch(SkillFx.Octahedron, spark, 70, _island);
        _flakes = new SkillFx.Batch(SkillFx.Octahedron, SkillFx.Unlit(Color.white), 140, _island);
        _patches = new SkillFx.Batch(SkillFx.Heptagon, SkillFx.Unlit(SkillFx.Hex(0xe8f7ff, .75f)), 48, _island);
        _frostMat = SkillFx.Unlit(SkillFx.Hex(0xd9f4ff, 0f));
        _frost = SkillFx.Piece("Frost", _fx, SkillFx.Disc, _frostMat);
        _frostEdge = BattleVisual.Ring(_fx, CanopyR * 1.05f, SkillFx.Hex(0xeefaff, 0f));
        BuildBeam();
        Hide();
    }

    void Hide()
    {
        _flyer.gameObject.SetActive(false);
        _glow.gameObject.SetActive(false);
        _frost.gameObject.SetActive(false);
        _frostEdge.gameObject.SetActive(false);
        _coldLight.intensity = _pawLight.intensity = 0f;
    }

    Vector3 Local(Vector3 world) => _island.InverseTransformPoint(world);

    // False while she is still at her last cast. follow: a camera to go with the rain and come back, or null.
    public bool Cast(Camera follow)
    {
        if (Busy || !_cast.Actor.Seated) return false;
        if (_gesture >= 0f) { _gesture = -1f; _cast.Rest(); }
        // Where the umbrella leaves her paw.
        _cast.Pose(_clip, _clip.toss);
        _thrownFrom = Local(_cast.Actor.PropPiece.position);
        _cast.Pose(_clip, 0f);
        _t = 0f;
        _castId++;
        _shot.Begin(follow);
        return true;
    }

    // One unbroken flight from her paw: up and forward together from the throw, rising fast and easing into the sky
    // height, moving forward from the first moment and slowing over the cat house, where it shrinks away.
    static float Ease(float x) => .55f * x + .45f * Mathf.Sin(x * Mathf.PI / 2f);

    Vector3 UmbrellaAt(float t)
    {
        float u = Mathf.Clamp01((t - _clip.toss) / (_clip.glideEnd - _clip.toss)), lift = Mathf.Clamp01((t - _clip.toss) / (_clip.apex - _clip.toss));
        return new Vector3(Mathf.Lerp(_thrownFrom.x, 40f, 1f - (1f - lift) * (1f - lift)), 0f, Mathf.Lerp(_thrownFrom.z, GlideTo, Ease(u)));
    }

    float HeightAt(float t)
    {
        float lift = Mathf.Clamp01((t - _clip.toss) / (_clip.apex - _clip.toss));
        return Mathf.Lerp(_thrownFrom.y, SkyY, 1f - Mathf.Pow(1f - lift, 3f));
    }

    bool Raining(float t) => t >= _clip.toss && t < _clip.glideEnd;

    // The share of drops falling: a few from the throw, building up as the canopy opens, thinning out before the end.
    float Density(float t) => SkillFx.Smooth(_clip.toss, _clip.apex + .25f, t) * (1f - SkillFx.Smooth(_clip.glideEnd - .5f, _clip.glideEnd, t));

    void Update()
    {
        if (_island == null) return;
        float dt = Time.deltaTime;
        if (_t >= 0f)
        {
            _t += dt;
            if (_t <= _clip.End) Frame(_t);
            else
            {
                _cast.Rest();
                Hide();
                _t = -1f;
                EndShot();
            }
        }
        Beam(dt);
        if (_t >= 0f && Raining(_t)) _targets.Rained(_island.TransformPoint(UmbrellaAt(_t)), CanopyR, _castId);
    }

    void Frame(float t)
    {
        _cast.Pose(_clip, t);
        var c = _clip;
        bool flying = t >= c.toss && t < c.gone;
        _flyer.gameObject.SetActive(flying);
        float scale = 1f;
        if (flying)
        {
            float shrink = SkillFx.Smooth(c.glideEnd - .1f, c.gone, t);
            _flyer.localPosition = UmbrellaAt(t) + Vector3.up * HeightAt(t);
            // Out of her paw it opens to full size on the way up; over the cat house it shrinks to nothing, spinning faster.
            scale = Mathf.Max(1e-3f, Mathf.Lerp(1f, CanopyR / _flyerBase, SkillFx.Smooth(c.toss, c.apex - .1f, t)) * (1f - shrink));
            _flyer.localScale = Vector3.one * scale;
            _flyer.localRotation = Quaternion.Euler(0f, -(t * 3f + shrink * shrink * 8f) * Mathf.Rad2Deg, 0f);
        }
        Rain(t);
        Effects(t, scale);
    }

    // Sleet: ice needles slanting in a cold wind, each shattering into a flat burst of chips where it lands.
    void Rain(float t)
    {
        _drops.Clear();
        float tilt = Mathf.Atan2(Wind, 4f) * Mathf.Rad2Deg;
        for (int i = 0; i < 320; i++)
        {
            float phase = SkillFx.Hash(i) * RainFall, cycle = Mathf.Floor((t - phase) / RainFall), born = cycle * RainFall + phase, age = t - born;
            if (!Raining(born) || SkillFx.Hash(i * 11 + cycle * 5) > .55f * Density(born)) continue;
            var c = UmbrellaAt(born);
            float a = SkillFx.Hash(i * 3 + cycle) * 2f * Mathf.PI, r = CanopyR * Mathf.Sqrt(SkillFx.Hash(i * 7 + cycle * 13));
            float u = age / RainFall;
            const float Land = .86f;
            float x = c.x + Mathf.Cos(a) * r, z = c.z - Mathf.Sin(a) * r;
            if (u < Land)
            {
                float h = u / Land;
                _drops.Add(new Vector3(x - Wind * h, (HeightAt(born) - .3f) * (1f - h), z), Quaternion.Euler(0f, 0f, -tilt), new Vector3(.028f, .24f, .028f));
            }
            else
            {
                float k = (u - Land) / (1f - Land);
                _drops.Add(new Vector3(x - Wind, .04f, z), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f),
                    new Vector3(.03f + .12f * k, .012f * (1f - k), .03f + .12f * k));
            }
        }
        _drops.Draw();
    }

    void Effects(float t, float flyerScale)
    {
        var c = _clip;
        float open = SkillFx.Smooth(c.toss, c.apex, t) * (1f - SkillFx.Smooth(c.glideEnd - .1f, c.gone, t));
        var at = UmbrellaAt(t);
        // The cold light sits in the hollow of the canopy and travels with it, with a soft glow there.
        var hollow = new Vector3(at.x, HeightAt(t) + _flyerTop * .6f * flyerScale, at.z);
        _coldLight.intensity = 6f * open;
        _coldLight.transform.localPosition = hollow;
        _glow.gameObject.SetActive(open > 0f);
        if (open > 0f)
        {
            _glow.localPosition = hollow;
            var view = Following ? _shot.Camera : Camera.main;
            if (view != null) _glow.rotation = view.transform.rotation;
            _glow.localScale = Vector3.one * (CanopyR * 1.3f * open);
            _glowMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, .75f * open));
        }
        float flash = Mathf.Max(0f, 1f - Mathf.Abs(t - c.toss - .05f) / .35f);
        _pawLight.intensity = 2.2f * flash;
        _pawLight.transform.localPosition = _thrownFrom;

        // Burst: shards fly out of her paw as the umbrella leaves it.
        _burst.Clear();
        float b = (t - c.toss) / .7f;
        if (b >= 0f && b < 1f)
            for (int i = 0; i < 26; i++)
            {
                float th = SkillFx.Hash(i + 3) * 2f * Mathf.PI, ph = SkillFx.Hash(i + 9) * 1.3f, r = 1.3f * (1f - (1f - b) * (1f - b));
                _burst.Spark(_thrownFrom + new Vector3(Mathf.Cos(th) * Mathf.Cos(ph) * r, Mathf.Sin(ph) * r - .3f * b * b, -Mathf.Sin(th) * Mathf.Cos(ph) * r),
                    .07f * (1f - b), b * 9f + i);
            }
        _burst.Draw();

        // Trail: glitter left along the flight, each piece drifting down and fading.
        _trail.Clear();
        for (int i = 0; i < 70; i++)
        {
            float born = c.toss + i / 70f * (c.glideEnd - c.toss), age = (t - born) / .7f;
            if (age < 0f || age >= 1f) continue;
            var p = UmbrellaAt(born);
            float j = SkillFx.Hash(i * 5) - .5f, k = SkillFx.Hash(i * 7) - .5f;
            _trail.Spark(new Vector3(p.x + j * 1.4f, HeightAt(born) - .2f - age * .8f, p.z - k * 1.4f), .06f * (1f - age), age * 7f + i);
        }
        _trail.Draw();

        // Snow: slower and wider than the rain, swaying as it falls.
        _flakes.Clear();
        const float Fall = 1.5f;
        for (int i = 0; i < 140; i++)
        {
            float phase = SkillFx.Hash(i + 50) * Fall, cycle = Mathf.Floor((t - phase) / Fall), born = cycle * Fall + phase, age = (t - born) / Fall;
            if (!Raining(born) || SkillFx.Hash(i * 13 + cycle * 7) > .7f * Density(born)) continue;
            var p = UmbrellaAt(born);
            float th = SkillFx.Hash(i * 3 + cycle * 2) * 2f * Mathf.PI, r = CanopyR * 1.1f * Mathf.Sqrt(SkillFx.Hash(i * 17 + cycle));
            float sway = Mathf.Sin(age * 7f + i) * .25f;
            _flakes.Spark(new Vector3(p.x + Mathf.Cos(th) * r + sway, (HeightAt(born) - .5f) * (1f - age), p.z - Mathf.Sin(th) * r - Mathf.Cos(age * 6f + i) * .2f),
                .045f, age * 10f + i);
        }
        _flakes.Draw();

        // Patches of snow and ice left on the ground the rain has crossed, melting away one by one.
        _patches.Clear();
        for (int i = 0; i < 48; i++)
        {
            float born = c.toss + .3f + i / 48f * (c.glideEnd - c.toss - .3f), life = 1.6f + SkillFx.Hash(i * 19) * 1.6f, age = t - born;
            if (age < 0f || age >= life) continue;
            var p = UmbrellaAt(born);
            float th = SkillFx.Hash(i * 23) * 2f * Mathf.PI, r = CanopyR * .9f * Mathf.Sqrt(SkillFx.Hash(i * 29));
            float k = Mathf.Min(1f, age / .25f) * (1f - SkillFx.Smooth(life - 1f, life, age)), size = (.25f + SkillFx.Hash(i * 31) * .45f) * k;
            _patches.Add(new Vector3(p.x + Mathf.Cos(th) * r, .025f + i * 1e-4f, p.z - Mathf.Sin(th) * r),
                Quaternion.Euler(0f, SkillFx.Hash(i * 37) * 360f, 0f), new Vector3(size, 1f, size * (.6f + SkillFx.Hash(i * 41) * .4f)));
        }
        _patches.Draw();

        // Frost on the ground under the canopy.
        float lay = Density(t);
        _frost.gameObject.SetActive(lay > 0f);
        _frostEdge.gameObject.SetActive(lay > 0f);
        _frost.localPosition = new Vector3(at.x, .03f, at.z);
        _frost.localScale = Vector3.one * (CanopyR * 1.05f);
        _frostMat.SetColor("_BaseColor", SkillFx.Hex(0xd9f4ff, .22f * lay));
        _frostEdge.transform.localPosition = new Vector3(at.x, .035f, at.z);
        _frostEdge.startColor = _frostEdge.endColor = SkillFx.Hex(0xeefaff, .3f * lay);
    }

    const float ShotBack = .5f;    // seconds from the umbrella's end to the battle's own view

    // Level with her from the side; as the umbrella leaves, round to the battle's own angle and along the lane with it;
    // the rain over, on to the battle's view, the angle never changing again.
    void LateUpdate()
    {
        if (!Following || _t < 0f) return;
        var c = _clip;
        float t = _t;
        if (t >= c.gone + ShotBack) { EndShot(); return; }
        float f = SkillFx.Smooth(c.toss - .1f, c.apex + .25f, t);
        float along = 0f;
        for (int i = -3; i <= 3; i++) along += UmbrellaAt(t + i * .1f).z / 7f;   // evened out, so the camera starts and stops softly
        var focus = Vector3.Lerp(Local(transform.position) + Vector3.up * .35f, new Vector3(40f, 4f, along), f);
        Vector3 home = _shot.Home.eulerAngles;
        var rotation = Quaternion.Euler(Mathf.LerpAngle(8f, home.x, f), Mathf.LerpAngle(home.y - 45f, home.y, f), 0f);
        float far = 4f * Mathf.Pow(34f / 4f, f) * Mathf.Max(1f, 1.48f / _shot.Camera.aspect);
        _shot.Place(_island.TransformPoint(focus) - rotation * Vector3.forward * far, rotation, Mathf.Lerp(34f, _shot.HomeFov, f),
            SkillFx.Smooth(c.glideEnd - .2f, c.gone + ShotBack, t));
    }

    public void EndShot() => _shot.End();

    void OnDisable() => EndShot();

    // ---- Passive: Tia băng ----

    public float BeamEvery { get; set; } = 4f;
    enum Phase { Wait, Charge, Shot }
    Phase _phase;
    float _beamClock, _age, _gesture = -1f;
    Transform _target;
    Vector3 _struck;
    Transform _ray, _core, _spark;
    LineRenderer _splash;
    bool _beamOn;

    public bool BeamAuto
    {
        get => _beamOn;
        set
        {
            if (_beamOn == value) return;
            _beamOn = value;
            ResetBeam();
        }
    }

    public string BeamInfo => !_beamOn ? "" : _phase == Phase.Wait ? "Đang chờ" : "Trúng 1 mèo";

    void BuildBeam()
    {
        _ray = SkillFx.Piece("Ray", _fx, SkillFx.Cube, SkillFx.Unlit(SkillFx.Hex(0xe8fbff, .9f)));
        _core = SkillFx.Piece("Core", _fx, SkillFx.Cube, SkillFx.Unlit(SkillFx.Hex(0x7fd6ff, .55f)));
        _spark = SkillFx.Piece("Spark", _fx, SkillFx.Octahedron, SkillFx.Unlit(SkillFx.Hex(0xe6f7ff, .7f)));
        _splash = BattleVisual.Ring(_fx, 1f, SkillFx.Hex(0xbfeaff));
        ResetBeam();
    }

    void HideBeam()
    {
        _ray.gameObject.SetActive(false);
        _core.gameObject.SetActive(false);
        _spark.gameObject.SetActive(false);
        _splash.gameObject.SetActive(false);
    }

    void ResetBeam()
    {
        if (_gesture >= 0f) { _gesture = -1f; _cast.Rest(); }
        _beamClock = BeamEvery - 1f;
        _phase = Phase.Wait;
        _age = 0f;
        _target = null;
        HideBeam();
    }

    Vector3 TipAt => Local(_cast.Actor.PropPiece.TransformPoint(Tip));

    void Beam(float dt)
    {
        if (!_beamOn) return;
        float charge = _beamClip.charge, shot = _beamClip.shot;
        _beamClock += dt;
        _age += dt;
        if (_phase == Phase.Wait && _beamClock >= BeamEvery)
        {
            _target = _targets.BeamTarget();
            if (_target != null)
            {
                _phase = Phase.Charge;
                _age = _beamClock = 0f;
                // Only from her chair at rest; while the cast has her standing the beam just leaves the tip.
                _gesture = _cast.Actor.Seated && !_cast.Active && _t < 0f ? 0f : -1f;
            }
        }
        if (_gesture >= 0f)
        {
            _gesture += dt;
            if (_gesture >= _beamClip.End) { _gesture = -1f; _cast.Rest(); }
            else _cast.Pose(_beamClip, _gesture);
        }
        if (_phase == Phase.Charge && _age >= charge)
        {
            _phase = _target != null ? Phase.Shot : Phase.Wait;   // it may have fallen meanwhile
            _age = 0f;
            if (_target != null)
            {
                _struck = Local(_targets.Chest(_target));
                _targets.Beamed(_target);
            }
        }
        if (_phase == Phase.Shot && _age >= shot) { _phase = Phase.Wait; _age = 0f; }
        HideBeam();
        if (_phase == Phase.Charge)
        {
            _spark.gameObject.SetActive(true);
            _spark.localPosition = TipAt;
            _spark.localRotation = Quaternion.Euler(_age * 9f * Mathf.Rad2Deg, _age * 7f * Mathf.Rad2Deg, 0f);
            _spark.localScale = new Vector3(.05f, .12f, .05f) * (.4f + _age / charge);
        }
        if (_phase == Phase.Shot)
        {
            Vector3 from = TipAt, to = _struck;
            float len = Vector3.Distance(from, to), u = _age / shot;
            foreach (var (m, w) in new[] { (_ray, .05f), (_core, .13f) })
            {
                m.gameObject.SetActive(true);
                m.localPosition = Vector3.Lerp(from, to, .5f);
                m.localRotation = Quaternion.LookRotation(to - from);
                m.localScale = new Vector3(w * (1f - u * .6f), w * (1f - u * .6f), len);
            }
            _splash.gameObject.SetActive(true);
            _splash.transform.localPosition = new Vector3(to.x, .05f, to.z);
            _splash.transform.localScale = Vector3.one * (.3f + .9f * u);
            _splash.startColor = _splash.endColor = SkillFx.Hex(0xbfeaff, 1f - u);
        }
    }
}
