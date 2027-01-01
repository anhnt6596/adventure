using System.Collections.Generic;
using UnityEngine;
using static JointedBlocks;
using static UnityEngine.Mathf;
using Random = UnityEngine.Random;

// The turtle and the shark.
public sealed partial class SeaLife
{
    sealed class Turtle
    {
        public SeaTrack Way;
        public float Gone, Pace = .8f, Down = Deep, Own = 2.4f, Breath, Up, Beat;
    }

    JointedBlocks _turtle;
    Transform _turtleHead;
    readonly Transform[] _fore = new Transform[2], _hind = new Transform[2];
    Turtle _dive;

    void BuildTurtle()
    {
        const int skin = 0x8cc152, paddle = 0x6fa33d;
        _turtle = new JointedBlocks("Turtle", transform);
        var body = _turtle.Joint(_turtle.Root, Vector3.zero,
            new(0f, -.12f, 0f, 1.14f, .14f, 1.44f, 0xf2dfa4), new(0f, .04f, 0f, 1.3f, .2f, 1.6f, 0x4f7a34), new(0f, .2f, .02f, 1f, .16f, 1.24f, 0x6d9a3f),
            new(0f, .32f, .04f, .6f, .12f, .76f, 0x8bb653), new(0f, .02f, .88f, .14f, .1f, .22f, skin));
        _turtleHead = _turtle.Joint(body, new Vector3(0f, 0f, -.78f),
            new(0f, 0f, -.1f, .24f, .2f, .3f, skin), new(0f, .05f, -.38f, .4f, .34f, .42f, skin), new(-.17f, .12f, -.46f, .1f, .1f, .12f, Dark),
            new(.17f, .12f, -.46f, .1f, .1f, .12f, Dark), new(0f, -.05f, -.6f, .24f, .12f, .06f, paddle));
        for (int i = 0; i < 2; i++)
        {
            float k = i * 2 - 1;
            _fore[i] = _turtle.Joint(body, new Vector3(k * .52f, -.04f, -.5f),
                new(k * .34f, 0f, .04f, .7f, .09f, .36f, skin), new(k * .74f, 0f, .18f, .34f, .08f, .28f, paddle));
            _hind[i] = _turtle.Joint(body, new Vector3(k * .44f, -.05f, .66f), new Block(k * .18f, 0f, .1f, .38f, .08f, .32f, skin));
        }
        _turtle.Done(_look, new Bounds(Vector3.zero, Vector3.one * 4f));
    }

    void Dive(Reef reef)
    {
        _dive = new Turtle { Way = Visit(reef, 1), Breath = Random.Range(6f, 10f) };
        _turtle.Root.gameObject.SetActive(_small);
    }

    void EndDive()
    {
        _dive = null;
        _turtle.Root.gameObject.SetActive(false);
    }

    bool SwimTurtle(Turtle s, float dt)
    {
        if (s.Up > 0f) s.Up -= dt;
        else if (s.Gone > 12f && s.Gone < s.Way.Long - 14f && (s.Breath -= dt) < 0f)
            (s.Up, s.Breath, s.Own) = (Random.Range(6f, 8f), Random.Range(16f, 24f), Random.Range(1.7f, 3.2f));
        bool air = s.Up > 0f;
        // A stroke of both fore flippers, then a long glide on it; for air it only hangs there.
        float b = s.Beat = Repeat(s.Beat + dt * (air ? .22f : .42f), 1f);
        float stroke = b < .62f ? Sin(2f * PI * b / .62f) : 0f, pull = Ease(b / .3f) - Ease((b - .3f) / .7f);
        s.Pace += ((air ? .22f : .65f + .5f * pull) - s.Pace) * Near(1.4f, dt);
        s.Gone += s.Pace * dt;
        var (at, turn) = s.Way.At(s.Gone);
        float was = s.Down;
        s.Down += ((air ? .12f : Over(at, turn, Sunk(s.Gone, s.Way.Long, s.Own, 13f), .55f)) - s.Down) * Near(.9f, dt);
        _turtle.Root.SetLocalPositionAndRotation(new Vector3(at.x, _sea - s.Down + .04f * Sin(_time * 1.3f), at.y),
            Turn(Clamp((was - s.Down) / dt * .6f, -.35f, .35f) + .05f * stroke, turn, .05f * Sin(_time * .5f)));
        for (int i = 0; i < 2; i++)
        {
            float k = i * 2 - 1;
            _fore[i].localRotation = Turn(.25f * stroke, 0f, 0f) * Turn(0f, -k * (.15f - .75f * pull), 0f) * Turn(0f, 0f, k * .6f * stroke);
            _hind[i].localRotation = Turn(0f, k * .25f * Sin(_time * 1.3f), 0f);
        }
        _turtleHead.localRotation = Turn((air ? .45f : 0f) + .06f * Sin(_time * .9f), .22f * Sin(_time * .37f), 0f);
        return s.Gone < s.Way.Long - .1f;
    }

