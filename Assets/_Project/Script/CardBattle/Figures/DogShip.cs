using System.Collections.Generic;
using UnityEngine;

// The dogs' warship: their base in battle and the play button in the lobby, one model for both: the Blender model
// Resources/Models/DogShip (Tools/Blender/dog_ship.py, the design in Docs/ui-mockups/ship.html). A landing ship whose
// deck lies level with the road: a ramp as wide as the road slides straight out of its bow onto it, so the troops come
// down the steps of the keep, a low dais, along the front of the deck and over the ramp onto the main axis without a step.
// The model brings the ship; this puts on what is alive or the player's: the admirals sprawled in their chairs on the
// keep, the rigging, the anchor chains and the flag's picture. The raised bow corners (Guard0-1) are left empty: slots
// for defenders.
//
// Landed (in battle) the sails roll up and draw in, the yards fold down, the rigging runs in, hatches open round the
// masts, the masts sink into the hull and the hatches close, while the ramp slides out and the anchors drop; put to
// sea it all plays back, the masts rising as the ramp draws in.
//
// Laid out in hold widths (the keep's square, centred on the structure) and scaled to the given width; the model is
// built at the battle's width and scaled to match, the dogs are troop-sized whatever the width. The bow is the model's
// -z, turned square to the grid toward whatever it is told to face.
public partial class DogShip : MonoBehaviour
{
    const float FlashTime = 0.08f;
    static readonly Color[] Wreck = { new Color(0.5f, 0.36f, 0.24f), new Color(0.4f, 0.28f, 0.18f), new Color(0.9f, 0.86f, 0.76f) };
    // The fisher's rod's pitch at rest, and how much more at the top of a catch's snap (no more than keeps its tip out
    // past the rail).
    const float RodSnap = 19f;
    // A catch, keyed (seconds, hold widths; timed from the catch the gallery's tuning settled on): its length; the
    // rod's snap up and back down; the line's swing out from straight down, up to Peak and back over the whole catch,
    // reeled in to Reeled meanwhile; how far behind the rod's tip its end follows (each point along it lags by its
    // share of this, so the line whips round in a wide arc); when the fish lets go, its flight into the bucket and
    // its hop there.
    const float CatchTime = 2f, SnapDown = 1.15f;
    internal const float SnapUp = 0.25f, SnapDone = 1.85f;
    const float Peak = 150f, SwingUp = 0.6f, SwingDown = 0.75f, Reeled = 0.2f, LineLag = 0.18f;
    internal const float LetGo = 0.55f, FlyTime = 0.75f;
    const float FishLand = 0.15f;
    public const float CatchLands = LetGo + FlyTime;   // seconds from a catch to its fish in the bucket
    // The fish leaves the line going the way the line's end was, this much faster, plus a lift up (hold widths/s);
    // it drops into the bucket at FishDrop.
    const float FishFling = 1.3f, FishLift = 0.35f, FishDrop = 0.5f;
    // The line at rest hangs nearly straight down, reaching the water this little way out past the rod's tip; drawn
    // in this many straight bits along its curve.
    const float LineOut = 0.015f;
    const int LineBits = 12;
    // The crew's run indoors, in hold widths and seconds: top speed on the flat, how fast they speed up and slow down,
    // how long before they set off; and the share of the speed on each leg of a way (the stairs and the doorway slower).
    const float HelmRun = 0.8f, HelmAccel = 1.2f, HelmBrake = 1.8f, HelmReact = 0.25f;
    static readonly float[] HelmLegPace = { 1f, 1f, 0.55f, 1f, 0.55f, 1f, 0.6f };
    // She runs faster than he does: enough to be through the door before he comes round the corner to it.
    static readonly float[] NavigatorLegPace = { 0.9f, 0.7f, 1.2f, 1.4f, 1.4f, 1.4f, 0.75f };
    // The navigator's way, hold widths: from her post, the look-out in the port bow corner, back off its open end and a
    // step down to the deck; then along the port side, between the keep and the fishing row, to the door, where it joins
    // the helmsman's last two points. Whoever has her post runs it.
    public static readonly Vector3 LookOut = new Vector3(-0.74f, Deck + 0.045f, -0.95f);
    static readonly Vector3[] NavigatorWay =
        { LookOut, new Vector3(-0.72f, LookOut.y, -0.8f), new Vector3(-0.67f, Deck, -0.73f),
          new Vector3(-0.57f, Deck, -0.62f), new Vector3(-0.57f, Deck, 0.62f), new Vector3(-0.45f, Deck, 0.7f) };
    const float HelmDoorReach = 0.3f;  // the door opens as one comes this close along the way
    const float DoorGap = 0.2f;        // how far one is out of the door before the next comes out
    const float HelmDoorTime = 0.25f;
    const float HelmLookAhead = 0.08f; // one faces a point this far ahead on the way, so turns before a corner
    const float PennantFlap = 12f;
    public const float LandTime = 2.3f;       // the whole landing (or putting to sea), sails to ramp
    const float ModelWidth = 3.6f;     // the width the model is built at, in its own units
    const float ThroneDrop = 0.5f;     // how far down the admiral's chair is stowed, in hold widths

    // The hull, in hold widths, as the model has it.
    public const float Bow = -1.2f;
    const float Stern = 1.3f;
    public const float Deck = 0.02f;
    public const float WaterY = -0.2f;       // where she floats, unless told another (Waterline)
    const float Rail = 0.08f;
    public const float RampLength = 0.12f;   // from the bow to the bridge's end, which the plank comes down on
    const float BowStart = -0.4f;
    const float SternStart = 0.7f;
    const float BowHalf = 0.64f;
    const float SternHalf = 0.5f;
    // How deep a mast sinks and how short it telescopes to: down there the hull, rounding in, is still wide enough at
    // the masts to hold them, and the stowed mast's top is under the deck.
    const float MastSink = 0.34f;
    const float MastStowed = 0.3f;
    const string DefaultFlag = "Flags/default";

    // The mockup's paint (fleet-paint.js), sRGB as it shows there.
    static readonly Color Rope = new Color32(0xe5, 0xb9, 0x79, 0xff);
    static readonly Color Iron = new Color32(0x34, 0x43, 0x63, 0xff);
    static readonly Color SailCloth = new Color32(0xff, 0xf7, 0xda, 0xff);   // the sheets' own colour, as the model has it
    static readonly Color FishingLine = new Color(0.92f, 0.92f, 0.88f);

    // A mast with what hangs on it (the model's Mast<i>, Mast<i>_Yard<k>L/R, _Sail0/1, _Pennant, _Hole, _DoorL/R),
    // and the ropes running to it, laid afresh each frame in hold widths.
    sealed class Rig
    {
        public Transform Root, Pennant;
        public Vector3 Rest;
        public float Top, X, Z, Y, Stretch = 1f;
        public readonly List<(Transform hinge, int e)> Yards = new List<(Transform, int)>();
        public readonly List<Transform> Sails = new List<Transform>();
        public readonly List<(Transform line, Vector3 anchor)> Shrouds = new List<(Transform, Vector3)>();
        public readonly List<(Transform hinge, int e)> Doors = new List<(Transform, int)>();
        public Renderer Hole;
        public Vector3 At(float share) => new Vector3(X, Y + Top * share * Stretch, Z);
    }

