using UnityEngine;

// Presentation only. All distances are in the admiral's seat frame (+Z toward the bow), or, cast on foot, in that of the spot
// he casts from, facing the way he does.
// Whoever casts supplies the destination and hears of each landing; damage and cooldown are never decided here.
[DefaultExecutionOrder(100)]   // its shot over the camera rig's
public sealed class DragonPalmVisual : MonoBehaviour
{
    [System.Serializable]
    sealed class Clip
    {
        public float launch, mainScale;
        public float[] time, seat, legs, shoulders, head, left, right, flick, flight;
        public bool[] standing;
    }

    static Clip _clip;
    AdmiralFigure _actor;
    AdmiralOnFoot _foot;   // casting from among the troops, in place of his chair
    Transform _pose, _seat, _legs, _shoulders, _torso, _left, _right;
    Fx _fx;
    Dragon _main, _lane;
    readonly Dragon[] _children = new Dragon[5];
    readonly float[] _lifetimes = new float[5];
    int _count;
    float _cast = -1, _pass = -1, _clock, _ground, _handTime = -1;
    bool _gesture, _burst;
    float _breadth = 1f;   // the explosion's size, to the mockup's
    float _duration, _yaw;
    System.Action<Vector3, bool> _landed;
    Vector3 _destination;
    static readonly Color Gold = new Color(1f, .65f, .08f);

    public bool Busy => _cast >= 0 || _pass >= 0 || _handTime >= 0;
    // From the cast until the dragon and the small ones it breaks into have all come down.
    public bool Casting => _cast >= 0;
    public bool Repeat { get; set; }
    readonly SkillShot _shot = new SkillShot();
    public bool Following => _shot.On;

    Transform Pivot(string label, Transform parent, string model = null)
    {
        var t = new GameObject(label) { layer = gameObject.layer }.transform;
        t.SetParent(parent, false);
        if (model != null) AdmiralFigure.Model(model, t);
        return t;
    }

    // For one who casts on foot: the leap is his own, only the dragon and its lights are here.
    internal static DragonPalmVisual OnFoot(AdmiralOnFoot foot, Transform parent)
    {
        var go = new GameObject("DragonPalmOnFoot") { layer = BattleVisual.Layer };
        go.transform.SetParent(parent, false);
        var visual = go.AddComponent<DragonPalmVisual>();
        visual._foot = foot;
        return visual;
    }

    const float SmallerOnFoot = .62f;
    float Launch => _foot != null ? _foot.Launch : _clip.launch;
    float MainScale => _foot != null ? SmallerOnFoot : _clip.mainScale;

    void Awake()
    {
        _actor = GetComponent<AdmiralFigure>();
        _clip ??= JsonUtility.FromJson<Clip>(AssetService.Get<TextAsset>(ModelKey.Of("AdmiralBangCast")).text);
        _fx = new Fx(gameObject.layer);
        if (_actor == null) return;
        _pose = Pivot("DragonPalm", transform);
        _seat = Pivot("Seated", _pose, "AdmiralBangCastSeat");
        _legs = Pivot("Legs", _pose, "AdmiralBangCastLegs");
        _shoulders = Pivot("Shoulders", _pose);
        _torso = Pivot("Torso", _shoulders, "AdmiralBangCastTorso");
        _left = Pivot("ArmL", _shoulders, "AdmiralBangCastArm");
        _right = Pivot("ArmR", _shoulders, "AdmiralBangCastArm");
        _pose.gameObject.SetActive(false);
    }

    void OnDestroy() => _fx?.Destroy();

    void Pose(float seconds)
    {
        if (_foot != null) return;
        if (!_pose.gameObject.activeSelf)
        {
            _actor.ShowCast(true);
            _pose.gameObject.SetActive(true);
        }
        var c = _clip;
        int i = 0;
        while (i < c.time.Length - 2 && c.time[i + 1] <= seconds) ++i;
        float u = Mathf.InverseLerp(c.time[i], c.time[i + 1], seconds);
        // Never interpolate the shoulders between two different parent frames.
        if (c.standing[i] != c.standing[i + 1]) u = 0;
        _seat.gameObject.SetActive(!c.standing[i]);
        _legs.gameObject.SetActive(c.standing[i]);
        _torso.gameObject.SetActive(c.standing[i]);
        AdmiralFigure.Set(_seat, c.seat, i, u);
        AdmiralFigure.Set(_legs, c.legs, i, u);
        AdmiralFigure.Set(_shoulders, c.shoulders, i, u);
        AdmiralFigure.Set(_actor.HeadPiece, c.head, i, u);
        AdmiralFigure.Set(_left, c.left, i, u);
        AdmiralFigure.Set(_right, c.right, i, u);
    }

