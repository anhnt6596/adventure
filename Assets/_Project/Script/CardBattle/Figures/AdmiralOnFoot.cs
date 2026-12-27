using UnityEngine;

// An admiral on his feet among the troops, moved by what his mockup's fight does (Docs/ui-mockups/bang-fight.js, sent out by
// Tools/Blender/admirals_export.js --fight): standing, walking, his blow, the leap of his skill, and his fall, on his knees at
// the end of it, where he stays. Every part is put where the samples have it; only the shawl's hang is worked out here.
sealed class AdmiralOnFoot : IPosedBlows
{
    [System.Serializable]
    sealed class Clip
    {
        public float fps;
        public float[] body, torso, legL, legR, head, armL, armR, kneel;
        public float Length => (kneel.Length - 1) / fps;
    }

    [System.Serializable]
    sealed class Moves
    {
        public Clip stand, walk, blow, leap, fall;
        public float cycle, strike, launch, wide, hem, loose, floor;   // cycle: the ground one round of walk covers
        public float[] palm;                                           // where his palm is as the dragon leaves it
    }

    const int Parts = 7;
    const float BlendTime = 0.12f, Paw = 0.275f;   // down his arm

    readonly BlockFigure _f;
    readonly Moves _moves;
    readonly Transform[] _parts;
    readonly Vector3[] _at = new Vector3[Parts], _size = new Vector3[Parts];
    readonly Quaternion[] _turn = new Quaternion[Parts];
    Clip _clip;      // what he is in the middle of; null: standing or walking
    float _age, _rate, _walked, _kneel;

    // The shawl, its corners in the torso's frame.
    Mesh _shawl;
    Vector3[] _hung, _now;
    Matrix4x4 _toMesh;

    public static void Build(BlockFigure f, string who) => _ = new AdmiralOnFoot(f, AdmiralFigure.CardOf(who));

    AdmiralOnFoot(BlockFigure f, string name)
    {
        _f = f;
        _moves = JsonUtility.FromJson<Moves>(AssetService.Get<TextAsset>(ModelKey.Of(name + "Fight")).text);
        f.Body = f.Pivot("Body", null, Vector3.zero);
        f.Torso = f.Pivot("Torso", f.Body, Vector3.zero);
        f.LegL = f.Pivot("LegL", f.Body, Vector3.zero);
        f.LegR = f.Pivot("LegR", f.Body, Vector3.zero);
        f.Head = f.Pivot("Head", null, Vector3.zero);
        f.ArmL = f.Pivot("ArmL", f.Torso, Vector3.zero);
        f.ArmR = f.Pivot("ArmR", f.Torso, Vector3.zero);
        f.Grip = f.Pivot("Grip", f.ArmR, Vector3.down * Paw);
        _parts = new[] { f.Body, f.Torso, f.LegL, f.LegR, f.Head, f.ArmL, f.ArmR };
        f.Wear(AdmiralFigure.Model(name + "FightTorso", f.Torso));
        f.Wear(AdmiralFigure.Model(name + "FightLegL", f.LegL));
        f.Wear(AdmiralFigure.Model(name + "FightLegR", f.LegR));
        f.Wear(AdmiralFigure.Model(name + "Head", f.Head));
        f.Wear(AdmiralFigure.Model(name + "CastArm", f.ArmL));
        f.Wear(AdmiralFigure.Model(name + "CastArm", f.ArmR));
        var shawl = AdmiralFigure.Model(name + "FightShawl", f.Torso);
        f.Wear(shawl);
        Unpick(shawl.GetComponentInChildren<MeshFilter>());
        f.Moves = this;
        f.Gale = PalmWind.Look;
        f.Posing = _ => Pose();
        f.Busy = () => _clip != null;
        f.Ending = _ => { if (_clip != _moves.fall) Play(_moves.fall); Pose(); return false; };
        f.Remains = true;
        Pose();
    }

    void Play(Clip clip, float rate = 1f) => (_clip, _age, _rate) = (clip, 0f, rate);

    public void WindUp(float duration)
    {
        if (_clip == null) Play(_moves.blow, _moves.strike / Mathf.Max(0.01f, duration));
    }

    // His skill's leap; the dragon leaves his palm Launch seconds into it.
    public void Leap() => Play(_moves.leap);
    public float LeapTime => _moves.leap.Length;
    public float Launch => _moves.launch;
    // Seconds into it that he is back on the ground.
    public float Lands
    {
        get
        {
            const float Off = 0.02f;
            var body = _moves.leap.body;
            int i = _moves.leap.kneel.Length - 1;
            while (i > 0 && body[i * 10 + 1] < Off) i--;
            return (i + 1) / _moves.leap.fps;
        }
    }
    public Transform Figure => _f.transform;
    public Vector3 Palm => _f.ArmR.TransformPoint(Vector3.down * Paw);
    // Where that will be when he turns to a spot to cast.
    public Vector3 PalmToward(Vector3 at)
    {
        Vector3 way = at - _f.transform.position;
        way.y = 0f;
        var turn = way.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(way) : _f.transform.rotation;
        var p = _moves.palm;
        return _f.transform.position + turn * (new Vector3(p[0], p[1], p[2]) * _f.transform.lossyScale.y);
    }
    // How far up in the leap he is.
    public float Up => Mathf.Max(0f, _f.Head.localPosition.y - _moves.stand.head[1]);

