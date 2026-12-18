using System.Collections.Generic;
using UnityEngine;

// The player's gatling: two dogs on a plank deck that turn together toward the target. The one in front stands
// with its head thrown back and its hinged jaw hanging wide open, an orange in its mouth; the one behind swats its
// backside with a board, fast, and every swat shoots the orange out, the next in its mouth a moment later. A crate
// of oranges stands in the deck's corner.
//
// Built in footprint widths (the deck is one wide) and scaled to the structure's size; the dogs are troop-sized.
public class GatlingPost : MonoBehaviour, IGatlingView
{
    const float FlashTime = 0.08f;
    const float Deck = 0.08f;          // everything but the deck stands on its top
    const float TurnSpeed = 720f;      // degrees a second, as fast as a figure turns, so the pair stays in line
    const float SwatTime = 0.12f;      // the board's swing through and back after a hit
    const float SwatThrough = 0.3f;    // share of the swat spent swinging in; the rest coming back
    // Right arm pitch (see BlockFigure): resting, drawn back, and at the hit.
    const float ArmRest = -10f;
    const float ArmBack = 75f;
    const float ArmHit = -45f;
    const float JoltTime = 0.1f;
    const float JawOpen = 35f;         // the gunner's jaw hangs this far open, and snaps this much wider on a shot
    const float JawSnap = 20f;
    const float ReloadTime = 0.1f;     // the mouth is empty this long after a shot, then holds the next orange

    static readonly Color Plank = new Color(0.62f, 0.45f, 0.28f);
    static readonly Color PlankDark = new Color(0.5f, 0.35f, 0.21f);
    static readonly Color Board = new Color(0.78f, 0.62f, 0.4f);
    static readonly Color Orange = new Color(1f, 0.55f, 0.1f);
    static readonly Color Leaf = new Color(0.3f, 0.6f, 0.22f);

    readonly List<Renderer> _parts = new List<Renderer>();
    FigureModel _model;   // its Blender model, if it has one (BlockBake): the boxes not in _parts
    readonly List<Material> _paint = new List<Material>();
    Transform _turn, _mouth, _held;
    BlockFigure _gunner, _swatter;
    Vector3 _aim = Vector3.forward;
    float _flash, _swat, _jolt, _reload;
    float _wind = -1f, _windTime;   // the board drawn back, 0 to 1 over the wind-up; below 0 when not winding up

    public float Height { get; private set; }
    public Vector3 Muzzle => _mouth.position;

    // dogHeight in world units.
    public static GatlingPost Build(BattleStructure structure, float radius, Color side, float dogHeight)
    {
        var root = new GameObject("GatlingPost") { layer = BattleVisual.Layer }.transform;
        root.SetParent(structure.transform, false);
        float scale = radius * 2f * 0.9f;
        root.localScale = Vector3.one * scale;

        var post = root.gameObject.AddComponent<GatlingPost>();
        BlockBake.Begin("GatlingPost", root, side);
        post.Floor(root, side);
        post.Crate(root, new Vector3(0.36f, Deck, -0.36f));
        post._turn = post.Pivot("Turn", root, new Vector3(0f, Deck, 0f));
        post.Crew(post._turn, dogHeight / scale);
        post.Height = Deck * scale + dogHeight;
        post._model = BlockBake.End();
        structure.Health.Damaged += _ => post.Flash();
        return post;
    }

    // Planks laid side by side over a darker frame, a skirt in the side's colour round it.
    void Floor(Transform root, Color side)
    {
        Part(root, new Vector3(0f, Deck * 0.35f, 0f), new Vector3(0.96f, Deck * 0.7f, 0.96f), side);
        Part(root, new Vector3(0f, Deck * 0.5f, 0f), new Vector3(0.9f, Deck, 0.9f), PlankDark);
        for (int i = 0; i < 5; i++)
            Part(root, new Vector3(-0.36f + i * 0.18f, Deck + 0.004f, 0f), new Vector3(0.16f, 0.008f, 0.86f),
                i % 2 == 0 ? Plank : Board);
    }

    // An open crate heaped with oranges.
    void Crate(Transform root, Vector3 at)
    {
        const float S = 0.16f, H = 0.1f;
        Part(root, at + new Vector3(0f, H * 0.5f, 0f), new Vector3(S, H, S), PlankDark);
        Part(root, at + new Vector3(0f, H * 0.5f, 0f), new Vector3(S + 0.012f, 0.025f, S + 0.012f), Plank);
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            Part(root, at + new Vector3(x * 0.035f, H + 0.012f, z * 0.035f), new Vector3(0.06f, 0.05f, 0.06f), Orange);
        Part(root, at + new Vector3(0.005f, H + 0.045f, 0f), new Vector3(0.06f, 0.05f, 0.06f), Orange);
        Part(root, at + new Vector3(0.005f, H + 0.074f, 0f), new Vector3(0.015f, 0.01f, 0.015f), Leaf);
    }

