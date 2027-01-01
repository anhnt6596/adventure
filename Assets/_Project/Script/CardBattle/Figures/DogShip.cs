using System.Collections.Generic;
using UnityEngine;

// The dogs' warship: their base in battle, the ship of the opening and of the gallery, one model for all of them: the
// Blender model Resources/Models/Ships/DogShip (Tools/Blender/dog_ship.py), made from the mockup Docs/ui-mockups/ship-tile.js.
// A landing ship whose deck lies level with the road, laid out in the battle's squares: three rows of five on the open fore
// deck, then the low dais with the admiral's chair, then the quarterdeck with the wheel, a door under it. Her plank slides
// straight out of the bow and its head drops onto the quay: it is the two rows between the deck and the bridge. The model
// brings the ship; this puts on what is alive: the admiral on his chair, the crew, the fishers, and the anchors' chains. The raised bow corners
// (Guard0-1) are left empty: slots for defenders. What moves of her in landing is in DogShip.Works.cs.
//
// Laid out in hold widths, five squares each, and scaled to the given width; the model is built at the battle's width and
// scaled to match, the dogs are troop-sized whatever the width. Her origin is the middle of the deck. The bow is the
// model's -z, turned square to the grid toward whatever it is told to face.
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
    static readonly float[] HelmLegPace = { 1f, 1f, 1f, 0.55f, 1f, 0.6f };
    // She runs faster than he does: enough to be through the door before he comes round the corner to it.
    static readonly float[] NavigatorLegPace = { 0.7f, 1.4f, 1.4f, 1.4f, 0.75f };
    // A place on her as the mockup gives it, in squares: from her middle line, over the deck, and toward the bow from the
    // quay's edge, which is a square off the bow (-1); her middle is at -5.5.
    const float Square = 0.2f;
    public static Vector3 At(float x, float y, float z) => new Vector3(x, y, -(z + 5.5f)) * Square;

    // The navigator's way: from her post, the look-out in the bow corner, off its open end and a step down to the deck,
    // along the side to the foot of the stairs and across to the door, where it joins the helmsman's last two points.
    // Whoever has her post runs it. His: back from the wheel, down the other side's stairs.
    public static readonly Vector3 LookOut = At(-3.02f, 0.25f, -1.52f);
    static readonly Vector3 DoorStep = At(0f, 0f, -7.5f), Indoors = At(0f, 0f, -8.4f);
    static readonly Vector3[] NavigatorWay = { LookOut, At(-3.03f, 0f, -2.3f), At(-3.03f, 0f, -7.32f), At(-2.65f, 0f, -7.46f), DoorStep, Indoors };
    static readonly Vector3[] HelmWay =
        { At(0f, 1.4f, -8.92f), At(0f, 1.4f, -9.55f), At(2.98f, 1.4f, -9.55f), At(2.98f, 1.4f, -9.25f), At(2.98f, 0f, -7.25f), DoorStep, Indoors };
    const float HelmDoorReach = 0.3f;  // the door opens as one comes this close along the way
    const float DoorGap = 0.2f;        // how far one is out of the door before the next comes out
    const float HelmDoorTime = 0.25f;
    const float HelmLookAhead = 0.08f; // one faces a point this far ahead on the way, so turns before a corner
    public const float LandTime = 3.1f;       // the whole landing (or putting to sea), sails to plank
    const float ModelWidth = 3.6f;     // the width the model is built at, in its own units

    // The hull, in hold widths, as the model has it.
    public const float Bow = -0.9f;
    const float Stern = 0.9f;
    public const float Deck = 0f;
    public const float WaterY = -0.2f;       // where she floats, unless told another (Waterline)
    public const float RampLength = 0.4f;    // from the bow to where the cats' rows begin: the two rows on the plank
    const float BeamHalf = 0.7f;

    static readonly Color32 Iron = new Color32(0x32, 0x46, 0x69, 0xff), Brass = new Color32(0xff, 0xbd, 0x39, 0xff);   // the chains', as her picture has them
    static readonly Color FishingLine = new Color(0.92f, 0.92f, 0.88f);

    readonly List<BlockFigure> _dogs = new List<BlockFigure>();
    Transform _root;
    readonly List<Seat> _seats = new List<Seat>();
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
    float _helmDoorOpen;
    int _admirals = 1;

    // The fishing row: the deck along the ship's port side (-x), four slots in a line along it, each facing out over the rail. A slot is
    // empty until a card is played into it; the fishing card brings its fisher's kit: his seat crate, the fisher with
    // his rod and his bucket beside him (Dog.BuildFisher), the line and the fish he lands, each catch into his own
    // bucket. Other cards may bring something else into a slot later.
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
    static readonly float[] FishRow = { -0.46f, -0.23f, 0f, 0.23f };
    const float FishSlotX = -0.56f;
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
    FigureModel _model;
    float _flash, _width, _ready, _target;

    public float Height { get; private set; }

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
            // The dais goes down through the deck with all that stands on it; the ship stays.
            var keep = Part("Keep");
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

    // The fore deck, hold widths: the three rows of squares from the bow to the foot of the dais' steps. A troop card dragged
    // here puts its troop down where it is dropped; the steps are not part of it.
    const float KeepFront = -0.25f;      // the foot of the dais' steps
    const float ForeDeckHalf = 0.5f;

    // The fore deck's middle and its size, across the ship and along it, in the world.
    public Vector3 ForeDeckAt => _root.TransformPoint(new Vector3(0f, Deck, (KeepFront + Bow) / 2f));
    public Vector2 ForeDeckSize => new Vector2(2f * ForeDeckHalf, KeepFront - Bow) * _width;

    // Over the ship, its lowered ramp too.
    public bool Aboard(Vector3 world)
    {
        Vector3 p = _root.InverseTransformPoint(world);
        return Mathf.Abs(p.x) <= BeamHalf && p.z <= Stern && p.z >= Bow - RampLength;
    }

    // The spot of the fore deck nearest to a point.
    public Vector3 NearestOnForeDeck(Vector3 world)
    {
        const float Inside = 0.01f;
        Vector3 p = _root.InverseTransformPoint(world);
        p.x = Mathf.Clamp(p.x, Inside - ForeDeckHalf, ForeDeckHalf - Inside);
        p.z = Mathf.Clamp(p.z, Bow + Inside, KeepFront - Inside);
        return _root.TransformPoint(p);
    }

    public bool OnForeDeck(Vector3 world)
    {
        Vector3 p = _root.InverseTransformPoint(world);
        return Mathf.Abs(p.x) <= ForeDeckHalf && p.z <= KeepFront && p.z >= Bow;
    }

    // The keep's walls, hold widths from the ship's middle: the foot of its steps in front (KeepFront) and its
    // sides' outer faces. The cats stand and strike along these. The base stands on the ship's middle.
    const float WallSide = 0.3f;
    public float WallFrontReach => -KeepFront * _width;   // world units from the ship's middle out to the steps' foot
    public float WallSideReach => WallSide * _width;

    // Where our troops come out: on the keep, at the head of its steps, which they run down to the deck: hold widths.
    const float InnerDoorZ = 0f;
    const float InnerDoorHalf = 0.17f;
    const float GateHalf = 0.25f;        // how far either side of the middle they keep on the steps
    const float StepsBack = -0.05f, StepsFoot = -0.25f, KeepFloor = 0.12f;   // the steps' top and foot, and the floor they come down from, over the deck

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
        new Vector3(-Aside, Deck, Bow - RampLength), new Vector3(-Aside, Deck, Bow),
        NavigatorWay[1], NavigatorWay[2]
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
        foreach (var mesh in _bent) Destroy(mesh);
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

    // The water's level, hold widths: she is as deep in it as the sea she is put on makes her.
    public float Waterline { get; set; } = WaterY;

    // The ship alone at a place that is as large as her (a hold width to its unit) and turned as she is: nobody aboard, all
    // sail set.
    public static DogShip Moor(Transform berth)
    {
        var ship = Create(berth, 1f, BattleColors.PlayerStructure, Vector3.back, manned: false);
        ship.transform.localRotation = Quaternion.identity;
        foreach (var part in ship.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = berth.gameObject.layer;
        return ship;
    }

    // Under parent, at sea, sails set. navigator: hers at the bow; false where the scene puts its own there. manned: false,
    // and there is no crew, no fisher and no admiral.
    public static DogShip Create(Transform parent, float width, Color side, Vector3 facing, bool navigator = true, bool manned = true)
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
        ship.Seats(manned);
        if (manned)
        {
            ship.Crew(navigator);
            ship.Angler();
            ship.Fishers = 0;
        }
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

    // ---------- the admiral ----------

    // The starters (Docs/art/ADMIRALS.md), seated, each with his own things on the table beside him: models made from the
    // admirals' mockup, in the ship model's units.
    static readonly string[] Starters = { "Chief", "Bang", "Frost" };
    const float SeatUp = 0.1818f / ModelWidth;   // the chair's origin over the floor it stands on

    // A chair with its table, and who sits on it: null for nobody.
    sealed class Seat
    {
        public Transform At;
        public string Who;
    }

    // An admiral aboard with what lies on his table; taken from chair to chair.
    sealed class Officers
    {
        public Transform Place;
        public AdmiralFigure Figure;
    }
    readonly Dictionary<string, Officers> _officers = new Dictionary<string, Officers>();

    // His chair stands on the dais, in the middle; the two on the deck beside it come out only for who sits there.
    void Seats(bool manned)
    {
        foreach (var (carrier, at) in new[] { (Part("Keep"), At(0f, 0.6f, -5.95f)), (_root, At(-2.9f, 0f, -5.4f)), (_root, At(2f, 0f, -5.4f)) })
        {
            var spot = Pivot("Seat", _root, at + Vector3.up * SeatUp);
            spot.localRotation = Quaternion.Euler(0f, 180f, 0f);   // he faces the bow
            spot.localScale = Vector3.one / ModelWidth;
            if (carrier != _root) spot.SetParent(carrier, true);
            AdmiralFigure.Model("AdmiralChair", spot);
            _seats.Add(new Seat { At = spot });
        }
        if (manned) foreach (string who in Starters)
        {
            var place = Pivot("Officer", _seats[0].At, Vector3.zero);
            var figure = AdmiralFigure.Create(who, place);
            _officers[who] = new Officers { Place = place, Figure = figure };
            if (figure == null) continue;
            var kit = Pivot("Kit", place, figure.Table.position);
            kit.localRotation = figure.Table.rotation;
            AdmiralFigure.Model("Admiral" + who + "Kit", kit);
        }
        Admirals = 1;
    }

    // How many sit aboard, the commander's chair first.
    public int Admirals
    {
        get => _admirals;
        set
        {
            int n = Mathf.Clamp(value, 0, Starters.Length);
            SeatOfficers(n > 0 ? Starters[0] : null, n > 1 ? Starters[1] : null, n > 2 ? Starters[2] : null);
        }
    }

    // The admiral of a name aboard, whichever chair is his; null when he is not.
    public AdmiralFigure Officer(string who) =>
        who != null && _officers.TryGetValue(who, out var officer) && officer.Figure != null && officer.Place.gameObject.activeSelf
            && officer.Figure.gameObject.activeSelf ? officer.Figure : null;

    // A battle has the commander alone, or his chair empty; the gallery fills the chairs beside him too.
    public void SeatOfficers(string commander, string left = null, string right = null)
    {
        if (_seats.Count == 0) return;
        var lineup = new[] { commander, left, right };
        _admirals = 0;
        foreach (var (who, officer) in _officers)
        {
            int seat = System.Array.IndexOf(lineup, who);
            officer.Place.gameObject.SetActive(seat >= 0);
            if (seat < 0) continue;
            _admirals++;
            officer.Place.SetParent(_seats[seat].At, false);
        }
        for (int i = 0; i < _seats.Count; i++)
        {
            _seats[i].Who = lineup[i];
            _seats[i].At.gameObject.SetActive(i == 0 || lineup[i] != null);
        }
    }

    // The helmsman at the wheel, his hands on it, and the navigator on the look-out in the bow corner; in battle they are
    // indoors (see Run).
    void Crew(bool navigator)
    {
        var way = new List<Vector3>(HelmWay);
        _helmDoor = Part("Door");
        var helmsman = Muster(way, HelmLegPace, ModelScales.Of("Helmsman"), (at, h) => BlockFigure.Create(global::Dog.BuildHelmsman, at, h, "Helmsman"));
        helmsman.Figure.Posing = f =>
        {
            // Both paws forward on the wheel's spokes, a little apart.
            const float Reach = 1.68f, Apart = 12.6f;
            f.ArmL.localScale = f.ArmR.localScale = new Vector3(1f, helmsman.Posted ? Reach : 1f, 1f);
            if (!helmsman.Posted) return;
            f.ArmL.localRotation = Quaternion.Euler(-90f, Mathf.Sign(f.ArmL.localPosition.x) * Apart, 0f);
            f.ArmR.localRotation = Quaternion.Euler(-90f, Mathf.Sign(f.ArmR.localPosition.x) * Apart, 0f);
        };
        if (navigator)
        {
            Muster(new List<Vector3>(NavigatorWay), NavigatorLegPace, ModelScales.Of(TroopFigure.AnnouncerDog), (at, h) => BlockFigure.Create(TroopFigure.AnnouncerDog, at, h));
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
        _helmDoor.localRotation = Quaternion.Euler(0f, -door * 90f, 0f);   // swinging in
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

    // A dog standing at a point in parent's frame, facing the given way in the ship's; height in world units.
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

    // The fishing row's slots, each with its fisher's kit built and hidden till a card seats him:
    // the fisher (Dog.BuildFisher) on his crate facing out to port, holding his rod, his bucket beside him; the line;
    // the fish he lands.
    void Angler()
    {
        for (int i = 0; i < FishRow.Length; i++)
        {
            var s = new FishSlot { At = new Vector3(FishSlotX, Deck, FishRow[i]), Phase = i * FisherBob };
            var f = s.Fisher = Dog(s.At, Vector3.left, ModelScales.Of("Fisher"), global::Dog.Fisher, _root);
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

    static float Span(float u, float a, float b)
    {
        float k = Mathf.Clamp01((u - a) / (b - a));
        return k * k * (3f - 2f * k);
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