    sealed class Anchor
    {
        public Transform Body, Chain;
        public Vector3 Rest, Hawse;
        public float? Bed;   // the seabed's level under it, hold widths, where it is known (AnchorOn)
    }

    static readonly (float x, float z, float top)[] Masts =
        { (-0.74f, -0.58f, 1.1f), (0.74f, -0.58f, 1.1f), (-0.74f, 0.5f, 1.25f), (0.74f, 0.5f, 1.25f) };

    readonly List<Transform> _pennants = new List<Transform>();
    readonly List<Rig> _rigs = new List<Rig>();
    readonly List<(Transform line, Rig from, Rig to)> _stays = new List<(Transform, Rig, Rig)>();
    readonly List<Anchor> _anchors = new List<Anchor>();
    readonly List<BlockFigure> _dogs = new List<BlockFigure>();
    Transform _root, _ramp;
    bool _rampDown;
    readonly List<Throne> _thrones = new List<Throne>();
    // One of the crew who has a post at sea and is indoors in battle: the way from the post (0) to inside the door
    // (Length), in the root's frame, and how far along it.
    sealed class Hand
    {
        public BlockFigure Figure;
        public Transform Spot;
        public List<Vector3> Way;
        public float[] LegPace;
        public float At, Speed, Wait, Length;
        public float DoorAt => Length - Vector3.Distance(Way[Way.Count - 2], Way[Way.Count - 1]);
        public bool Inside => At >= Length - 1e-4f;
        public bool Posted => At < 1e-4f;
    }

    readonly List<Hand> _crew = new List<Hand>();
    Transform _helmDoor;
    Renderer _helmHole;
    float _helmDoorOpen;
    int _admirals = 1;
    int _occupiedSeats = 1;

    // The fishing row: the deck along the ship's port side (the right-hand side as the battle camera sees it), four
    // slots in a line along it (the model's Fish0-3, on the deck, no turn), each facing out over the rail. A slot is
    // empty until a card is played into it; the fishing card brings its fisher's kit: his seat crate, the fisher with
    // his rod and his bucket beside him (Dog.BuildFisher), the line and the fish he lands, each catch into his own
    // bucket. Other cards may bring something else into a slot later.
    const int FishSlots = 4;
    // The middle of a slot's floor from its spot, hold widths: a little inboard and toward the bow, between the
    // fisher's crate and his bucket (the slot's glow pad in the mockup). Where its marker shows and a card drops.
    static readonly Vector3 FishPad = new Vector3(0.035f, 0f, -0.035f);
    const float FisherBob = 1.7f;   // each fisher's rod bobs this far (radians) out of step with the one before

    sealed class FishSlot
    {
        public Transform Kit, Line, Rod, RodTip, Fish;
        public BlockFigure Fisher;
        public readonly List<Transform> LineBits = new List<Transform>();
        public Vector3 At, BucketAt, FishFrom, FishGo, HookWas;
        public bool On, FishFlying, HookWet = true;
        public float Catch = -1f, LineRipple, Phase;
        public global::Fisher Bound;   // the card's fisher whose catches it plays
        public System.Action Caught;
    }
    readonly List<FishSlot> _fishSlots = new List<FishSlot>();

    // A ring spreading on the water where something goes in or comes out: segments round a circle, growing out to
    // Reach while they thin away to nothing over Life (hold widths, seconds).
    sealed class Ring
    {
        public Transform Root;
        public readonly List<Transform> Bits = new List<Transform>();
        public float Age = -1f, Wait, Reach, Life, Width;
    }
    readonly List<Ring> _ripples = new List<Ring>();
    const int RippleBits = 16;
    static readonly Color Foam = new Color(0.86f, 0.94f, 1f);
    readonly List<bool> _anchorWet = new List<bool>();
    FigureModel _model;
    readonly List<Renderer> _flag = new List<Renderer>();
    Material _flagPaint;   // made by SetFlag; the one the model came with is an asset
    float _flash, _width, _ready, _target;

    public float Height { get; private set; }

    // The commander sits forward in the middle. Both supports sit aft on independent lifts.
    public int Admirals
    {
        get => _admirals;
        set
        {
            _admirals = Mathf.Clamp(value, 1, _thrones.Count);
            _occupiedSeats = (1 << _admirals) - 1;
        }
    }

    // Landed: sails stowed, masts down, ramp out, anchors down, as in battle. Changing it plays the landing (or the
    // putting to sea) over a couple of seconds.
    public bool Landed
    {
        get => _target > 0.5f;
        set => _target = value ? 1f : 0f;
    }

    // Just over a slot's fisher's head as he sits on his crate, for his catch's countdown; null while the slot has no
    // fisher.
    public Vector3? FisherTopAt(int slot) =>
        HasFisher(slot)
            ? _fishSlots[slot].Fisher.transform.position + Vector3.up * (ModelScales.Of("Fisher") * global::Dog.FisherTop)
            : (Vector3?)null;

    // Just over a slot's bucket.
    public Vector3 BucketTop(int slot) => _root.TransformPoint(_fishSlots[slot].BucketAt + Vector3.up * 0.07f);

    // The landing (or the putting to sea) has played out.
    public bool Settled => Mathf.Approximately(_ready, _target);

    public int FishSlotCount => _fishSlots.Count;

    // The middle of a slot's floor, world: where its marker shows and a card is dropped into it.
    public Vector3 FishSlotAt(int slot) => _root.TransformPoint(_fishSlots[slot].At + FishPad);

    public bool HasFisher(int slot) => slot >= 0 && slot < _fishSlots.Count && _fishSlots[slot].On && _fishSlots[slot].Fisher != null;

    // A slot's fisher's kit shown or taken away: the crate, the fisher, his bucket, his line.
    public void SetFisher(int slot, bool on)
    {
        if (slot < 0 || slot >= _fishSlots.Count) return;
        var s = _fishSlots[slot];
        s.On = on;
        foreach (var t in new[] { s.Kit, s.Line })
            if (t != null) t.gameObject.SetActive(on);
        if (!on)
        {
            s.Catch = -1f;
            if (s.Fish != null) s.Fish.gameObject.SetActive(false);
        }
    }

    // How many slots have a fisher; set, the first that many have one (the gallery, as the mockup's fishers).
    public int Fishers
    {
        get
        {
            int n = 0;
            for (int i = 0; i < _fishSlots.Count; i++) if (_fishSlots[i].On) n++;
            return n;
        }
        set
        {
            for (int i = 0; i < _fishSlots.Count; i++) SetFisher(i, i < value);
        }
    }

    // A fisher on deck or none, as when there was only the one: on, the first slot has him.
    public bool Fisher
    {
        get => Fishers > 0;
        set => Fishers = value ? Mathf.Max(1, Fishers) : 0;
    }

    // A card's fisher seated in a slot: the slot's kit comes on and plays each of his catches.
    public void Man(int slot, global::Fisher fisher)
    {
        if (slot < 0 || slot >= _fishSlots.Count || fisher == null) return;
        var s = _fishSlots[slot];
        Unbind(s);
        s.Bound = fisher;
        s.Caught = () => Catch(slot);
        fisher.Caught += s.Caught;
        SetFisher(slot, true);
    }

    static void Unbind(FishSlot s)
    {
        if (s.Bound != null && s.Caught != null) s.Bound.Caught -= s.Caught;
        s.Bound = null;
        s.Caught = null;
    }

    // One catch for every fisher on deck.
    public void Catch()
    {
        for (int i = 0; i < _fishSlots.Count; i++) Catch(i);
    }