    // ---- The shark: after the flying fish, round what drifts, or only passing.

    enum Job { Pass, Hunt, Crate }

    sealed class Shark
    {
        public SeaTrack Way;
        public Job Job;
        public float Gone, Pace = 2.4f, Down = Deep, Fin, Burst, Beat, Dive;
        public bool Tired, Bumped;
        public Vector2 At;
    }

    JointedBlocks _shark;
    Transform _mid, _rear, _tail;
    readonly Transform[] _fins = new Transform[2];
    Shark _prowl;

    void BuildShark()
    {
        const int back = 0x587080, side = 0x6f8896, belly = 0xe3ecea, fin = 0x48606f;
        _shark = new JointedBlocks("Shark", transform);
        _shark.Root.localScale = Vector3.one * 1.15f;
        var front = new List<Block>
        {
            new(0f, .1f, -.75f, 1.02f, .66f, 1.5f, back), new(0f, -.24f, -.7f, 1f, .3f, 1.4f, belly), new(0f, .06f, -1.72f, .82f, .46f, .5f, side),
            new(0f, -.22f, -1.62f, .76f, .2f, .5f, belly), new(0f, -.13f, -1.84f, .7f, .07f, .3f, 0x7b3040),
            new(-.45f, .14f, -1.55f, .1f, .13f, .13f, Dark), new(.45f, .14f, -1.55f, .1f, .13f, .13f, Dark),
            new(0f, .6f, -.28f, .13f, .4f, .74f, fin), new(0f, .9f, -.14f, .12f, .28f, .5f, fin), new(0f, 1.13f, -.02f, .11f, .22f, .3f, fin),
        };
        for (int i = 0; i < 6; i++) front.Add(new Block(i % 2 == 0 ? -.52f : .52f, .02f, -.98f + i / 2 * .17f, .03f, .34f, .06f, fin));
        var head = _shark.Joint(_shark.Root, Vector3.zero, front.ToArray());
        for (int i = 0; i < 2; i++)
        {
            float k = i * 2 - 1;
            _fins[i] = _shark.Joint(head, new Vector3(k * .46f, -.22f, -.66f),
                new(k * .36f, 0f, .1f, .74f, .1f, .5f, fin), new(k * .82f, 0f, .28f, .34f, .09f, .32f, fin));
        }
        _mid = _shark.Joint(head, new Vector3(0f, 0f, -.04f),
            new(0f, .1f, .5f, .8f, .54f, 1.1f, back), new(0f, -.18f, .46f, .78f, .22f, 1f, belly), new(0f, .44f, .72f, .1f, .2f, .3f, fin));
        _rear = _shark.Joint(_mid, new Vector3(0f, 0f, 1f), new(0f, .1f, .36f, .46f, .36f, .84f, side), new(0f, -.06f, .34f, .44f, .16f, .74f, belly));
        _tail = _shark.Joint(_rear, new Vector3(0f, .1f, .72f),
            new(0f, .3f, .14f, .13f, .44f, .36f, fin), new(0f, .66f, .32f, .12f, .42f, .32f, fin), new(0f, .98f, .48f, .11f, .3f, .24f, fin),
            new(0f, -.12f, .18f, .12f, .34f, .3f, fin), new(0f, -.34f, .3f, .1f, .2f, .22f, fin));
        _shark.Done(_look, new Bounds(Vector3.zero, Vector3.one * 7f));
    }