    // The swatter behind, a board in its right paw, its right shoulder in line with the gunner's middle; the
    // gunner in front, its backside where the board lands.
    void Crew(Transform turn, float height)
    {
        _swatter = Dog(turn, new Vector3(-0.235f * height, 0f, -0.2f * height - 0.1f), height);
        var board = _swatter.Pivot("Board", _swatter.ArmR, new Vector3(0f, -0.22f, 0f));
        _swatter.Box(board, new Vector3(0f, -0.14f, 0f), new Vector3(0.16f, 0.3f, 0.035f), Board);
        _swatter.Box(board, new Vector3(0f, -0.005f, 0f), new Vector3(0.05f, 0.06f, 0.045f), PlankDark);
        _swatter.Posing = f =>
        {
            float arm = ArmRest, lean = 0f;
            if (_swat > 0f)
            {
                float k = 1f - _swat / SwatTime;
                arm = k < SwatThrough
                    ? Mathf.Lerp(ArmBack, ArmHit, k / SwatThrough)
                    : Mathf.Lerp(ArmHit, ArmRest, (k - SwatThrough) / (1f - SwatThrough));
                lean = k < SwatThrough ? 10f : Mathf.Lerp(10f, 0f, (k - SwatThrough) / (1f - SwatThrough));
            }
            else if (_wind >= 0f)
            {
                float k = Mathf.SmoothStep(0f, 1f, _wind);
                arm = Mathf.Lerp(ArmRest, ArmBack, k);
                lean = -8f * k;
            }
            f.ArmR.localRotation = Quaternion.Euler(arm, 0f, 0f);
            f.ArmL.localRotation = Quaternion.Euler(-20f, -15f, 0f);
            f.Torso.localRotation = Quaternion.Euler(lean, 0f, 0f);
        };

        Transform jaw = null;
        var spot = Pivot("Spot", turn, new Vector3(0f, 0f, 0.21f * height - 0.1f));
        _gunner = BlockFigure.Create(f => jaw = global::Dog.BuildGaper(f), spot, height, "GaperDog");
        _gunner.Aim(_aim);
        _mouth = _gunner.Muzzle;
        // The next orange, waiting in its mouth: world-sized like the one that flies.
        _held = Pivot("Orange", _mouth, Vector3.zero);
        Dress(_held);
        _held.localScale = Vector3.one / _mouth.lossyScale.x;
        _gunner.Posing = f =>
        {
            // Leant back, chin up, jaw hanging wide, paws braced out; each hit throws the head up a little
            // further and the jaw wider.
            float jolt = _jolt > 0f ? _jolt / JoltTime : 0f;
            f.Torso.localRotation = Quaternion.Euler(-10f - 6f * jolt, 0f, 0f);
            f.Head.localRotation = Quaternion.Euler(-25f - 10f * jolt, 0f, 0f);
            jaw.localRotation = Quaternion.Euler(JawOpen + JawSnap * jolt, 0f, 0f);
            f.ArmL.localRotation = Quaternion.Euler(-30f, -35f, 0f);
            f.ArmR.localRotation = Quaternion.Euler(-30f, 35f, 0f);
        };
    }

    BlockFigure Dog(Transform parent, Vector3 at, float height)
    {
        var spot = Pivot("Spot", parent, at);
        var dog = BlockFigure.Create(TroopFigure.PlainDog, spot, height);
        dog.Aim(_aim);
        return dog;
    }

    public void WindUp(Vector3 direction, float duration)
    {
        Turn(direction);
        _wind = 0f;
        _windTime = Mathf.Max(0.01f, duration);
    }

    // The board lands: the orange goes.
    public void Strike(Vector3 direction)
    {
        Turn(direction);
        _wind = -1f;
        _swat = SwatTime;
        _jolt = JoltTime;
        _held.gameObject.SetActive(false);
        _reload = ReloadTime;
    }

    void Turn(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 1e-6f) return;
        _aim = direction.normalized;
        _gunner.Aim(_aim);
        _swatter.Aim(_aim);
    }

    // What the round flies as: an orange with a leaf, in world units.
    public void Dress(Transform round)
    {
        BlockFigure.Cube(round, Vector3.zero, new Vector3(0.12f, 0.11f, 0.12f), Orange);
        BlockFigure.Cube(round, new Vector3(0f, 0.06f, 0f), new Vector3(0.03f, 0.015f, 0.03f), Leaf, shadow: false);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (_flash > 0f && (_flash -= dt) <= 0f) Paint(false);
        if (_wind >= 0f) _wind = Mathf.Min(1f, _wind + dt / _windTime);
        if (_swat > 0f) _swat -= dt;
        if (_jolt > 0f) _jolt -= dt;
        if (_reload > 0f && (_reload -= dt) <= 0f) _held.gameObject.SetActive(true);
        _turn.rotation = Quaternion.RotateTowards(_turn.rotation, Quaternion.LookRotation(_aim), TurnSpeed * dt);
    }

    Transform Pivot(string name, Transform parent, Vector3 at)
    {
        var t = new GameObject(name) { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        return t;
    }

    void Part(Transform parent, Vector3 center, Vector3 size, Color color)
    {
        var r = BlockFigure.Cube(parent, center, size, color, takesShadows: true);
        if (r == null) return;   // its model brings it
        _parts.Add(r);
        _paint.Add(r.sharedMaterial);
    }

    void Flash()
    {
        _flash = FlashTime;
        Paint(true);
        _gunner.Flash();
        _swatter.Flash();
    }

    void Paint(bool white)
    {
        if (_model != null) _model.Flash = white ? 1f : 0f;
        for (int i = 0; i < _parts.Count; i++)
            if (_parts[i] != null) _parts[i].sharedMaterial = white ? BlockFigure.Material(Color.white, true) : _paint[i];
    }
}
