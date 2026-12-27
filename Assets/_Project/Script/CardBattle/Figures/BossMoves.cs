using System.Collections.Generic;
using UnityEngine;

// One named move a boss can be shown doing, and the call that plays it.
public readonly struct BossSkill
{
    public readonly string Name;
    public readonly System.Action Play;
    public BossSkill(string name, System.Action play) { Name = name; Play = play; }
}

// A figure with named moves of its own: whatever shows it (the gallery, later the battle) lists them and plays them
// by name without knowing the boss.
public interface IBossSkills
{
    string Title { get; }
    IReadOnlyList<BossSkill> Skills { get; }
}

// A boss figure's moves: each a timed pose laid over the figure's own after it has posed itself, so a move only says
// where the limbs go and how strongly, and lets go at its end. A boss's standing look (a sway, flying cloth) goes in
// Rest, played every frame under any move.
public abstract class BossMoves : MonoBehaviour, IBossSkills
{
    protected BlockFigure F;
    readonly List<BossSkill> _skills = new List<BossSkill>();
    System.Action<float> _move;
    System.Action _end;
    float _t, _length, _k, _was;

    public abstract string Title { get; }
    public IReadOnlyList<BossSkill> Skills => _skills;
    public bool Busy => _move != null;

    // World units the figure stands, and the ways it faces.
    protected float H => F.transform.lossyScale.y;
    protected Vector3 Foot => F.transform.position;
    protected Vector3 Ahead => F.transform.forward;
    protected Vector3 Right => F.transform.right;
    protected Vector3 PawR => F.Grip.position;
    protected Vector3 PawL => F.ArmL.TransformPoint(new Vector3(0f, -0.22f, 0f));

    internal void Bind(BlockFigure figure)
    {
        F = figure;
        var own = figure.Posing;
        figure.Posing = f =>
        {
            own?.Invoke(f);
            Rest();
            Step();
        };
        Define();
    }

    protected abstract void Define();
    protected virtual void Rest() { }

    // A move: length in seconds; pose is told how far along it is (0..1) every frame; end runs once it is over.
    protected void Skill(string name, float length, System.Action<float> pose, System.Action end = null) =>
        _skills.Add(new BossSkill(name, () =>
        {
            _end?.Invoke();
            _move = pose;
            _end = end;
            _length = length;
            _t = _k = _was = 0f;
        }));

    void Step()
    {
        if (_move == null) return;
        _t += Time.deltaTime;
        _was = _k;
        _k = Mathf.Clamp01(_t / _length);
        var move = _move;
        move(_k);
        if (_k < 1f || _move != move) return;
        _move = null;
        var end = _end;
        _end = null;
        end?.Invoke();
    }

    // True on the one frame the move passes the given point.
    protected bool At(float mark) => _was < mark && _k >= mark;

    // 0 → 1 over [a, b].
    protected static float Span(float k, float a, float b) => Mathf.Clamp01((k - a) / (b - a));
    protected static float Smooth(float x) => x * x * (3f - 2f * x);
    // In over [a, b], held, out over [c, d]: how strongly a move holds its pose.
    protected static float Hold(float k, float a, float b, float c, float d) =>
        Smooth(Span(k, a, b)) * (1f - Smooth(Span(k, c, d)));

    // Turns a part toward a pose, by w of the way from where the figure has it.
    protected static void Turn(Transform part, float w, float pitch, float yaw = 0f, float roll = 0f)
    {
        if (part == null || w <= 0f) return;
        part.localRotation = Quaternion.Slerp(part.localRotation, Quaternion.Euler(pitch, yaw, roll), Mathf.Clamp01(w));
    }

    // Each arm's pitch (negative forward and up), and how far it swings out to its own side.
    protected void Arms(float w, float pitchL, float pitchR, float spreadL = 0f, float spreadR = 0f)
    {
        Turn(F.ArmL, w, pitchL, -spreadL);
        Turn(F.ArmR, w, pitchR, spreadR);
    }

    protected void Shift(Vector3 by) => F.Body.localPosition += by;

    protected void Show(bool shown)
    {
        foreach (var r in F.GetComponentsInChildren<Renderer>(true)) r.enabled = shown;
    }
}

// The moves' effects, all made of boxes: bits that fly and shrink away, trails that snake along a path (a dragon),
// beams, and the ground ring a blast leaves. Placeholders until the moves have art of their own.
public static class BossFx
{
    static Transform Holder(Vector3 at, string name)
    {
        var t = BattleVisual.Loose(name).transform;
        t.position = at;
        return t;
    }