    // One catch: the rod snaps up, the line swings out and halfway up with a fish on it, the fish flies over the rail
    // into his bucket and the line falls back to the water.
    public void Catch(int slot)
    {
        if (!HasFisher(slot)) return;
        _fishSlots[slot].Catch = 0f;
        _fishSlots[slot].FishFlying = false;
    }

    // The picture on the flag at the stern, on both faces of its sheet (the model's Picture faces).
    public void SetFlag(Texture2D picture)
    {
        if (picture == null || _flag.Count == 0) return;
        var m = ClothMaterial(picture);
        if (_flagPaint != null) Destroy(_flagPaint);
        _flagPaint = m;
        foreach (var sheet in _flag) SetPicture(sheet, m);
    }

    // A cloth's picture over the sheet's own colour (where the picture is clear), lit as the rest of the ship.
    static Material ClothMaterial(Texture2D picture)
    {
        picture.wrapMode = TextureWrapMode.Clamp;
        var m = new Material(AssetService.Get<Material>("Look/ClothNoShadows"));
        m.SetTexture("_BaseMap", picture);
        m.SetColor("_BaseColor", SailCloth);
        return m;
    }

    static void SetPicture(Renderer sheet, Material picture)
    {
        var slots = sheet.sharedMaterials;
        if (slots.Length < 2)
        {
            Debug.LogError($"[DogShip] '{sheet.name}' has no Picture faces in the model.");
            return;
        }
        slots[1] = picture;
        sheet.sharedMaterials = slots;
    }

    // The sails' picture, one material for every ship.
    static Material _sailPaint;

    static Material SailMaterial()
    {
        if (_sailPaint == null) _sailPaint = ClothMaterial(AssetService.Get<Texture2D>(DefaultFlag));
        return _sailPaint;
    }

    // As the battle's base: already landed, and flashing when the structure is hurt.
    public static DogShip Build(BattleStructure structure, float width, Color side, Vector3 facing)
    {
        var ship = Create(structure.transform, width, side, facing);
        ship._target = ship._ready = 1f;
        ship.Settle();
        structure.Health.Damaged += _ => ship.Flash();
        return ship;
    }

    // As the battle's base on the island (BattleIsland): the island's own ship, which sails in and docks. It flashes when
    // the structure is hurt; its raised bow corners (Guard0-1) are the huts defenders
    // go up on (HutPlace); a fisher sits in each slot of the fishing row the
    // Fishing Dog card is played into (Man). Answers the structure's height.
    public float Defend(BattleStructure structure)
    {
        _base = structure;
        structure.Health.Damaged += _ => Flash();
        structure.Health.Died += _ =>
        {
            // The keep goes down through the deck with all that stands on it; the ship stays.
            var keep = Part("Keep");
            Part("KeepStairs").SetParent(keep, true);
            Collapse.GoPart(structure.transform.position, 2f * structure.RectHalf.x, structure.Height, keep, Wreck);
        };
        if (_model != null)
            for (int i = 0; i < 2; i++)
            {
                var post = Part("Guard" + i);
                if (post != null) _huts.Add(post);
            }
        return Height;
    }

    // The raised bow corners (Guard0-1) are the huts: a ranged troop card dragged onto one puts its troop up there as a
    // defender (BattleWorld.PostDefender).
    readonly List<Transform> _huts = new List<Transform>();
    public int HutCount => _huts.Count;
    public Vector3 HutTop(int hut) => _huts[hut].position;

    // Where a defender stands on a hut, hold widths across from its middle: either side of it, the outboard place first;
    // alone on it, in the middle.
    const float HutPlaceOff = 0.075f;

    public Vector3 HutPlace(int hut, int place, bool alone = false)
    {
        Vector3 top = _root.InverseTransformPoint(_huts[hut].position);
        float outboard = top.x < 0f ? -1f : 1f;
        float x = alone ? 0f : (place == 0 ? outboard : -outboard) * HutPlaceOff;
        return _root.TransformPoint(top + new Vector3(x, 0f, 0f));
    }

    // The fore deck, hold widths: the open deck from the foot of the keep's steps to the bow, between the raised corners,
    // short of the ramp. A troop card dragged here puts its troop down where it is dropped; the steps are not part of it.
    const float KeepFront = -0.52f;      // the foot of the keep's steps
    const float ForeDeckHalf = 0.5f;
    const float ForeDeckBowGap = 0.08f;  // kept off the bow's rim, where the ramp starts

    // The fore deck's middle and its size, across the ship and along it, in the world.
    public Vector3 ForeDeckAt => _root.TransformPoint(new Vector3(0f, Deck, (KeepFront + Bow + ForeDeckBowGap) / 2f));
    public Vector2 ForeDeckSize => new Vector2(2f * ForeDeckHalf, KeepFront - Bow - ForeDeckBowGap) * _width;

    // Over the ship, its lowered ramp too.
    public bool Aboard(Vector3 world)
    {
        Vector3 p = _root.InverseTransformPoint(world);
        return Mathf.Abs(p.x) <= BowHalf && p.z <= Stern && p.z >= Bow - RampLength;
    }

    // The spot of the fore deck nearest to a point.
    public Vector3 NearestOnForeDeck(Vector3 world)
    {
        const float Inside = 0.01f;
        Vector3 p = _root.InverseTransformPoint(world);
        p.x = Mathf.Clamp(p.x, Inside - ForeDeckHalf, ForeDeckHalf - Inside);
        p.z = Mathf.Clamp(p.z, Bow + ForeDeckBowGap + Inside, KeepFront - Inside);
        return _root.TransformPoint(p);
    }

    public bool OnForeDeck(Vector3 world)
    {
        Vector3 p = _root.InverseTransformPoint(world);
        return Mathf.Abs(p.x) <= ForeDeckHalf && p.z <= KeepFront && p.z >= Bow + ForeDeckBowGap;
    }

    // The keep's walls, hold widths from the ship's middle: the foot of its steps in front (KeepFront) and its
    // sides' outer faces. The cats stand and strike along these. The base stands on the ship's middle.
    const float WallSide = 0.45f;
    public float WallFrontReach => -KeepFront * _width;   // world units from the ship's middle out to the steps' foot
    public float WallSideReach => WallSide * _width;

    // Where our troops come out: on the keep, at the head of its steps, which they run down to the deck: hold widths.
    const float InnerDoorZ = -0.2f;
    const float InnerDoorHalf = 0.17f;
    const float GateHalf = 0.28f;        // how far either side of the middle they keep on the steps
    const float StepsBack = -0.235f, StepsFoot = -0.5f, KeepFloor = 0.194f;   // the steps' top and foot, and the floor they come down from, over the deck

    // The middle of the steps' head, world units, at ground height (0): a troop's figure is lifted by StepHeight.
    public Vector3 InnerDoor
    {
        get
        {
            Vector3 p = _root.TransformPoint(new Vector3(0f, Deck, InnerDoorZ));
            p.y = 0f;
            return p;
        }
    }
    public float InnerDoorHalfWidth => InnerDoorHalf * _width;
    public float GateHalfWidth => GateHalf * _width;

    // How high over the deck one stands on the keep or its steps, world units; 0 off them.
    public float StepHeight(Vector3 world)
    {
        Vector3 p = _root.InverseTransformPoint(world);
        return Mathf.Abs(p.x) <= WallSide && p.z <= WallSide ? KeepFloor * _width * Mathf.InverseLerp(StepsFoot, StepsBack, p.z) : 0f;
    }

