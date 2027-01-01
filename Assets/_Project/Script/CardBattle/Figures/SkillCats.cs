using System.Collections.Generic;
using UnityEngine;

// The admirals' practice cats (Docs/ui-mockups/dragon-palm.js, dummy()): block cats with an HP bar walking from the cat
// house down the island's main axis toward the ship, in the island's frame. A skill slows, hurts or freezes them; a
// frozen one stops, turns ice blue and grows shards placed and sized from its own bounds, so any troop size gets a
// fitting crust. Walking speed, HP and respawns are demo values.
public sealed class SkillCats : IFrostTargets, IHoundPack
{
    public sealed class Cat
    {
        public Transform Root, Bar, Fill;
        public float X, Z, Z0, Frozen, FogTime, Dead;
        public int Hp, Max, CastHit = -1;
        public bool Slowed;
        public Renderer[] Body;
        public Material[] Paint;
        public IceCrust Crust;
        public bool Alive => Hp > 0;
    }

    public const float Walk = .55f, Slow = .45f;
    public readonly List<Cat> All = new List<Cat>();
    readonly Transform _root;
    static Material _ice;

    // A tight group and a few strays (x and z on the island's map), so a skill's choice shows.
    static readonly Vector2[] Start =
    {
        new Vector2(39.5f, 44f), new Vector2(40.3f, 44.4f), new Vector2(40.9f, 43.8f), new Vector2(40f, 45.1f),
        new Vector2(38.9f, 47.5f), new Vector2(41.2f, 49f), new Vector2(40f, 51f),
    };

    public SkillCats(Transform island, int hp = 4)
    {
        _root = new GameObject("SkillCats") { layer = island.gameObject.layer }.transform;
        _root.SetParent(island, false);
        _ice ??= BlockFigure.Material(IceCrust.Ice, false);
        foreach (var at in Start)
        {
            Vector3 on = CatIsland.BridgeFoot + new Vector3(at.x - 40f, 0f, at.y - 44f) * 0.6f;
            All.Add(Build(on.x, on.z, hp));
        }
        Shown = false;
    }

    public bool Shown
    {
        get => _root.gameObject.activeSelf;
        set
        {
            _root.gameObject.SetActive(value);
            foreach (var c in All)
            {
                c.Z = c.Z0;
                c.Hp = c.Max;
                c.Dead = c.Frozen = c.FogTime = 0f;
                c.CastHit = -1;
                Freeze(c, false);
                c.Crust.Clear();
            }
        }
    }

    Cat Build(float x, float z, int hp)
    {
        var c = new Cat { X = x, Z = z, Z0 = z, Hp = hp, Max = hp };
        c.Root = new GameObject("Cat") { layer = _root.gameObject.layer }.transform;
        c.Root.SetParent(_root, false);
        c.Root.localPosition = new Vector3(x, 0f, z);
        Color fur = SkillFx.Hex(hp == 1 ? 0xe28752 : 0x727d95), dark = SkillFx.Hex(0x441e24);
        var body = new List<Renderer>();
        void Box(Transform parent, Color color, float bx, float by, float bz, float w, float h, float d, float rz = 0f, List<Renderer> into = null)
        {
            var r = BlockFigure.Cube(parent, new Vector3(bx, by, bz), new Vector3(w, h, d), color, new Vector3(0f, 0f, rz * Mathf.Rad2Deg), true, true);
            into?.Add(r);
        }
        // The mockup's front is toward the ship: -z here.
        Box(c.Root, fur, 0f, .29f, 0f, .43f, .54f, .37f, 0f, body);
        Box(c.Root, fur, 0f, .7f, 0f, .65f, .48f, .5f, 0f, body);
        Box(c.Root, SkillFx.Hex(0xffebcf), 0f, .6f, -.25f, .34f, .16f, .04f, 0f, body);
        Box(c.Root, SkillFx.Hex(0xac3332), 0f, .44f, 0f, .54f, .11f, .42f, 0f, body);
        foreach (float s in new[] { -1f, 1f })
        {
            Box(c.Root, fur, .22f * s, .98f, 0f, .17f, .2f, .19f, -.18f * s, body);
            Box(c.Root, dark, .15f * s, .74f, -.26f, .07f, .1f, .04f, 0f, body);
            Box(c.Root, fur, .13f * s, .07f, -.05f, .19f, .14f, .37f, 0f, body);
        }
        c.Body = body.ToArray();
        c.Paint = System.Array.ConvertAll(c.Body, r => r.sharedMaterial);
        c.Bar = new GameObject("Bar") { layer = _root.gameObject.layer }.transform;
        c.Bar.SetParent(c.Root, false);
        c.Bar.localPosition = Vector3.up * 1.25f;
        Box(c.Bar, dark, 0f, 0f, 0f, .84f, .14f, .035f);
        c.Fill = BlockFigure.Cube(c.Bar, new Vector3(0f, 0f, -.03f), new Vector3(.76f, .08f, .025f), SkillFx.Hex(0x67e985),
            default, false, true).transform;

        var bounds = new Bounds(c.Body[0].bounds.center, Vector3.zero);
        foreach (var r in c.Body) bounds.Encapsulate(r.bounds);
        bounds.center -= c.Root.position;
        c.Crust = IceCrust.On(c.Root, bounds);
        return c;
    }