    void Rest()
    {
        if (_foot != null || !_pose.gameObject.activeSelf) return;
        _pose.gameObject.SetActive(false);
        _actor.ShowCast(false);
    }

    const float DrawnRadius = 2f;   // the reach the mockup's explosion is drawn for

    // radius: how far the large dragon's explosion reaches. landed: where a dragon came down, and whether it was the large one. False when he is busy.
    public bool Cast(Vector3 destination, int fragments, Camera follow = null,
                     System.Action<Vector3, bool> landed = null, float radius = DrawnRadius)
    {
        if (_foot == null && !_actor.Seated || _cast >= 0) return false;
        if (_foot != null)
        {
            Vector3 way = destination - _foot.Figure.position;
            way.y = 0f;
            transform.SetPositionAndRotation(_foot.Figure.position, way.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(way) : _foot.Figure.rotation);
            transform.localScale = Vector3.one * (_foot.Figure.lossyScale.y / transform.parent.lossyScale.y);
            _foot.Leap();
        }
        _landed = landed;
        _breadth = radius / DrawnRadius;
        _gesture = false;
        _cast = 0;
        _burst = false;
        _count = Mathf.Clamp(fragments, 0, _children.Length);
        _destination = transform.InverseTransformPoint(destination);
        _shot.Begin(follow);
        _main ??= new Dragon(this, true);
        Flight(PalmsTo(destination), destination);
        _yaw = Mathf.Atan2(_destination.x - _main.Path[0].x, _destination.z - _main.Path[0].z) * Mathf.Rad2Deg;
        Pose(0);
        return true;
    }

    Vector3 PalmsTo(Vector3 destination) => _foot != null ? _foot.PalmToward(destination) : transform.TransformPoint(new Vector3(_clip.flight[0], _clip.flight[1], _clip.flight[2]));
    // How far up in his leap he is at this moment, told by his head, and how far below its top.
    const float Leap = 1.15f;
    float Up => _foot != null ? _foot.Up : Mathf.Clamp(_actor.HeadPiece.localPosition.y - _clip.head[1], 0f, Leap);
    float Under => Leap - Up;
    static float FlightTime(float distance) => .25f + distance * .03f;

    // Seconds from a cast until the dragon comes down there.
    public float Delay(Vector3 destination) => Launch + FlightTime(Vector3.Distance(PalmsTo(destination), destination));

    // The mockup's flight() in world units: straight at the spot, from the top of his leap, with a slight lift and a slight sway to either side, a centripetal Catmull-Rom through
    // five points.
    const float Lift = .12f, Sway = .02f;   // Sway: a share of the distance
    void Flight(Vector3 from, Vector3 to)
    {
        float d = Vector3.Distance(from, to), sway = Sway * d;
        _duration = FlightTime(d);
        // The mockup mirrors z, so its cross product changes sign here.
        var side = Vector3.Cross(Vector3.up, to - from).normalized;
        Vector3 At(float u, float y, float x)
        {
            return Vector3.Lerp(from, to, u) + Vector3.up * y + side * x;
        }
        var points = new[] { from, At(.19f, Lift * .6f, sway), At(.51f, Lift, -sway), At(.86f, Lift * .5f, -sway), to };
        int last = _main.Path.Length - 1;
        for (int i = 0; i <= last; i++)
        {
            float at = (float)i / last * (points.Length - 1);
            int k = Mathf.Min((int)at, points.Length - 2);
            Vector3 b = points[k], c = points[k + 1];
            Vector3 a = k > 0 ? points[k - 1] : 2f * b - c, e = k + 2 < points.Length ? points[k + 2] : 2f * c - b;
            _main.Path[i] = transform.InverseTransformPoint(Spline(a, b, c, e, at - k));
        }
        _main.Measure();
    }