    // From the foot of the ramp up over the fore deck and along the port side, past the keep, to the stern: in the world.
    const float Aside = 0.49f;   // between the troops' squares and the ramp's edge
    public Vector3[] WayAft => System.Array.ConvertAll(new[]
    {
        new Vector3(-Aside, Deck, Bow - RampLength), new Vector3(-Aside, Deck, Bow + ForeDeckBowGap),
        NavigatorWay[3], NavigatorWay[4]
    }, p => _root.TransformPoint(p));

    // On the steps: from their head to their foot, no wider than troops keep to (inset by margin, world units), so a
    // troop put there runs straight down them.
    public bool InYard(Vector3 world, float margin)
    {
        Vector3 p = _root.InverseTransformPoint(world);
        float m = margin / _width;
        return Mathf.Abs(p.x) <= GateHalf - m && p.z <= InnerDoorZ && p.z >= KeepFront;
    }
    BattleStructure _base;
    global::Fisher _baseFisher;
    readonly List<global::Fisher> _found = new List<global::Fisher>();

    // The passive card's fisher, should one come to the base after the body is built (on the ship the card is played
    // into a slot instead, BattleWorld.FillFishSlot, which seats its fisher itself): he takes the first slot.
    void WatchFisher()
    {
        if (_base == null || _baseFisher != null) return;
        _base.GetComponents(_found);
        foreach (var f in _found)
            if (f.Slot < 0) { _baseFisher = f; break; }
        if (_baseFisher != null) Man(0, _baseFisher);
    }

    void OnDestroy()
    {
        foreach (var s in _fishSlots) Unbind(s);
        if (_flagPaint != null) Destroy(_flagPaint);
    }

    // Ends the landing or the putting to sea at once, as if it had played out: landed with the crew indoors, or at
    // sea with them at their posts.
    public void Settle()
    {
        _ready = _target;
        foreach (var hand in _crew)
        {
            hand.At = _target > 0.5f ? hand.Length : 0f;
            hand.Speed = 0f;
        }
    }

    // The bare model under parent, for anything that only shows it (the lobby, the gallery): at sea, sails set.
    // navigator: hers at the bow; false where the scene puts its own there.
    // The water's level, hold widths: she is as deep in it as the sea she is put on makes her.
    public float Waterline { get; set; } = WaterY;

    public static DogShip Create(Transform parent, float width, Color side, Vector3 facing, bool navigator = true)
    {
        var root = new GameObject("DogShip") { layer = BattleVisual.Layer }.transform;
        root.SetParent(parent, false);
        root.localScale = Vector3.one * width;
        float yaw = Mathf.Round(Mathf.Atan2(-facing.x, -facing.z) * Mathf.Rad2Deg / 90f) * 90f;
        root.rotation = Quaternion.Euler(0f, yaw, 0f);

        var ship = root.gameObject.AddComponent<DogShip>();
        ship._root = root;
        ship._width = width;
        ship._model = FigureModel.Spawn("DogShip", root, side);
        if (ship._model == null) return ship;
        ship._model.transform.localScale = Vector3.one / ModelWidth;
        ship._model.FlashOnly = ship.Part("Keep");   // the keep is the base the cats attack: only it flashes when hit
        ship.Rigging();
        ship.Anchors();
        ship.Flag();
        ship.Thrones();
        ship.Crew(navigator);
        ship.Angler();
        ship.Fishers = 0;
        ship.Height = 0.7f * width;
        ship.Pose(0f);
        return ship;
    }

    Transform Part(string name)
    {
        var t = _model.Part(name);
        if (t == null) Debug.LogError($"[DogShip] the model has no '{name}'.");
        return t;
    }

    // Half-beam at deck level along z, as the model's hull: where the shrouds are made fast to the rail.
    static float HalfBeam(float z)
    {
        if (z < BowStart)
        {
            float t = Mathf.Min(1f, (BowStart - z) / (BowStart - Bow));
            return BowHalf + (1f - BowHalf) * Mathf.Sqrt(1f - t * t);
        }
        if (z > SternStart)
        {
            float t = Mathf.Min(1f, (z - SternStart) / (Stern - SternStart));
            return SternHalf + (1f - SternHalf) * Mathf.Sqrt(1f - t * t);
        }
        return 1f;
    }

    // The masts' moving parts from the model, shrouds from the rail up to each and stays from each forward mast's head
    // to the one behind it.
    void Rigging()
    {
        _ramp = Part("Ramp");
        _pennants.Add(Part("Ensign"));
        for (int i = 0; i < Masts.Length; i++)
        {
            var (x, z, top) = Masts[i];
            var rig = new Rig { Root = Part("Mast" + i), Top = top, X = x, Z = z, Y = Deck };
            rig.Rest = rig.Root.localPosition;
            for (int k = 0; k < 2; k++)
            {
                rig.Yards.Add((Part($"Mast{i}_Yard{k}L"), -1));
                rig.Yards.Add((Part($"Mast{i}_Yard{k}R"), 1));
                var sail = Part($"Mast{i}_Sail{k}");
                // The model has the sheet; its picture goes on its front face, toward the bow.
                SetPicture(sail.GetComponent<Renderer>(), SailMaterial());
                rig.Sails.Add(sail);
            }
            rig.Pennant = Part($"Mast{i}_Pennant");
            _pennants.Add(rig.Pennant);
            rig.Hole = Part($"Mast{i}_Hole").GetComponent<Renderer>();
            rig.Doors.Add((Part($"Mast{i}_DoorL"), -1));
            rig.Doors.Add((Part($"Mast{i}_DoorR"), 1));
            float sx = Mathf.Sign(x);
            foreach (float dz in new[] { -0.1f, 0.1f })
                rig.Shrouds.Add((Line(0.008f, Rope), V(sx * (HalfBeam(z + dz) - 0.03f), Deck + Rail, z + dz)));
            _rigs.Add(rig);
        }
        _stays.Add((Line(0.008f, Rope), _rigs[0], _rigs[2]));
        _stays.Add((Line(0.008f, Rope), _rigs[1], _rigs[3]));
    }

    // Each bone anchor's chain from its gold hawse on the bow.
    void Anchors()
    {
        for (int i = 0; i < 2; i++)
        {
            var body = Part("Anchor" + i);
            float s = i == 0 ? -1f : 1f;
            const float Z = -0.8f;
            _anchors.Add(new Anchor
            {
                Body = body, Rest = body.localPosition, Chain = Line(0.012f, Iron),
                Hawse = V(s * (HalfBeam(Z) + 0.01f), Deck - 0.02f, Z),
            });
        }
    }

    // Where she lies now her anchors go down to the seabed and a third of the way into it. seabed: its height under a
    // place, both in the world.
    public void AnchorOn(System.Func<Vector3, float> seabed)
    {
        foreach (var an in _anchors)
        {
            Vector3 under = _root.TransformPoint(an.Hawse);
            under.y = seabed(under);
            an.Bed = _root.InverseTransformPoint(under).y;
        }
    }

    // The flag on the stern staff: one flat cloth showing a picture, so a flag the player picks later is only another
    // picture (SetFlag).
    void Flag()
    {
        // The model has the flag's sheet; its picture goes on both its faces.
        _flag.Add(Part("Ensign").GetComponent<Renderer>());
        SetFlag(AssetService.Get<Texture2D>(DefaultFlag));
    }