    // One flying bit: velocity in world units a second; it shrinks away over its life.
    public static void Bit(Vector3 at, Vector3 size, Color color, Vector3 velocity, float life, float gravity = 0f,
                           float spin = 0f, float grow = 0f, Quaternion? facing = null)
    {
        var bit = FxBit.Pool.Take(out bool fresh);
        if (fresh) bit.Cube = BlockFigure.Cube(bit.transform, Vector3.zero, size, color, shadow: false, solo: true);
        bit.Cube.transform.localScale = size;
        bit.Cube.sharedMaterial = BlockFigure.Material(color, false);
        bit.transform.SetPositionAndRotation(at, facing ?? Quaternion.identity);
        bit.transform.localScale = Vector3.one;
        bit.Fly(velocity, life, gravity, spin, grow);
    }

    // A bit made of several boxes (a star), built by the caller on the holder. whole: it keeps its size to the end, and is gone then.
    public static Transform Shape(Vector3 at, System.Action<Transform> build, Vector3 velocity, float life, float spin = 0f,
                                  Quaternion? facing = null, bool whole = false)
    {
        var t = Holder(at, "FxShape");
        if (facing.HasValue) t.rotation = facing.Value;
        build(t);
        var bit = t.gameObject.AddComponent<FxBit>();
        bit.Whole = whole;
        bit.Fly(velocity, life, 0f, spin, 0f);
        return t;
    }

    public static void Burst(Vector3 at, int count, float size, Color color, float speed, float life, float gravity = 0f)
    {
        for (int i = 0; i < count; i++)
            Bit(at, Vector3.one * size * Random.Range(0.6f, 1.2f), color, Random.onUnitSphere * speed * Random.Range(0.5f, 1f),
                life * Random.Range(0.7f, 1.1f), gravity, Random.Range(-360f, 360f));
    }

    // Smoke: grey bits that drift up and swell as they fade.
    public static void Puff(Vector3 at, float size, int count = 16)
    {
        for (int i = 0; i < count; i++)
        {
            var v = Random.insideUnitSphere * size * 2f;
            v.y = Mathf.Abs(v.y) + size;
            float g = Random.Range(0.55f, 0.8f);
            Bit(at + Random.insideUnitSphere * size * 0.4f, Vector3.one * size * Random.Range(0.4f, 0.7f),
                new Color(g, g, g * 1.05f), v, Random.Range(0.5f, 0.8f), 0f, Random.Range(-90f, 90f), 1.5f);
        }
    }