    static Vector3 Spline(Vector3 a, Vector3 b, Vector3 c, Vector3 e, float u)
    {
        float t1 = Mathf.Sqrt(Vector3.Distance(a, b)), t2 = t1 + Mathf.Sqrt(Vector3.Distance(b, c)), t3 = t2 + Mathf.Sqrt(Vector3.Distance(c, e));
        if (t1 < 1e-4f || t2 - t1 < 1e-4f || t3 - t2 < 1e-4f) return Vector3.Lerp(b, c, u);
        float t = Mathf.Lerp(t1, t2, u);
        Vector3 ab = Vector3.LerpUnclamped(a, b, t / t1), bc = Vector3.LerpUnclamped(b, c, (t - t1) / (t2 - t1)),
            ce = Vector3.LerpUnclamped(c, e, (t - t2) / (t3 - t2));
        return Vector3.LerpUnclamped(Vector3.LerpUnclamped(ab, bc, t / t2), Vector3.LerpUnclamped(bc, ce, (t - t1) / (t3 - t1)), u);
    }

    // Turned from the waist to the spot as he winds up, back as he relaxes.
    void Face()
    {
        if (_foot != null) return;
        float weight = SkillFx.Smooth(.1f, _clip.launch - .12f, _cast) * (1f - SkillFx.Smooth(_clip.launch + .32f, _clip.launch + .93f, _cast));
        var turn = Quaternion.AngleAxis(_yaw * weight, Vector3.up);
        var waist = _shoulders.localPosition;
        _shoulders.localRotation = turn * _shoulders.localRotation;
        _actor.HeadPiece.localPosition = waist + turn * (_actor.HeadPiece.localPosition - waist);
        _actor.HeadPiece.localRotation = turn * _actor.HeadPiece.localRotation;
    }

    // Looks at him from ahead, rising with his leap, until a third of the dragon is out of his hands, then it cuts
    // to the battle's view for the rest of its flight and the explosion.
    void LateUpdate()
    {
        if (!Following) return;
        float cut = Launch + SkillShot.CutAfter;
        if (_cast >= cut) { EndShot(); return; }
        _shot.Close(transform, transform.position, new Vector3(0f, (_foot != null ? .7f : .35f) + .7f * Up, .1f), new Vector3(1.5f, .5f, 2.9f), new Vector3(.7f, -.1f, 2.9f), _cast / cut);
    }

    public void EndShot() => _shot.End();

    void OnDisable()
    {
        EndShot();
        _fx?.Hide();
    }

    void Impact()
    {
        _burst = true;
        var at = transform.TransformPoint(_destination);
        _landed?.Invoke(at, true);
        GroundScar.Shatter(at, DrawnRadius * _breadth);
        float angle = Random.value * 2 * Mathf.PI;
        for (int i = 0; i < _count; ++i)
        {
            var dragon = _children[i] ??= new Dragon(this, false);
            float a = angle + (i + Random.Range(-.24f, .24f)) * 2 * Mathf.PI / _count;
            Vector3 offset = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Random.Range(1.22f, 3f);
            // Keep most fragments inside the four-unit-wide bridge.
            if (i < _count - 1) offset.x = Mathf.Clamp(offset.x, -1.76f, 1.76f);
            float height = Random.Range(1.15f, 1.8f);
            for (int j = 0; j < dragon.Path.Length; j++)
            {
                float u = (float)j / (dragon.Path.Length - 1);
                dragon.Path[j] = _destination + u * offset + Vector3.up * (4 * height * u * (1 - u));
            }
            dragon.Measure();
            _lifetimes[i] = Random.Range(.58f, .7f);
        }
    }

