using System;
using System.Collections.Generic;
using UnityEngine;
using static JointedBlocks;
using static UnityEngine.Mathf;
using Random = UnityEngine.Random;

// The small ones: schools over the reef or under what drifts, and flying fish.
public sealed partial class SeaLife
{
    const int Dark = 0x1d2a33, White = 0xffffff;
    const int Each = 7;

    sealed class Fish
    {
        public Transform Body, Tail;
        public Vector3 At;     // y: over the surface
        public Vector2 Kick;   // away from what startled it
        public float Turn, Lag, Side, High, Own;
    }

    // Each keeps its place in the school as well as it can.
    sealed class School
    {
        public JointedBlocks Body;
        public readonly Fish[] All = new Fish[Each];
        public bool On, Leaving;
        public SeaTrack Way;
        public Drift Under;    // its way is then round this
        public int Reef;       // none: -1
        public float Gone, Pace, Dart, Start, Graze, Cruise, Rest;
        public Vector2 Head;
    }

    readonly School[] _schools = new School[3];

    void BuildFish()
    {
        for (int n = 0; n < _schools.Length; n++)
        {
            var school = _schools[n] = new School { Body = new JointedBlocks("School", transform) };
            for (int i = 0; i < Each; i++)
            {
                var body = school.Body.Joint(school.Body.Root, Vector3.zero,
                    new(0f, 0f, -.02f, .2f, .34f, .5f, White), new(0f, 0f, -.32f, .16f, .24f, .14f, White), new(0f, .21f, .04f, .05f, .12f, .26f, 0xe8e8e8),
                    new(0f, -.11f, -.1f, .21f, .12f, .36f, 0xfff4dc), new(0f, .05f, -.27f, .22f, .09f, .09f, Dark));
                var tail = school.Body.Joint(body, new Vector3(0f, 0f, .23f),
                    new(0f, 0f, .06f, .1f, .18f, .14f, White), new(0f, .1f, .19f, .05f, .2f, .16f, 0xe8e8e8), new(0f, -.1f, .19f, .05f, .2f, .16f, 0xe8e8e8));
                school.All[i] = new Fish { Body = body, Tail = tail, Own = i * 2.4f, Lag = .42f * i, Side = .8f * Sin(i * 7.44f) };
            }
            school.Body.Done(_look, default);
        }
        BuildFliers();
    }

    void ComeToReef()
    {
        int there = 0;
        foreach (var school in _schools) there += school.On ? 1 : 0;
        int reef = Random.Range(0, _reefs.Length);
        _nextReef = _time + Random.Range(12f, 30f);
        if (there < 2 && !Array.Exists(_schools, s => s.On && s.Reef == reef)) Graze(_reefs[reef]);
    }

    void Graze(Reef reef) => Gather(Visit(reef, Random.Range(1, 3)), null, Array.IndexOf(_reefs, reef), reef.Tint, reef.Tint);

    School Gather(SeaTrack way, Drift under, int reef, Color tint, Color other)
    {
        var s = Array.Find(_schools, x => !x.On);
        if (s == null) return null;
        (s.On, s.Leaving, s.Way, s.Under, s.Reef) = (true, false, way, under, reef);
        (s.Gone, s.Pace, s.Dart, s.Start, s.Graze, s.Cruise, s.Rest) = (0f, .9f, 0f, Random.Range(5f, 10f), 0f, 2f, 0f);
        var (at, turn) = way.At(0f);
        s.Head = at + Middle(under);
        foreach (var f in s.All)
        {
            (f.At, f.Turn, f.Kick) = (new Vector3(s.Head.x, -Deep, s.Head.y), turn, Vector2.zero);
            f.High = Random.Range(-.5f, .5f);
            f.Body.localScale = Vector3.one * Random.Range(.85f, 1.2f);
        }
        s.Body.Paint(joint => joint / 2 % 2 == 0 ? tint : other);
        s.Body.Root.gameObject.SetActive(_small);
        return s;
    }

    static Vector2 Middle(Drift under) => under?.At ?? Vector2.zero;

    void EndSchool(School s)
    {
        s.On = false;
        s.Body.Root.gameObject.SetActive(false);
    }

    // They burst apart and find each other again.
    static void Startle(School s, Vector2 from)
    {
        (s.Dart, s.Graze) = (1.6f, 0f);
        foreach (var f in s.All) f.Kick = Way(Atan2(f.At.z - from.y, f.At.x - from.x) + Random.Range(-.6f, .6f)) * Random.Range(1.6f, 3.2f);
    }

