using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Random = UnityEngine.Random;

// What swims and drifts round an island, as Docs/ui-mockups/sea-life.js has it. Nothing is always there: each comes up out of
// the deep, does what its kind does, and goes down again. Small fish graze on the reef; a turtle comes up for air; flying
// fish leap when the shark is after them; a crate or a barrel bobs up, drifts, draws small fish under it, then the
// shark, and sinks at last. Places are in the parent's frame; whoever made it calls Step each frame.
public sealed partial class SeaLife : MonoBehaviour
{
    public enum Kind { Fish, Turtle, Hunt, Crate, Shark }

    // A round over the rock: its middle and how wide it is, and two places in deep water, to come from and go to. Tint: of its fish.
    public readonly struct Reef
    {
        public readonly Vector2 At, Reach, From, To;
        public readonly Color Tint;
        public Reef(float x, float z, float wide, float deep, Vector2 from, Vector2 to, int rgb = 0xffffff)
        {
            (At, Reach, From, To) = (new Vector2(x, z), new Vector2(wide, deep), from, to);
            Tint = ((Color)JointedBlocks.Hex(rgb)).linear;
        }
    }

    const float Deep = 4.8f;   // down there the water hides them

    float _sea, _far, _time;
    DepthSea.Bed _bed;
    Reef[] _reefs, _turtles;
    Material _look;
    float _nextReef, _nextTurtle, _nextSea;
    Kind _last = Kind.Fish;
    bool _small = true;

    // The way a camera looks, in radians from x toward z: what happens out at sea happens where it can be seen.
    public float Facing { get; set; }

    // sea: the height of its surface. far: how far off the middle there is deep water all round.
    public static SeaLife Create(Transform parent, float sea, float far, DepthSea.Bed bed, Reef[] reefs, Reef[] turtles)
    {
        var root = new GameObject("Sea life") { layer = parent.gameObject.layer };
        root.transform.SetParent(parent, false);
        var life = root.AddComponent<SeaLife>();
        (life._sea, life._far, life._bed, life._reefs, life._turtles) = (sea, far, bed, reefs, turtles);
        life._look = AssetService.Get<Material>("Look/FigureNoShadows");
        life.BuildFish();
        life.BuildTurtle();
        life.BuildShark();
        life.BuildCrate();
        life.Clear();
        return life;
    }

    // The small ones, all but the shark and what drifts: from far off they are neither seen nor moved.
    public bool Small
    {
        get => _small;
        set
        {
            if (_small == value) return;
            _small = value;
            ShowSmall();
        }
    }

    void ShowSmall()
    {
        foreach (var school in _schools) school.Body.Root.gameObject.SetActive(_small && school.On);
        _fliers.Root.gameObject.SetActive(_small && _flight != null);
        _turtle.Root.gameObject.SetActive(_small && _dive != null);
    }

    bool Busy => _flight != null || _prowl != null || _drift != null;

    // All gone at once, and the first of them come in a while.
    public void Clear()
    {
        _flight = null;
        _prowl = null;
        _drift = null;
        _dive = null;
        foreach (var school in _schools) school.On = false;
        ShowSmall();
        _shark.Root.gameObject.SetActive(false);
        _crate.gameObject.SetActive(false);
        (_nextReef, _nextTurtle, _nextSea) = (_time + 3f, _time + 9f, _time + 15f);
    }

    // One of them comes now, the others gone.
    public void Call(Kind kind)
    {
        Clear();
        if (kind == Kind.Fish) Graze(_reefs[0]);
        else if (kind == Kind.Turtle) Dive(_turtles[0]);
        else Begin(kind);
    }

    void Begin(Kind kind)
    {
        _last = kind;
        if (kind == Kind.Crate) SetAdrift();
        else if (kind == Kind.Shark) Prowl(Offshore(1.1f, _far + 5f), Job.Pass);
        else
        {
            var way = Offshore(1.9f, _far);
            Fly(way);
            Prowl(way, Job.Hunt, 2f);
        }
    }

