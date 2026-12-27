using System;
using UnityEngine;

// Moves that play an attack in their own way: told as it winds up, the blow to land when duration is up.
interface IPosedBlows
{
    void WindUp(float duration);
}

// The moves of a troop that is posed by hand: how it stands and strides, and its attack and its skill as poses set at moments of
// them and blended in between. It is laid over what the figure's own walk and idle do. A species' builder binds one to its figure.
abstract class KeyedMoves : IPosedBlows
{
    // Arms and what the paws hold are turned as Euler angles in the torso's frame: pitch 0 hangs down, -90 points
    // ahead, -180 up; then yaw. Legs left at NaN walk.
    protected sealed record Key
    {
        public float T;                // seconds into the move
        public bool Snap;              // reached gathering speed, as a blow is
        public Vector3 R, L, Held, HeldL, Torso, Head;   // Held: in the right paw; HeldL: in the left
        public Vector3 At;             // the body off its spot, in body heights
        public float Yaw;              // the whole body turned about
        public float Low;              // squatting by, in body heights
        public float LegL = float.NaN, LegR = float.NaN;
        public float A, B, C;          // what else it moves of its own
    }

    struct Posed
    {
        public Quaternion R, L, Held, HeldL, Torso, Head;
        public Vector3 At;
        public float Yaw, Low, LegL, LegR, A, B, C;

        public static Posed Lerp(in Posed a, in Posed b, float k) => new Posed
        {
            R = Quaternion.Slerp(a.R, b.R, k), L = Quaternion.Slerp(a.L, b.L, k), Held = Quaternion.Slerp(a.Held, b.Held, k),
            HeldL = Quaternion.Slerp(a.HeldL, b.HeldL, k), Low = Mathf.Lerp(a.Low, b.Low, k),
            Torso = Quaternion.Slerp(a.Torso, b.Torso, k), Head = Quaternion.Slerp(a.Head, b.Head, k),
            At = Vector3.Lerp(a.At, b.At, k), Yaw = Mathf.Lerp(a.Yaw, b.Yaw, k),
            LegL = Mathf.Lerp(a.LegL, b.LegL, k), LegR = Mathf.Lerp(a.LegR, b.LegR, k), A = Mathf.Lerp(a.A, b.A, k), B = Mathf.Lerp(a.B, b.B, k), C = Mathf.Lerp(a.C, b.C, k),
        };
    }

    protected BlockFigure F { get; private set; }
    protected Key Rest = new Key(), Stride = new Key();   // standing, and on the move
    protected float ArmSwing;                             // of the arms as it walks, in degrees

    // length seconds long, its keys between the stand it begins and ends in. Each beat has its moment and what it shows
    // then, if anything: the attack's blow, or whatever the skill does there.
    protected sealed class Move
    {
        public readonly float Length;
        public bool Loops;             // over and over, until another is played
        public readonly Key[] Keys;
        public readonly (float at, Action show)[] Beats;
        public Move(float length, Key[] keys, params (float at, Action show)[] beats) => (Length, Keys, Beats) = (length, keys, beats);
    }

    protected Move Attack, Skill;      // Skill: null for none
    protected Move OtherAttack;        // takes turns with Attack, blow by blow; null for none
    // Taken up over whatever else it does, with all but the right arm, unless StanceTakesAll: in through its keys, held at the last of them for as
    // long as Stands says, and out again by its end. Null for none.
    protected Move Stance;
    protected virtual bool Stands => false;
    protected virtual bool StanceTakesAll => false;
    protected Transform GripL { get; private set; }

    Move _move;
    Action<int, int> _beat;
    bool _other;                       // whose turn it is
    float _age, _rate = 1f, _hip;
    float _stance = -1f;               // seconds into the stance; below 0 when not in it
    Vector3 _torso;
    protected float A { get; private set; }
    protected float B { get; private set; }
    protected float C { get; private set; }

    protected static Vector3 V(float x, float y = 0f, float z = 0f) => new Vector3(x, y, z);

    // Builds the boxes and sets the poses.
    protected abstract void Lay(BlockFigure f);
    // What else it moves of its own.
    protected virtual void Also(float lean) { }

