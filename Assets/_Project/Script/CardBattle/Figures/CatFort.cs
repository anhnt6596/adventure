using System.Collections.Generic;
using UnityEngine;

// The enemy's base: the cats' fort, over its whole square, built the way cats would, out of cardboard boxes. Boxes
// in a low wall run round a plank floor, parted at the front for the gate, a sentry cat up on each front corner
// stack. At the back the great box, its flaps open, a cat's face cut in its front and a fish skeleton hung over it;
// beside it a tall scratching post with carpeted shelves in the side's colour, where the cat king lounges on top in
// its bed under the side's pennant. Balls of yarn lie about the yard. The two sentries defend the base, each throwing
// fish skeletons at a target of its own.
//
// Built in footprint widths (the floor is a square one wide) and scaled to the structure's footprint; the cats are
// troop-sized whatever the footprint. Its front is turned square to the grid toward whatever it is told to face:
// the player's base.
//
// On a mixed island (Style) the base is that island's own, one of cat-forts.js's 18, drawn for a square
// StyledFor wide and as much smaller as its own is, painted in the island's paint; its two sentries then stand at the front corners of its yard.
public class CatFort : MonoBehaviour
{
    const float FlashTime = 0.08f;
    const float KingHeight = 0.65f;
    const float PennantFlap = 12f;
    const float Floor = 0.02f;
    const float StyledFor = 3.6f;
    const float GrowsBack = 0.46f;
    const float Inset = 0.38f;         // the box wall's middle line, from the square's middle
    const float Box = 0.08f;           // a wall box's side
    const float GateGap = 0.2f;        // wide enough for the troops coming out, no more

    static readonly Color Planks = new Color(0.5f, 0.36f, 0.24f);
    static readonly Color PlanksDark = new Color(0.4f, 0.28f, 0.18f);
    static readonly Color Cardboard = new Color(0.78f, 0.6f, 0.4f);
    static readonly Color CardboardDark = new Color(0.68f, 0.5f, 0.32f);
    static readonly Color Tape = new Color(0.9f, 0.84f, 0.66f);
    static readonly Color Hole = new Color(0.12f, 0.08f, 0.06f);
    static readonly Color Sisal = new Color(0.86f, 0.76f, 0.56f);
    static readonly Color SisalDark = new Color(0.7f, 0.6f, 0.42f);
    static readonly Color Bone = new Color(0.96f, 0.93f, 0.82f);
    static readonly Color Gold = BattleColors.Of(ResourceKind.Gold);

    readonly List<Renderer> _parts = new List<Renderer>();
    FigureModel _model;   // its Blender model, if it has one (BlockBake): the boxes not in _parts
    readonly List<Material> _paint = new List<Material>();
    readonly List<Transform> _pennants = new List<Transform>();
    readonly List<BlockFigure> _cats = new List<BlockFigure>();
    readonly List<IShooterView> _guards = new List<IShooterView>();
    readonly List<BlockFigure> _guardBodies = new List<BlockFigure>();
    Transform _root;
    float _flash, _width;

    public float Height { get; private set; }
    public IShooterView[] Guards => _guards.ToArray();
    // Where each guard stands, in the same order: a guard's reach is measured from it, not from the base.
    public Transform[] GuardSpots => _guardBodies.ConvertAll(g => g.transform).ToArray();

    // The fort without anyone on its towers, for a level whose base does not fight back.
    public void SendGuardsAway()
    {
        foreach (var g in _guardBodies) if (g != null) g.gameObject.SetActive(false);
        _guards.Clear();
    }

    // The base's look on a mixed island: one of CatFort01..18 (1-based; 0 for the cardboard fort) and its paint.
    public struct Style
    {
        public int Number;
        public Color Paint;
        public bool Vacant;   // nobody on its throne
        public float Size;    // in times its own; 0 as 1
        public TroopFigure Boss;   // who sits there; Capsule for its own
    }

    // Where its boss sits; null in one without a throne.
    public Transform Seat { get; private set; }
    // The troop's figure that sits there, one that can (IEnthroned); null for the base's own boss, or none.
    public BlockFigure Boss { get; private set; }
    public float Scale => _width / StyledFor;   // of the models of cat-forts.js as they stand here
    public float Width => _width;

    // Its boss without the base, seated, for a picture of him.
    public static void BossAlone(Transform parent, Style style)
    {
        var model = FigureModel.Spawn($"CatFort{style.Number:00}", parent, style.Paint.linear);
        var boss = model != null ? model.Part("Body") : null;
        if (boss == null) return;
        boss.SetParent(parent, true);
        model.gameObject.SetActive(false);
    }