    public void Step(float dt)
    {
        if (dt <= 0f) return;
        _time += dt;
        if (_small && _time > _nextReef) ComeToReef();
        if (_small && _time > _nextTurtle && _dive == null)
        {
            Dive(_turtles[Random.Range(0, _turtles.Length)]);
            _nextTurtle = _time + Random.Range(80f, 130f);
        }
        if (_time > _nextSea && !Busy)
        {
            Kind next;
            do next = (Kind)Random.Range((int)Kind.Hunt, (int)Kind.Shark + 1); while (next == _last);
            Begin(next);
        }
        bool was = Busy;
        if (_drift != null && !Float(_drift, dt)) EndDrift();
        if (_flight != null && !SwimFliers(_flight, dt)) EndFlight();
        if (_prowl != null && !SwimShark(_prowl, dt)) EndProwl();
        if (was && !Busy) _nextSea = _time + Random.Range(25f, 55f);
        if (!_small) return;
        if (_dive != null && !SwimTurtle(_dive, dt)) EndDive();
        foreach (var school in _schools)
            if (school.On && !SwimSchool(school, dt)) EndSchool(school);
    }

    void OnDestroy()
    {
        foreach (var school in _schools) school.Body.Destroy();
        _fliers.Destroy();
        _turtle.Destroy();
        _shark.Destroy();
        foreach (var mesh in _wares) Destroy(mesh);
    }

    // In from the deep, round the reef so many times, and out.
    static SeaTrack Visit(Reef reef, int rounds)
    {
        float way = Random.value < .5f ? 1f : -1f;
        float Angle(Vector2 p) => Atan2((p.y - reef.At.y) / reef.Reach.y, (p.x - reef.At.x) / reef.Reach.x);
        float first = Angle(reef.From), turn = (rounds + Repeat(way * (Angle(reef.To) - first) / (2f * PI), 1f)) * 2f * PI;
        int n = CeilToInt(turn / .7f);
        var places = new List<Vector2> { reef.From };
        for (int i = 0; i <= n; i++) places.Add(reef.At + Vector2.Scale(reef.Reach, Way(first + way * turn * i / n)));
        places.Add(reef.To);
        return new SeaTrack(places);
    }

    // Round the island out at sea, on the side the camera looks toward.
    SeaTrack Offshore(float turn, float reach)
    {
        float way = Random.value < .5f ? 1f : -1f, from = Facing + Random.Range(-.5f, .5f) - way * turn / 2f;
        var places = new Vector2[9];
        for (int i = 0; i < places.Length; i++) places[i] = Way(from + way * turn * i / 8f) * (reach + 2.5f * Sin(i * 1.7f + from));
        return new SeaTrack(places);
    }

    static Vector2 Way(float angle) => new(Cos(angle), Sin(angle));
    static float Ease(float k) => SmoothStep(0f, 1f, k);
    static float Near(float rate, float dt) => 1f - Exp(-rate * dt);

    // How deep it is at this point of its way: up out of the deep on a slant, and down again.
    static float Sunk(float gone, float all, float own, float slant) => Lerp(Deep, own, Ease(Min(gone, all - gone) / slant));

    // No deeper than the floor lets it here and a little ahead, with so much room under it.
    float Over(Vector2 at, float turn, float deep, float room) =>
        Max(.35f, Min(deep, Min(_bed.At(at), _bed.At(at - new Vector2(Sin(turn), Cos(turn)) * 1.1f)) - room));

    static readonly Color Water = ((Color)JointedBlocks.Hex(0xf4fcff)).linear;

    // Water thrown up, wherever something breaks the surface.
    void Splash(Vector2 at, float size, int count)
    {
        var bits = Spray.Create(.9f, 7f, transform.TransformPoint(0f, _sea, 0f).y, gameObject.layer);
        for (int i = 0; i < count; i++)
        {
            var way = Way((i + Random.value) / count * 2f * PI);
            var from = at + way * (.2f * size);
            var push = way * (Random.Range(.6f, 1.3f) * size);
            bits.Add(transform.TransformPoint(from.x, _sea, from.y), transform.TransformDirection(push.x, Random.Range(1.8f, 3.4f) * Sqrt(size), push.y),
                Random.Range(.16f, .3f) * size, Water);
        }
    }
}
