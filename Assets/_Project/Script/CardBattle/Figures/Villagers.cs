using System.Collections.Generic;
using UnityEngine;

// The dogs of the village, for any scene (the model Village/Villager): one body, his cloth any colour, and what each does, with
// what he holds for it. All those of one Villagers are one draw. Add them, Done, then Pose each frame.
// Their moves are the mockup's (island.js, poseResidents): change them there first.
public sealed class Villagers
{
    public enum Role { Idle, Sword, Harvest, Teacher, Pupil, Pick, Vendor, Wave, Customer, Elder, Carry, Bail, Peek, Sort }

    public const float Round = 8f;   // seconds in which every move comes round

    public sealed class One
    {
        public Transform At;         // his feet; turned and moved by whoever placed him
        internal Role Role;
        internal float Phase;
        internal Transform Body, Torso, Head, Tail, ArmL, ArmR, Pail, FootL, FootR, Load;
        internal readonly Transform[] Drops = new Transform[5];
        // Of one who carries: how far up his load is, 0 to 1 (there is none in his hands below a third), and his step, -1 to 1.
        public float Hold, Stride;
    }

    static readonly string[] Everyone = { "Torso", "Head", "Tail", "ArmL", "ArmR" };

    readonly Transform _root;
    readonly ModelCrowd _crowd = new();
    readonly List<One> _all = new();
    readonly Dictionary<string, MeshFilter> _parts = new();
    SkinnedMeshRenderer _skin;

    public Mesh Mesh => _skin.sharedMesh;

    public Villagers(Transform root)
    {
        _root = root;
        foreach (var part in AssetService.Get<GameObject>(ModelKey.Of("Villager")).GetComponentsInChildren<MeshFilter>(true))
            _parts[part.name.Split('<')[0]] = part;
    }

    // phase: what sets his moves apart from the others'. load, of one who carries: LoadFish or LoadFruit.
    public One Add(Role role, Color cloth, Transform under, Vector3 at, Quaternion turn, float scale = 1f, float phase = 0f, string load = null)
    {
        var one = new One { Role = role, Phase = phase, At = Joint("Villager", under, at) };
        one.At.localRotation = turn;
        one.At.localScale = Vector3.one * scale;
        one.Body = Joint("Body", one.At, Vector3.zero);

        Transform Part(string name, Transform on, Vector3 from)
        {
            var part = _parts.TryGetValue(name + role, out var own) ? own : _parts[name];
            var joint = Joint(name, on, Pivot(part) - from);
            _crowd.Add(part, joint, cloth);
            return joint;
        }

        var torso = Pivot(_parts["Torso"]);
        one.Torso = Part("Torso", one.Body, Vector3.zero);
        one.Head = Part("Head", one.Torso, torso);
        one.Tail = Part("Tail", one.Torso, torso);
        one.ArmL = Part("ArmL", one.Torso, torso);
        one.ArmR = Part("ArmR", one.Torso, torso);
        if (role == Role.Carry)
        {
            one.FootL = Part("FootL", one.At, Vector3.zero);
            one.FootR = Part("FootR", one.At, Vector3.zero);
            if (load != null) one.Load = Part(load, one.Body, Vector3.zero);
        }
        else Part("Feet", one.Body, Vector3.zero);
        if (role == Role.Bail)
        {
            one.Pail = Part("Pail", one.ArmR, Pivot(_parts["ArmR"]));
            for (int i = 0; i < one.Drops.Length; i++) one.Drops[i] = Part("Drop" + i, one.Body, Vector3.zero);
        }
        _all.Add(one);
        return one;
    }

    static Vector3 Pivot(MeshFilter part) => part.transform.root.InverseTransformPoint(part.transform.position);

    static Transform Joint(string name, Transform under, Vector3 at)
    {
        var joint = new GameObject(name) { layer = under.gameObject.layer }.transform;
        joint.SetParent(under, false);
        joint.localPosition = at;
        return joint;
    }

    // bounds: where they ever go, in the root's frame.
    public void Done(Bounds bounds) => _skin = _crowd.Done("Villagers", _root, bounds, casts: true);

    public bool Shown { set => _skin.enabled = value; }

    public void Pose(float time)
    {
        time %= Round;
        foreach (var one in _all) Pose(one, time);
    }

    // About x, then y, then z, each about the axes as the one before left them: the mockup's order. In radians.
    static Quaternion Turn(float x, float y, float z) =>
        Quaternion.AngleAxis(x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);
    static Quaternion Turn(Vector3 by) => Turn(by.x, by.y, by.z);

    // Eased through (moment, value) stops of a motion that comes round, u from 0 to 1.
    static float Along(float u, params (float at, float value)[] stops)
    {
        for (int i = 1; i < stops.Length; i++)
            if (u <= stops[i].at)
                return Mathf.Lerp(stops[i - 1].value, stops[i].value, Mathf.SmoothStep(0f, 1f, (u - stops[i - 1].at) / (stops[i].at - stops[i - 1].at)));
        return stops[^1].value;
    }