    // Off for good, away from there.
    static void Scatter(School s, Vector2 from)
    {
        var h = s.Head;
        float a = Atan2(h.y - from.y, h.x - from.x) + Random.Range(-.3f, .3f);
        (s.Under, s.Reef, s.Leaving, s.Gone) = (null, -1, true, 0f);
        s.Way = new SeaTrack(new[] { h, h + Way(a) * 8f, h + Way(a + .3f) * 22f });
        Startle(s, from);
        s.Dart = 6f;
    }

    bool SwimSchool(School s, float dt)
    {
        s.Dart = Max(0f, s.Dart - dt);
        s.Graze = Max(0f, s.Graze - dt);
        if ((s.Start -= dt) < 0f)
        {
            s.Start = Random.Range(5f, 12f);
            // Mostly they stop to graze; now and then something startles them, or nothing at all.
            if (!s.Leaving && s.Gone > 14f && s.Gone < s.Way.Long - 14f)
            {
                if (Random.value < .65f) s.Graze = Random.Range(3f, 6f);
                else Startle(s, s.Head + Random.insideUnitCircle);
            }
        }
        // Now over the rock, now half way up, seldom near the surface.
        if ((s.Rest -= dt) < 0f)
        {
            s.Rest = Random.Range(6f, 13f);
            s.Cruise = s.Under != null ? Random.Range(1.1f, 3f) : Random.value < .2f ? Random.Range(.6f, 1f) : Random.Range(1.5f, 3.6f);
        }
        float want = s.Dart > 0f ? 3f : s.Graze > 0f ? .12f : .9f;
        s.Pace += (want - s.Pace) * Near(s.Dart > 0f ? 6f : 1.6f, dt);
        s.Gone += s.Pace * dt;
        var middle = Middle(s.Under);
        s.Head = s.Way.At(s.Gone).at + middle;
        float wide = 1f + .5f * Ease(s.Graze);
        foreach (var f in s.All)
        {
            var (at, turn) = s.Way.At(s.Gone - f.Lag);
            float side = f.Side * wide + .25f * Sin(_time * .9f + f.Own), on = .1f * s.Graze * Sin(_time * .5f + f.Own * 2f);
            float c = Cos(turn), n = Sin(turn);
            var place = at + middle + new Vector2(c * side - n * on, -n * side - c * on);
            var was = new Vector2(f.At.x, f.At.z);
            var now = was + (place - was) * Near(f.Kick == Vector2.zero ? 3.2f : 1.6f, dt) + f.Kick * dt;
            f.Kick = f.Kick.sqrMagnitude < .01f ? Vector2.zero : f.Kick * Exp(-2.2f * dt);
            var move = (now - was) / dt;
            float fast = move.magnitude;
            if (fast > .25f) f.Turn += Turned(f.Turn, Atan2(-move.x, -move.y)) * Near(7f, dt);
            // Grazing, each dips its head to the rock.
            float nibble = s.Graze > 0f ? Max(0f, Sin(_time * 1.7f + f.Own * 3f)) : 0f, own = s.Graze > 0f ? Deep : s.Cruise + f.High;
            float down = Over(now, f.Turn, s.Leaving ? Lerp(own, Deep, Ease(s.Gone / 18f)) : Sunk(s.Gone - f.Lag, s.Way.Long, own, 10f), .32f);
            f.At = new Vector3(now.x, f.At.y + (-down - .1f * Sin(_time * .8f + f.Own) - .12f * nibble - f.At.y) * Near(s.Dart > 0f ? 3f : 1.5f, dt), now.y);
            f.Body.SetLocalPositionAndRotation(f.At + Vector3.up * _sea, Turn(-.7f * nibble, f.Turn, 0f));
            f.Tail.localRotation = Turn(0f, .55f * Sin(_time * (6f + 4f * Min(2f, fast)) + f.Own), 0f);
        }
        s.Body.Skin.localBounds = new Bounds(new Vector3(s.Head.x, _sea - 2f, s.Head.y), new Vector3(16f, 7f, 16f));
        return s.Gone < s.Way.Long - .1f;
    }

    static float Turned(float from, float to) => DeltaAngle(from * Rad2Deg, to * Rad2Deg) * Deg2Rad;
    static Quaternion Turn(float x, float y, float z) => Quaternion.Euler(x * Rad2Deg, y * Rad2Deg, z * Rad2Deg);

    // ---- Flying fish: they swim deep enough to be left alone; only what hunts them drives them out of the water.

    sealed class Flier
    {
        public Transform Body, Tail, Wings;
        public float Lag, Side, Y, Wait, Air, Time, High;
    }

    sealed class Flight
    {
        public SeaTrack Way;
        public float Gone = 20f, Pace = 3f, Alarm;
        public float Last => Gone - Hindmost;
        public const float Hindmost = 1.25f * (Each - 1) + .25f;
    }

