using System.Collections.Generic;
using UnityEngine;

// The player's mortar: a big squat iron mortar pointing at the sky inside a ring of sandbags, up on a mound of
// earth with steps cut up its back, crewed by two dogs. As a
// shot winds up the loader lifts a water balloon over the muzzle and drops it in; on the shot the other yanks the
// firing cord, the barrel kicks down and a puff of smoke goes up. What it lobs is the water balloon, wobbling in
// flight, that bursts where it lands into a splash spreading over the whole blast and a shower of drops: the cats'
// worst fear.
//
// Built in footprint widths (the sandbags ring a square one wide) and scaled to the structure's size.
public class MortarPit : MonoBehaviour, ILobberView
{
    const float FlashTime = 0.08f;
    const float DogHeight = 0.5f;
    const float Mound = 0.3f;          // everything but the mound stands on its top
    const float Tilt = 20f;            // the barrel leans this far from upright, toward the target
    const float TurnSpeed = 360f;      // degrees a second
    const float KickTime = 0.3f;       // the barrel's kick and settle after a shot
    const float Kick = 0.08f;
    const float ReloadTime = 0.6f;     // the loader's paws are empty this long after the drop
    const float YankTime = 0.35f;

    static readonly Color Sandbag = new Color(0.82f, 0.74f, 0.55f);
    static readonly Color SandbagDark = new Color(0.68f, 0.6f, 0.43f);
    static readonly Color Earth = new Color(0.52f, 0.4f, 0.28f);
    static readonly Color EarthDark = new Color(0.42f, 0.31f, 0.21f);
    static readonly Color Grass = new Color(0.45f, 0.68f, 0.32f);
    static readonly Color Iron = new Color(0.3f, 0.31f, 0.34f);
    static readonly Color IronDark = new Color(0.2f, 0.2f, 0.23f);
    static readonly Color Cord = new Color(0.85f, 0.76f, 0.55f);
    static readonly Color Water = new Color(0.35f, 0.65f, 1f);
    static readonly Color WaterPale = new Color(0.7f, 0.88f, 1f);
    static readonly Color Smoke = new Color(0.92f, 0.92f, 0.9f);

    readonly List<Renderer> _parts = new List<Renderer>();
    FigureModel _model;   // its Blender model, if it has one (BlockBake): the boxes not in _parts
    readonly List<Material> _paint = new List<Material>();
    Transform _turn, _barrel, _mouth, _cordEnd, _cord, _held;
    BlockFigure _loader, _puller;
    Vector3 _aim = Vector3.forward;
    float _flash, _kick, _yank, _reload;
    float _wind = -1f, _windTime;   // the loader's lift, 0 to 1 over the wind-up; below 0 when not winding up

    public float Height { get; private set; }
    public Vector3 Muzzle => _mouth.position;

    public static MortarPit Build(BattleStructure structure, float radius, Color side)
    {
        var root = new GameObject("MortarPit") { layer = BattleVisual.Layer }.transform;
        root.SetParent(structure.transform, false);
        float scale = radius * 2f * 0.9f;
        root.localScale = Vector3.one * scale;

        var pit = root.gameObject.AddComponent<MortarPit>();
        BlockBake.Begin("MortarPit", root, side);
        pit.Raise(root);
        var top = pit.Pivot("Top", root, new Vector3(0f, Mound, 0f));
        pit.Ground(top);
        pit.Gun(top, side);
        pit.Crew(top);
        pit.Height = (Mound + 0.75f) * scale;
        pit._model = BlockBake.End();
        structure.Health.Damaged += _ => pit.Flash();
        return pit;
    }

    // Two tiers of earth, grass on the top, steps up to the gap in the sandbags.
    void Raise(Transform root)
    {
        Part(root, new Vector3(0f, Mound * 0.25f, 0f), new Vector3(1.04f, Mound * 0.5f, 1.04f), EarthDark);
        Part(root, new Vector3(0f, Mound * 0.75f, 0f), new Vector3(0.98f, Mound * 0.5f, 0.98f), Earth);
        Part(root, new Vector3(0f, Mound - 0.005f, 0f), new Vector3(0.96f, 0.012f, 0.96f), Grass);
        for (int i = 0; i < 3; i++)
            Part(root, new Vector3(0f, Mound * (i + 1) / 4f * 0.5f, -0.47f - (2 - i) * 0.07f),
                new Vector3(0.24f, Mound * (i + 1) / 4f, 0.07f), EarthDark);
    }

    // A patch of earth ringed by two courses of sandbags, open at the back for the crew.
    void Ground(Transform root)
    {
        Part(root, new Vector3(0f, 0.015f, 0f), new Vector3(1f, 0.03f, 1f), Earth);
        for (int course = 0; course < 2; course++)
        {
            float y = 0.03f + 0.045f + course * 0.09f;
            float shift = course * 0.08f;   // the upper course laid over the joints of the lower
            for (int edge = 0; edge < 4; edge++)
            {
                var rot = Quaternion.Euler(0f, edge * 90f, 0f);
                for (int i = 0; i < 5; i++)
                {
                    float along = -0.4f + i * 0.2f + shift;
                    if (along > 0.42f) continue;
                    if (edge == 2 && Mathf.Abs(along) < 0.15f) continue;   // the opening at the back
                    Part(root, rot * new Vector3(along, y, 0.44f), new Vector3(0.18f, 0.09f, 0.11f),
                        (i + course) % 2 == 0 ? Sandbag : SandbagDark, new Vector3(0f, edge * 90f, 0f));
                }
            }
        }
    }