    internal void Bind(BlockFigure f)
    {
        F = f;
        Lay(f);
        _hip = f.LegL.localPosition.y;
        _torso = f.Torso.localPosition;
        f.Moves = this;
        f.Posing = _ => Pose();
        f.Busy = () => _move != null;
        f.CallOff = () => { if (Striking || Playing(Skill)) _move = null; };
        if (Skill != null) f.Cast = beat => Play(Skill, 1f, beat);
    }

    // The left paw's own grip, as Frame gives the right.
    protected void LeftGrip() => GripL = F.Pivot("GripL", F.ArmL, F.Grip.localPosition);

    protected void Play(Move move, float rate = 1f, Action<int, int> beat = null)
    {
        _move = move;
        _age = 0f;
        _rate = rate;
        _beat = beat;
    }

    // Goes on in another move from the same moment; the one who had this one played hears no more beats of it.
    protected void TurnInto(Move move)
    {
        _move = move;
        _beat = null;
    }

    // The last move, played by a figure that is no longer posed: its Ending calls this each frame, from the first on.
    protected void PlayOut(Move end)
    {
        if (_move != end) Play(end, 1f, null);
        F.Body.localPosition = Vector3.zero;
        F.Torso.localPosition = _torso;
        F.Torso.localRotation = F.Head.localRotation = F.LegL.localRotation = F.LegR.localRotation = Quaternion.identity;
        Pose();
    }

    // The same, and gone once it has lain there and faded: true when nothing is left of it.
    protected bool PlayOut(Move end, float age, float lies, float fades)
    {
        PlayOut(end);
        if (age > lies) F.Fade = Mathf.Clamp01(1f - (age - lies) / fades);
        return age >= lies + fades;
    }

    protected bool Playing(Move move) => _move != null && _move == move;
    protected float Age => _age;

    bool Striking => _move != null && (_move == Attack || _move == OtherAttack);

    // The blow lands when duration is up, at its own pace.
    public void WindUp(float duration)
    {
        if (Striking && _age < _move.Beats[^1].at) return;
        var move = _other && OtherAttack != null ? OtherAttack : Attack;
        _other = !_other;
        Play(move, move.Beats[0].at / Mathf.Max(0.01f, duration), null);
    }

    protected float SkillAge => _move != null && _move == Skill ? _age : -1f;   // seconds into it; below 0 when not using it
    protected float Walking => F.Walking;
    protected float Tall => F.transform.lossyScale.y;
    protected Vector3 World(float x, float y, float z) => F.Body.TransformPoint(V(x, y, z));

    Posed Of(Key key, float step) => new Posed
    {
        R = Quaternion.Euler(key.R + V(step)), L = Quaternion.Euler(key.L - V(step)), Held = Quaternion.Euler(key.Held),
        HeldL = Quaternion.Euler(key.HeldL), Low = key.Low,
        Torso = Quaternion.Euler(key.Torso), Head = Quaternion.Euler(key.Head), At = key.At, Yaw = key.Yaw,
        LegL = float.IsNaN(key.LegL) ? Mathf.DeltaAngle(0f, F.LegL.localEulerAngles.x) : key.LegL,
        LegR = float.IsNaN(key.LegR) ? Mathf.DeltaAngle(0f, F.LegR.localEulerAngles.x) : key.LegR,
        A = key.A, B = key.B, C = key.C,
    };