    void UpdateCast(float dt)
    {
        _cast += dt;
        float flight = _cast - Launch;
        float age = flight - _duration;
        if (_cast <= _clip.time[_clip.time.Length - 1]) { Pose(_cast); Face(); }
        else Rest();
        if (flight < 0)
        {
            Effects(0f, age);
            return;
        }
        float u = Mathf.Clamp01(flight / _duration);
        float d = _main.Length * (.8f * u + .2f * u * u * u * u + Mathf.Max(0, age) * 1.6f / _duration);
        _main.Draw(d, .85f * MainScale);
        Effects(d, age);
        if (age < 0) return;
        if (!_burst) Impact();
        for (int i = 0; i < _count; ++i)
        {
            var child = _children[i];
            child.Draw(child.Length * age / _lifetimes[i], .33f);
            if (age >= _lifetimes[i] && age - dt < _lifetimes[i])
            {
                var spot = transform.TransformPoint(child.Path[child.Path.Length - 1]);
                _landed?.Invoke(spot, false);
            }
        }
        for (int i = 0; i < _count; ++i)
        {
            float landing = (age - _lifetimes[i]) / .28f;
            if (landing >= 0f && landing < 1f)
                _fx.Ring(_fx.Ripples[i], transform.TransformPoint(_children[i].Path[^1]), .15f + .46f * landing, 1f - landing);
        }
        if (age > 1.1f && !Following)
        {
            _cast = -1;
            _fx.Hide();
        }
    }

    // The light gathering in his palms, the sparks round the flight, and the explosion, as the mockup's frame() has
    // them. travel: how far the dragon's head is along its path; age: seconds since it struck.
    void Effects(float travel, float age)
    {
        _fx.Hide();
        float launch = Launch, since = Mathf.Max(0f, age);
        Vector3 drop = _cast >= launch ? Vector3.zero : _foot != null ? transform.InverseTransformPoint(_foot.Palm) - _main.Path[0] : Vector3.down * Under;   // his hands are still on their way up
        Vector3 palms = transform.TransformPoint(_main.Path[0] + drop), target = transform.TransformPoint(_destination);
        float charge = SkillFx.Smooth(0f, .24f, _cast) * (1f - SkillFx.Smooth(launch - .04f, launch + .14f, _cast));
        float burst = SkillFx.Smooth(-.05f, .09f, age) * (1f - SkillFx.Smooth(.09f, .44f, age));
        bool flying = travel > 0f && travel < _main.Length;
        if (charge + burst > 0f) _fx.Show(_fx.Ball, burst > 0f ? target : palms, (.105f * charge + .87f * _breadth * burst) * 2f);
        if (charge > 0f)
        {
            _fx.Ring(_fx.Halo, palms, .42f - .22f * charge, charge);
            var view = Following ? _shot.Camera : Camera.main;
            if (view != null) _fx.Halo.rotation = view.transform.rotation * Quaternion.Euler(90f, 0f, 0f);
        }
        _fx.Lamp.transform.position = charge > 0f ? palms : flying ? transform.TransformPoint(_main.At(travel)) : target;
        _fx.Lamp.intensity = charge * .52f + burst * 10f + (flying ? 2f : 0f);
        if (age >= 0f && age < .68f)
        {
            float left = 1f - age / .68f;
            _fx.Ring(_fx.Wave, target + Vector3.up * .02f, (.22f + 2.22f * (1f - left * left * left)) * _breadth, 1f - SkillFx.Smooth(.1f, .68f, age));
        }
        float grown = SkillFx.Smooth(0f, 1.8f, travel);
        for (int i = 0; i < Fx.Sparks; i++)
        {
            float a = i * 2.4f, r = .6f + .4f * Mathf.Cos(i * 17f), q = since / (.46f + r * .32f), size;
            Vector3 at;
            if (age >= 0f)
            {
                if (q >= 1f) continue;
                float reach = (1f + r * 2f) * q;
                at = target + new Vector3(Mathf.Cos(a) * reach, 6f * r * q * (1f - q), Mathf.Sin(a) * reach);
                size = .11f * (1f - q);
            }
            else
            {
                if (charge <= 0f && !flying) continue;
                float turn = a + _cast * 5f, round = (charge > 0f ? .62f - .42f * charge : .55f) * r;
                at = transform.TransformPoint(_main.At(Mathf.Max(0f, travel - i * .095f)) + drop)
                     + new Vector3(Mathf.Cos(turn) * round, Mathf.Sin(turn) * round, 0f);
                size = .028f * (charge > 0f ? charge : grown);
            }
            (i % 2 == 1 ? _fx.Golden : _fx.Pale).Add(at, Quaternion.Euler(a * Mathf.Rad2Deg, _cast * 7f * Mathf.Rad2Deg, a * Mathf.Rad2Deg),
                new Vector3(size, size * 2f, size));
        }
        _fx.Golden.Draw();
        _fx.Pale.Draw();
    }

