using UnityEngine;

// Presentation only. All distances are in the admiral's seat frame (+Z toward the bow).
// The Gallery supplies a destination, never damage, collision or cooldown decisions.
public sealed class DragonPalmVisual : MonoBehaviour
{
    [System.Serializable]
    sealed class Clip
    {
        public float launch, duration, mainScale;
        public float[] time, seat, legs, shoulders, head, left, right, flick, flight;
        public bool[] standing;
    }

    static Clip _clip;
    AdmiralFigure _actor;
    Transform _pose, _seat, _legs, _shoulders, _torso, _left, _right, _charge;
    Dragon _main, _lane;
    readonly Dragon[] _children = new Dragon[5];
    readonly float[] _lifetimes = new float[5];
    int _count;
    float _cast = -1, _pass = -1, _clock, _ground, _handTime = -1;
    bool _gesture, _burst;
    Vector3 _destination;
    static readonly Color Gold = new Color(1f, .65f, .08f);

    public bool Busy => _cast >= 0 || _pass >= 0 || _handTime >= 0;
    public bool Repeat { get; set; }
    public bool Following => _camera != null;
    Camera _camera;
    Vector3 _returnEye, _returnLook;
    Quaternion _returnRotation;
    float _returnFov;

    Transform Pivot(string label, Transform parent, string model = null)
    {
        var t = new GameObject(label) { layer = gameObject.layer }.transform;
        t.SetParent(parent, false);
        if (model != null) AdmiralFigure.Model(model, t);
        return t;
    }

    void Awake()
    {
        _actor = GetComponent<AdmiralFigure>();
        _clip ??= JsonUtility.FromJson<Clip>(Resources.Load<TextAsset>("Models/AdmiralBangCast").text);
        _pose = Pivot("DragonPalm", transform);
        _seat = Pivot("Seated", _pose, "AdmiralBangCastSeat");
        _legs = Pivot("Legs", _pose, "AdmiralBangCastLegs");
        _shoulders = Pivot("Shoulders", _pose);
        _torso = Pivot("Torso", _shoulders, "AdmiralBangCastTorso");
        _left = Pivot("ArmL", _shoulders, "AdmiralBangCastArm");
        _right = Pivot("ArmR", _shoulders, "AdmiralBangCastArm");
        _pose.gameObject.SetActive(false);
        _charge = Pivot("Charge", transform);
        BlockFigure.Cube(_charge, Vector3.zero, Vector3.one, Gold, default, false);
        BattleVisual.Ring(_charge, 1f, Gold).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        _charge.gameObject.SetActive(false);
    }

    void Pose(float seconds)
    {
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
        if (!_pose.gameObject.activeSelf) return;
        _pose.gameObject.SetActive(false);
        _actor.ShowCast(false);
    }

    public void Cast(Vector3 destination, int fragments, Camera follow = null, float focusDistance = 10f)
    {
        if (!_actor.Seated || _cast >= 0) return;
        _gesture = false;
        _cast = 0;
        _burst = false;
        _count = Mathf.Clamp(fragments, 0, _children.Length);
        _destination = transform.InverseTransformPoint(destination);
        if (follow != null)
        {
            _camera = follow;
            _returnEye = follow.transform.position;
            _returnRotation = follow.transform.rotation;
            _returnLook = _returnEye + follow.transform.forward * focusDistance;
            _returnFov = follow.fieldOfView;
        }
        _main ??= new Dragon(this, true);
        var path = _clip.flight;
        var delta = _destination - Point(path, path.Length - 3);
        for (int i = 0; i < path.Length; i += 3)
        {
            float u = (float)i / (path.Length - 3);
            _main.Path[i / 3] = Point(path, i) + delta * Mathf.SmoothStep(0, 1, u);
        }
        _main.Measure();
        _charge.localPosition = _main.Path[0];
        _charge.gameObject.SetActive(true);
        _charge.localScale = Vector3.zero;
        Pose(0);
    }

    static Vector3 Point(float[] path, int i) => new Vector3(path[i], path[i + 1], path[i + 2]);