    // A thin bar from one point to another that narrows away.
    public static void Beam(Vector3 from, Vector3 to, float width, Color color, float life)
    {
        var beam = FxBeam.Pool.Take(out bool fresh);
        if (fresh)
        {
            beam.Glow = BlockFigure.Cube(beam.transform, Vector3.zero, Vector3.one, color, shadow: false, solo: true);
            beam.Core = BlockFigure.Cube(beam.transform, Vector3.zero, Vector3.one, color, shadow: false, solo: true);
        }
        Vector3 d = to - from;
        beam.transform.SetPositionAndRotation((from + to) * 0.5f, d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d) : Quaternion.identity);
        beam.transform.localScale = Vector3.one;
        beam.Glow.transform.localScale = new Vector3(width * 2.2f, width * 2.2f, d.magnitude * 0.98f);
        beam.Core.transform.localScale = new Vector3(width, width, d.magnitude);
        beam.Glow.sharedMaterial = BlockFigure.Material(color, false);
        beam.Core.sharedMaterial = BlockFigure.Material(Color.Lerp(color, Color.white, 0.6f), false);
        beam.Begin(life);
    }

    // The ground torn open along a line: one length of the furrow, its two lips turned up and out, clods rolling off them. at: whose
    // forward the line runs; x, z: where on it, in its frame; n counts the lengths. Kept for a troop with an axe: nobody uses it yet.
    static readonly Color Earth = new Color(0.4f, 0.27f, 0.16f), Furrow = new Color(0.13f, 0.08f, 0.05f), Dusty = new Color(0.72f, 0.62f, 0.48f);
    public static void Tear(Transform at, float x, float z, float length, int n)
    {
        void One(float px, float y, float pz, Vector3 size, Color colour, Vector3 way, float life, float gravity = 0f, float spin = 0f, float grow = 0f, Quaternion? turned = null) =>
            Bit(at.TransformPoint(new Vector3(px, y, pz)), size, colour, at.rotation * way, life, gravity, spin, grow, at.rotation * (turned ?? Quaternion.identity));
        One(x, 0.006f, z, new Vector3(0.15f, 0.014f, length * 1.25f), Furrow, Vector3.zero, 1.3f);
        for (int side = -1; side <= 1; side += 2)
        {
            float high = Random.Range(0.12f, 0.2f), shade = Random.Range(0.85f, 1.15f);
            One(x + side * 0.13f, high * 0.3f, z, new Vector3(0.08f, high, length * 1.1f), Earth * shade, new Vector3(side * 0.1f, 0f, 0f), 1.15f, turned: Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(-14f, 14f), side * -38f));
            One(x + side * 0.1f, 0.07f, z, Vector3.one * Random.Range(0.06f, 0.115f), Earth * (shade * 1.15f), new Vector3(side * Random.Range(0.6f, 1.25f), Random.Range(1f, 1.7f), 0.5f), 0.55f, 5.5f, Random.Range(-300f, 300f));
            if (n % 2 == 0) One(x + side * 0.16f, 0.06f, z - 0.03f, Vector3.one * Random.Range(0.07f, 0.12f), Dusty, new Vector3(side * Random.Range(0.3f, 0.5f), 0.25f, 0f), 0.45f, 0f, 60f, 0.8f);
        }
    }

    public static void Ring(Vector3 at, float radius, Color color) => BlastMark.Show(at, radius, color);

    // A snake of boxes along a path (u from 0 to 1 over duration), weaving side to side; landed is told where it ends.
    public static void Trail(System.Func<float, Vector3> path, float duration, int segments, float size, Color body,
                             Color head, float weave, System.Action<Vector3> landed = null)
    {
        var t = Holder(path(0f), "FxTrail");
        var trail = t.gameObject.AddComponent<FxTrail>();
        trail.Path = path;
        trail.Duration = duration;
        trail.Weave = weave;
        trail.Landed = landed;
        trail.Parts = new Transform[segments];
        for (int i = 0; i < segments; i++)
        {
            var part = new GameObject("Segment") { layer = BattleVisual.Layer }.transform;
            part.SetParent(t, false);
            float s = size * (i == 0 ? 1.4f : Mathf.Lerp(1f, 0.45f, i / (float)segments));
            BlockFigure.Cube(part, Vector3.zero, Vector3.one * s, i == 0 ? head : body, default, false);
            if (i == 0)
                for (int side = -1; side <= 1; side += 2)
                    BlockFigure.Cube(part, new Vector3(side * s * 0.35f, s * 0.6f, -s * 0.3f), new Vector3(s * 0.15f, s * 0.5f, s * 0.15f),
                        body, new Vector3(-30f, 0f, side * 20f), false);
            part.gameObject.SetActive(false);
            trail.Parts[i] = part;
        }
    }

    sealed class FxBit : MonoBehaviour
    {
        internal static readonly LoosePool<FxBit> Pool = new LoosePool<FxBit>("FxBit");
        internal Renderer Cube;   // its one box; without one it is a shape built once, not used again
        internal bool Whole;
        Vector3 _velocity, _size;
        float _life, _gravity, _spin, _grow, _t;

        internal void Fly(Vector3 velocity, float life, float gravity, float spin, float grow)
        {
            (_velocity, _life, _gravity, _spin, _grow) = (velocity, Mathf.Max(0.05f, life), gravity, spin, grow);
            _size = transform.localScale;
            _t = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            _velocity += Vector3.down * _gravity * dt;
            transform.position += _velocity * dt;
            if (_spin != 0f) transform.Rotate(Vector3.up, _spin * dt, Space.Self);
            float k = _t / _life;
            if (!Whole) transform.localScale = _size * Mathf.Max(0f, (1f + _grow * k) * (1f - k * k));
            if (_t < _life) return;
            if (Cube != null) Pool.Rest(this);
            else Destroy(gameObject);
        }
    }

    sealed class FxBeam : MonoBehaviour
    {
        internal static readonly LoosePool<FxBeam> Pool = new LoosePool<FxBeam>("FxBeam");
        internal Renderer Glow, Core;
        float _life, _t;

        internal void Begin(float life)
        {
            _life = life;
            _t = 0f;
        }

        void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / _life);
            transform.localScale = new Vector3(1f - k, 1f - k, 1f);
            if (_t < _life) return;
            Pool.Rest(this);
        }
    }

    sealed class FxTrail : MonoBehaviour
    {
        const float Gap = 0.035f;     // path share between segments
        internal System.Func<float, Vector3> Path;
        internal System.Action<Vector3> Landed;
        internal Transform[] Parts;
        internal float Duration, Weave;
        float _t;
        bool _landed;

        void Update()
        {
            _t += Time.deltaTime;
            float u = _t / Duration;
            for (int i = 0; i < Parts.Length; i++)
            {
                float ui = u - i * Gap;
                bool on = ui >= 0f && ui <= 1f;
                Parts[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 at = Path(ui);
                Vector3 dir = Path(Mathf.Min(1f, ui + 0.01f)) - Path(Mathf.Max(0f, ui - 0.01f));
                if (dir.sqrMagnitude < 1e-8f) dir = Vector3.forward;
                Vector3 side = Vector3.Cross(dir.normalized, Vector3.up);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
                at += side.normalized * Mathf.Sin(ui * 18f + i * 0.6f) * Weave * Mathf.Sin(Mathf.Clamp01(ui) * Mathf.PI);
                Parts[i].position = at;
                Parts[i].rotation = Quaternion.LookRotation(dir);
            }
            if (!_landed && u >= 1f)
            {
                _landed = true;
                Landed?.Invoke(Path(1f));
            }
            if (u - Parts.Length * Gap > 1f) Destroy(gameObject);
        }
    }
}