    // The effects' pieces, in the world rather than on the ship, made once and shown as a cast needs them.
    sealed class Fx
    {
        public const int Sparks = 54;
        public readonly Transform Ball, Halo, Wave;
        public readonly Transform[] Ripples = new Transform[5];
        public readonly Light Lamp;
        public readonly SkillFx.Batch Golden, Pale;
        readonly GameObject _root;
        readonly System.Collections.Generic.List<Material> _materials = new System.Collections.Generic.List<Material>();

        public Fx(int layer)
        {
            _root = new GameObject("DragonPalmFx") { layer = layer };
            var pale = Unlit(0xfff9a8);
            Ball = SkillFx.Piece("Ball", _root.transform, SkillFx.Sphere, pale);
            Halo = SkillFx.Piece("Halo", _root.transform, SkillFx.Ring, Unlit(0xffbf16));
            Wave = SkillFx.Piece("Wave", _root.transform, SkillFx.Ring, Unlit(0xfff2ad));
            for (int i = 0; i < Ripples.Length; i++)
                Ripples[i] = SkillFx.Piece("Ripple", _root.transform, SkillFx.Ring, Unlit(0xffcf53));
            Lamp = SkillFx.Lamp("Lamp", _root.transform, SkillFx.Hex(0xffb332), 4f);
            Golden = new SkillFx.Batch(SkillFx.Cube, Unlit(0xffad13), Sparks, _root.transform);
            Pale = new SkillFx.Batch(SkillFx.Cube, pale, Sparks, _root.transform);
            Hide();
        }

        Material Unlit(int rgb)
        {
            var m = SkillFx.Unlit(SkillFx.Hex(rgb));
            _materials.Add(m);
            return m;
        }

        public void Show(Transform piece, Vector3 at, float size)
        {
            piece.gameObject.SetActive(true);
            piece.position = at;
            piece.localScale = Vector3.one * size;
        }

        public void Ring(Transform ring, Vector3 at, float radius, float alpha)
        {
            Show(ring, at, radius);
            var m = ring.GetComponent<Renderer>().sharedMaterial;
            var c = m.GetColor("_BaseColor");
            c.a = alpha;
            m.SetColor("_BaseColor", c);
        }

        public void Hide()
        {
            if (_root == null) return;   // the scene may take it down first
            foreach (Transform t in _root.transform)
                if (t != Lamp.transform) t.gameObject.SetActive(false);
            Lamp.intensity = 0f;
            Golden.Clear();
            Pale.Clear();
        }

        public void Destroy()
        {
            foreach (var m in _materials) Object.Destroy(m);
            if (_root != null) Object.Destroy(_root);
        }
    }

    // One visual pass. Only an idle admiral gestures; the projectile always leaves on time.
    public void Pass(float groundY)
    {
        if (_handTime >= 0 || (_pass >= 0 && _pass < 2.84f)) return;
        _ground = transform.InverseTransformPoint(new Vector3(transform.position.x, groundY, transform.position.z)).y;
        _gesture = _actor.Seated && !_pose.gameObject.activeSelf;
        _handTime = 0;
        _lane ??= new Dragon(this, false);
    }

    void UpdatePass(float dt)
    {
        float previous = _handTime;
        _handTime += dt;
        const float lead = .16f;
        if (!_actor.Seated || (_cast >= 0 && _cast < 2.22f)) _gesture = false;
        if (_gesture)
        {
            Pose(0);
            var q = _clip.flick;
            float weight = Mathf.SmoothStep(0, 1, _handTime / lead) * (1 - Mathf.SmoothStep(0, 1, (_handTime - lead - .045f) / .245f));
            _left.localRotation = Quaternion.Slerp(_left.localRotation, new Quaternion(q[0], q[1], q[2], q[3]), weight);
            if (_handTime >= lead + .29f) { _gesture = false; Rest(); }
        }
        if (_handTime < lead) return;
        if (_handTime >= lead + .29f) _handTime = -1;
        if (previous < lead)
        {
            _pass = Mathf.Max(0, previous + dt - lead);
            var from = _gesture ? transform.InverseTransformPoint(_left.TransformPoint(Vector3.down * .275f)) : new Vector3(0, .2f, .22f);
            float lane = Random.Range(-1.5f, 1.5f);
            for (int i = 0; i < _lane.Path.Length; i++)
            {
                float z = Mathf.Lerp(from.z, 16.63f, (float)i / (_lane.Path.Length - 1));
                float dive = Mathf.SmoothStep(0, 1, (z - .67f) / .86f);
                float low = .5f + .06f * Mathf.Sin((31.57f + z) * 2);
                float y = Mathf.Lerp(from.y + .17f * Mathf.SmoothStep(0, 1, (z - from.z) / (.55f - from.z)),
                    _ground + low, dive);
                _lane.Path[i] = new Vector3(Mathf.Lerp(from.x, lane, dive), y, z);
            }
            _lane.Measure();
        }
    }