    public static CatFort Build(BattleStructure structure, float width, Color side, Vector3 facing,
        Style style = default)
    {
        var fort = Create(structure.transform, width, side, facing, style);
        structure.Health.Damaged += _ => fort.Flash();
        structure.Health.Died += _ => Collapse.Go(structure.transform.position, width, fort.Height, fort.transform,
            style.Number > 0 ? new[] { style.Paint, Planks, PlanksDark } : new[] { Cardboard, CardboardDark, PlanksDark, side });
        return fort;
    }

    // The bare fort under parent, for anything that only shows it (the gallery's island): nothing hits it.
    public static CatFort Create(Transform parent, float width, Color side, Vector3 facing,
        Style style = default)
    {
        var root = new GameObject("CatFort") { layer = BattleVisual.Layer }.transform;
        root.SetParent(parent, false);
        float size = style.Number > 0 && style.Size > 0f ? style.Size : 1f;
        float own = width;
        root.localScale = Vector3.one * (width *= size);
        // The model's front is -z.
        float yaw = Mathf.Round(Mathf.Atan2(-facing.x, -facing.z) * Mathf.Rad2Deg / 90f) * 90f;
        root.rotation = Quaternion.Euler(0f, yaw, 0f);
        root.position += root.forward * (own * (size - 1f) * GrowsBack);   // a bigger one keeps its front about where it was

        var fort = root.gameObject.AddComponent<CatFort>();
        BlockBake.Begin("CatFort", root, side);
        fort._root = root;
        fort._width = width;
        if (style.Number > 0 && fort.Styled(root, style)) return fort;
        fort.Ground(root, side);
        fort.Walls(root);
        fort.GreatBox(root);
        fort.Post(root, side);
        fort.Height = 0.62f * width;
        fort._model = BlockBake.End();
        return fort;
    }

    bool Styled(Transform root, Style style)
    {
        var holder = Pivot("Model", root, Vector3.zero);
        holder.localScale = Vector3.one / StyledFor;
        var model = FigureModel.Spawn($"CatFort{style.Number:00}", holder, style.Paint.linear);
        if (model == null)
        {
            Destroy(holder.gameObject);
            return false;
        }
        _model = model;
        Seat = model.Part("BossSeat");
        if (style.Vacant && model.Part("Body") is Transform boss) boss.gameObject.SetActive(false);
        else if (style.Boss != TroopFigure.Capsule) Enthrone(style.Boss);
        var bounds = new Bounds(root.position, Vector3.zero);
        foreach (var r in model.GetComponentsInChildren<Renderer>(true)) bounds.Encapsulate(r.bounds);
        Height = bounds.max.y - root.position.y;
        foreach (float x in new[] { -Inset, Inset })
        {
            var cat = Cat(root, new Vector3(x, Floor, -Inset), Vector3.back, TroopFigure.SiameseCat, ModelScales.Of(TroopFigure.SiameseCat));
            _guards.Add(cat.AsShooter());
            _guardBodies.Add(cat);
        }
        return true;
    }

    void Enthrone(TroopFigure who)
    {
        if (Seat == null) return;
        if (_model.Part("Body") is Transform own) own.gameObject.SetActive(false);
        var spot = Pivot("Boss", _root, Vector3.zero);
        spot.localScale = Vector3.one / _width;
        spot.rotation = _root.rotation * Quaternion.Euler(0f, 180f, 0f);
        Boss = BlockFigure.Create(who, spot, ModelScales.Of(who));
        if (!(Boss.Moves is IEnthroned throned)) { Debug.LogError($"[CatFort] {who} cannot sit on a throne."); return; }
        Vector3 seat = Seat.position;
        throned.Sit();
        spot.position = new Vector3(seat.x, _root.position.y + throned.Down(0f, Scale).high, seat.z);
    }

    // A plank floor and balls of yarn in the side's colour lying about it.
    void Ground(Transform root, Color side)
    {
        Part(root, new Vector3(0f, Floor * 0.5f, 0f), new Vector3(1f, Floor, 1f), PlanksDark);
        for (int i = 0; i < 6; i++)
            Part(root, new Vector3(0f, Floor + 0.002f, -0.4f + i * 0.16f), new Vector3(0.88f, 0.004f, 0.13f), Planks);
        foreach (var (x, z, s) in new[] { (0.22f, -0.2f, 0.05f), (-0.25f, -0.26f, 0.04f), (0.3f, 0.02f, 0.035f) })
        {
            Part(root, new Vector3(x, Floor + s * 0.5f, z), Vector3.one * s, side, new Vector3(0f, 30f, 0f));
            Part(root, new Vector3(x, Floor + s * 0.5f, z), new Vector3(s * 1.05f, s * 0.2f, s * 1.05f), Color.Lerp(side, Color.black, 0.2f), new Vector3(0f, 30f, 0f));
            Part(root, new Vector3(x + s * 0.7f, Floor + 0.003f, z - s * 0.4f), new Vector3(s * 1.2f, 0.004f, 0.006f), side, new Vector3(0f, -20f, 0f));
        }
    }