    public static void Freeze(Cat c, bool on)
    {
        for (int i = 0; i < c.Body.Length; i++) c.Body[i].sharedMaterial = on ? _ice : c.Paint[i];
    }

    // ---- Lady Frost's ice ----

    public float FreezeSeconds { get; set; } = 2f;
    const float BeamSeconds = 2f;

    static void Freeze(Cat c, float seconds)
    {
        c.Frozen = Mathf.Max(c.Frozen, seconds);
        Freeze(c, true);
    }

    public void Rained(Vector3 at, float radius, int cast)
    {
        at = _root.InverseTransformPoint(at);
        foreach (var c in All)
            if (c.Alive && c.CastHit != cast && new Vector2(c.X - at.x, c.Z - at.z).magnitude <= radius)
            {
                c.CastHit = cast;
                Freeze(c, FreezeSeconds);
            }
    }

    // Distance from the bridge (x 38.24..41.76, z 38..44), then how far across it the cat has come.
    public Transform BeamTarget()
    {
        Cat best = null;
        float score = float.MaxValue;
        foreach (var c in All)
        {
            if (!c.Alive || c.Frozen > 0f) continue;
            float dx = Mathf.Max(0f, Mathf.Abs(c.X - 40f) - 1.76f), dz = Mathf.Max(0f, Mathf.Max(38f - c.Z, c.Z - 44f));
            float d = Mathf.Sqrt(dx * dx + dz * dz) * 100f + c.Z;
            if (d < score) { score = d; best = c; }
        }
        return best?.Root;
    }

    public Vector3 Chest(Transform target) => target.position + Vector3.up * .65f;

    public void Beamed(Transform target)
    {
        foreach (var c in All) if (c.Root == target) Freeze(c, BeamSeconds);
    }

    // ---- The Chieftain's hounds, to look at: each appears, runs up the island to the cat house, bites once, vanishes ----

    enum State { Off, Appear, Run, Bite, Vanish }
    const float HouseFace = 47.3f, HoundSpeed = 8f, HoundScale = .558f;
    readonly HoundFigure[] _hounds = new HoundFigure[3];
    readonly State[] _state = new State[3];
    readonly float[] _clock = new float[3];

    public void Appear(int i, Vector3 at)
    {
        if (_hounds[i] == null) _hounds[i] = HoundFigure.Create((HoundFigure.Coat)i, _root.parent, HoundScale);
        var dog = _hounds[i];
        dog.transform.position = at;
        dog.Run(0f);
        dog.Show(false, false);
        dog.Show(true);
        Set(i, State.Appear);
    }

    void Set(int i, State state)
    {
        _state[i] = state;
        _clock[i] = 0f;
    }

    void Hounds(float dt)
    {
        for (int i = 0; i < _hounds.Length; i++)
        {
            if (_state[i] == State.Off) continue;
            var dog = _hounds[i];
            _clock[i] += dt;
            if (_state[i] == State.Appear && _clock[i] >= .55f) Set(i, State.Run);
            else if (_state[i] == State.Run)
            {
                dog.Run(HoundSpeed / (HoundFigure.Tall * HoundScale));
                dog.transform.localPosition += Vector3.forward * (HoundSpeed * dt);
                if (dog.transform.localPosition.z < HouseFace) continue;
                dog.Run(0f);
                dog.Bite();
                Set(i, State.Bite);
            }
            else if (_state[i] == State.Bite && _clock[i] >= .75f) { dog.Show(false); Set(i, State.Vanish); }
            else if (_state[i] == State.Vanish && _clock[i] >= .7f) Set(i, State.Off);
        }
    }

    // Walk (slowed in a cloud, stopped while frozen), melt, respawn, and face the bars to the camera.
    public void Tick(float dt, Camera viewer)
    {
        Hounds(dt);
        if (!Shown) return;
        foreach (var c in All)
        {
            if (!c.Alive)
            {
                if ((c.Dead -= dt) <= 0f) { c.Hp = c.Max; c.Z = 51f; }
            }
            else if (c.Frozen > 0f)
            {
                c.Frozen -= dt;
                if (c.Frozen <= 0f) Freeze(c, false);
            }
            else
            {
                c.Z -= Walk * (c.Slowed ? Slow : 1f) * dt;
                if (c.Z < 38.6f) c.Z = 51.5f;
            }
            c.Crust.Tick(dt, c.Frozen > 0f);
            c.Root.gameObject.SetActive(c.Alive);
            c.Root.localPosition = new Vector3(c.X, c.Frozen > 0f ? 0f : Mathf.Abs(Mathf.Sin(c.Z * 9f)) * .05f, c.Z);
            if (viewer != null) c.Bar.rotation = viewer.transform.rotation;
            float fill = .76f * c.Hp / c.Max;
            c.Fill.localScale = new Vector3(fill, .08f, .025f);
            c.Fill.localPosition = new Vector3((fill - .76f) / 2f, 0f, -.03f);
        }
    }
}