    static readonly (float, float)[] Stoop = { (0f, -.1f), (.28f, -.72f), (.36f, -.72f), (.54f, .16f), (.66f, -.26f), (1f, -.1f) };
    static readonly (float, float)[] Reach = { (0f, .7f), (.28f, .5f), (.36f, .6f), (.54f, 1.25f), (.66f, 2f), (1f, .7f) };
    static readonly (float, float)[] Tip = { (0f, 0f), (.18f, -.7f), (.34f, 0f), (.54f, .15f), (.66f, -1.7f), (.8f, -1.4f), (1f, 0f) };
    static readonly (float, float)[] Rise = { (0f, 0f), (.3f, 0f), (.36f, .45f), (.44f, .45f), (.5f, 1f), (.84f, 1f), (.88f, 0f), (1f, 0f) };
    static readonly (float, float)[] Glance = { (0f, 0f), (.5f, 0f), (.58f, .75f), (.66f, .75f), (.74f, -.75f), (.8f, -.75f), (.84f, 0f), (1f, 0f) };

    static void Pose(One one, float t)
    {
        const float pi = Mathf.PI;
        float slow = t * pi / 2f + one.Phase, sway = Mathf.Sin(slow), work = .5f + .5f * Mathf.Sin(2f * slow);
        float lift = Mathf.Pow(.5f + .5f * Mathf.Sin(slow * 1.5f), 4f);
        float up = .22f + .017f * Mathf.Sin(1.5f * slow), left = .24f + .14f * sway;
        Vector3 torso = new(.04f * sway, 0f, 0f), head = new(.07f * Mathf.Sin(slow * 1.5f), .29f * sway, .045f * Mathf.Cos(slow));
        Vector3 right = new(.24f - .14f * sway, 0f, 0f);
        switch (one.Role)
        {
            case Role.Sword:
                float swing = work * work * work;
                torso.x = -.32f * swing;
                right.x = 1.56f - 1.52f * swing - torso.x;   // the blade stays above level even in the lunge
                torso.y = .48f * (swing - .5f);
                head.y = -torso.y;
                break;
            case Role.Harvest:
                torso.x = -.13f - .47f * work;
                right.x = .69f - .21f * work;
                left = .75f;
                break;
            case Role.Teacher:
                right.x = .93f + .56f * work;
                right.y = .57f + .39f * work;
                torso.y = .22f + .35f * sway;
                break;
            case Role.Pupil:
                right.x = 1.44f + 1.35f * lift;
                head.x = -.35f + .65f * lift;
                left = 1.44f;
                break;
            case Role.Pick:
                right.x = 1.15f + 1.34f * work;
                head.x = .31f * work;
                break;
            case Role.Vendor or Role.Wave:
                right.x = 2.32f + .52f * sway;
                right.z = .42f + .37f * Mathf.Sin(1.5f * pi * t + one.Phase);
                break;
            case Role.Customer or Role.Elder:
                head.x = -.23f * work;
                break;
            case Role.Carry:
                left = 1.35f * one.Hold + .46f * one.Stride * (1f - one.Hold);
                right.x = 1.35f * one.Hold - .46f * one.Stride * (1f - one.Hold);
                one.Body.localPosition = new Vector3(0f, .046f * Mathf.Abs(one.Stride), 0f);
                one.FootL.localRotation = Turn(.52f * one.Stride, 0f, 0f);
                one.FootR.localRotation = Turn(-.52f * one.Stride, 0f, 0f);
                if (!one.Load) break;
                one.Load.localScale = one.Hold > .32f ? Vector3.one : Vector3.zero;
                one.Load.localPosition = new Vector3(0f, -.44f, -.16f) * (1f - one.Hold);
                break;
            case Role.Bail:
                // Stoop and fill, heave it up, fling it out, in two seconds.
                float u = Mathf.Repeat(t / 2f + one.Phase * .37f, 1f), reach = Along(u, Reach);
                torso.x = Along(u, Stoop);
                left = right.x = reach - torso.x;
                one.Pail.localRotation = Turn(Along(u, Tip) - reach, 0f, 0f);
                head = new Vector3(-.5f * torso.x, 0f, 0f);
                for (int i = 0; i < one.Drops.Length; i++)
                {
                    float f = (u - .6f) * 2f - .035f * i;
                    bool flies = f is >= 0f and <= .62f;   // else it waits under the ground
                    one.Drops[i].localPosition = flies
                        ? new Vector3((i - 2) * .1f * (1f + 3f * f), 1.05f + (2.3f + .22f * (i % 3)) * f - 5.6f * f * f, -.75f - (2.5f + .3f * (i * 2 % 5)) * f)
                        : new Vector3(0f, -3f, 0f);
                    if (flies) one.Drops[i].localRotation = Turn(5f * f + i, 3f * f, 0f);
                }
                break;
            case Role.Peek:
                // Up out of his hole, a look to either side, and down again.
                float round = Mathf.Repeat(t / 8f, 1f), rise = Along(round, Rise);
                up = .22f + .92f * rise;
                head = new Vector3(0f, Along(round, Glance), 0f);
                left = right.x = 1.5f * rise;   // on the rim; by his sides below, or they stick out of the bank
                break;
            case Role.Sort:
                torso.x = -.44f * work;
                left = right.x = .69f + .74f * work;
                break;
        }
        one.Torso.SetLocalPositionAndRotation(new Vector3(0f, up, 0f), Turn(torso));
        one.Head.localRotation = Turn(head);
        one.Tail.localRotation = Turn(0f, .64f * Mathf.Sin(2f * pi * t + one.Phase), 0f);
        one.ArmL.localRotation = Turn(left, 0f, 0f);
        one.ArmR.localRotation = Turn(right);
    }
}