    // A base plate that turns to the target, the barrel leaning that way on it, a band in the side's colour round
    // the barrel and a lip at the muzzle.
    void Gun(Transform root, Color side)
    {
        _turn = Pivot("Turn", root, new Vector3(0f, 0.03f, 0.08f));
        Part(_turn, new Vector3(0f, 0.035f, 0f), new Vector3(0.44f, 0.07f, 0.44f), IronDark);
        for (int s = -1; s <= 1; s += 2)
            Part(_turn, new Vector3(s * 0.17f, 0.12f, 0f), new Vector3(0.06f, 0.12f, 0.2f), IronDark);
        var lean = Pivot("Lean", _turn, new Vector3(0f, 0.12f, 0f), new Vector3(Tilt, 0f, 0f));
        _barrel = Pivot("Barrel", lean, Vector3.zero);
        // A fat breech, a long tube with raised rings along it, a wide lip round a black mouth.
        Part(_barrel, new Vector3(0f, 0.09f, 0f), new Vector3(0.36f, 0.18f, 0.36f), Iron);
        Part(_barrel, new Vector3(0f, 0.34f, 0f), new Vector3(0.3f, 0.34f, 0.3f), Iron);
        Part(_barrel, new Vector3(0f, 0.2f, 0f), new Vector3(0.38f, 0.04f, 0.38f), IronDark);
        Part(_barrel, new Vector3(0f, 0.32f, 0f), new Vector3(0.32f, 0.08f, 0.32f), side);
        Part(_barrel, new Vector3(0f, 0.53f, 0f), new Vector3(0.38f, 0.07f, 0.38f), IronDark);
        Part(_barrel, new Vector3(0f, 0.566f, 0f), new Vector3(0.24f, 0.005f, 0.24f), Color.black);
        _mouth = Pivot("Mouth", _barrel, new Vector3(0f, 0.57f, 0f));
        _cordEnd = Pivot("CordEnd", _barrel, new Vector3(0.18f, 0.08f, 0f));
    }

    // The loader on the left, the puller on the right, both behind the gun and facing it; the cord between the
    // puller's paw and the breech.
    void Crew(Transform root)
    {
        _loader = Dog(root, new Vector3(-0.28f, 0.03f, -0.22f), new Vector3(0.6f, 0f, 1f));
        _held = Pivot("Balloon", _loader.Grip, new Vector3(0f, -0.1f, 0f));
        _held.localScale = Vector3.one * 0.9f;
        Balloon(_held, (p, c, s, col) => _loader.Box(p, c, s, col));
        _loader.Posing = f =>
        {
            // Both paws up over the muzzle as the shot winds up, down again after.
            float lift = _wind >= 0f ? Mathf.SmoothStep(0f, 1f, _wind) : 0f;
            float arm = Mathf.Lerp(-50f, -150f, lift);
            f.ArmR.localRotation = Quaternion.Euler(arm, -10f, 0f);
            f.ArmL.localRotation = Quaternion.Euler(arm, 10f, 0f);
            f.Torso.localRotation = Quaternion.Euler(lift * 12f, 0f, 0f);
        };

        _puller = Dog(root, new Vector3(0.33f, 0.03f, -0.25f), new Vector3(-0.5f, 0f, 1f));
        _cord = Pivot("Cord", root, Vector3.zero);
        Part(_cord, Vector3.zero, Vector3.one, Cord);
        _puller.Posing = f =>
        {
            // Holding the cord out in front; yanked back hard on the shot.
            float yank = _yank > 0f ? Mathf.Sin(_yank / YankTime * Mathf.PI) : 0f;
            f.ArmR.localRotation = Quaternion.Euler(Mathf.Lerp(-55f, 15f, yank), 0f, 0f);
            f.ArmL.localRotation = Quaternion.Euler(Mathf.Lerp(-45f, 10f, yank), 0f, 0f);
            f.Torso.localRotation = Quaternion.Euler(-14f * yank, 0f, 0f);
        };
    }

    BlockFigure Dog(Transform root, Vector3 at, Vector3 facing)
    {
        var spot = Pivot("Spot", root, at);
        var dog = BlockFigure.Create(TroopFigure.PlainDog, spot, DogHeight);
        Vector3 world = root.TransformDirection(facing).normalized;
        dog.Aim(world);
        dog.transform.rotation = Quaternion.LookRotation(world);
        return dog;
    }

