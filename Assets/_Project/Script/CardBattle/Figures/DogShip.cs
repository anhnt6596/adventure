using System.Collections.Generic;
using UnityEngine;

// The dogs' warship: their base in battle and the play button in the lobby, one model for both: the Blender model
// Resources/Models/DogShip (Tools/Blender/dog_ship.py, the design in Docs/ui-mockups/ship.html). A landing ship whose
// deck lies level with the road: a ramp as wide as the road slides straight out of its bow onto it, so the troops come
// out of the keep's black doorway, along the front of the deck and over the ramp onto the main axis without a step.
// The model brings the ship; this puts on what is alive or the player's: the admirals sprawled in their chairs on the
// keep, the rigging, the anchor chains and the flag's picture. The bow turrets' tops (Guard0-1) are left empty: slots
// for defenders built later.
//
// Landed (in battle) the sails roll up and draw in, the yards fold down, the rigging runs in, hatches open round the
// masts, the masts sink into the hull and the hatches close, while the ramp slides out and the anchors drop; put to
// sea it all plays back, the masts rising as the ramp draws in.
//
// Laid out in hold widths (the keep's square, centred on the structure) and scaled to the given width; the model is
// built at the battle's width and scaled to match, the dogs are troop-sized whatever the width. The bow is the model's
// -z, turned square to the grid toward whatever it is told to face.
public class DogShip : MonoBehaviour
{
    const float FlashTime = 0.08f;
    const float AdmiralHeight = 0.95f * 0.65f;   // shrunk with his chair (SeatSize in the model: the walled keep's shallower terrace)
    const float HelmsmanHeight = 0.68f;   // taller than the wheel
    const float FisherHeight = 0.6f;
    // The fisher's rod's pitch at rest, and how much more at the top of a catch's snap (no more than keeps its tip out
    // past the rail).
    const float RodPitch = 40f, RodSnap = 19f;
    // A catch, keyed (seconds, hold widths; timed from the catch the gallery's tuning settled on): its length; the
    // rod's snap up and back down; the line's swing out from straight down, up to Peak and back over the whole catch,
    // reeled in to Reeled meanwhile; how far behind the rod's tip its end follows (each point along it lags by its
    // share of this, so the line whips round in a wide arc); when the fish lets go, its flight into the bucket and
    // its hop there.
    const float CatchTime = 2f, SnapUp = 0.25f, SnapDown = 1.15f, SnapDone = 1.85f;
    const float Peak = 150f, SwingUp = 0.6f, SwingDown = 0.75f, Reeled = 0.2f, LineLag = 0.18f;
    const float LetGo = 0.55f, FlyTime = 0.75f, FishLand = 0.15f;
    // The fish leaves the line going the way the line's end was, this much faster, plus a lift up (hold widths/s);
    // it drops into the bucket at FishDrop.
    const float FishFling = 1.3f, FishLift = 0.35f, FishDrop = 0.5f;
    // The line at rest hangs nearly straight down, reaching the water this little way out past the rod's tip; drawn
    // in this many straight bits along its curve.
    const float LineOut = 0.015f;
    const int LineBits = 12;
    // The helmsman's run, in hold widths and seconds: his top speed on the flat, the share of it on each leg of his
    // way (the stairs and the doorway slower), how fast he speeds up and slows down, how long before he sets off.
    const float HelmRun = 0.8f, HelmAccel = 1.2f, HelmBrake = 1.8f, HelmReact = 0.25f;
    static readonly float[] HelmLegPace = { 1f, 1f, 0.55f, 1f, 0.55f, 1f, 0.6f };
    const float HelmDoorReach = 0.3f;  // the door opens as he comes this close along his way
    const float HelmDoorTime = 0.25f;
    const float HelmLookAhead = 0.08f; // he faces a point this far ahead on his way, so he turns before a corner
    const float PennantFlap = 12f;
    public const float LandTime = 2.3f;       // the whole landing (or putting to sea), sails to ramp
    const float ModelWidth = 3.6f;     // the width the model is built at, in its own units
    const float ThroneDrop = 0.5f;     // how far down the admiral's chair is stowed, in hold widths