    // One course of boxes along the four sides, low so it hides little, a gap in the front one. Each side owns the
    // corner it starts from, so no two boxes stand in one spot; neighbours alternate in height so their tops never
    // lie flush. The two front corners are stacked a box higher, a sentry on each.
    void Walls(Transform root)
    {
        int per = Mathf.FloorToInt(Inset * 2f / Box);
        float step = Inset * 2f / per;
        for (int edge = 0; edge < 4; edge++)
        {
            var rot = Quaternion.Euler(0f, edge * 90f, 0f);
            for (int i = 0; i < per; i++)
            {
                float along = -Inset + i * step;
                if (edge == 2 && Mathf.Abs(along) < GateGap * 0.5f) continue;
                float wobble = ((i * 7 + edge * 3) % 5 - 2) * 3f;
                float size = Box * (i % 2 == 0 ? 0.96f : 0.84f);
                Vector3 at = rot * new Vector3(along, Floor, Inset);
                CardBox(root, at, size, edge * 90f + wobble, (i + edge) % 2 == 0, open: false);
                if (at.z > -Inset + 0.01f || Mathf.Abs(at.x) < Inset - 0.01f) continue;

                CardBox(root, at + Vector3.up * size, Box * 0.8f, edge * 90f - wobble, true, open: false);
                var cat = Cat(root, at + Vector3.up * (size + Box * 0.8f), Vector3.back, TroopFigure.SiameseCat, ModelScales.Of(TroopFigure.SiameseCat));
                _guards.Add(cat.AsShooter());
                _guardBodies.Add(cat);
            }
        }
        // The gate's lintel: a long box laid across the gap, resting on the boxes either side (sunk into the taller).
        CardBox(root, new Vector3(0f, Floor + Box * 0.84f, -Inset), Box * 0.7f, 0f, false, open: false, length: GateGap + 0.16f);
    }

    // A cardboard box standing on at, its side size, turned yaw degrees: tape down the middle of its top, or its
    // four flaps folded open. length stretches it along its own x.
    void CardBox(Transform root, Vector3 at, float size, float yaw, bool light, bool open, float length = 0f)
    {
        var b = Pivot("Box", root, at, new Vector3(0f, yaw, 0f));
        float w = length > 0f ? length : size;
        Part(b, new Vector3(0f, size * 0.5f, 0f), new Vector3(w, size, size), light ? Cardboard : CardboardDark);
        if (!open)
        {
            Part(b, new Vector3(0f, size + 0.001f, 0f), new Vector3(w * 1.001f, 0.003f, size * 0.22f), Tape);
            Part(b, new Vector3(w * 0.5f + 0.001f, size * 0.8f, 0f), new Vector3(0.003f, size * 0.4f, size * 0.22f), Tape);
            return;
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var flapX = Pivot("Flap", b, new Vector3(s * w * 0.5f, size, 0f), new Vector3(0f, 0f, s * -60f));
            Part(flapX, new Vector3(s * size * 0.2f, 0f, 0f), new Vector3(size * 0.4f, 0.006f, size * 0.98f), Cardboard);
            var flapZ = Pivot("Flap", b, new Vector3(0f, size, s * size * 0.5f), new Vector3(s * 60f, 0f, 0f));
            Part(flapZ, new Vector3(0f, 0f, s * size * 0.2f), new Vector3(w * 0.98f, 0.006f, size * 0.4f), CardboardDark);
        }
    }

    // The great box at the back: flaps open, a cat's face cut in its front, a fish skeleton hung above the face.
    void GreatBox(Transform root)
    {
        const float S = 0.34f;
        var at = new Vector3(-0.06f, Floor, 0.16f);
        CardBox(root, at, S, 0f, true, open: true, length: 0.4f);
        float front = at.z - S * 0.5f - 0.002f;
        // The cut-out face: a dark opening with two ears on top, eyes left standing as cardboard inside it.
        Part(root, new Vector3(at.x, Floor + 0.1f, front), new Vector3(0.14f, 0.14f, 0.004f), Hole);
        for (int s = -1; s <= 1; s += 2)
        {
            Part(root, new Vector3(at.x + s * 0.05f, Floor + 0.185f, front), new Vector3(0.04f, 0.035f, 0.004f), Hole);
            Part(root, new Vector3(at.x + s * 0.035f, Floor + 0.125f, front - 0.001f), new Vector3(0.025f, 0.03f, 0.004f), Gold);
        }
        var fish = Pivot("Fish", root, new Vector3(at.x, Floor + 0.27f, front - 0.004f), new Vector3(0f, 0f, 90f));
        fish.localScale = Vector3.one * 0.32f;
        FishBone.Build(fish, Vector3.zero, (p, c, s, col) => Part(p, c, s, Bone));
    }