    readonly Flier[] _flock = new Flier[Each];
    JointedBlocks _fliers;
    Flight _flight;

    void BuildFliers()
    {
        _fliers = new JointedBlocks("Flying fish", transform);
        for (int i = 0; i < Each; i++)
        {
            var body = _fliers.Joint(_fliers.Root, Vector3.zero,
                new(0f, 0f, 0f, .24f, .24f, .86f, 0x3f86d8), new(0f, -.07f, -.02f, .25f, .12f, .8f, 0xeaf4fb), new(0f, .01f, -.5f, .18f, .18f, .16f, 0x3f86d8),
                new(0f, .05f, -.44f, .25f, .1f, .1f, Dark));
            var tail = _fliers.Joint(body, new Vector3(0f, 0f, .42f),
                new(0f, 0f, .08f, .1f, .12f, .18f, 0x3f86d8), new(0f, .12f, .24f, .05f, .26f, .16f, 0x2b62a8), new(0f, -.12f, .24f, .05f, .3f, .16f, 0x2b62a8));
            var wings = _fliers.Joint(body, Vector3.zero,
                new(-.5f, .07f, -.06f, .8f, .04f, .34f, 0x9fd3f5), new(.5f, .07f, -.06f, .8f, .04f, .34f, 0x9fd3f5),
                new(-.78f, .07f, .06f, .26f, .04f, .3f, 0x6fb4ea), new(.78f, .07f, .06f, .26f, .04f, .3f, 0x6fb4ea));
            body.localScale = Vector3.one * 1.05f;
            _flock[i] = new Flier { Body = body, Tail = tail, Wings = wings, Side = 1.5f * Sin(i * 2.7f) };
        }
        _fliers.Done(_look, default);
    }

    void Fly(SeaTrack way)
    {
        _flight = new Flight { Way = way };
        for (int i = 0; i < Each; i++)
        {
            var f = _flock[i];
            (f.Lag, f.Y, f.Wait, f.Air) = (1.25f * i + Random.Range(0f, .5f), -Deep, 0f, 0f);
        }
        _fliers.Root.gameObject.SetActive(_small);
    }

    void EndFlight()
    {
        _flight = null;
        _fliers.Root.gameObject.SetActive(false);
    }

    bool SwimFliers(Flight s, float dt)
    {
        s.Alarm = Max(0f, s.Alarm - dt);
        s.Pace += ((s.Alarm > 0f ? 5.2f : 3f) - s.Pace) * Near(1.5f, dt);
        s.Gone += s.Pace * dt;
        if (_small) foreach (var f in _flock) SwimFlier(s, f, dt);
        var middle = s.Way.At(s.Gone - 4f).at;
        _fliers.Skin.localBounds = new Bounds(new Vector3(middle.x, _sea - 1f, middle.y), new Vector3(16f, 9f, 16f));
        return s.Last < s.Way.Long - .1f;
    }

    void SwimFlier(Flight s, Flier f, float dt)
    {
        float gone = s.Gone - f.Lag, pitch = 0f, wings = 0f;
        var (at, turn) = s.Way.At(gone);
        at += new Vector2(Cos(turn), -Sin(turn)) * f.Side;
        float calm = -Sunk(gone, s.Way.Long, s.Alarm > 0f ? .35f : 2.3f, 12f);
        if (f.Air > 0f)
        {
            f.Air -= dt;
            float k = 1f - f.Air / f.Time;
            if (k >= 1f)
            {
                (f.Air, f.Y, f.Wait) = (0f, -.1f, Random.Range(.5f, 1.6f));
                Splash(at, .8f, 4);
            }
            else
            {
                // Out on a slant, a sail on spread wings, and in again head first.
                f.Y = -.1f + f.High * (1f - (2f * k - 1f) * (2f * k - 1f));
                pitch = .75f * (1f - 2f * k);
                wings = Ease(4f * Min(k, 1f - k));
            }
        }
        else
        {
            f.Y += (calm - f.Y) * Near(3f, dt);
            f.Wait -= dt;
            if (s.Alarm > 0f && f.Wait < 0f && f.Y > -.7f)
            {
                f.Air = f.Time = Random.Range(1.1f, 1.5f);
                f.High = Random.Range(1.3f, 2.3f);
                Splash(at, .7f, 4);
            }
        }
        f.Body.SetLocalPositionAndRotation(new Vector3(at.x, _sea + f.Y, at.y), Turn(pitch, turn, 0f));
        f.Tail.localRotation = Turn(0f, (wings > 0f ? .12f : .5f) * Sin(_time * 16f + f.Lag), 0f);
        f.Wings.localScale = new Vector3(.25f + .75f * wings, 1f, 1f);
    }
}