    // Something that rises out of its own hatch in the keep's floor: an admiral's chair (the admiral in it), his table.
    sealed class Lift
    {
        public Transform Up;
        public Vector3 Rest;
        public Renderer Hole;
        public readonly List<(Transform hinge, int e)> Doors = new List<(Transform, int)>();
    }

    // An admiral's chair and his table, which come up together.
    sealed class Throne
    {
        public Lift Chair, Table;
        public AdmiralFigure Figure;
        public Transform Kit;
        public Transform FigureAnchor, KitAnchor;
    }

    Lift LiftOf(string name)
    {
        var up = Part(name);
        var lift = new Lift { Up = up, Rest = up.localPosition, Hole = Part(name + "Hole").GetComponent<Renderer>() };
        lift.Doors.Add((Part(name + "DoorL"), -1));
        lift.Doors.Add((Part(name + "DoorR"), 1));
        return lift;
    }

    void Thrones()
    {
        for (int i = 0; ; i++)
        {
            if (_model.Part("Throne" + i) == null) break;   // past the last chair: not an error, so not Part()
            var throne = new Throne { Chair = LiftOf("Throne" + i), Table = LiftOf("Table" + i) };
            _thrones.Add(throne);
            Admiral(i, throne);
        }
    }

    // The helmsman at the wheel, his hands on it, and the navigator on the look-out in the bow corner; in battle they are
    // indoors (see Run).
    void Crew(bool navigator)
    {
        var way = new List<Vector3>();
        for (int i = 0; ; i++)
        {
            var p = _model.Part("Helm" + i);   // past the path's last point: not an error, so not Part()
            if (p == null) break;
            way.Add(_root.InverseTransformPoint(p.position));
        }
        if (way.Count < 2) return;
        _helmDoor = Part("HelmDoor");
        _helmHole = Part("HelmDoorHole").GetComponent<Renderer>();
        var helmsman = Muster(way, HelmLegPace, ModelScales.Of("Helmsman"), (at, h) => BlockFigure.Create(global::Dog.BuildHelmsman, at, h, "Helmsman"));
        helmsman.Figure.Posing = f =>
        {
            if (!helmsman.Posted) return;
            // Both paws forward on the wheel's lower spokes.
            f.ArmL.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            f.ArmR.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        };
        if (navigator)
        {
            var hers = new List<Vector3>(NavigatorWay) { way[way.Count - 2], way[way.Count - 1] };
            Muster(hers, NavigatorLegPace, ModelScales.Of(TroopFigure.AnnouncerDog), (at, h) => BlockFigure.Create(TroopFigure.AnnouncerDog, at, h));
        }
        RunCrew(0f);
    }

    Hand Muster(List<Vector3> way, float[] legPace, float height, System.Func<Transform, float, BlockFigure> make)
    {
        var hand = new Hand { Way = way, LegPace = legPace };
        for (int i = 0; i < way.Count - 1; i++) hand.Length += Vector3.Distance(way[i], way[i + 1]);
        hand.At = _ready * hand.Length;
        hand.Figure = Dog(way[0], Vector3.back, height, make, _root);
        hand.Spot = hand.Figure.transform.parent;
        _crew.Add(hand);
        return hand;
    }

    // The crew run from their posts to the door and in when the ship lands, out and back when it puts to sea, one at a
    // time through the door, which opens as one comes to it and shuts behind the last. They may finish after the
    // landing does.
    void RunCrew(float dt)
    {
        if (_crew.Count == 0) return;
        bool landing = _target > 0.5f, wanted = false;
        foreach (var hand in _crew)
            wanted |= hand.Inside ? !landing : hand.At > hand.DoorAt - HelmDoorReach;
        _helmDoorOpen = Mathf.MoveTowards(_helmDoorOpen, wanted ? 1f : 0f, dt / HelmDoorTime);

        bool clear = _helmDoorOpen >= 0.9f;   // for one indoors to come out
        foreach (var hand in _crew)
        {
            Run(hand, landing ? hand.Length : 0f, clear, dt);
            clear &= hand.At < hand.DoorAt - DoorGap;
        }

        float door = _helmDoorOpen * _helmDoorOpen * (3f - 2f * _helmDoorOpen);
        _helmDoor.localRotation = Quaternion.Euler(0f, -door * 100f, 0f);   // hinged on its starboard side, swinging out
        _helmHole.enabled = door > 0.01f;
    }

    // One of the crew on the way to goal: off a moment after the order, speeding up and slowing down, slower on the
    // stairs and through the doorway.
    void Run(Hand hand, float goal, bool doorClear, float dt)
    {
        float left = goal - hand.At;
        if (Mathf.Abs(left) < 1e-5f) { hand.Speed = 0f; hand.Wait = 0f; }
        else if ((hand.Wait += dt) >= HelmReact && !(hand.Inside && !doorClear))
        {
            float dir = Mathf.Sign(left);
            int leg = LegAt(hand.Way, hand.At + dir * 1e-4f, out _);
            float top = Mathf.Min(HelmRun * hand.LegPace[Mathf.Min(leg, hand.LegPace.Length - 1)], Mathf.Sqrt(2f * HelmBrake * Mathf.Abs(left)));
            hand.Speed = Mathf.MoveTowards(hand.Speed, top, (top > hand.Speed ? HelmAccel : HelmBrake) * dt);
            hand.At = Mathf.Clamp(hand.At + dir * hand.Speed * dt, 0f, hand.Length);
        }

        int at = LegAt(hand.Way, hand.At, out float k);
        Vector3 a = hand.Way[at], b = hand.Way[at + 1];
        hand.Spot.localPosition = Vector3.Lerp(a, b, k);
        float moving = hand.Speed > 1e-4f ? Mathf.Sign(goal - hand.At) : 0f;
        Vector3 along = b - a;
        along.y = 0f;
        hand.Figure.Moving = _root.TransformDirection(along.normalized * moving) * (hand.Speed * _width);
        Vector3 ahead = PointAt(hand.Way, Mathf.Clamp(hand.At + moving * HelmLookAhead, 0f, hand.Length)) - hand.Spot.localPosition;
        ahead.y = 0f;
        if (ahead.sqrMagnitude < 1e-8f) ahead = along * moving;
        hand.Figure.Aim(moving != 0f && ahead.sqrMagnitude > 1e-8f ? _root.TransformDirection(ahead) : _root.TransformDirection(Vector3.back));
        hand.Spot.gameObject.SetActive(!hand.Inside);
    }

    // The point the distance d along a way, in the root's frame.
    static Vector3 PointAt(List<Vector3> way, float d)
    {
        int i = LegAt(way, d, out float k);
        return Vector3.Lerp(way[i], way[i + 1], k);
    }

    // Which leg of a way the distance d along it falls on, and how far along that leg (0 to 1).
    static int LegAt(List<Vector3> way, float d, out float k)
    {
        for (int i = 0; i < way.Count - 1; i++)
        {
            float len = Vector3.Distance(way[i], way[i + 1]);
            if (d <= len || i == way.Count - 2)
            {
                k = len > 0f ? Mathf.Clamp01(d / len) : 1f;
                return i;
            }
            d -= len;
        }
        k = 0f;
        return 0;
    }