    // The camera looks across the palms at release, then tracks the head to the ground.
    // Blend the orbit about its focus so the return never cuts through the deck.
    void LateUpdate()
    {
        if (!Following) return;
        float age = _cast - _clip.launch - _clip.duration;
        if (age >= 1.85f) { EndShot(); return; }
        float chase = Mathf.SmoothStep(0, 1, (_cast - _clip.launch + .08f) / .81f);
        float back = Mathf.SmoothStep(0, 1, (age - 1.12f) / .73f);
        Vector3 head = age >= 0 ? _destination : _cast <= _clip.launch ? _main.Path[0] : _main.Head;
        var aim = Vector3.Lerp(head, _destination, .14f);
        aim.y = Mathf.Max(_destination.y + .53f, head.y - .68f);
        var focus = transform.TransformPoint(Vector3.Lerp(new Vector3(0, .02f, -.04f), aim, chase));
        var offset = Vector3.Lerp(new Vector3(.46f, 2.25f, 3.75f), new Vector3(12, 6, -4), chase);
        offset = transform.TransformVector(offset) * Mathf.Max(1, 1.48f / _camera.aspect);
        focus = Vector3.Lerp(focus, _returnLook, back);
        offset = Vector3.Slerp(offset, _returnEye - _returnLook, back);
        _camera.transform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
        _camera.fieldOfView = Mathf.Lerp(34f, _returnFov, back);
    }

    public void EndShot()
    {
        if (!Following) return;
        _camera.transform.SetPositionAndRotation(_returnEye, _returnRotation);
        _camera.fieldOfView = _returnFov;
        _camera = null;
    }

    void OnDisable() => EndShot();

    void Impact()
    {
        _burst = true;
        var at = transform.TransformPoint(_destination);
        BlastMark.Show(at, 2.3f, Gold);
        BossFx.Burst(at, 30, .1f, Gold, 4f, .56f, 8f);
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
        float flight = _cast - _clip.launch;
        float age = flight - _clip.duration;
        if (_cast <= _clip.time[_clip.time.Length - 1]) Pose(_cast);
        else Rest();
        float charge = Mathf.SmoothStep(0, 1, (_cast - .2f) / .36f) * (1 - Mathf.SmoothStep(0, 1, (flight + .04f) / .18f));
        _charge.localScale = Vector3.one * (.19f * charge);
        _charge.localRotation = Quaternion.Euler(0, 0, 480 * _cast);
        if (flight < 0) return;
        if (flight > .14f) _charge.gameObject.SetActive(false);
        float u = Mathf.Clamp01(flight / _clip.duration);
        float d = _main.Length * (.8f * u + .2f * u * u * u * u + Mathf.Max(0, age) * 1.6f / _clip.duration);
        _main.Draw(d, .85f * _clip.mainScale);
        if (age < 0) return;
        if (!_burst) Impact();
        for (int i = 0; i < _count; ++i)
        {
            var child = _children[i];
            child.Draw(child.Length * age / _lifetimes[i], .33f);
            if (age >= _lifetimes[i] && age - dt < _lifetimes[i])
                BlastMark.Show(transform.TransformPoint(child.Path[child.Path.Length - 1]), .6f, Gold);
        }
        if (age > 1.1f && !Following) _cast = -1;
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
        public readonly Vector3[] Path = new Vector3[101];
        readonly float[] _length = new float[101];
        public float Length => _length[_length.Length - 1];
        public Vector3 Head => _pieces[0].localPosition;

        public Dragon(DragonPalmVisual owner, bool large)
        {
            _large = large;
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

        public void Draw(float d, float scale)
        {
            int j = Path.Length - 1;
            for (int i = 0; i < _pieces.Length; i++)
            {
                var p = _pieces[i];
                float size = _large && i > 0 ? .88f * _clip.mainScale * (1 - .75f * (i - 1) / 34)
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
                d -= i == 0 ? (_large ? .37f * _clip.mainScale : size * .58f) : size * .28f;
            }
        }
    }
}