    void Pose()
    {
        float dt = Time.deltaTime, walks = _f.Walking;
        _walked = walks > 0f ? Mathf.Repeat(_walked + _f.Pace * dt / (_moves.cycle * _f.transform.lossyScale.y), 1f) : 0f;
        Take(_moves.stand, 0f, 1f);
        if (_clip != _moves.fall) _size[1].y *= 1f + 0.012f * Mathf.Sin(Time.time * 2.4f);
        if (walks > 0f) Take(_moves.walk, _walked * _moves.walk.Length, walks);
        if (_clip != null)
        {
            _age += dt * _rate * (_clip == _moves.blow ? _f.SwingRate : 1f);
            Take(_clip, _age, Mathf.Clamp01(_age / BlendTime));
            if (_age >= _clip.Length && _clip != _moves.fall) _clip = null;
        }
        for (int i = 0; i < Parts; i++)
        {
            _parts[i].localPosition = _at[i];
            _parts[i].localRotation = _turn[i];
            _parts[i].localScale = _size[i];
        }
        Drape();
    }

    // Goes so much of the way over to a clip as it is at that moment.
    void Take(Clip c, float age, float share)
    {
        int last = c.kneel.Length - 1;
        float f = Mathf.Clamp(age * c.fps, 0f, last);
        int i = Mathf.Min((int)f, Mathf.Max(0, last - 1)), j = Mathf.Min(i + 1, last);
        float u = f - i;
        for (int n = 0; n < Parts; n++)
        {
            float[] v = n switch { 0 => c.body, 1 => c.torso, 2 => c.legL, 3 => c.legR, 4 => c.head, 5 => c.armL, _ => c.armR };
            int a = i * 10, b = j * 10;
            var at = Vector3.Lerp(new Vector3(v[a], v[a + 1], v[a + 2]), new Vector3(v[b], v[b + 1], v[b + 2]), u);
            var turn = Quaternion.Slerp(new Quaternion(v[a + 3], v[a + 4], v[a + 5], v[a + 6]), new Quaternion(v[b + 3], v[b + 4], v[b + 5], v[b + 6]), u);
            var size = Vector3.Lerp(new Vector3(v[a + 7], v[a + 8], v[a + 9]), new Vector3(v[b + 7], v[b + 8], v[b + 9]), u);
            if (share >= 1f) (_at[n], _turn[n], _size[n]) = (at, turn, size);
            else (_at[n], _turn[n], _size[n]) = (Vector3.Lerp(_at[n], at, share), Quaternion.Slerp(_turn[n], turn, share), Vector3.Lerp(_size[n], size, share));
        }
        _kneel = Mathf.Lerp(_kneel, Mathf.Lerp(c.kneel[i], c.kneel[j], u), share);
    }

    // Its own mesh, every face with corners of its own: it is bent each frame, and a face is lit by the way it then lies.
    void Unpick(MeshFilter filter)
    {
        var from = filter.sharedMesh;
        var to = _f.Torso.worldToLocalMatrix * filter.transform.localToWorldMatrix;
        _toMesh = to.inverse;
        var corners = from.vertices;
        var pictures = from.uv;
        var faces = from.triangles;
        _hung = new Vector3[faces.Length];
        _now = new Vector3[faces.Length];
        var uv = new Vector2[faces.Length];
        var order = new int[faces.Length];
        for (int i = 0; i < faces.Length; i++)
        {
            _hung[i] = to.MultiplyPoint3x4(corners[faces[i]]);
            _now[i] = corners[faces[i]];
            uv[i] = pictures[faces[i]];
            order[i] = i;
        }
        _shawl = new Mesh { name = "Shawl", vertices = _now, uv = uv, triangles = order };
        _shawl.MarkDynamic();
        _shawl.bounds = new Bounds(from.bounds.center, from.bounds.size * 4f);
        filter.sharedMesh = _shawl;
        filter.gameObject.AddComponent<OwnMesh>();
    }

    // It hangs from his shoulders: its hem stays upright under him however he turns, and gives way to his legs. In front each
    // panel goes with its own leg stepping out; the back is one sheet, and goes whole with the leg furthest back. On his knees
    // the hem lies round him on the ground.
    void Drape()
    {
        const float Waist = 1e-3f;
        Vector3 torso = _at[1], left = _at[2], right = _at[3];
        float turnL = Bend(_turn[2]), turnR = Bend(_turn[3]);
        var undo = Matrix4x4.TRS(torso, _turn[1], _size[1]).inverse;
        for (int i = 0; i < _hung.Length; i++)
        {
            float x = _hung[i].x, y = _hung[i].y, z = _hung[i].z * _moves.loose;
            if (y > Waist)
            {
                _now[i] = _toMesh.MultiplyPoint3x4(_hung[i]);
                continue;
            }
            bool front = z > 0f, isLeft = front ? left.x * x > 0f : turnL > turnR;
            float turn = isLeft ? turnL : turnR, set = isLeft ? left.z : right.z;
            bool along = front ? turn < 0f : turn > 0f;
            float c = along ? Mathf.Cos(turn) : 1f, s = along ? Mathf.Sin(turn) : 0f, by = front ? Mathf.Max(0f, set) : Mathf.Min(0f, set);
            bool hem = y <= _moves.hem + Waist;
            // The waist goes along with a leg set ahead or back, but does not turn with it.
            var at = hem ? new Vector3(x * _moves.wide, torso.y + _moves.hem * c - z * s, by + _moves.hem * s + z * c) : new Vector3(x * _moves.wide, torso.y, by + z);
            if (hem && _kneel > 0f) at = Vector3.Lerp(at, new Vector3(x * _moves.wide * 1.16f, _moves.floor, front ? z + 0.1f : z - 0.17f), _kneel);
            _now[i] = _toMesh.MultiplyPoint3x4(undo.MultiplyPoint3x4(at));
        }
        var bounds = _shawl.bounds;
        _shawl.vertices = _now;
        _shawl.RecalculateNormals();
        _shawl.bounds = bounds;
    }

    static float Bend(Quaternion q) => Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(q.x, q.w) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
}