    // A round-ish balloon of water, its knot on top, in world units at scale 1.
    static void Balloon(Transform root, System.Action<Transform, Vector3, Vector3, Color> box)
    {
        box(root, Vector3.zero, new Vector3(0.2f, 0.18f, 0.2f), Water);
        box(root, Vector3.zero, new Vector3(0.24f, 0.12f, 0.15f), Water);
        box(root, Vector3.zero, new Vector3(0.15f, 0.12f, 0.24f), Water);
        box(root, new Vector3(-0.04f, 0.05f, 0.06f), new Vector3(0.05f, 0.04f, 0.05f), WaterPale);
        box(root, new Vector3(0f, 0.11f, 0f), new Vector3(0.04f, 0.04f, 0.04f), Water);
    }

    public void WindUp(Vector3 direction, float duration)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > 1e-6f) _aim = direction.normalized;
        _wind = 0f;
        _windTime = Mathf.Max(0.01f, duration);
    }

    // The balloon is in: the cord is yanked, the barrel kicks and smokes.
    public void Strike(Vector3 direction)
    {
        _wind = -1f;
        _held.gameObject.SetActive(false);
        _reload = ReloadTime;
        _yank = YankTime;
        _kick = KickTime;

        var puff = Spray.Create(0.6f, -1.5f);
        float size = transform.lossyScale.x;
        for (int i = 0; i < 6; i++)
            puff.Add(Muzzle, (Random.insideUnitSphere * 0.4f + Vector3.up * 0.6f) * size, size * Random.Range(0.08f, 0.14f), Smoke);
    }

    // What the shell flies as.
    public void Dress(Transform shell)
    {
        Balloon(shell, (p, c, s, col) => BlockFigure.Cube(p, c, s, col));
        shell.localScale = Vector3.one * transform.lossyScale.x;
        shell.gameObject.AddComponent<Wobble>();
    }

    // Where the shell lands: a sheet of water spreading out to the blast's edge along the ground, and drops thrown
    // up out of the middle.
    public void Burst(Vector3 at, float radius)
    {
        at.y = 0.02f;
        var sheet = Spray.Create(0.45f, 0f);
        int ring = 14;
        for (int i = 0; i < ring; i++)
        {
            float a = (i + Random.value * 0.5f) / ring * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            sheet.Add(at, dir * radius / 0.45f, radius * 0.35f, i % 3 == 0 ? WaterPale : Water, tumble: false);
        }
        var drops = Spray.Create(0.6f, 9f);
        for (int i = 0; i < 14; i++)
        {
            var v = Random.insideUnitSphere * 1.2f;
            v.y = Mathf.Abs(v.y) + 1.6f;
            drops.Add(at + Vector3.up * 0.1f, v, Random.Range(0.05f, 0.09f), i % 2 == 0 ? Water : WaterPale);
        }
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (_flash > 0f && (_flash -= dt) <= 0f) Paint(false);
        if (_wind >= 0f) _wind = Mathf.Min(1f, _wind + dt / _windTime);
        if (_yank > 0f) _yank -= dt;
        if (_reload > 0f && (_reload -= dt) <= 0f) _held.gameObject.SetActive(true);

        _turn.rotation = Quaternion.RotateTowards(_turn.rotation, Quaternion.LookRotation(_aim), TurnSpeed * dt);
        float kick = 0f;
        if (_kick > 0f)
        {
            _kick -= dt;
            float k = 1f - _kick / KickTime;
            kick = k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f;
        }
        _barrel.localPosition = Vector3.down * (Kick * kick);

        // Stretched from the puller's paw to the breech.
        Vector3 a = _puller.Grip.position, b = _cordEnd.position;
        _cord.position = (a + b) * 0.5f;
        if ((b - a).sqrMagnitude > 1e-6f) _cord.rotation = Quaternion.LookRotation(b - a);
        float thick = 0.012f * transform.lossyScale.x;
        _cord.localScale = new Vector3(thick, thick, (b - a).magnitude) / transform.lossyScale.x;
    }

    Transform Pivot(string name, Transform parent, Vector3 at, Vector3 euler = default)
    {
        var t = new GameObject(name) { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(euler);
        return t;
    }

    void Part(Transform parent, Vector3 center, Vector3 size, Color color, Vector3 euler = default)
    {
        var r = BlockFigure.Cube(parent, center, size, color, euler, takesShadows: true);
        if (r == null) return;   // its model brings it
        _parts.Add(r);
        _paint.Add(r.sharedMaterial);
    }

    void Flash()
    {
        _flash = FlashTime;
        Paint(true);
        _loader.Flash();
        _puller.Flash();
    }

    void Paint(bool white)
    {
        if (_model != null) _model.Flash = white ? 1f : 0f;
        for (int i = 0; i < _parts.Count; i++)
            if (_parts[i] != null) _parts[i].sharedMaterial = white ? BlockFigure.Material(Color.white, true) : _paint[i];
    }

    // A water balloon in flight sloshes: squashed one way, then the other.
    class Wobble : MonoBehaviour
    {
        Vector3 _rest;
        float _t;

        void Start() => _rest = transform.localScale;

        void Update()
        {
            _t += Time.deltaTime;
            float s = Mathf.Sin(_t * 22f) * 0.12f;
            transform.localScale = Vector3.Scale(_rest, new Vector3(1f + s, 1f - s, 1f + s));
        }
    }
}