    // The hull, in hold widths, as the model has it.
    const float Bow = -1.2f;
    const float Stern = 1.3f;
    const float Deck = 0.02f;
    public const float WaterY = -0.2f;
    const float Rail = 0.08f;
    const float RampLength = 0.6f;
    const float BowStart = -0.4f;
    const float SternStart = 0.7f;
    const float BowHalf = 0.64f;
    const float SternHalf = 0.5f;
    const float KeepTop = Deck + 0.3f;
    // How deep a mast sinks and how short it telescopes to: down there the hull, rounding in, is still wide enough at
    // the masts to hold them, and the stowed mast's top is under the deck.
    const float MastSink = 0.34f;
    const float MastStowed = 0.3f;
    const string DefaultFlag = "Flags/default";

    static readonly Color Rope = new Color(0.82f, 0.72f, 0.5f);
    static readonly Color Iron = new Color(0.24f, 0.25f, 0.28f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
    static readonly Color Cream = new Color(0.95f, 0.92f, 0.82f);
    static readonly Color Coat = new Color(0.14f, 0.2f, 0.42f);
    static readonly Color Hat = new Color(0.08f, 0.07f, 0.08f);
    static readonly Color Fur = new Color(0.86f, 0.66f, 0.42f);
    static readonly Color Belt = new Color(0.12f, 0.09f, 0.06f);
    static readonly Color Smirk = new Color(0.3f, 0.1f, 0.1f);
    static readonly Color Leather = new Color(0.4f, 0.25f, 0.12f);
    static readonly Color SailCloth = new Color(0.986f, 0.973f, 0.94f);   // the sheets' own colour, as the model has it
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
    }

    static readonly (float x, float z, float top)[] Masts =
        { (-0.74f, -0.58f, 1.1f), (0.74f, -0.58f, 1.1f), (-0.74f, 0.5f, 1.25f), (0.74f, 0.5f, 1.25f) };

    readonly List<Transform> _pennants = new List<Transform>();
    readonly List<Rig> _rigs = new List<Rig>();
    readonly List<(Transform line, Rig from, Rig to)> _stays = new List<(Transform, Rig, Rig)>();
    readonly List<Anchor> _anchors = new List<Anchor>();
    readonly List<BlockFigure> _dogs = new List<BlockFigure>();
    Transform _root, _ramp;
    Vector3 _rampRest;
    readonly List<Throne> _thrones = new List<Throne>();
    readonly List<Vector3> _helmPath = new List<Vector3>();   // in the root's frame
    BlockFigure _helmsman;
    Transform _helmSpot, _helmDoor;
    Renderer _helmHole;
    bool _atWheel;
    float _helmAt, _helmSpeed, _helmWait, _helmDoorOpen, _helmLength;
    int _admirals = 1;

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
    float _flash, _width, _ready, _target;

    public float Height { get; private set; }

    // How many admirals sit on the keep's roof in battle, 1 to 3: the first in the middle at the back, the second
    // in front of him to port, the third to starboard. Only their chairs come up.
    public int Admirals
    {
        get => _admirals;
        set => _admirals = Mathf.Clamp(value, 1, _thrones.Count);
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
            ? _fishSlots[slot].Fisher.transform.position + Vector3.up * (FisherHeight * (1f + global::Dog.FisherSeat))
            : (Vector3?)null;

    // Over the first fisher on deck, if any.
    public Vector3? FisherTop
    {
        get
        {
            for (int i = 0; i < _fishSlots.Count; i++)
                if (HasFisher(i)) return FisherTopAt(i);
            return null;
        }
    }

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
        var old = Picture(_flag[0]);
        if (old != null && old != _sailPaint && old.shader == m.shader) Destroy(old);
        foreach (var sheet in _flag) SetPicture(sheet, m);
    }