    // The starters, one on each chair from the back one (Docs/art/ADMIRALS.md), seated, each with his own things on
    // the table beside him: models made from the admirals' mockup, in the ship model's units.
    static readonly string[] Starters = { "Chief", "Bang", "Frost" };

    void Admiral(int i, Throne throne)
    {
        string who = Starters[i % Starters.Length];
        // The figure faces the bow; his table's things lie in the table's own frame (the ship model's).
        var seat = Spot("Admiral" + who, Part("Admiral" + i), throne.Chair.Up, _root.TransformDirection(Vector3.back));
        throne.Figure = AdmiralFigure.Create(who, seat);
        throne.Kit = AdmiralFigure.Model("Admiral" + who + "Kit", Spot("Admiral" + who + "Kit", throne.Table.Up, throne.Table.Up, _root.TransformDirection(Vector3.forward)))?.transform;
        throne.FigureAnchor = throne.Figure != null ? throne.Figure.transform.parent : null;
        throne.KitAnchor = throne.Kit?.parent;
    }

    // The admiral of a name aboard, whichever chair is his and whether it has risen yet; null when he is not.
    public AdmiralFigure Officer(string who)
    {
        int i = System.Array.IndexOf(Starters, who);
        var figure = i >= 0 && i < _thrones.Count ? _thrones[i].Figure : null;
        return figure != null && figure.gameObject.activeSelf ? figure : null;
    }

    // A battle has the commander alone; the gallery fills the chairs beside him too.
    public void SeatOfficers(string commander, string left = null, string right = null)
    {
        var lineup = new[] { commander, left, right };
        _occupiedSeats = _admirals = 0;
        for (int index = 0; index < _thrones.Count; index++)
        {
            var actor = _thrones[index];
            int seat = System.Array.IndexOf(lineup, Starters[index]);
            bool present = seat >= 0 && seat < _thrones.Count;
            if (actor.Figure != null) actor.Figure.gameObject.SetActive(present);
            if (actor.Kit != null) actor.Kit.gameObject.SetActive(present);
            if (!present) continue;
            _occupiedSeats |= 1 << seat;
            _admirals++;
            var target = _thrones[seat];
            if (actor.Figure != null && target.FigureAnchor != null) actor.Figure.transform.SetParent(target.FigureAnchor, false);
            if (actor.Kit != null && target.KitAnchor != null) actor.Kit.SetParent(target.KitAnchor, false);
        }
    }

    // A frame at spot riding carrier, facing the given way, in the ship model's units.
    Transform Spot(string name, Transform spot, Transform carrier, Vector3 facing)
    {
        var at = Pivot(name, carrier, carrier.InverseTransformPoint(spot.position));
        at.rotation = Quaternion.LookRotation(facing);
        at.localScale = Vector3.one * (_model.transform.lossyScale.x / carrier.lossyScale.x);
        return at;
    }

    // A dog standing at spot (one of the model's attach points), facing the given way in the ship's frame; height in
    // world units. carrier: the moving part it rides on, if any.
    BlockFigure Dog(Transform spot, Vector3 facing, float height, TroopFigure kind = TroopFigure.PlainDog, Transform carrier = null) =>
        Dog(spot, facing, height, (at, h) => BlockFigure.Create(kind, at, h), carrier);

    // As above, made by make(parent, height in the parent's units).
    BlockFigure Dog(Transform spot, Vector3 facing, float height, System.Func<Transform, float, BlockFigure> make, Transform carrier = null)
    {
        var parent = carrier != null ? carrier : _root;
        return Dog(parent.InverseTransformPoint(spot.position), facing, height, make, parent);
    }

    // As above, at a point in parent's frame.
    BlockFigure Dog(Vector3 spot, Vector3 facing, float height, System.Func<Transform, float, BlockFigure> make, Transform parent)
    {
        var at = Pivot("Spot", parent, spot);
        at.localScale = Vector3.one * (_root.lossyScale.x / parent.lossyScale.x);
        var dog = make(at, height / _width);
        Vector3 world = _root.TransformDirection(facing).normalized;
        dog.Aim(world);
        dog.transform.rotation = Quaternion.LookRotation(world);
        _dogs.Add(dog);
        return dog;
    }

    // The fishing row's slots (spots Fish0-3), each with its fisher's kit built and hidden till a card seats him:
    // the fisher (Dog.BuildFisher) on his crate facing out to port, holding his rod, his bucket beside him; the line;
    // the fish he lands.
    void Angler()
    {
        for (int i = 0; i < FishSlots; i++)
        {
            var spot = Part("Fish" + i);
            if (spot == null) break;
            var s = new FishSlot { At = _root.InverseTransformPoint(spot.position), Phase = i * FisherBob };
            var f = s.Fisher = Dog(spot, Vector3.left, ModelScales.Of("Fisher"), global::Dog.Fisher);
            s.Kit = f.transform.parent;   // the spot Dog put him on
            s.Rod = Find(f.transform, "Rod");
            s.RodTip = Find(f.transform, "RodTip");
            s.Fish = Find(f.transform, "Fish");
            s.BucketAt = _root.InverseTransformPoint(Find(f.transform, "Bucket").position);
            global::Dog.SeatFisher(f);

            s.Line = Pivot("FishingLine", _root, Vector3.zero);
            for (int b = 0; b < LineBits; b++)
            {
                var bit = Line(0.003f, FishingLine);
                bit.SetParent(s.Line, false);
                s.LineBits.Add(bit);
            }
            _fishSlots.Add(s);
        }
    }

    void Fishing(float dt, float t)
    {
        foreach (var s in _fishSlots)
            if (s.On && s.Fisher != null) Fishing(s, dt, t);
    }

    // The rod bobbing a little while he waits; a catch snaps it up and lays it back. The line swings out ahead of him
    // and halfway up round the rod's tip, never back against the rail; there the fish lets go and flies over the rail
    // into his bucket while the line falls back down to the water.
    void Fishing(FishSlot s, float dt, float t)
    {
        if (s.Catch >= 0f && (s.Catch += dt) >= CatchTime + LineLag) s.Catch = -1f;
        bool catching = s.Catch >= 0f;
        float c = Mathf.Max(0f, s.Catch);
        s.Rod.localRotation = Quaternion.Euler(-(global::Dog.RodPitch + Mathf.Sin(t * 1.3f + s.Phase) * 2f + CatchLift(c)), 0f, 0f);

        Vector3 tip = _root.InverseTransformPoint(s.RodTip.position);
        Vector3 outward = tip - s.At;
        outward.y = 0f;
        outward = outward.sqrMagnitude > 1e-8f ? outward.normalized : Vector3.left;
        // The line, each point along it where the end of a line that long would have been a moment before.
        float rest = tip.y - Waterline;
        Vector3 prev = tip;
        for (int i = 0; i < s.LineBits.Count; i++)
        {
            float u = (i + 1f) / s.LineBits.Count, d = catching ? c - u * LineLag : 0f;
            float a = Swing(d) * Mathf.Deg2Rad, len = LineLength(d, rest) * u;
            Vector3 next = tip + outward * (Mathf.Sin(a) * len + LineOut * u * (1f - Mathf.Abs(Mathf.Sin(a))))
                         + Vector3.down * (Mathf.Cos(a) * len);
            Lay(s.LineBits[i], prev, next);
            prev = next;
        }
        Vector3 hook = prev;

        // Rings where the line meets the water: small and slow while he waits, a splash as the fish comes out and as
        // the line drops back in.
        bool hookWet = hook.y <= Waterline + 0.005f;
        Vector3 onWater = new Vector3(hook.x, Waterline, hook.z);
        if (hookWet != s.HookWet)
        {
            s.HookWet = hookWet;
            Splash(onWater);
        }
        if (hookWet && (s.LineRipple -= dt) <= 0f)
        {
            s.LineRipple = 1.4f;
            Ripple(onWater, 0f, 0.07f, 1.2f, 0.005f);
        }

        PlaceFish(s, c, catching, hook, outward, t, dt);
        s.HookWas = hook;
    }