    void Prowl(SeaTrack way, Job job, float gone = 0f)
    {
        _prowl = new Shark { Way = way, Job = job, Gone = gone, Fin = Random.Range(3f, 8f) };
        _shark.Root.gameObject.SetActive(true);
    }

    void EndProwl()
    {
        _prowl = null;
        _shark.Root.gameObject.SetActive(false);
    }

    bool SwimShark(Shark s, float dt)
    {
        // Mostly a shade down there; for a while its fin cuts the water.
        if ((s.Fin -= dt) < -9f) s.Fin = Random.Range(9f, 16f);
        float pace = 2.4f, own = s.Fin < 0f ? .72f : 2.7f;
        var middle = Vector2.zero;
        if (s.Job == Job.Hunt && !s.Tired)
        {
            float gap = _flight != null ? _flight.Last - s.Gone : 99f;
            (pace, own) = (4.5f, 2.6f);
            if (gap < 5f)
            {
                _flight.Alarm = 2.5f;
                s.Burst += dt;
                (pace, own) = (5.1f, .6f);
            }
            // It never lasts: they are in the air, and it has run itself out.
            if (s.Burst > 7f || gap > 40f) (s.Tired, s.Dive) = (true, s.Gone);
        }
        else if (s.Job == Job.Hunt)
        {
            (pace, own) = (1.7f, Lerp(.6f, Deep, Ease((s.Gone - s.Dive) / 14f)));
            if (own > Deep - .05f) return false;
        }
        else if (s.Job == Job.Crate)
        {
            middle = _wreck;
            pace = _drift == null || _drift.Sinking ? 3f : s.Way.Long - s.Gone < 26f && !s.Bumped ? 3.4f : 2.1f;
            own = s.Gone > s.Way.Long * .45f && !s.Bumped ? .75f : 2.2f;
            foreach (var school in _schools)
                if (school.On && school.Under != null && Vector2.Distance(s.At, school.Head) < 6.5f) Scatter(school, s.At);
            if (_drift != null && !s.Bumped && s.Gone > s.Way.Long * .5f && Vector2.Distance(s.At, _wreck) < 2.9f)
            {
                s.Bumped = true;
                Knock(_drift, s.At);
            }
        }
        s.Pace += (pace - s.Pace) * Near(1.2f, dt);
        s.Gone += s.Pace * dt;
        float b = s.Beat += dt * (1.1f + .62f * s.Pace), was = s.Down;
        var (at, turn) = s.Way.At(s.Gone);
        s.Down += (Sunk(s.Gone, s.Way.Long, own, 16f) - s.Down) * Near(1.3f, dt);
        s.At = at + middle;
        _shark.Root.SetLocalPositionAndRotation(new Vector3(s.At.x, _sea - s.Down, s.At.y),
            Turn(Clamp((was - s.Down) / dt * .3f, -.3f, .3f), turn + .05f * Sin(b), .03f * Sin(b)));
        _mid.localRotation = Turn(0f, .16f * Sin(b - .9f), 0f);
        _rear.localRotation = Turn(0f, .24f * Sin(b - 1.7f), 0f);
        _tail.localRotation = Turn(0f, .3f * Sin(b - 2.4f), 0f);
        for (int i = 0; i < 2; i++) _fins[i].localRotation = Turn(0f, 0f, (1 - i * 2) * (.3f + .05f * Sin(b * .3f)));
        return s.Gone < s.Way.Long - .1f;
    }
}