    // A cloth's picture over the sheet's own colour (where the picture is clear), lit as the rest of the ship.
    static Material ClothMaterial(Texture2D picture)
    {
        picture.wrapMode = TextureWrapMode.Clamp;
        var m = new Material(Resources.Load<Material>("Look/ClothNoShadows"));
        m.SetTexture("_BaseMap", picture);
        m.SetColor("_BaseColor", SailCloth);
        return m;
    }

    static Material Picture(Renderer sheet) => sheet.sharedMaterials.Length > 1 ? sheet.sharedMaterials[1] : null;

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
        if (_sailPaint == null) _sailPaint = ClothMaterial(Resources.Load<Texture2D>(DefaultFlag));
        return _sailPaint;
    }

    // As the battle's base: already landed, and flashing when the structure is hurt.
    public static DogShip Build(BattleStructure structure, float width, Color side, Vector3 facing)
    {
        var ship = Create(structure.transform, width, side, facing);
        ship._target = ship._ready = 1f;
        ship._helmAt = ship._helmLength;   // indoors already
        structure.Health.Damaged += _ => ship.Flash();
        return ship;
    }

    // As the battle's base on the island (BattleIsland): the island's own ship, which sails in and docks. It flashes when
    // the structure is hurt; its bow turrets' tops (Guard0-1) are manned by the base's sentries, as the keep's front
    // towers were, and are the huts defenders go up on (HutPlace); a fisher sits in each slot of the fishing row the
    // Fishing Dog card is played into (Man). Answers the structure's height.
    public float Defend(BattleStructure structure, float guardHeight)
    {
        _base = structure;
        structure.Health.Damaged += _ => Flash();
        if (_model != null)
            for (int i = 0; i < 2; i++)
            {
                var post = Part("Guard" + i);
                if (post == null) continue;
                _huts.Add(post);
                var dog = Dog(post, Vector3.back, guardHeight, TroopFigure.ThrowingDog);
                _guards.Add(dog.AsShooter());
                _guardBodies.Add(dog);
            }
        return Height;
    }

    public IShooterView[] Guards => _guards.ToArray();
    // Where each guard stands, in the same order: a guard's reach is measured from it, not from the base.
    public Transform[] GuardSpots => _guardBodies.ConvertAll(g => g.transform).ToArray();

    // Only so many posts are manned; the dogs on the others are not there at all.
    public void ManGuards(int count)
    {
        for (int i = _guardBodies.Count - 1; i >= Mathf.Max(0, count); i--)
        {
            if (_guardBodies[i] != null) _guardBodies[i].gameObject.SetActive(false);
            _guardBodies.RemoveAt(i);
            _guards.RemoveAt(i);
        }
    }

    readonly List<IShooterView> _guards = new List<IShooterView>();
    readonly List<BlockFigure> _guardBodies = new List<BlockFigure>();

    // The bow turrets' tops (Guard0-1) are the huts: a ranged troop card dragged onto one puts its troop up there as a
    // defender (BattleWorld.PostDefender). Hut i's sentry, while it is manned, stands in its middle; ManGuards drops
    // sentries from the last post back, so hut i is manned while i is under the sentries left.
    readonly List<Transform> _huts = new List<Transform>();
    public int HutCount => _huts.Count;
    public bool HutManned(int hut) => hut >= 0 && hut < _guardBodies.Count;
    public Vector3 HutTop(int hut) => _huts[hut].position;

    // Where a defender stands on a hut, hold widths across from its middle: beside the sentry on the outboard side
    // when one mans it, else either side of the middle, the outboard place first.
    const float HutBesideSentry = 0.09f;
    const float HutPlaceOff = 0.075f;

    public Vector3 HutPlace(int hut, int place)
    {
        Vector3 top = _root.InverseTransformPoint(_huts[hut].position);
        float outboard = top.x < 0f ? -1f : 1f;
        float x = HutManned(hut) ? outboard * HutBesideSentry : (place == 0 ? outboard : -outboard) * HutPlaceOff;
        return _root.TransformPoint(top + new Vector3(x, 0f, 0f));
    }

    // The fore deck, hold widths: the open deck from the perimeter wall's outer face to the bow, between the turrets,
    // short of the ramp. A troop card dragged here puts its troop down where it is dropped; the yard inside the wall
    // is not part of it.
    const float KeepFront = -0.52f;      // the perimeter wall's outer face (the keep's own front was -0.45)
    const float ForeDeckHalf = 0.4f;     // inside the turrets' platforms, which reach in to about 0.44
    const float ForeDeckBowGap = 0.08f;  // kept off the bow's rim, where the ramp starts

    public bool OnForeDeck(Vector3 world)
    {
        Vector3 p = _root.InverseTransformPoint(world);
        return Mathf.Abs(p.x) <= ForeDeckHalf && p.z <= KeepFront && p.z >= Bow + ForeDeckBowGap;
    }

    // The keep's walls, hold widths from the ship's middle: the perimeter wall's outer face in front (KeepFront) and
    // its sides' outer faces. The cats stand and strike along these. The base stands on the ship's middle.
    const float WallSide = 0.45f;
    public float WallFrontReach => -KeepFront * _width;   // world units from the ship's middle out to the wall's face
    public float WallSideReach => WallSide * _width;

    // The keep's inner door, where our troops come out, and the yard they cross to the wall's gate: hold widths.
    const float InnerDoorZ = -0.2f;
    const float InnerDoorHalf = 0.17f;
    const float GateHalf = 0.28f;        // the gate's clear width either side of the middle, open above

    // The middle of the inner door on the deck, world units, at ground height (0) as troops stand.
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

    // In the yard: between the inner door and the wall's outer face, no wider than the gate (inset by margin, world
    // units), so a troop put there walks straight out through the gate.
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
    }

    // Ends the landing or the putting to sea at once, as if it had played out: landed with the helmsman indoors, or at
    // sea with him at the wheel.
    public void Settle()
    {
        _ready = _target;
        _helmAt = _target > 0.5f ? _helmLength : 0f;
        _helmSpeed = 0f;
    }

    // The bare model under parent, for anything that only shows it (the lobby, the gallery): at sea, sails set.
    public static DogShip Create(Transform parent, float width, Color side, Vector3 facing)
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
        ship.Helm();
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
        _rampRest = _ramp.localPosition;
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
                // The model has the sheet; its picture goes on both its faces.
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

    // The flag on the stern staff: one flat cloth showing a picture, so a flag the player picks later is only another
    // picture (SetFlag).
    void Flag()
    {
        // The model has the flag's sheet; its picture goes on both its faces.
        _flag.Add(Part("Ensign").GetComponent<Renderer>());
        SetFlag(Resources.Load<Texture2D>(DefaultFlag));
    }

    // The admiral: big and stout in a navy coat with gold epaulettes and buttons over a white waistcoat, a black
    // bicorne trimmed in gold set at an angle; sprawled back in his chair, chin up, eyes half shut and smirking, one
    // leg crossed over the other, an arm out on the armrest and a spyglass held across his chest.
    // The admiral's chair is only up in battle: on a lift under a hatch in the keep's roof.
    // Something that rises out of its own hatch in the keep's roof: an admiral's chair (the admiral in it), his table.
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
            Admiral(Part("Admiral" + i), throne.Chair.Up);
        }
    }

    // The helmsman at the wheel, his hands on it; in battle he is indoors (see Helmsman).
    void Helm()
    {
        for (int i = 0; ; i++)
        {
            var p = _model.Part("Helm" + i);   // past the path's last point: not an error, so not Part()
            if (p == null) break;
            _helmPath.Add(_root.InverseTransformPoint(p.position));
        }
        if (_helmPath.Count < 2) return;
        for (int i = 0; i < _helmPath.Count - 1; i++) _helmLength += Vector3.Distance(_helmPath[i], _helmPath[i + 1]);
        _helmDoor = Part("HelmDoor");
        _helmHole = Part("HelmDoorHole").GetComponent<Renderer>();
        _helmsman = Dog(Part("Helm0"), Vector3.back, HelmsmanHeight,
            (at, h) => BlockFigure.Create(global::Dog.BuildHelmsman, at, h, "Helmsman"));
        _helmSpot = _helmsman.transform.parent;
        _helmsman.Posing = f =>
        {
            if (!_atWheel) return;
            // Both paws forward on the wheel's lower spokes.
            f.ArmL.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            f.ArmR.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        };
        _helmAt = _ready * _helmLength;
        Helmsman(0f);
    }

    // The helmsman runs from the wheel to the door and in when the ship lands, out and back up when it puts to sea:
    // off a moment after the order, speeding up and slowing down, slower on the stairs and through the doorway,
    // the door opening as he comes to it and shutting behind him. He may finish after the landing does.
    void Helmsman(float dt)
    {
        if (_helmsman == null) return;
        float goal = _target > 0.5f ? _helmLength : 0f;
        bool inside = _helmAt >= _helmLength - 1e-4f;
        float doorAt = _helmLength - Vector3.Distance(_helmPath[_helmPath.Count - 2], _helmPath[_helmPath.Count - 1]);
        bool doorWanted = (_helmAt > doorAt - HelmDoorReach && !(inside && goal >= _helmLength)) || (inside && goal <= 0f);
        _helmDoorOpen = Mathf.MoveTowards(_helmDoorOpen, doorWanted ? 1f : 0f, dt / HelmDoorTime);

        float left = goal - _helmAt;
        if (Mathf.Abs(left) < 1e-5f) { _helmSpeed = 0f; _helmWait = 0f; }
        else if ((_helmWait += dt) >= HelmReact && !(inside && _helmDoorOpen < 0.9f))
        {
            float dir = Mathf.Sign(left);
            int leg = LegAt(_helmAt + dir * 1e-4f, out _);
            float top = Mathf.Min(HelmRun * HelmLegPace[Mathf.Min(leg, HelmLegPace.Length - 1)], Mathf.Sqrt(2f * HelmBrake * Mathf.Abs(left)));
            _helmSpeed = Mathf.MoveTowards(_helmSpeed, top, (top > _helmSpeed ? HelmAccel : HelmBrake) * dt);
            _helmAt = Mathf.Clamp(_helmAt + dir * _helmSpeed * dt, 0f, _helmLength);
        }

        int at = LegAt(_helmAt, out float k);
        Vector3 a = _helmPath[at], b = _helmPath[at + 1];
        _helmSpot.localPosition = Vector3.Lerp(a, b, k);
        float moving = _helmSpeed > 1e-4f ? Mathf.Sign(goal - _helmAt) : 0f;
        Vector3 along = b - a;
        along.y = 0f;
        _helmsman.Moving = _root.TransformDirection(along.normalized * moving) * (_helmSpeed * _width);
        Vector3 ahead = PointAt(Mathf.Clamp(_helmAt + moving * HelmLookAhead, 0f, _helmLength)) - _helmSpot.localPosition;
        ahead.y = 0f;
        if (ahead.sqrMagnitude < 1e-8f) ahead = along * moving;
        _helmsman.Aim(moving != 0f && ahead.sqrMagnitude > 1e-8f ? _root.TransformDirection(ahead) : _root.TransformDirection(Vector3.back));
        _atWheel = _helmAt < 1e-4f;
        _helmSpot.gameObject.SetActive(_helmAt < _helmLength - 1e-4f);

        float door = _helmDoorOpen * _helmDoorOpen * (3f - 2f * _helmDoorOpen);
        _helmDoor.localRotation = Quaternion.Euler(0f, -door * 100f, 0f);   // hinged on its starboard side, swinging out
        _helmHole.enabled = door > 0.01f;
    }

    // The point the distance d along the helmsman's way, in the root's frame.
    Vector3 PointAt(float d)
    {
        int i = LegAt(d, out float k);
        return Vector3.Lerp(_helmPath[i], _helmPath[i + 1], k);
    }

    // Which leg of the helmsman's way the distance d along it falls on, and how far along that leg (0 to 1).
    int LegAt(float d, out float k)
    {
        for (int i = 0; i < _helmPath.Count - 1; i++)
        {
            float len = Vector3.Distance(_helmPath[i], _helmPath[i + 1]);
            if (d <= len || i == _helmPath.Count - 2)
            {
                k = len > 0f ? Mathf.Clamp01(d / len) : 1f;
                return i;
            }
            d -= len;
        }
        k = 0f;
        return 0;
    }

    void Admiral(Transform seat, Transform chair)
    {
        var a = Dog(seat, Vector3.back, AdmiralHeight, carrier: chair);
        float neck = a.Neck;
        // A hair wider than his head (0.46), so where the head sinks into the collar no sides share a plane.
        a.Box(a.Torso, V(0f, neck * 0.5f, 0f), V(0.48f, neck + 0.03f, 0.33f), Coat);
        a.Box(a.Torso, V(0f, neck * 0.5f, 0.166f), V(0.16f, neck * 0.85f, 0.01f), Cream, shadow: false);
        a.Box(a.Torso, V(0f, 0.06f, 0f), V(0.5f, 0.05f, 0.35f), Belt);
        a.Box(a.Torso, V(0f, 0.06f, 0.176f), V(0.07f, 0.05f, 0.01f), Gold, shadow: false);
        for (int i = 0; i < 3; i++)
        for (int x = -1; x <= 1; x += 2)
            a.Box(a.Torso, V(x * 0.12f, 0.13f + i * 0.07f, 0.168f), V(0.03f, 0.03f, 0.01f), Gold, shadow: false);
        foreach (var (arm, outer) in new[] { (a.ArmL, -1), (a.ArmR, 1) })
        {
            a.Box(arm, V(0f, -0.09f, 0f), V(0.13f, 0.19f, 0.15f), Coat);
            a.Box(arm, V(0f, 0.025f, 0f), V(0.18f, 0.04f, 0.2f), Gold);
            for (int i = 0; i < 3; i++) a.Box(arm, V(outer * 0.08f, -0.015f, -0.06f + i * 0.06f), V(0.015f, 0.05f, 0.02f), Gold, shadow: false);
        }
        SeatedLegs(a);
        var hat = a.Pivot("Bicorne", a.Head, V(0f, 0.4f, 0.01f), V(0f, 0f, -8f));
        a.Box(hat, Vector3.zero, V(0.62f, 0.1f, 0.16f), Hat);
        a.Box(hat, V(0f, 0.07f, 0f), V(0.44f, 0.08f, 0.13f), Hat);
        a.Box(hat, V(0f, -0.043f, 0f), V(0.64f, 0.02f, 0.17f), Gold);   // its underside just below the hat's
        a.Box(hat, V(0.12f, 0.05f, 0.082f), V(0.07f, 0.07f, 0.01f), Gold, shadow: false);   // proud of the hat's front
        for (int x = -1; x <= 1; x += 2)
            a.Box(a.Head, V(x * 0.11f, 0.235f, 0.214f), V(0.075f, 0.035f, 0.02f), Fur, shadow: false);
        a.Box(a.Head, V(0.03f, 0.05f, 0.332f), V(0.1f, 0.015f, 0.01f), Smirk, V(0f, 0f, 12f), shadow: false);
        // Through his paw (0.1 by 0.08 by 0.11 at the sleeve's end), every face clear of the paw's by 5 mm or more.
        var glass = a.Pivot("Spyglass", a.ArmL, V(0.06f, -0.22f, 0.035f));
        a.Box(glass, Vector3.zero, V(0.3f, 0.05f, 0.05f), Gold);
        a.Box(glass, V(-0.05f, 0f, 0f), V(0.09f, 0.06f, 0.06f), Leather);

        a.Posing = f =>
        {
            // Seated: hips on the seat (his legs are SeatedLegs').
            f.Body.localPosition = V(0f, -0.195f, 0f);
            f.Torso.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            f.Head.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            f.ArmL.localRotation = Quaternion.Euler(-110f, -35f, 0f);
            f.ArmR.localRotation = Quaternion.Euler(-20f, 40f, 0f);
        };
    }

    // The admiral's legs, knees bent, in place of the frame's straight ones: the left thigh along the seat and its shin
    // hanging over the seat's front edge, the right leg crossed over the left knee, its boot out past it. Built on
    // Body, the seat 0.195 above it.
    static void SeatedLegs(BlockFigure a)
    {
        Color pants = Color.gray, boot = Color.black;
        foreach (var leg in new[] { a.LegL, a.LegR })
        {
            var boxes = leg.GetComponentsInChildren<Renderer>();
            if (boxes.Length >= 2)
            {
                pants = BlockFigure.ColorOf(boxes[0].sharedMaterial);
                boot = BlockFigure.ColorOf(boxes[1].sharedMaterial);
            }
            for (int i = leg.childCount - 1; i >= 0; i--) Object.DestroyImmediate(leg.GetChild(i).gameObject);
        }
        Vector3 seat = V(0f, 0.195f, 0f);
        a.Box(a.Body, seat + V(-0.1f, 0.06f, 0.14f), V(0.13f, 0.12f, 0.28f), pants);
        a.Box(a.Body, seat + V(-0.1f, -0.08f, 0.27f), V(0.12f, 0.22f, 0.12f), pants);    // a hair inside the thigh's sides
        a.Box(a.Body, seat + V(-0.1f, -0.18f, 0.31f), V(0.14f, 0.06f, 0.18f), boot);
        a.Box(a.Body, seat + V(0.02f, 0.16f, 0.16f), V(0.13f, 0.12f, 0.3f), pants, V(7.25f, -25.22f, -3.4f));
        a.Box(a.Body, seat + V(-0.08f, 0.14f, 0.32f), V(0.13f, 0.12f, 0.2f), pants, V(0f, -70f, -20f));
        a.Box(a.Body, seat + V(-0.19f, 0.1f, 0.36f), V(0.14f, 0.16f, 0.08f), boot, V(0f, -70f, 0f));
    }

    // A dog standing at spot (one of the model's attach points), facing the given way in the ship's frame; height in
    // world units. carrier: the moving part it rides on, if any.
    BlockFigure Dog(Transform spot, Vector3 facing, float height, TroopFigure kind = TroopFigure.PlainDog, Transform carrier = null) =>
        Dog(spot, facing, height, (at, h) => BlockFigure.Create(kind, at, h), carrier);

    // As above, made by make(parent, height in the parent's units).
    BlockFigure Dog(Transform spot, Vector3 facing, float height, System.Func<Transform, float, BlockFigure> make, Transform carrier = null)
    {
        var parent = carrier != null ? carrier : _root;
        var at = Pivot("Spot", parent, parent.InverseTransformPoint(spot.position));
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
            var f = s.Fisher = Dog(spot, Vector3.left, FisherHeight,
                (at, h) => BlockFigure.Create(global::Dog.BuildFisher, at, h, "Fisher"));
            s.Kit = f.transform.parent;   // the spot Dog put him on
            var rod = s.Rod = Find(f.transform, "Rod");
            s.RodTip = Find(f.transform, "RodTip");
            s.Fish = Find(f.transform, "Fish");
            s.BucketAt = _root.InverseTransformPoint(Find(f.transform, "Bucket").position);
            f.Posing = d =>
            {
                // Sitting on his crate, both paws forward on the rod (his bent legs are Dog.BuildFisher's).
                d.Body.localPosition = V(0f, global::Dog.FisherBodyY, 0f);
                float lift = (rod.localEulerAngles.x > 180f ? 360f - rod.localEulerAngles.x : -rod.localEulerAngles.x) - RodPitch;
                d.ArmL.localRotation = d.ArmR.localRotation = Quaternion.Euler(-80f - lift * 0.6f, 0f, 0f);
            };

            s.Line = Pivot("FishingLine", _root, Vector3.zero);
            for (int b = 0; b < LineBits; b++)
            {
                var bit = Line(0.003f, FishingLine);
                bit.SetParent(s.Line, false);
                s.LineBits.Add(bit);
            }
            s.Fish.gameObject.SetActive(false);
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
        float snap = catching ? Ease(Span(c, 0f, SnapUp)) * (1f - Ease(Span(c, SnapDown, SnapDone))) : 0f;
        s.Rod.localRotation = Quaternion.Euler(-(RodPitch + Mathf.Sin(t * 1.3f + s.Phase) * 2f + RodSnap * snap), 0f, 0f);

        Vector3 tip = _root.InverseTransformPoint(s.RodTip.position);
        Vector3 outward = tip - s.At;
        outward.y = 0f;
        outward = outward.sqrMagnitude > 1e-8f ? outward.normalized : Vector3.left;
        // The line, each point along it where the end of a line that long would have been a moment before.
        float rest = tip.y - WaterY;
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
        bool hookWet = hook.y <= WaterY + 0.005f;
        Vector3 onWater = new Vector3(hook.x, WaterY, hook.z);
        if (hookWet != s.HookWet)
        {
            s.HookWet = hookWet;
            for (int n = 0; n < 3; n++) Ripple(onWater, n * 0.15f, 0.13f, 1f, 0.008f);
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

    static float Ease(float u) => u * u * (3f - 2f * u);

    // The line's swing out from straight down (degrees) and its length (hold widths), the time c into a catch.
    static float Swing(float c) =>
        c <= 0f || c >= CatchTime ? 0f : Peak * Ease(Span(c, 0f, SwingUp)) * (1f - Ease(Span(c, SwingDown, CatchTime)));

    static float LineLength(float c, float rest) =>
        c <= 0f || c >= CatchTime ? rest
        : Mathf.Lerp(rest, Reeled, Ease(Span(c, 0f, 0.35f)) * (1f - Ease(Span(c, SwingDown, CatchTime))));

    // A ring on the water at at (its x and z; the ship's frame), after wait seconds.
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
        ring.Root.localPosition = new Vector3(at.x, WaterY + 0.002f, at.z);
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
            Helmsman(dt);
            Fishing(dt, Time.time);
            Ripples(dt);
        }
    }

    static float Span(float u, float a, float b)
    {
        float k = Mathf.Clamp01((u - a) / (b - a));
        return k * k * (3f - 2f * k);
    }

    // Lays everything that moves for the landing's progress and the time t (pennants, sails, swaying anchors). The
    // model's parts move in its own units (ModelWidth to a hold width); the lines are laid in hold widths.
    void Pose(float t)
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

        _ramp.localPosition = _rampRest + Vector3.back * (RampLength * ModelWidth * ramp);

        // The admirals come up once the ship is in: each hatch opens and its chair rises through it (back to sea,
        // down and shut). A chair with no admiral stays down, its hatch shut.
        float roofOpen = Span(r, 0.5f, 0.6f), rise = Span(r, 0.58f, 0.88f);
        for (int i = 0; i < _thrones.Count; i++)
        {
            float up = i < _admirals ? 1f : 0f;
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
        // The anchors drop with the ramp, swaying a little as they hang.
        for (int i = 0; i < _anchors.Count; i++)
        {
            var an = _anchors[i];
            float drop = ramp * (Deck + 0.03f - (WaterY - 0.45f));
            an.Body.localPosition = an.Rest + Vector3.down * (drop * ModelWidth);
            // Rings where it goes into the water or comes out of it.
            Vector3 at = _root.InverseTransformPoint(an.Body.position);
            bool wet = at.y < WaterY;
            while (_anchorWet.Count <= i) _anchorWet.Add(wet);
            if (wet != _anchorWet[i])
            {
                _anchorWet[i] = wet;
                for (int k = 0; k < 3; k++) Ripple(at, k * 0.18f, 0.2f, 1.3f, 0.012f);
            }
            an.Body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f + an.Hawse.x) * 3f * (1f - ramp * 0.7f));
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