    void Pose()
    {
        float before = _age;
        if (_move != null) _age += Time.deltaTime * _rate * (Striking ? F.SwingRate : 1f);
        float step = Mathf.DeltaAngle(0f, F.LegL.localEulerAngles.x) / BlockFigure.LegSwing * ArmSwing;
        var stand = Posed.Lerp(Of(Rest, step), Of(Stride, step), Walking);
        var now = _move != null ? Moving(_move, _age, stand, step) : stand;
        if (Stance != null) now = Standing(now, step);

        F.ArmR.localRotation = now.R;
        F.ArmL.localRotation = now.L;
        F.Grip.localRotation = Quaternion.Inverse(now.R) * now.Held;
        if (GripL != null) GripL.localRotation = Quaternion.Inverse(now.L) * now.HeldL;
        F.Torso.localRotation *= now.Torso;
        F.Head.localRotation *= now.Head;
        F.LegL.localRotation = Quaternion.Euler(now.LegL, 0f, 0f);
        F.LegR.localRotation = Quaternion.Euler(now.LegR, 0f, 0f);
        for (int i = 0; i < 2; i++)
        {
            var leg = i == 0 ? F.LegL : F.LegR;
            leg.localScale = V(1f, 1f - now.Low / _hip, 1f);
            leg.localPosition = V(leg.localPosition.x, _hip - now.Low, leg.localPosition.z);
        }
        F.Torso.localPosition -= V(0f, now.Low);
        F.Body.localPosition += now.At;
        F.Body.localRotation = Quaternion.Euler(0f, now.Yaw, 0f);
        (A, B, C) = (now.A, now.B, now.C);
        Also(Mathf.DeltaAngle(0f, now.Torso.eulerAngles.x));

        if (_move == null) return;
        Beat(_move, before, _age, _beat);
        if (_age < _move.Length) return;
        if (_move.Loops) _age -= _move.Length;
        else _move = null;
    }

    static void Beat(Move move, float before, float age, Action<int, int> told)
    {
        var beats = move.Beats;
        for (int i = 0; i < beats.Length; i++)
        {
            if (before >= beats[i].at || age < beats[i].at) continue;
            beats[i].show?.Invoke();
            told?.Invoke(i, beats.Length);
        }
    }

    Posed Standing(in Posed now, float step)
    {
        if (_stance < 0f && !Stands) return now;
        float before = _stance, held = Stance.Keys[^1].T;
        _stance = Mathf.Max(0f, _stance) + Time.deltaTime;
        if (Stands) _stance = Mathf.Min(_stance, held);
        var over = Moving(Stance, _stance, now, step);
        if (!StanceTakesAll) (over.R, over.Held) = (now.R, now.Held);
        Beat(Stance, before, _stance, null);
        if (_stance >= Stance.Length) _stance = -1f;
        return over;
    }

    Posed Moving(Move move, float age, in Posed stand, float step)
    {
        var keys = move.Keys;
        int next = 0;
        while (next < keys.Length && keys[next].T <= age) next++;
        var a = next > 0 ? Of(keys[next - 1], step) : stand;
        var b = next < keys.Length ? Of(keys[next], step) : stand;
        float from = next > 0 ? keys[next - 1].T : 0f, to = next < keys.Length ? keys[next].T : move.Length;
        float t = Mathf.InverseLerp(from, to, age);
        return Posed.Lerp(a, b, next < keys.Length && keys[next].Snap ? t * t : Mathf.SmoothStep(0f, 1f, t));
    }

    // Bends an arm so that its paw is at to, in the torso's frame, the elbow out toward pole. upper and lower: how
    // long its two parts are; fore: the pivot at its elbow.
    protected static void Bend(Transform arm, Transform fore, Vector3 shoulder, Vector3 to, Vector3 pole, float upper, float lower)
    {
        Vector3 way = to - shoulder;
        float off = way.magnitude, most = upper + lower - 0.002f;
        way /= off;
        // Too far: it lengthens a third at the most, and then the shoulder comes along.
        float longer = Mathf.Clamp(off / most, 1f, 1.35f);
        arm.localScale = V(1f, longer, 1f);
        if (off > most) (shoulder, off) = (to - way * most * longer, most);
        float along = (upper * upper - lower * lower + off * off) / (2f * off);
        Vector3 out_ = (pole - way * Vector3.Dot(pole, way)).normalized;
        Vector3 elbow = shoulder + way * along + out_ * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
        arm.localPosition = shoulder;
        arm.localRotation = Quaternion.FromToRotation(Vector3.down, (elbow - shoulder).normalized);
        fore.localRotation = Quaternion.Inverse(arm.localRotation) * Quaternion.FromToRotation(Vector3.down, longer > 1f ? way : (to - elbow).normalized);
    }
}