    // A tall sisal post at the back right with two carpeted shelves and a bed on top, all in the side's colour, the
    // king lounging in the bed under the pennant.
    void Post(Transform root, Color side)
    {
        var at = new Vector3(0.24f, Floor, 0.22f);
        const float H = 0.46f;
        Part(root, at + new Vector3(0f, 0.012f, 0f), new Vector3(0.18f, 0.024f, 0.18f), side);
        Part(root, at + new Vector3(0f, H * 0.5f, 0f), new Vector3(0.06f, H, 0.06f), Sisal);
        for (int i = 1; i < 8; i++)
            Part(root, at + new Vector3(0f, i * H / 8f, 0f), new Vector3(0.064f, 0.008f, 0.064f), SisalDark);
        // Each shelf runs right through the post, so none of its ends lies flush with the post's sides.
        Part(root, at + new Vector3(-0.03f, 0.2f, 0f), new Vector3(0.16f, 0.02f, 0.12f), side);
        Part(root, at + new Vector3(0.02f, 0.33f, -0.02f), new Vector3(0.14f, 0.02f, 0.12f), side);
        // The bed: a cushion with a raised rim.
        Part(root, at + new Vector3(0f, H + 0.012f, 0f), new Vector3(0.18f, 0.024f, 0.18f), side);
        for (int s = -1; s <= 1; s += 2)
        {
            Part(root, at + new Vector3(s * 0.08f, H + 0.035f, 0f), new Vector3(0.025f, 0.025f, 0.18f), Color.Lerp(side, Color.black, 0.15f));
            Part(root, at + new Vector3(0f, H + 0.035f, s * 0.08f), new Vector3(0.16f, 0.025f, 0.025f), Color.Lerp(side, Color.black, 0.15f));
        }
        Part(root, at + new Vector3(0.07f, H + 0.12f, 0.07f), new Vector3(0.006f, 0.2f, 0.006f), PlanksDark);
        var pennant = Pivot("Pennant", root, at + new Vector3(0.07f, H + 0.19f, 0.07f));
        Part(pennant, new Vector3(0.035f, 0f, 0f), new Vector3(0.07f, 0.035f, 0.004f), side);
        Part(pennant, new Vector3(0.078f, 0f, 0f), new Vector3(0.02f, 0.018f, 0.004f), side);
        _pennants.Add(pennant);

        var king = Cat(root, at + new Vector3(0f, H + 0.024f, 0f), new Vector3(-0.3f, 0f, -1f), TroopFigure.FatCat, KingHeight);
        king.Box(king.Head, new Vector3(0f, 0.37f, 0.01f), new Vector3(0.3f, 0.07f, 0.26f), Gold);
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            king.Box(king.Head, new Vector3(x * 0.12f, 0.43f, 0.01f + z * 0.1f), new Vector3(0.05f, 0.06f, 0.05f), Gold);
        // Lounging: sat down, paws on its belly, the head lolling now and then.
        float seed = Random.value * 10f;
        king.Posing = f =>
        {
            f.Body.localPosition = new Vector3(0f, -0.2f, 0f);
            f.LegL.localRotation = Quaternion.Euler(-80f, -10f, 0f);
            f.LegR.localRotation = Quaternion.Euler(-80f, 10f, 0f);
            f.Head.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin((Time.time + seed) * 0.6f) * 10f);
            f.ArmL.localRotation = Quaternion.Euler(-40f, 20f, 0f);
            f.ArmR.localRotation = Quaternion.Euler(-40f, -20f, 0f);
            f.Torso.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        };
    }

    // facing in the fort's frame; height in world units.
    BlockFigure Cat(Transform parent, Vector3 at, Vector3 facing, TroopFigure kind, float height)
    {
        var spot = Pivot("Spot", parent, at);
        var cat = BlockFigure.Create(kind, spot, height / _width);
        Vector3 world = _root.TransformDirection(facing).normalized;
        cat.Aim(world);
        cat.transform.rotation = Quaternion.LookRotation(world);
        _cats.Add(cat);
        return cat;
    }

    void Update()
    {
        if (_flash > 0f && (_flash -= Time.deltaTime) <= 0f) Paint(false);
        float t = Time.time;
        for (int i = 0; i < _pennants.Count; i++)
            _pennants[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 4f + i * 1.3f) * PennantFlap, 0f);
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
        foreach (var cat in _cats) cat.Flash();
    }

    void Paint(bool white)
    {
        if (_model != null) _model.Flash = white ? 1f : 0f;
        for (int i = 0; i < _parts.Count; i++)
            if (_parts[i] != null) _parts[i].sharedMaterial = white ? BlockFigure.Material(Color.white, true) : _paint[i];
    }
}