    void PlaceFish(FishSlot s, float c, bool catching, Vector3 hook, Vector3 outward, float t, float dt)
    {
        bool shown = catching && c > 0.02f && c < LetGo + FlyTime + FishLand;
        s.Fish.gameObject.SetActive(shown);
        if (!shown) return;
        if (c < LetGo)
        {
            // Hanging on the line's end, nose up the line, wriggling.
            Vector3 tip = _root.InverseTransformPoint(s.RodTip.position);
            Vector3 along = hook - tip;
            along = along.sqrMagnitude > 1e-10f ? along.normalized : Vector3.down;
            Vector3 up = Mathf.Abs(along.y) < 0.99f ? Vector3.up : outward;
            s.Fish.position = _root.TransformPoint(hook);
            s.Fish.rotation = _root.rotation * Quaternion.LookRotation(along, up) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 30f) * 25f);
            return;
        }
        if (!s.FishFlying)
        {
            // Off on the line end's own way, carried on from it.
            s.FishFlying = true;
            s.FishFrom = s.HookWas;
            s.FishGo = (hook - s.HookWas) / Mathf.Max(dt, 1e-4f) * FishFling + Vector3.up * FishLift;
        }
        // A high arc into the bucket's mouth, tumbling, then a little hop as it lands before it sinks in.
        float k = Span(c, LetGo, LetGo + FlyTime), land = Span(c, LetGo + FlyTime, LetGo + FlyTime + FishLand);
        Vector3 into = s.BucketAt + Vector3.up * (0.03f + Mathf.Sin(Mathf.PI * land) * 0.012f - land * 0.02f);
        // From where it left, at the speed it left with, round into the bucket coming down.
        float k2 = k * k, k3 = k2 * k;
        Vector3 at = (2f * k3 - 3f * k2 + 1f) * s.FishFrom + (k3 - 2f * k2 + k) * FlyTime * s.FishGo
                   + (-2f * k3 + 3f * k2) * into + (k3 - k2) * FlyTime * (Vector3.down * FishDrop);
        s.Fish.position = _root.TransformPoint(at);
        s.Fish.rotation = _root.rotation * Quaternion.LookRotation(Vector3.up, -outward) * Quaternion.Euler(k * 280f, 0f, 0f);
    }

    // How much higher than at rest the rod is held, the time c into a catch; none at 0.
    internal static float CatchLift(float c) =>
        RodSnap * Ease(Span(c, 0f, SnapUp)) * (1f - Ease(Span(c, SnapDown, SnapDone)));

    static float Ease(float u) => u * u * (3f - 2f * u);

    // The line's swing out from straight down (degrees) and its length (hold widths), the time c into a catch.
    static float Swing(float c) =>
        c <= 0f || c >= CatchTime ? 0f : Peak * Ease(Span(c, 0f, SwingUp)) * (1f - Ease(Span(c, SwingDown, CatchTime)));

    static float LineLength(float c, float rest) =>
        c <= 0f || c >= CatchTime ? rest
        : Mathf.Lerp(rest, Reeled, Ease(Span(c, 0f, 0.35f)) * (1f - Ease(Span(c, SwingDown, CatchTime))));

    // A ring on the water at at (its x and z; the ship's frame), after wait seconds.
    void Splash(Vector3 at)
    {
        for (int n = 0; n < 3; n++) Ripple(at, n * 0.15f, 0.13f, 1f, 0.008f);
    }

    void Ripple(Vector3 at, float wait, float reach, float life, float width)
    {
        Ring ring = null;
        foreach (var r in _ripples) if (r.Age < 0f) { ring = r; break; }
        if (ring == null)
        {
            ring = new Ring { Root = Pivot("Ripple", _root, Vector3.zero) };
            for (int i = 0; i < RippleBits; i++)
                ring.Bits.Add(BlockFigure.Cube(ring.Root, Vector3.zero, Vector3.one, Foam, shadow: false, solo: true).transform);
            _ripples.Add(ring);
        }
        ring.Root.localPosition = new Vector3(at.x, Waterline + 0.002f, at.z);
        ring.Age = 0f;
        ring.Wait = wait;
        ring.Reach = reach;
        ring.Life = life;
        ring.Width = width;
        ring.Root.gameObject.SetActive(false);
    }

    void Ripples(float dt)
    {
        foreach (var r in _ripples)
        {
            if (r.Age < 0f) continue;
            if (r.Wait > 0f) { r.Wait -= dt; continue; }
            r.Age += dt;
            float u = r.Age / r.Life;
            if (u >= 1f) { r.Age = -1f; r.Root.gameObject.SetActive(false); continue; }
            r.Root.gameObject.SetActive(true);
            float radius = r.Reach * (0.15f + 0.85f * (1f - (1f - u) * (1f - u)));
            float width = r.Width * (1f - u);
            float length = 2f * Mathf.PI * radius / RippleBits * 1.08f;
            for (int i = 0; i < r.Bits.Count; i++)
            {
                float a = i * 2f * Mathf.PI / RippleBits;
                var bit = r.Bits[i];
                bit.localPosition = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                bit.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                bit.localScale = new Vector3(width, 0.002f, length);
            }
        }
    }

    public void Flash()
    {
        _flash = FlashTime;
        Paint(true);
        foreach (var dog in _dogs)
            if (dog != null && _model != null && _model.FlashOnly != null && dog.transform.IsChildOf(_model.FlashOnly)) dog.Flash();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        WatchFisher();
        if (_flash > 0f && (_flash -= dt) <= 0f) Paint(false);
        _ready = Mathf.MoveTowards(_ready, _target, dt / LandTime);
        if (_model != null)
        {
            Pose(Time.time);
            RunCrew(dt);
            Fishing(dt, Time.time);
            Stray(dt);
            Ripples(dt);
        }
    }

    // A hop between a and b, h high.
    static float Hop(float u, float a, float b, float h) => u <= a || u >= b ? 0f : h * 4f * (u - a) * (b - u) / ((b - a) * (b - a));

    static float Span(float u, float a, float b)
    {
        float k = Mathf.Clamp01((u - a) / (b - a));
        return k * k * (3f - 2f * k);
    }

    // Lays everything that moves for the landing's progress and the time t (pennants, sails, swaying anchors). The
    // model's parts move in its own units (ModelWidth to a hold width); the lines are laid in hold widths.
    void Pose(float t)
    {
        bool docked = _ready >= 1f && _target > 0.5f;
        if (!docked || _dockedSeats != _occupiedSeats) Works(t);
        _dockedSeats = docked ? _occupiedSeats : NotDocked;
        Sway(t);
    }

    const int NotDocked = -1;
    int _dockedSeats = NotDocked;   // the chairs up when it was last laid docked: docked with the same ones, its works stand still
    float _rampOut;

    // What the landing works: the ramp, the hatches, the chairs, the masts with all that hangs on them.
    void Works(float t)
    {
        float r = _ready;
        // Landing: the sails roll up, the rolls draw in, the yards fold; hatches open, the masts sink, the ramp
        // starts out as they go and is out a moment before they are down, then the hatches close.
        float furl = Span(r, 0f, 0.23f), gather = Span(r, 0.23f, 0.3f), fold = Span(r, 0.29f, 0.4f);
        float sink = Span(r, 0.46f, 0.89f), ramp = Span(r, 0.43f, 0.83f);
        float hatch = Span(r, 0.37f, 0.46f) * (1f - Span(r, 0.89f, 1f));
        if (_target < 0.5f)
        {
            // Putting to sea: hatches open, then the ramp draws in while the masts rise, all together.
            hatch = Span(r, 1f, 0.9f) * Span(r, 0.37f, 0.45f);
            sink = Span(r, 0.45f, 0.9f);
            ramp = Span(r, 0.5f, 0.9f);
        }
        _rampOut = ramp;

        // Let go, the plank turns down about its heel, faster and faster, and hops twice; it is drawn up evenly.
        const float DropFrom = 0.43f, DropTo = 0.83f, Falls = 0.6f;   // Falls: the share of it before it first lands
        float u = Mathf.InverseLerp(DropFrom, DropTo, r);
        float down = _target < 0.5f ? ramp : u < Falls ? u * u / (Falls * Falls) : 1f - Hop(u, Falls, 0.84f, 0.07f) - Hop(u, 0.84f, 1f, 0.015f);
        _ramp.localRotation = Quaternion.Euler((1f - down) * 90f, 0f, 0f);
        bool landed = u >= Falls && _target > 0.5f;
        if (landed && !_rampDown && _root.gameObject.activeInHierarchy && r < 1f)
            foreach (float x in new[] { -0.45f, -0.15f, 0.15f, 0.45f }) SpawnSmoke.At(_root.TransformPoint(new Vector3(x, Deck, Bow - RampLength)));
        _rampDown = landed;

        // The admirals come up once the ship is in: each hatch opens and its chair rises through it (back to sea,
        // down and shut). A chair with no admiral stays down, its hatch shut.
        float roofOpen = Span(r, 0.5f, 0.6f), rise = Span(r, 0.58f, 0.88f);
        for (int i = 0; i < _thrones.Count; i++)
        {
            float up = (_occupiedSeats & (1 << i)) != 0 ? 1f : 0f;
            foreach (var lift in new[] { _thrones[i].Chair, _thrones[i].Table })
            {
                foreach (var (hinge, e) in lift.Doors) hinge.localRotation = Quaternion.Euler(0f, 0f, e * roofOpen * up * 110f);
                lift.Hole.enabled = roofOpen * up > 0.01f;
                lift.Up.localPosition = lift.Rest + Vector3.down * (ThroneDrop * ModelWidth * (1f - rise * up));
                lift.Up.gameObject.SetActive(rise * up > 0.001f);
            }
        }

        int n = 0;
        foreach (var rig in _rigs)
        {
            rig.Y = Deck - sink * MastSink;
            // Telescoping as it sinks: the hull is shallower than a mast is tall.
            rig.Stretch = 1f - sink * (1f - MastStowed / rig.Top);
            rig.Root.localPosition = rig.Rest + Vector3.down * (sink * MastSink * ModelWidth);
            rig.Root.localScale = new Vector3(1f, rig.Stretch, 1f);
            rig.Root.gameObject.SetActive(sink < 0.999f);
            foreach (var (hinge, e) in rig.Yards) hinge.localRotation = Quaternion.Euler(0f, 0f, -e * fold * 88f);
            foreach (var s in rig.Sails)
            {
                s.localRotation = Quaternion.Euler((5f + Mathf.Sin(t * 1.7f + n++) * 3f) * (1f - furl), 0f, 0f);
                s.localScale = new Vector3(Mathf.Max(0.001f, (1f - 0.08f * furl) * (1f - gather)), 1f - 0.9f * furl, 1f + 1.5f * furl);
                s.gameObject.SetActive(gather < 0.999f);
            }
            rig.Pennant.localScale = new Vector3(1f - 0.75f * furl, 1f, 1f);
            // The shrouds run in to the rail as the sails roll up.
            Vector3 head = rig.At(0.7f);
            foreach (var (line, anchor) in rig.Shrouds) Lay(line, anchor, Vector3.Lerp(anchor, head, 1f - furl));
            rig.Hole.enabled = hatch > 0.01f;
            foreach (var (hinge, e) in rig.Doors) hinge.localRotation = Quaternion.Euler(0f, 0f, e * hatch * 110f);
        }
        foreach (var (line, from, to) in _stays)
        {
            Vector3 a = from.At(0.98f), b = to.At(0.94f);
            Lay(line, a, Vector3.Lerp(a, b, 1f - furl));
        }
    }

    // What never hangs still.
    void Sway(float t)
    {
        // The anchors drop with the ramp, swaying a little as they hang.
        for (int i = 0; i < _anchors.Count; i++)
        {
            var an = _anchors[i];
            const float OverBed = 0.12f, Hangs = 0.45f;   // its ring over the seabed; under the water, where that is not known
            float drop = _rampOut * (Deck + 0.03f - (an.Bed + OverBed ?? Waterline - Hangs));
            an.Body.localPosition = an.Rest + Vector3.down * (drop * ModelWidth);
            // Rings where it goes into the water or comes out of it.
            Vector3 at = _root.InverseTransformPoint(an.Body.position);
            bool wet = at.y < Waterline;
            while (_anchorWet.Count <= i) _anchorWet.Add(wet);
            if (wet != _anchorWet[i])
            {
                _anchorWet[i] = wet;
                for (int k = 0; k < 3; k++) Ripple(at, k * 0.18f, 0.2f, 1.3f, 0.012f);
            }
            an.Body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f + an.Hawse.x) * 3f * (1f - _rampOut * 0.7f));
            Lay(an.Chain, an.Hawse, at);
        }
        for (int i = 0; i < _pennants.Count; i++)
            _pennants[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 4f + i * 1.3f) * PennantFlap, 0f);
    }

    // A rope or chain of thickness t, in hold widths under the ship, laid between two points with Lay.
    Transform Line(float t, Color color)
    {
        var g = Pivot("Line", _root, Vector3.zero);
        BlockFigure.Cube(g, Vector3.zero, V(t, 1f, t), color);
        return g;
    }

    // Lays a line from a to b in its parent's frame; one drawn in to nothing is hidden.
    static void Lay(Transform line, Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float len = d.magnitude;
        line.localPosition = (a + b) * 0.5f;
        if (len > 1e-5f) line.localRotation = Quaternion.FromToRotation(Vector3.up, d / len);
        var piece = line.GetChild(0);
        var size = piece.localScale;
        piece.localScale = new Vector3(size.x, len, size.z);
        line.gameObject.SetActive(len > 0.003f);
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Transform Find(Transform under, string name)
    {
        foreach (var t in under.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        Debug.LogError($"[DogShip] no '{name}' under '{under.name}'.");
        return null;
    }

    Transform Pivot(string name, Transform parent, Vector3 at)
    {
        var t = new GameObject(name) { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        return t;
    }

    void Paint(bool white)
    {
        if (_model != null) _model.Flash = white ? 1f : 0f;
    }
}