    void Fly(float dt)
    {
        _pass += dt;
        float distance = _pass * 6.1f;
        _lane.Draw(distance, .288f);
        if (distance >= _lane.Length)
        {
            _lane.Hide();
            BossFx.Burst(transform.TransformPoint(_lane.Path[_lane.Path.Length - 1]), 16, .1f, Gold, 3f, .45f);
            _pass = -1;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (_pass >= 0) Fly(dt);
        if (Repeat && (_clock += dt) >= 3f) { _clock %= 3f; Pass(0); }
        if (!Repeat) _clock = 0;
        if (_cast >= 0) UpdateCast(dt);
        if (_handTime >= 0) UpdatePass(dt);
    }

    // Mesh instances are reused across casts. Sample by travelled distance so the tail follows
    // the head around a bend instead of stretching between successive frames.
    sealed class Dragon
    {
        readonly Transform[] _pieces;
        readonly bool _large;
        readonly DragonPalmVisual _owner;
        public readonly Vector3[] Path = new Vector3[101];
        readonly float[] _length = new float[101];
        public float Length => _length[_length.Length - 1];
        public Vector3 Head => _pieces[0].localPosition;

        public Dragon(DragonPalmVisual owner, bool large)
        {
            _large = large;
            _owner = owner;
            _pieces = new Transform[large ? 35 : 13];
            var root = owner.Pivot(large ? "Dragon" : "SmallDragon", owner.transform);
            for (int i = 0; i < _pieces.Length; i++)
            {
                string model = i == 0 ? "DragonHead" : (i - 1) % 3 == 0 ? "DragonSpine" : "DragonScale";
                _pieces[i] = owner.Pivot(model, root, model);
            }
            Hide();
        }

        public void Hide()
        {
            foreach (var p in _pieces) p.gameObject.SetActive(false);
        }

        public void Measure()
        {
            for (int i = 1; i < Path.Length; i++)
                _length[i] = _length[i - 1] + Vector3.Distance(Path[i - 1], Path[i]);
        }

        // The point a distance along the path.
        public Vector3 At(float d)
        {
            int j = 1;
            while (j < Path.Length - 1 && _length[j] < d) j++;
            return Vector3.Lerp(Path[j - 1], Path[j], Mathf.InverseLerp(_length[j - 1], _length[j], d));
        }

        public void Draw(float d, float scale)
        {
            int j = Path.Length - 1;
            for (int i = 0; i < _pieces.Length; i++)
            {
                var p = _pieces[i];
                float size = _large && i > 0 ? .88f * _owner.MainScale * (1 - .75f * (i - 1) / 34)
                    : scale * (1 - .76f * i / _pieces.Length);
                bool shown = d > 0 && d < Length;
                if (p.gameObject.activeSelf != shown) p.gameObject.SetActive(shown);
                if (shown)
                {
                    while (j > 1 && _length[j - 1] > d) j--;
                    float u = Mathf.InverseLerp(_length[j - 1], _length[j], d);
                    var dir = Path[j] - Path[j - 1];
                    p.localPosition = Vector3.Lerp(Path[j - 1], Path[j], u);
                    p.localRotation = Quaternion.LookRotation(dir) * Quaternion.AngleAxis(11 * Mathf.Sin(6 * d / Length), Vector3.forward);
                    p.localScale = Vector3.one * size * Mathf.SmoothStep(0, 1, d / (_large ? 1.3f : .42f));
                }
                d -= i == 0 ? (_large ? .37f * _owner.MainScale : size * .58f) : size * .28f;
            }
        }
    }
}
