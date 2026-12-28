using System.Collections.Generic;
using UnityEngine;

// An upright animal of flat-coloured boxes, Crossy Road style, animated in code: a stride matched to its unit's
// real speed, the wind-up and blow AttackRunner drives, a white flash when hit, and a fall when it dies. Most
// stand for a troop and follow it; one with no unit (an archer on a tower) stays put and turns to whatever it
// is told to aim at.
//
// Built in body heights: the feet are at 0 and the top of the head at about 1, and the root's scale turns
// that into world units. Each species is a builder that lays its boxes on the bones (see Dog and Cat).
public class BlockFigure : MonoBehaviour, IHeavySwingView
{
    const float TurnSpeed = 720f;      // degrees a second
    const float Stride = 0.9f;         // ground one full step cycle covers, in body heights
    internal const float LegSwing = 40f;
    const float ArmSwing = 30f;
    const float Bob = 0.05f;
    const float WalkLean = 4f;

    // Arm pitch: 0 hangs down, negative swings forward and up, -180 points straight up. Spread turns both arms
    // outward about the body's upright, so arms held out in front open to the sides.
    // A club comes down overhead with the right arm, the left left to the walk.
    static readonly Pose ClubWindUp = new Pose(-190f, float.NaN, 0f, -10f);   // whatever it holds pointing back
    static readonly Pose ClubStrike = new Pose(-15f, float.NaN, 0f, 14f);
    // The harder one: drawn right back, the other arm out ahead, and the whole body thrown after it.
    static readonly Pose HeavyClubWindUp = new Pose(-215f, -75f, 0f, -22f) { Twist = 28f, Ahead = -0.08f, LegL = -24f, LegR = 20f };
    static readonly Pose HeavyClubStrike = new Pose(-5f, 40f, 0f, 30f) { Twist = -22f, Ahead = 0.14f, LegL = 24f, LegR = -30f };
    // Two fists raised high behind the head, leaning well back, then brought down together.
    static readonly Pose SlamWindUp = new Pose(-190f, -190f, 0f, -22f);
    static readonly Pose SlamStrike = new Pose(-30f, -30f, 0f, 22f);
    // Both arms out in front opened wide to the sides, then swept in to meet.
    static readonly Pose SlapWindUp = new Pose(-80f, -80f, 75f, -4f);
    static readonly Pose SlapStrike = new Pose(-80f, -80f, -30f, 8f);
    // A bat (a big bone, a stick) is carried upright at the right shoulder, drawn up over it with the body turned away
    // and the weight on the back leg, then brought down level into the foe's middle with a step in behind it.
    static readonly Pose BatRest = new Pose(-47f, float.NaN, 0f, 0f) { Out = 38f, Hand = -98f, Tilt = 10f };
    static readonly Pose BatWindUp = new Pose(-110f, -65f, 0f, -14f)
        { Out = 57f, OutL = 25f, Hand = -68f, Tilt = 11f, Twist = 12f, LegL = -24f, LegR = 16f, Ahead = -0.05f, Lift = -0.015f };
    static readonly Pose BatStrike = new Pose(-81f, 40f, 0f, 18f)
        { Out = 12f, OutL = 25f, Hand = -21f, Tilt = -25f, Twist = -3f, LegL = -36f, LegR = 34f, Ahead = 0.13f, Lift = -0.045f };
    // The bat's heavy blow: heaved up over the head in both paws while it grows as long as two of him, the body reared
    // back, held there, then slammed down flat along the ground ahead with a leap behind it.
    static readonly Pose HeavyBatWindUp = new Pose(-168f, -160f, 0f, -20f)
        { Out = 14f, OutL = 10f, Hand = -46f, LegL = -20f, LegR = 18f, Ahead = -0.07f };
    static readonly Pose HeavyBatStrike = new Pose(-52f, -48f, 0f, 34f)
        { Out = -8f, OutL = -8f, Hand = -34f, LegL = -38f, LegR = 34f, Ahead = 0.1f, Lift = -0.055f };
    const float HeavyRaise = 0.42f;    // of the wind-up: the rest of it is the pause at the top
    const float HeavyFall = 0.13f;     // and of its end, in seconds: coming down
    const float HeavyHold = 0.42f;     // the bone stays where it came down
    const float HeavySize = 2.4f;      // times its size what it holds swells to as it goes up, where SlamArea does not say
    const float HeavyHand = 0.3f;      // body heights ahead of its middle the paw comes down
    const float HeavyLeap = 0.26f, LeapTime = 0.3f;   // off the ground at the end of the pause, down again with the blow
    // A brute's fists: hung low and a little out, heaved up over the head with the body reared back, then driven into
    // the ground ahead with its whole weight over them.
    static readonly Pose PoundRest = new Pose(-8f, -8f, 0f, 0f) { Out = 7f, OutL = 7f };
    static readonly Pose PoundWindUp = new Pose(-172f, -172f, 0f, -20f)
        { Out = 36f, OutL = 36f, LegL = 12f, LegR = 12f, Ahead = -0.05f };
    static readonly Pose PoundStrike = new Pose(-62f, -62f, 0f, 36f)
        { Out = 6f, OutL = 6f, LegL = -30f, LegR = 30f, Ahead = 0.08f, Lift = -0.027f };
    // A wand held up ahead of the face, pointing at the sky, then slammed down, the spell leaving its tip.
    static readonly Pose CastRest = new Pose(float.NaN, float.NaN, 0f, 0f) { Hand = -50f };
    static readonly Pose CastWindUp = new Pose(-79f, -30f, 0f, -16f)
        { Out = 15f, OutL = 26f, Hand = -72f, Tilt = -8f, Twist = 10f, LegL = -18f, LegR = 14f, Ahead = -0.04f };
    static readonly Pose CastStrike = new Pose(-68f, 32f, 0f, 20f)
        { Out = 0f, OutL = 24f, Hand = -1f, Tilt = -13f, Twist = -2f, LegL = -30f, LegR = 28f, Ahead = 0.08f, Lift = -0.02f };
    // A headbutt: rocked back, then the whole body thrown head first at the foe, and back on its foot.
    static readonly Pose ButtWindUp = new Pose(float.NaN, float.NaN, 0f, -20f) { Ahead = -0.12f };
    static readonly Pose ButtStrike = new Pose(float.NaN, float.NaN, 0f, 42f) { Ahead = 0.02f, Lift = 0.03f };
    const float ButtTime = 0.1f, ButtHold = 0.08f, ButtRecover = 0.28f;
    const float ButtHalfDepth = 0.165f;   // of the body that tips: its lower edge is lifted clear of the ground by it
    const float ButtClear = 0.022f;       // with no feet to hide it, its base stands on the flagstones, which lie over the ground
    const float ButtHeadTuck = 1f / 3f;   // the head bent on by this share of the lean
    const float EyesOpenAt = 0.7f;        // of the way back
    const float PoundHold = 0.2f;
    const float CastHold = 0.22f;
    const float SlamTime = 0.07f;
    const float HoldTime = 0.08f;
    const float RecoverTime = 0.25f;
    const float StaleWindUp = 0.2f;    // a raised arm with no blow this long after the wind-up lowers again

    // A crossbow is held up level and kicks upward when it fires, the other arm bracing it.
    const float AimArm = -90f;
    const float BraceArm = -75f;
    const float RecoilArm = -112f;
    const float RecoilLean = -6f;
    const float RecoilTime = 0.05f;

    const float ReloadTime = 0.35f;    // a thrower's hand stays empty this long after the throw

    const float FlashTime = 0.22f;     // a hit whitens it at once, and that dies away over this long
    const float FlashWhite = 0.5f;     // how white at first: 1 hides its own colours
    const float FlameFlicker = 18f;    // a burning fuse's flame, flickers a second
    const float FuseSwell = 0.35f;     // a bomb's glowing part swells by this share as its fuse runs out
    const float FuseShake = 0.02f;     // and shakes this far, in body heights
    const int GlowSteps = 12;          // a glow's colour moves in this many steps: a material each
    const float FallTime = 0.3f;
    const float DropGravity = 9.8f;    // one held up off the ground (a flyer) drops to it as it falls
    const float LieTime = 0.5f;
    const float FadeTime = 0.4f;

    enum Swing { None, WindUp, Strike, Recover }

    // How it attacks: clubs what the right paw holds overhead, levels a crossbow and shoots, or, bare-handed,
    // slams both fists down from overhead or slaps in from both sides; with no arms, butts with its head.
    internal enum Hold { Club, Crossbow, Slam, Slap, Bat, Pound, Cast, Butt }

    // The arms, the legs and how the body stands in one frame. A NaN limb is left as the walk has it.
    struct Pose
    {
        public float R, L, Spread, Lean;
        public float Out, OutL;      // each arm swung out to its own side
        public float Hand;           // the grip's pitch against the arm, for a bat
        public float Tilt;           // and its lean out to the side, which keeps the bat clear of a big head
        public float Twist;          // the torso turned about its upright, the right shoulder back
        public float LegL, LegR;
        public float Ahead, Lift;    // the body moved off its spot, in body heights

        public Pose(float r, float l, float spread, float lean) : this()
        {
            R = r; L = l; Spread = spread; Lean = lean;
            LegL = LegR = float.NaN;
        }

        public Pose Over(Pose rest)
        {
            var p = this;
            if (float.IsNaN(R)) p.R = rest.R;
            if (float.IsNaN(L)) p.L = rest.L;
            if (float.IsNaN(LegL)) p.LegL = rest.LegL;
            if (float.IsNaN(LegR)) p.LegR = rest.LegR;
            return p;
        }

        public static Pose Lerp(Pose a, Pose b, float k) => new Pose
        {
            R = Mathf.Lerp(a.R, b.R, k), L = Mathf.Lerp(a.L, b.L, k),
            Spread = Mathf.Lerp(a.Spread, b.Spread, k), Lean = Mathf.Lerp(a.Lean, b.Lean, k),
            Out = Mathf.Lerp(a.Out, b.Out, k), OutL = Mathf.Lerp(a.OutL, b.OutL, k),
            Hand = Mathf.Lerp(a.Hand, b.Hand, k), Tilt = Mathf.Lerp(a.Tilt, b.Tilt, k), Twist = Mathf.Lerp(a.Twist, b.Twist, k),
            LegL = Mathf.Lerp(a.LegL, b.LegL, k), LegR = Mathf.Lerp(a.LegR, b.LegR, k),
            Ahead = Mathf.Lerp(a.Ahead, b.Ahead, k), Lift = Mathf.Lerp(a.Lift, b.Lift, k),
        };
    }

    static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();
    static readonly Dictionary<Color, Material> NoShadowMaterials = new Dictionary<Color, Material>();
    static readonly int FadeId = Shader.PropertyToID("_Fade"), HitId = Shader.PropertyToID("_Hit");
    static readonly int FlashId = Shader.PropertyToID("_Flash"), FlashColorId = Shader.PropertyToID("_FlashColor");
    static MaterialPropertyBlock _block;

    internal Transform Body, Torso, Head, ArmL, ArmR, LegL, LegR, Tail, Grip;
    internal float Neck;   // top of the torso, in Torso's frame: where the head goes
    internal Hold Holding;
    internal float LieLift = 0.14f;   // fallen flat on its back, how far its middle lies off the ground, in body heights
    internal Vector3 FallTurn = new Vector3(-90f, 0f, 0f);   // how it turns as it falls: onto its back
    internal Transform EyesOpen, EyesShut;   // one that shuts its eyes for its blow: either pair
    internal Transform Muzzle;   // where a shot leaves what it holds
    internal System.Action<Transform> Bolt = PlainBolt;   // the look of what its crossbow shoots, along +z in body heights

    // A model of its own put on it, to flash and fade with it.
    internal void Wear(FigureModel model) { if (model != null) _models.Add(model); }

    // Runs after the figure has posed itself each frame, so whoever owns it can hold a pose of its own over the
    // top: sitting at a winch, fanning, looking about.
    internal System.Action<BlockFigure> Posing;

    // Set by a species with ways of its own: an attack posed by hand; how it takes a jolt (a blow, a landing), told its
    // speed upward; what it does while its fuse runs (0 to 1) in place of heating up; how it goes once dead in place of
    // falling over, told the seconds since and answering whether it is gone.
    internal IPosedBlows Moves;
    internal System.Action<float> Jolt;
    internal System.Action<float> Swelling;
    internal System.Func<float, bool> Ending;
    internal System.Action<float> Settling;  // falling over as most do: what else of it goes limp, by this share of what is left each frame
    internal bool Remains;                   // its end leaves it there for good, on a square of its own
    internal float Hangs;                    // seconds one with such an end stays up before it drops
    internal float Dropped { get; private set; }   // how much of the way down it has come, 0 to 1
    // Its skill's move: plays it, calling back at each beat with which it is and out of how many; whether it is in the
    // middle of a move of its own; as it stands once it has grown, without the move, and how many times its size it is then.
    internal System.Action<System.Action<int, int>> Cast;
    internal System.Func<bool> Busy;
    internal System.Action Swollen;
    internal System.Action CallOff;   // the skill or blow it is in the middle of is broken off
    internal float BigSize = 1f;
    internal bool ThrownStraight;            // what it throws goes point first and at its own size, not tumbling and swollen
    internal System.Action<Transform> Piercing;   // the look of the one it throws through a whole file of them, along +z
    internal float PiercingSize = 1f;
    internal GaleLook Gale;                   // the wind its ordinary blow sends out, or the split its skill sends through the ground (SkillKind.Rift)
    internal System.Action<BlockFigure, System.Action> Swallow;   // in the middle of its skill: that one goes down, then the callback
    internal System.Action<Transform> Hurled;   // the look of what it throws and must fetch back, its middle the end that sticks
    internal bool Unarmed;                   // ...which is lying out there
    internal bool Primed;                    // full of mana, for one whose skill waits for a blow: a bat is big from then on
    internal bool Desperate;                 // badly hurt, and the fiercer for it
    internal System.Action Breaks;           // the shell it hides in breaks (TroopStats.shell)
    internal bool Venomous;                  // its blows poison (TroopStats.poison): what it shoots may look it
    internal bool Downed;                    // brought down, about to get up again
    internal bool Cowering;                  // a foe too near for it: it hides its head until this is off again
    internal bool Planted;                   // its shield driven into the ground: it stays behind it until this is off again
    internal float TargetOff = 1f;           // how far off the one it is fighting stands, in the world
    const float HalfBody = 0.12f;            // and about how far its front is from its middle
    internal float Walking => _walk;   // 0 standing, 1 on the move
    internal bool InPlay => _unit != null && _unit.InPlay;   // its troop in a battle being fought, not drawn up nor resting
    internal float Pace { get; private set; }   // how fast it goes, world units a second
    // The side it is built for; the player's when it belongs to none.
    internal bool ForCats => GetComponentInParent<Unit>() is Unit unit && unit.Team != Teams.Player;

    // A bomb's parts that heat up as its fuse runs out, and the flame at the fuse's end.
    internal readonly List<Renderer> Glow = new List<Renderer>();
    internal Transform Flame;

    // How fast one with no unit is being carried about by its owner (world units a second): it walks to match.
    internal Vector3 Moving;

    // Set by a species that throws what it holds: builds the flying copy under the given root, in body heights.
    internal System.Action<Transform> Thrown;
    public bool Throws => Thrown != null;
    public bool ThrowsBones { get; internal set; }
    // Set by a species with a wand: its shots are spells, cast from Muzzle.
    public bool Casts { get; internal set; }
    public float ThrowSize { get; set; } = 1f;   // what it throws, in flight, against the usual

    readonly List<Renderer> _renderers = new List<Renderer>();
    readonly List<Material> _paint = new List<Material>();
    readonly List<FigureModel> _models = new List<FigureModel>();   // its Blender models, if it has any: the boxes not in _renderers
    HoundFigure _hound;   // one on four legs moves itself; it has no bones of its own here

    Troop _unit;
    Vector3? _aim;         // facing when there is no unit to follow; none: as its parent faces, turning with it
    float _height, _seed;
    float _walk, _phase;
    Vector3 _torsoRest;
    Quaternion _tailRest;
    float _flash;
    float _reload;

    Swing _swing;
    float _swingT, _windTime;
    Pose _from;

    float _fuse = -1f, _fuseTime;
    System.Action<Vector3> _boom;
    Vector3 _fusePos;
    readonly List<Vector3> _glowRest = new List<Vector3>();

    float _falling = -1f;
    Quaternion _fallFrom;
    Vector3 _fallPos;
    float _ground;   // the height of the ground under it as it fell
    bool _fading;

    // One that follows a troop: walks when it walks, turns where it faces.
    public static BlockFigure Create(TroopFigure kind, Troop unit, float height)
    {
        var figure = Create(kind, unit.transform, height);
        figure._unit = unit;
        figure.transform.rotation = Quaternion.LookRotation(unit.FacingDir);
        return figure;
    }

    // One standing on its own under the given parent, facing the parent's forward until it is aimed.
    public static BlockFigure Create(TroopFigure kind, Transform parent, float height) =>
        Create(figure => Build(kind, figure), parent, height, kind.ToString());

    // One built by the given species builder rather than a troop kind: a one-off, a tower's crew member. model: its
    // Blender model's name (BlockBake).
    internal static BlockFigure Create(System.Action<BlockFigure> build, Transform parent, float height, string model)
    {
        var go = new GameObject("Figure") { layer = BattleVisual.Layer };
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * height;

        var figure = go.AddComponent<BlockFigure>();
        go.transform.rotation = Quaternion.LookRotation(parent.forward);
        figure._height = height;
        figure._seed = Random.value * 10f;
        BlockBake.Begin(model, go.transform, BlockBake.NoSide);
        build(figure);
        var baked = BlockBake.End();
        if (baked != null) figure._models.Add(baked);
        figure._torsoRest = figure.Torso.localPosition;
        if (figure.Tail != null) figure._tailRest = figure.Tail.localRotation;
        return figure;
    }

    static void Build(TroopFigure kind, BlockFigure figure)
    {
        switch (kind)
        {
            case TroopFigure.StickCat: Cat.BuildMelee(figure); break;
            case TroopFigure.CrossbowCat: CrossbowCat.Build(figure); break;
            case TroopFigure.BoneDog: Dog.BuildMelee(figure); break;
            case TroopFigure.ThrowingDog: Dog.BuildThrower(figure); break;
            case TroopFigure.CrossbowDog: Dog.BuildCrossbow(figure); break;
            case TroopFigure.PlainDog: Dog.BuildPlain(figure); break;
            case TroopFigure.GuardDog: Dog.BuildGuardian(figure); break;
            case TroopFigure.FatCat: Cat.BuildGuardian(figure); break;
            case TroopFigure.ArmoredCat: Cat.BuildArmoredMelee(figure); break;
            case TroopFigure.ArmoredFatCat: Cat.BuildArmoredGuardian(figure); break;
            case TroopFigure.Puppy: PuppyDog.Build(figure); break;
            case TroopFigure.BombCat: Cat.BuildBomber(figure); break;
            case TroopFigure.BombDog: Dog.BuildBomber(figure); break;
            case TroopFigure.AnnouncerDog: NavigatorDog.Build(figure); break;
            case TroopFigure.PeaDog: Dog.BuildPeaDog(figure); break;
            case TroopFigure.WizardDog: Dog.BuildWizard(figure); break;
            case TroopFigure.WizardCat: Cat.BuildWizard(figure); break;
            case TroopFigure.FlyingWizardCat: Cat.BuildBroomWizard(figure); break;
            case TroopFigure.FlyingCat: Cat.BuildFlyer(figure); break;
            case TroopFigure.PersianCat: Cat.BuildPersian(figure); break;
            case TroopFigure.MonkCat: MonkCat.Build(figure); break;
            case TroopFigure.ZitherCat: ZitherCat.Build(figure); break;
            case TroopFigure.NinjaCat: NinjaCat.Build(figure); break;
            case TroopFigure.SamuraiCat: SamuraiCat.Build(figure); break;
            case TroopFigure.RecklessCat: Cat.BuildReckless(figure); break;
            case TroopFigure.HeraldDog: HeraldDog.Build(figure); break;
            case TroopFigure.SleeperDog: SleeperDog.Build(figure); break;
            case TroopFigure.LadyDog: LadyDog.Build(figure); break;
            case TroopFigure.Hound: figure.Hound(); break;
            case TroopFigure.JellyDog: JellyDog.BuildBig(figure); break;
            case TroopFigure.JellyPup: JellyDog.BuildSmall(figure); break;
            case TroopFigure.SwordDog: SwordDog.Build(figure); break;
            case TroopFigure.SiameseCat: SiameseCat.Build(figure); break;
            case TroopFigure.BalloonCat: BalloonCat.Build(figure); break;
            case TroopFigure.ReaperDog: ReaperDog.Build(figure); break;
            case TroopFigure.ChefDog: ChefDog.Build(figure); break;
            case TroopFigure.MedicDog: MedicDog.Build(figure); break;
            case TroopFigure.BlackCat: BlackCat.Build(figure); break;
            case TroopFigure.StrawDoll: StrawDoll.Build(figure); break;
            case TroopFigure.Beaver: Beaver.Build(figure); break;
            case TroopFigure.Frog: Frog.Build(figure); break;
            case TroopFigure.ShieldSteelCat: ShieldSteelCat.Build(figure); break;
            case TroopFigure.ShieldWoodCat: ShieldWoodCat.Build(figure); break;
            case TroopFigure.DaggerDog: DaggerDog.Build(figure); break;
            case TroopFigure.PegDog: PegDog.Build(figure); break;
            case TroopFigure.MortarDog: MortarDog.Build(figure); break;
            case TroopFigure.SnackDog: SnackDog.Build(figure); break;
            case TroopFigure.MunCat: MunCat.Build(figure); break;
            case TroopFigure.AdmiralBang: AdmiralOnFoot.Build(figure, "Bang"); break;
            case TroopFigure.HagglerDog: HagglerDog.Build(figure); break;
            case TroopFigure.BarrelDog: BarrelDog.Build(figure); break;
        }
    }

    // The body every species shares: two legs, a torso, two arms and a grip in the right paw, angled forward
    // and down so that whatever it holds lands level in front at the end of a blow. The species adds the head,
    // the tail and what it carries; the head goes on Torso at (0, Neck, 0), and at stature 1 its top is at about 1.
    // Girth thins (below 1) or thickens the torso and limbs across; stature lengthens (above 1) the legs, torso
    // and arms. Neither touches the head or the feet. Paw thickens the hands alone.
    internal void Frame(Color legs, Color feet, Color torso, Color sleeves, Color paws, float girth = 1f,
                        float stature = 1f, float paw = 1f)
    {
        Body = Pivot("Body", null, Vector3.zero);
        Vector3 across = new Vector3(girth, 1f, girth);
        float hip = 0.26f * stature;
        float shin = hip - 0.04f;           // down to just inside the foot
        float sleeve = 0.18f * stature;
        Neck = 0.34f * stature;

        LegL = Pivot("LegL", Body, new Vector3(-0.1f * girth, hip, 0f));
        LegR = Pivot("LegR", Body, new Vector3(0.1f * girth, hip, 0f));
        foreach (var leg in new[] { LegL, LegR })
        {
            Box(leg, new Vector3(0f, -shin * 0.5f, 0f), Vector3.Scale(new Vector3(0.13f, shin, 0.15f), across), legs);
            Box(leg, new Vector3(0f, -hip + 0.025f, 0.02f), Vector3.Scale(new Vector3(0.14f, 0.05f, 0.18f), across), feet);
        }

        Torso = Pivot("Torso", Body, new Vector3(0f, hip, 0f));
        Box(Torso, new Vector3(0f, Neck * 0.5f, 0f), Vector3.Scale(new Vector3(0.36f, Neck, 0.26f), across), torso);

        ArmL = Pivot("ArmL", Torso, new Vector3(-0.235f * girth, Neck - 0.05f, 0f));
        ArmR = Pivot("ArmR", Torso, new Vector3(0.235f * girth, Neck - 0.05f, 0f));
        foreach (var arm in new[] { ArmL, ArmR })
        {
            Box(arm, new Vector3(0f, -sleeve * 0.5f, 0f), Vector3.Scale(new Vector3(0.11f, sleeve, 0.13f), across), sleeves);
            Box(arm, new Vector3(0f, -sleeve - 0.035f, 0f), Vector3.Scale(new Vector3(0.1f, 0.08f, 0.11f), across) * paw, paws);
        }

        Grip = Pivot("Grip", ArmR, new Vector3(0f, -sleeve - 0.04f, 0f), new Vector3(-50f, 0f, 0f));
    }

    void Hound()
    {
        Body = Torso = Pivot("Body", null, Vector3.zero);
        _hound = HoundFigure.CreateNext(Body, 1f / HoundFigure.Tall);
        _models.AddRange(_hound.Models);
        foreach (var r in _hound.Boxes) Add(r);
        FallTurn = new Vector3(0f, 0f, 90f);
        LieLift = 0.2f;
    }

    // A brute's body in the same parts: legs short, chest far broader than the hips, arms that thicken down to great
    // fists hanging by the ankles. The head goes on Torso at (0, Neck, BruteHeadAhead), sunk in front of the shoulders.
    internal const float BruteHeadAhead = 0.15f;
    internal void BruteFrame(Color fur, Color belly, Color paws, Color grooves)
    {
        const float hip = 0.2f;
        Body = Pivot("Body", null, Vector3.zero);
        Neck = 0.35f;
        LegL = Pivot("LegL", Body, new Vector3(-0.13f, hip, 0f));
        LegR = Pivot("LegR", Body, new Vector3(0.13f, hip, 0f));
        foreach (var leg in new[] { LegL, LegR })
        {
            Box(leg, new Vector3(0f, -0.075f, 0f), new Vector3(0.18f, 0.17f, 0.2f), fur);
            Box(leg, new Vector3(0f, -hip + 0.03f, 0.01f), new Vector3(0.19f, 0.06f, 0.215f), paws);
        }

        Torso = Pivot("Torso", Body, new Vector3(0f, hip, 0f));
        Box(Torso, new Vector3(0f, 0.12f, 0f), new Vector3(0.46f, 0.25f, 0.32f), fur);
        Box(Torso, new Vector3(0f, 0.325f, 0.005f), new Vector3(0.62f, 0.25f, 0.37f), fur);
        Box(Torso, new Vector3(0f, 0.1f, 0.165f), new Vector3(0.3f, 0.17f, 0.08f), belly);

        ArmL = Pivot("ArmL", Torso, new Vector3(-0.375f, 0.36f, 0.02f));
        ArmR = Pivot("ArmR", Torso, new Vector3(0.375f, 0.36f, 0.02f));
        foreach (var arm in new[] { ArmL, ArmR })
        {
            Box(arm, new Vector3(0f, -0.035f, 0f), new Vector3(0.19f, 0.23f, 0.23f), fur);
            Box(arm, new Vector3(0f, -0.23f, 0f), new Vector3(0.215f, 0.18f, 0.25f), fur);
            Box(arm, new Vector3(0f, -0.385f, 0.01f), new Vector3(0.24f, 0.15f, 0.28f), paws);
            for (int side = -1; side <= 1; side += 2)
                Box(arm, new Vector3(side * 0.042f, -0.41f, 0.151f), new Vector3(0.012f, 0.1f, 0.006f), grooves, shadow: false);
        }
        Grip = Pivot("Grip", ArmR, new Vector3(0f, -0.385f, 0f));
    }

    // The same kind dressed in armor, for those that have an armored look; any other as it is.
    public static TroopFigure ArmoredLook(TroopFigure kind) => kind switch
    {
        TroopFigure.StickCat => TroopFigure.ArmoredCat,
        TroopFigure.FatCat => TroopFigure.ArmoredFatCat,
        _ => kind,
    };

    static readonly Color Steel = new Color(0.66f, 0.7f, 0.76f);
    static readonly Color SteelDark = new Color(0.42f, 0.46f, 0.52f);

    // Steel over a built figure: the top of the head capped, a crest along it, a plate on the chest, a plate on
    // each shoulder. Head sizes as the species' head box, its top at headTop above the neck; plateFront how far
    // in front of the torso's middle its chest stands.
    internal void Armor(float girth, float plateFront, float headWidth, float headTop, float headDepth)
    {
        Box(Head, new Vector3(0f, headTop - 0.05f, 0f), new Vector3(headWidth + 0.04f, 0.14f, headDepth + 0.04f), Steel);
        Box(Head, new Vector3(0f, headTop + 0.06f, -0.02f), new Vector3(0.05f, 0.08f, headDepth * 0.8f), SteelDark);
        Box(Torso, new Vector3(0f, Neck * 0.55f, plateFront + 0.015f), new Vector3(0.3f * girth, Neck * 0.75f, 0.03f), Steel);
        foreach (var arm in new[] { ArmL, ArmR })
            Box(arm, new Vector3(0f, 0.01f, 0f), new Vector3(0.15f * girth, 0.07f, 0.18f * girth), SteelDark);
    }

    static readonly Color HatPurple = new Color(0.19f, 0.042f, 0.75f);
    static readonly Color HatBand = new Color(1f, 0.58f, 0.033f);
    static readonly Color WandWood = new Color(0.19f, 0.058f, 0.014f);
    static readonly Color WandTip = new Color(0.95f, 0.75f, 1f);

    // A tall pointed wizard's hat on the head, gold-banded with a star on the front, its tip flopping back; the
    // brim sits on the head's top, headTop above the neck.
    internal void WizardHat(float headTop)
    {
        Box(Head, new Vector3(0f, headTop + 0.02f, 0f), new Vector3(0.58f, 0.04f, 0.5f), HatPurple);
        Box(Head, new Vector3(0f, headTop + 0.06f, 0f), new Vector3(0.37f, 0.04f, 0.35f), HatBand);
        var hat = Pivot("Hat", Head, new Vector3(0f, headTop + 0.08f, 0f), new Vector3(-8f, 0f, 0f));
        Box(hat, new Vector3(0f, 0.06f, 0f), new Vector3(0.34f, 0.14f, 0.32f), HatPurple);
        Box(hat, new Vector3(0f, 0.06f, 0.161f), new Vector3(0.07f, 0.07f, 0.01f), HatBand, new Vector3(0f, 0f, 45f), shadow: false);
        var upper = Pivot("HatTop", hat, new Vector3(0f, 0.13f, 0f), new Vector3(-15f, 0f, 0f));
        Box(upper, new Vector3(0f, 0.06f, 0f), new Vector3(0.24f, 0.12f, 0.22f), HatPurple);
        Box(upper, new Vector3(0f, 0.16f, -0.02f), new Vector3(0.14f, 0.1f, 0.13f), HatPurple, new Vector3(-20f, 0f, 0f));
        Box(upper, new Vector3(0f, 0.23f, -0.06f), new Vector3(0.07f, 0.07f, 0.07f), HatPurple, new Vector3(-35f, 0f, 0f));
    }

    // A wand in the right paw, swung like a club to cast: its shots are spells from the glowing tip (Muzzle).
    internal void Wand(float length = 0.26f)
    {
        Casts = true;
        Box(Grip, new Vector3(0f, 0.01f - length * 0.5f, 0f), new Vector3(0.035f, length, 0.035f), WandWood);
        Box(Grip, new Vector3(0f, -0.01f - length, 0f), new Vector3(0.07f, 0.07f, 0.07f), WandTip, shadow: false);
        Muzzle = Pivot("Muzzle", Grip, new Vector3(0f, -0.03f - length, 0f));
    }

    // A joint the boxes hang from, placed in its parent's frame.
    internal Transform Pivot(string name, Transform parent, Vector3 at, Vector3 euler = default)
    {
        var t = new GameObject(name) { layer = gameObject.layer }.transform;
        t.SetParent(parent != null ? parent : transform, false);
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(euler);
        return t;
    }

    // One flat-coloured box of this figure, flashed with it when hit. Small details cast no shadow: it
    // would be lost in the body's own.
    internal void Box(Transform parent, Vector3 center, Vector3 size, Color color, Vector3 euler = default,
                      bool shadow = true)
    {
        Add(Cube(parent, center, size, color, euler, shadow));
    }

    // A box that heats up with the fuse (see Detonate).
    internal void GlowBox(Transform parent, Vector3 center, Vector3 size, Color color, bool shadow = true)
    {
        var r = Cube(parent, center, size, color, default, shadow, solo: true);
        Add(r);
        Glow.Add(r);
    }

    void Add(Renderer r)
    {
        if (r == null) return;   // the model brings it
        _renderers.Add(r);
        _paint.Add(r.sharedMaterial);
    }

    // One flat-coloured box on its own, lit like the figures: for things that leave a figure, a thrown bone.
    // Null when the figure being built has a Blender model, which brings the box (BlockBake). solo: built whatever
    // the model, and not part of it: a box the figure changes on its own (a fuse's glowing part). takesShadows: only
    // for the ground and static structures, walls and buildings; troops, items and effects only cast (Docs/art/RENDER.md,
    // Nhận bóng).
    internal static Renderer Cube(Transform parent, Vector3 center, Vector3 size, Color color, Vector3 euler = default,
                                  bool shadow = true, bool solo = false, bool takesShadows = false)
    {
        if (!solo && BlockBake.Skip(parent)) return null;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = size;

        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = Material(color, takesShadows);
        r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = true;
        if (!solo) BlockBake.Built(r, shadow);
        return r;
    }

    // An upright eight-sided slab of this figure, flashed with it when hit: across from side to side, high from bottom to top. One
    // solid, where boxes turned over one another would show their edges through each other. As AtlasCube, always built in code.
    internal void Octagon(Transform parent, Vector3 center, float across, float high, Color color, bool shadow = true)
    {
        var go = new GameObject("Octagon") { layer = parent.gameObject.layer };
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        go.transform.localScale = new Vector3(across, high, across);
        go.AddComponent<MeshFilter>().sharedMesh = OctagonMesh();
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = Material(color, false);
        r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        Add(r);
    }

    static Mesh _octagon;

    // One across and one high, a side to the front, each face flat.
    static Mesh OctagonMesh()
    {
        if (_octagon != null) return _octagon;
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var tris = new List<int>();
        Vector3 Corner(int i, float y) => Quaternion.Euler(0f, 22.5f + 45f * i, 0f) * new Vector3(0f, y, 0.5f / Mathf.Cos(22.5f * Mathf.Deg2Rad));
        // Corners given clockwise as seen from outside, as Unity draws them.
        void Face(Vector3 normal, params Vector3[] corners)
        {
            int first = verts.Count;
            foreach (var corner in corners) { verts.Add(corner); norms.Add(normal); }
            for (int i = 2; i < corners.Length; i++) { tris.Add(first); tris.Add(first + i - 1); tris.Add(first + i); }
        }
        var top = new Vector3[8];
        var bottom = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            top[i] = Corner(i, 0.5f);
            bottom[i] = Corner(7 - i, -0.5f);
            Face(Quaternion.Euler(0f, 45f * (i + 1), 0f) * Vector3.forward, Corner(i + 1, -0.5f), Corner(i + 1, 0.5f), Corner(i, 0.5f), Corner(i, -0.5f));
        }
        Face(Vector3.up, top);
        Face(Vector3.down, bottom);
        _octagon = new Mesh { name = "Octagon" };
        _octagon.SetVertices(verts);
        _octagon.SetNormals(norms);
        _octagon.SetTriangles(tris, 0);
        _octagon.RecalculateBounds();
        return _octagon;
    }

    // The atlas of small props and of the prints on troops' clothes (Look/PropsNoShadows, its picture
    // Art/Textures/PropsAtlas.png): 256 pixels, an 8 x 8 grid of 32-pixel cells. Each picture by name: its column and row,
    // row 0 at the top, and how many cells across and down. As Docs/ui-mockups/ship-model.js has them (AtlasCells,
    // paintPropsAtlas), which draws it. Small details that only hug a surface are painted there (Docs/art/MODELS.md).
    static readonly Dictionary<string, (int x, int y, int across, int down)> AtlasCells = new Dictionary<string, (int x, int y, int across, int down)>
    {
        { "bucketSide", (0, 0, 1, 1) }, { "bucketFront", (1, 0, 1, 1) }, { "bucketBack", (2, 0, 1, 1) }, { "bucketTop", (3, 0, 1, 1) },
        { "lidFace", (0, 1, 1, 1) }, { "lidEdge", (1, 1, 1, 1) }, { "crateSide", (2, 1, 1, 1) }, { "crateTop", (3, 1, 1, 1) },
        { "suitHips", (4, 0, 3, 1) }, { "suitPatch", (7, 0, 1, 1) }, { "suitChest", (4, 1, 2, 1) }, { "basketSide", (6, 1, 1, 1) },
        { "basketTop", (7, 1, 1, 1) }, { "auntFace", (0, 2, 1, 1) }, { "auntHair", (1, 2, 1, 1) }, { "auntFur", (2, 2, 1, 1) },
        { "auntLips", (3, 2, 1, 1) }, { "auntPale", (4, 2, 1, 1) }, { "suitSide", (5, 2, 2, 1) },
        { "pupFace", (0, 3, 2, 2) }, { "pupSide", (2, 3, 2, 2) }, { "pupTop", (4, 3, 1, 1) }, { "pupBack", (5, 3, 1, 1) },
        { "pupChest", (6, 3, 1, 1) }, { "pupFlank", (7, 3, 1, 1) }, { "pupRump", (4, 4, 1, 1) }, { "pupFur", (5, 4, 1, 1) },
        { "munFace", (0, 5, 2, 2) }, { "munSide", (2, 5, 2, 2) }, { "munChest", (4, 5, 2, 2) }, { "munVest", (6, 5, 1, 1) },
        { "munSilk", (2, 7, 1, 1) }, { "munEar", (3, 7, 1, 1) },
        { "munFur", (7, 5, 1, 1) }, { "whalerKnit", (6, 6, 1, 1) }, { "whalerWool", (7, 6, 1, 1) },
    };
    const float AtlasSize = 256f, AtlasCell = 32f;
    static Material _propsMaterial;
    static readonly Dictionary<string, Mesh> AtlasMeshes = new Dictionary<string, Mesh>();

    // Which atlas cell each face of a textured box shows; a face left null is not built (a bottom, a face against
    // the deck).
    internal struct AtlasFaces
    {
        public string px, nx, py, ny, pz, nz;
    }

    // One textured box of this figure, flashed and faded with it.
    internal void AtlasBox(Transform parent, Vector3 center, Vector3 size, AtlasFaces faces, Vector3 euler = default,
                           bool shadow = true)
    {
        Add(AtlasCube(parent, center, size, faces, euler, shadow));
    }

    // A box showing atlas cells, as the mockup's atlasPart. Always built in code, never skipped for a figure's Blender
    // model nor written to its dump (BlockBake): the dump carries flat-coloured boxes only, so no model brings it.
    internal static Renderer AtlasCube(Transform parent, Vector3 center, Vector3 size, AtlasFaces faces,
                                       Vector3 euler = default, bool shadow = true)
    {
        var go = new GameObject("AtlasBox") { layer = parent.gameObject.layer };
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        go.transform.localRotation = Quaternion.Euler(euler);   // Y, then X, then Z: the mockup's 'YXZ'
        go.transform.localScale = size;
        go.AddComponent<MeshFilter>().sharedMesh = AtlasMesh(faces);
        var r = go.AddComponent<MeshRenderer>();
        if (_propsMaterial == null) _propsMaterial = AssetService.Get<Material>("Look/PropsNoShadows");
        r.sharedMaterial = _propsMaterial;
        r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = true;   // the material takes none (NoShadows)
        return r;
    }

    // A unit box's mesh with these faces, shared by every box with the same faces. Each face's picture is laid as
    // three.js lays it on a BoxGeometry (u along the face's right as seen from outside, v up; the top's v toward -z,
    // the bottom's toward +z), inset half a texel so a cell's neighbours never bleed in.
    static Mesh AtlasMesh(AtlasFaces faces)
    {
        string[] names = { faces.px, faces.nx, faces.py, faces.ny, faces.pz, faces.nz };
        string key = string.Join("|", names);
        if (AtlasMeshes.TryGetValue(key, out var made) && made != null) return made;

        // Per face: its outward normal, the way u runs and the way v runs.
        Vector3[] normal = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        Vector3[] uDir = { Vector3.back, Vector3.forward, Vector3.right, Vector3.right, Vector3.right, Vector3.left };
        Vector3[] vDir = { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        float s = AtlasCell / AtlasSize, inset = 0.5f / AtlasSize;
        for (int f = 0; f < 6; f++)
        {
            if (string.IsNullOrEmpty(names[f]) || !AtlasCells.TryGetValue(names[f], out var cell)) continue;
            float u0 = cell.x * s, v0 = 1f - (cell.y + cell.down) * s, w = cell.across * s - 2f * inset, h = cell.down * s - 2f * inset;
            int first = verts.Count;
            for (int c = 0; c < 4; c++)
            {
                float u = c == 1 || c == 2 ? 1f : 0f, v = c >= 2 ? 1f : 0f;
                verts.Add(normal[f] * 0.5f + uDir[f] * (u - 0.5f) + vDir[f] * (v - 0.5f));
                norms.Add(normal[f]);
                uvs.Add(new Vector2(u0 + inset + u * w, v0 + inset + v * h));
            }
            // Wound so the face shows from outside (Unity: clockwise seen from the front).
            bool flip = Vector3.Dot(Vector3.Cross(verts[first + 1] - verts[first], verts[first + 2] - verts[first]), normal[f]) < 0f;
            int[] quad = flip ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 };
            foreach (int q in quad) tris.Add(first + q);
        }
        var mesh = new Mesh { name = "AtlasBox " + key };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        AtlasMeshes[key] = mesh;
        return mesh;
    }

    static readonly Color ThrowTrail = new Color(1f, 1f, 1f, 0.6f), CritTrail = new Color(1f, 0.7f, 0.1f, 0.95f);
    const float CritSize = 1.5f;   // a critical shot, in times its size; it trails gold
    const float ThrowGrow = 2f;   // what it throws swells to this many times its size in the paw, to read in flight

    // This figure as a tower's shooter: it winds up and throws what it holds itself.
    public IShooterView AsShooter() => new Shooter(this);

    sealed class Shooter : IShooterView
    {
        readonly BlockFigure _f;
        public Shooter(BlockFigure f) => _f = f;
        public void WindUp(Vector3 direction, float duration) => _f.WindUp(direction, duration);
        public void Strike(Vector3 direction) => _f.Strike(direction);
        public void Shoot(IDamageable target, float speed, float damage, object source) => _f.Throw(target, speed, damage, source);
    }

    // Lets go of what it holds toward the target; the hand is empty until it reaches for another.
    // next: where it leaps on to from there, if anywhere.
    public void Throw(IDamageable target, float speed, Blow damage, object source, System.Func<IDamageable, ThrownProp.Hop?> next = null)
    {
        // Sized in the world, so one standing inside a scaled building throws as big as a troop does.
        ThrownProp.Launch(Grip.position, target, speed, damage, source, Thrown, transform.lossyScale.y, tumble: !ThrownStraight,
            grow: (ThrownStraight ? 1f : ThrowGrow) * ThrowSize * (damage.Critical ? CritSize : 1f),
            trail: damage.Critical ? CritTrail : ThrowTrail, next: next);
        Grip.gameObject.SetActive(false);
        _reload = ReloadTime;
    }

    public void Pierce(IDamageable at, float length, float damage, int team, object source, Vector3? along = null) =>
        PiercingSpear.Launch(Grip.position, at, length, damage, team, source, Piercing, transform.lossyScale.y * PiercingSize, along);

    // Its shot, whichever it has: what it holds, thrown, a spell from its wand, or a bolt from its crossbow.
    public bool Fires => Throws || Casts || Holding == Hold.Crossbow;
    public void Fire(IDamageable target, float speed, Blow damage, object source)
    {
        if (Throws) Throw(target, speed, damage, source);
        else if (Casts) MagicOrb.Launch(Muzzle.position, target, speed, damage, source);
        else if (Holding == Hold.Crossbow)
            ThrownProp.Launch(Muzzle.position, target, speed, damage, source, Bolt, transform.lossyScale.x,
                tumble: false, grow: BoltGrow * (damage.Critical ? CritSize : 1f), trail: damage.Critical ? CritTrail : ThrowTrail);
    }

    // Its bolt as ever, but through all it meets, with a long trail.
    public void PierceShot(IDamageable at, float length, float speed, Blow damage, int team, object source, float loss, float lossMost) =>
        PiercingSpear.Launch(Muzzle.position, at, length, damage, team, source, Bolt, transform.lossyScale.x * BoltGrow * (damage.Critical ? CritSize : 1f),
            speed: speed, loss: loss, lossMost: lossMost, trail: (damage.Critical ? CritTrail : ThrowTrail, LongTrail));
    const float LongTrail = 0.4f;   // seconds

    const float BoltGrow = 2.5f;   // a bolt swells to this many times its size in the crossbow as it flies off, to read in flight
    static readonly Color BoltShaft = new Color(0.7f, 0.55f, 0.35f), BoltHead = new Color(0.45f, 0.48f, 0.52f);
    static readonly Color BoltFletch = new Color(0.95f, 0.95f, 0.92f);

    // Point along +z, in body heights: a shaft, a metal head and a cross of white flights.
    static void PlainBolt(Transform root)
    {
        Cube(root, Vector3.zero, new Vector3(0.025f, 0.025f, 0.3f), BoltShaft);
        Cube(root, new Vector3(0f, 0f, 0.16f), new Vector3(0.045f, 0.045f, 0.05f), BoltHead, shadow: false);
        Cube(root, new Vector3(0f, 0f, -0.13f), new Vector3(0.07f, 0.008f, 0.06f), BoltFletch, shadow: false);
        Cube(root, new Vector3(0f, 0f, -0.13f), new Vector3(0.008f, 0.07f, 0.06f), BoltFletch, shadow: false);
    }

    // In ice: it stops as it is, turns the ice's colour and grows shards, which melt off once it is let go.
    bool _frozen;
    IceCrust _crust;
    public bool Frozen
    {
        get => _frozen;
        set
        {
            if (_frozen == value) return;
            _frozen = value;
            if (value && _crust == null) _crust = IceCrust.On(transform, BodyBounds());
            Paint();
        }
    }

    // Its body in its own frame, what it holds left out.
    Bounds BodyBounds()
    {
        var turned = transform.rotation;
        transform.rotation = Quaternion.identity;
        Bounds? all = null;
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (Grip != null && r.transform.IsChildOf(Grip)) continue;
            if (all is Bounds b) { b.Encapsulate(r.bounds); all = b; }
            else all = r.bounds;
        }
        transform.rotation = turned;
        float scale = 1f / transform.lossyScale.y;
        return all is Bounds body ? new Bounds((body.center - transform.position) * scale, body.size * scale) : new Bounds(Vector3.up * .5f, Vector3.one);
    }

    // It died: no ice on the fallen.
    void Shatter()
    {
        _frozen = false;
        _crust?.Release();
        _crust = null;
    }

    const float HitJolt = -5f;
    public void Flash()
    {
        if (_falling >= 0f || _fuse >= 0f) return;
        _flash = FlashTime;
        Tint();
        Jolt?.Invoke(HitJolt);
    }

    // Turn to face a direction. Only one with no unit listens: a troop's figure faces where its troop faces.
    public void Aim(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > 1e-6f) _aim = direction.normalized;
    }

    public float SwingRate { get; set; } = 1f;   // times its own pace it plays its blows

    bool _heavy;      // the blow under way is a heavy one
    float _swell;     // how far what it holds has swollen for it, 0 to 1
    float _primed;    // how far of that is for being full of mana, before the blow
    const float PrimeTime = 0.35f;
    Vector3 _heldSize, _heldAt;
    Bounds _held;     // what it holds, in the grip's frame
    public void HeavyWindUp(Vector3 direction, float duration)
    {
        WindUp(direction, duration);
        _heavy = true;
    }

    Bounds Held()
    {
        Bounds? all = null;
        foreach (var r in Grip.GetComponentsInChildren<Renderer>())
        {
            var box = r.localBounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = Grip.InverseTransformPoint(r.transform.TransformPoint(
                    box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
                if (all is Bounds b) { b.Encapsulate(corner); all = b; }
                else all = new Bounds(corner, Vector3.zero);
            }
        }
        return all ?? default;
    }

    // The ground its heavy blow falls on, in the world: what it holds swells to be x wide and to end y from its middle.
    public Vector2 SlamArea { get; set; }

    // Times its own size what it holds has to be for that, with the paw so far ahead.
    Vector3 HeavyScale(float ahead)
    {
        if (SlamArea.y <= 0f) return Vector3.one * HeavySize;
        float tall = transform.lossyScale.y;
        return new Vector3(SlamArea.x / (tall * _held.size.x), Mathf.Max(1f, ((SlamArea.y - ahead) / tall + _held.max.y) / _held.size.y), HeavySize);
    }

    float PawAhead => Vector3.Dot(Grip.parent.TransformPoint(_heldAt) - transform.position, transform.forward);

    // What it holds, big for a heavy blow, or already while that is its next: it grows away from the paw, its near end staying by it, and comes down until it
    // lies on the ground.
    void Swell(float dt)
    {
        if (Holding != Hold.Bat) return;
        _primed = _heavy && _swing is Swing.Strike or Swing.Recover ? 0f : Mathf.MoveTowards(_primed, Primed ? 1f : 0f, dt / PrimeTime);
        float grown = Mathf.SmoothStep(0f, 1f, _primed), laid = 0f;
        if (_heavy)
            switch (_swing)
            {
                case Swing.WindUp:
                    grown = Mathf.Max(grown, Mathf.SmoothStep(0f, 1f, _swingT / (_windTime * HeavyRaise)));
                    laid = Mathf.Clamp01((_swingT - _windTime + HeavyFall) / HeavyFall);
                    laid *= laid;
                    break;
                case Swing.Strike: grown = laid = 1f; break;
                case Swing.Recover: grown = laid = 1f - Mathf.SmoothStep(0f, 1f, _swingT / RecoverTime); break;
            }
        if (grown == 0f && _swell == 0f) return;
        if (_swell == 0f)
        {
            (_heldSize, _heldAt) = (Grip.localScale, Grip.localPosition);
            _held = Held();
        }
        _swell = grown;
        Vector3 size = Vector3.Lerp(Vector3.one, HeavyScale(Mathf.Lerp(HeavyHand * transform.lossyScale.y, PawAhead, laid)), grown);
        float beyond = _held.max.y * (size.y - 1f);
        Grip.localScale = Vector3.Scale(_heldSize, size);
        if (laid > 0f)
        {
            float tall = transform.lossyScale.y, high = (Grip.parent.TransformPoint(_heldAt).y - transform.position.y) / tall;
            float drop = Mathf.Asin(Mathf.Clamp((high - _held.extents.z * size.z) / (beyond - _held.min.y * size.y), -1f, 1f)) * Mathf.Rad2Deg;
            Grip.rotation = Quaternion.Slerp(Grip.rotation, transform.rotation * Quaternion.Euler(drop - 90f, 0f, 0f), laid);
        }
        Grip.localPosition = _heldAt - Grip.localRotation * Vector3.up * beyond;
    }

    public void WindUp(Vector3 direction, float duration)
    {
        _heavy = false;
        Aim(direction);
        if (_hound != null) { _hound.Bite((TargetOff - HalfBody) / transform.lossyScale.y * HoundFigure.Tall); return; }
        if (Moves != null) { Moves.WindUp(duration); return; }
        if (Holding == Hold.Crossbow) return;   // already levelled: nothing to draw back
        _swing = Swing.WindUp;
        _swingT = 0f;
        _windTime = Mathf.Max(0.01f, duration);
    }

    // The blow is still playing out: the slam, the hold and the arm coming back.
    public bool InBlow => _hound != null && _hound.Biting || Busy != null && Busy() || _swing == Swing.Strike || _swing == Swing.Recover;
    // The blow has come down: the arms are at the bottom of the slam, or on their way back from it.
    public bool Landed => _swing == Swing.Strike && _swingT >= SlamTime || _swing == Swing.Recover;
    // Where the blow comes down, on the ground: under the hands, straight out in front of the body.
    public Vector3 BlowPoint
    {
        get
        {
            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
            Vector3 root = transform.position;
            Vector3 at = root + forward * Mathf.Max(0f, Vector3.Dot(Grip.position - root, forward));
            at.y = 0f;
            return at;
        }
    }

    public void Strike(Vector3 direction)
    {
        if (_hound != null || Moves != null) return;   // timed from the wind-up
        _swing = Swing.Strike;
        _swingT = 0f;
        if (Holding == Hold.Pound) BreakGround();
        else if (_heavy && Holding == Hold.Bat) Slam();
    }

    static readonly Color[] Rubble = { new Color(0.36f, 0.17f, 0.09f), new Color(0.24f, 0.1f, 0.06f), new Color(1f, 0.6f, 0.12f) };

    // Lumps of earth thrown up all round where the fists came down.
    void BreakGround()
    {
        float tall = transform.lossyScale.y;
        Vector3 at = transform.position + transform.forward * (0.5f * tall);
        var rubble = Spray.Create(0.6f, 9f);
        const int lumps = 11;
        for (int i = 0; i < lumps; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 360f * i / lumps, 0f) * Vector3.forward;
            rubble.Add(at + way * (0.24f * tall), way * Random.Range(0.7f, 1.5f) + Vector3.up * Random.Range(1.4f, 2.7f),
                Random.Range(0.07f, 0.15f) * tall, Rubble[i % Rubble.Length]);
        }
    }

    // Dust and earth driven out to both sides all along what lies there.
    static readonly Color Dust = new Color(0.86f, 0.84f, 0.78f), DustShade = new Color(0.7f, 0.67f, 0.6f);
    void Slam()
    {
        Vector3 size = HeavyScale(PawAhead);
        float tall = transform.lossyScale.y, far = (_held.max.y * (size.y - 1f) - _held.min.y * size.y) * tall, aside = _held.extents.x * size.x * tall;
        Vector3 from = Grip.parent.TransformPoint(_heldAt);
        from.y = transform.position.y;
        var dust = Spray.Create(0.55f, -1f);
        var rubble = Spray.Create(0.6f, 9f);
        const int rows = 6;
        for (int i = 0; i < rows; i++)
        for (int side = -1; side <= 1; side += 2)
        {
            float along = (i + Random.Range(0.3f, 0.9f)) / rows;
            Vector3 at = from + transform.forward * (far * along) + transform.right * (side * aside) + Vector3.up * (0.08f * tall);
            Vector3 way = transform.right * side + transform.forward * (0.5f * along);
            dust.Add(at, way * Random.Range(1f, 1.7f) + Vector3.up * Random.Range(0.2f, 0.6f), Random.Range(0.17f, 0.28f) * tall, i % 2 == 0 ? Dust : DustShade, tumble: false);
            if (i > 1) rubble.Add(at, way * Random.Range(0.6f, 1.2f) + Vector3.up * Random.Range(1.5f, 2.8f), Random.Range(0.07f, 0.13f) * tall, Rubble[i % 2]);
        }
    }

    // The unit is gone: the body leaves it, topples over backwards where it stood (dropping to the ground first if
    // it was held up off it), lies a moment and fades out.
    public void Fall()
    {
        if (_falling >= 0f) return;
        Shatter();
        _falling = 0f;
        if (_hound != null) _hound.Still = true;
        _flash = 0f;
        Paint();
        _ground = _unit != null ? _unit.transform.position.y : transform.position.y;
        if (_unit != null) transform.SetParent(_unit.transform.parent, true);
        _unit = null;
        _fallFrom = transform.rotation;
        _fallPos = transform.position;
    }

    // The unit is gone, and the figure is another's to move and to do away with.
    bool _letGo;
    internal void LetGo()
    {
        Shatter();
        _letGo = true;
        _flash = 0f;
        Paint();
        if (_unit != null) transform.SetParent(_unit.transform.parent, true);
        _unit = null;
    }

    // The unit is gone and this one is a bomb: it stays standing where it was while its glowing part heats from
    // black through orange to white, swelling and shaking, then calls boom where it stands and is gone.
    public void Detonate(float fuse, System.Action<Vector3> boom)
    {
        if (_fuse >= 0f || _falling >= 0f) return;
        Shatter();
        _fuse = 0f;
        _fuseTime = Mathf.Max(0.01f, fuse);
        _boom = boom;
        _flash = 0f;
        Paint();
        if (_unit != null) transform.SetParent(_unit.transform.parent, true);
        _unit = null;
        _fusePos = transform.position;
        foreach (var r in Glow) _glowRest.Add(r.transform.localScale);
    }

    // Black through orange to white.
    static Color Heat(float k) => k < 0.6f
        ? Color.Lerp(new Color(0.03f, 0.03f, 0.035f), new Color(1f, 0.45f, 0.1f), k / 0.6f)
        : Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.97f, 0.85f), (k - 0.6f) / 0.4f);

    void Fusing(float dt)
    {
        _fuse += dt;
        float k = Mathf.Clamp01(_fuse / _fuseTime);
        Swelling?.Invoke(k);
        if (k >= 1f)
        {
            _boom?.Invoke(_fusePos);
            Destroy(gameObject);
            return;
        }
        if (Swelling != null) return;
        var hot = Material(Heat(Mathf.Floor(k * GlowSteps) / GlowSteps), false);
        float swell = 1f + FuseSwell * k * k;
        for (int i = 0; i < Glow.Count; i++)
        {
            Glow[i].sharedMaterial = hot;
            Glow[i].transform.localScale = _glowRest[i] * swell;
        }
        transform.position = _fusePos + Random.insideUnitSphere * (FuseShake * _height * k);
    }

    // Takes up its pose at once, for a picture shot before its first frame.
    public void Settle() => LateUpdate();

    void LateUpdate()
    {
        if (_letGo) return;
        float dt = Time.deltaTime;
        if (_flash > 0f)
        {
            _flash = Mathf.Max(0f, _flash - dt);
            Tint();
        }
        if (Flame != null)
        {
            float flick = 0.75f + 0.5f * Mathf.PerlinNoise(Time.time * FlameFlicker, _seed);
            Flame.localScale = Vector3.one * (_fuse >= 0f ? flick * 1.5f : flick);
        }
        if (_fuse >= 0f) { Fusing(dt); return; }
        if (_reload > 0f && (_reload -= dt * SwingRate) <= 0f) Grip.gameObject.SetActive(true);
        if (_falling >= 0f) { Falling(dt); return; }
        if (_crust != null && !_crust.Tick(dt, _frozen) && !_frozen) Shatter();
        if (_hound != null) (_hound.Still, _hound.BiteRate) = (_frozen, SwingRate);
        if (_frozen) return;

        Vector3 facing = _unit != null ? _unit.FacingDir : _aim ?? transform.parent.forward;
        if (facing.sqrMagnitude > 1e-6f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), TurnSpeed * dt);

        Vector3 v = _unit != null ? _unit.Velocity : Moving;
        v.y = 0f;
        float speed = Pace = v.magnitude;
        if (_hound != null) { _hound.Run(speed / transform.lossyScale.y); return; }
        _walk = Mathf.MoveTowards(_walk, speed > 0.01f ? 1f : 0f, dt * 6f);
        _phase += speed / (Stride * transform.lossyScale.y) * Mathf.PI * 2f * dt;   // its size in the world: it may ride a scaled parent
        float step = Mathf.Sin(_phase) * _walk;
        float t = Time.time + _seed;

        bool crossbow = Holding == Hold.Crossbow;
        var pose = new Pose(crossbow ? AimArm : step * ArmSwing, crossbow ? BraceArm : -step * ArmSwing, 0f, 0f)
            { LegL = step * LegSwing, LegR = -step * LegSwing };
        bool bat = Holding == Hold.Bat;
        if (bat)
        {
            pose = BatRest.Over(pose);
            pose.R += step * ArmSwing * 0.3f;
        }
        else if (Holding == Hold.Cast) pose = CastRest.Over(pose);
        else if (Holding == Hold.Pound)
        {
            pose = PoundRest.Over(pose);
            pose.R += step * ArmSwing * 0.7f;
            pose.L -= step * ArmSwing * 0.7f;
        }
        SwingPose(dt, ref pose);
        float lean = pose.Lean;
        bool butt = Holding == Hold.Butt;
        // It tips from the ground up, walking too, not from a hip.
        if (butt) pose.Lift += ButtHalfDepth * Mathf.Sin(Mathf.Abs(lean + WalkLean * _walk) * Mathf.Deg2Rad) + ButtClear + 0.01f * (1f - _walk);
        if (EyesShut != null)
        {
            bool shut = _swing != Swing.None && !(_swing == Swing.Recover && _swingT >= ButtRecover * EyesOpenAt);
            EyesOpen.gameObject.SetActive(!shut);
            EyesShut.gameObject.SetActive(shut);
        }

        LegL.localRotation = Quaternion.Euler(pose.LegL, 0f, 0f);
        LegR.localRotation = Quaternion.Euler(pose.LegR, 0f, 0f);
        if (ThrowsBones) pose.Out += Mathf.Lerp(18f, 50f, (-60f - pose.R) / 130f);   // its bone swings clear of the body, and of the ears when raised
        if (Casts && Holding == Hold.Club) pose.Out += Mathf.Lerp(0f, 45f, (-60f - pose.R) / 130f);   // the wand clears the hat's brim
        ArmL.localRotation = Quaternion.Euler(pose.L, -pose.Spread, -pose.OutL);
        ArmR.localRotation = Quaternion.Euler(pose.R, pose.Spread, pose.Out);
        if (bat || Holding == Hold.Cast) Grip.localRotation = Quaternion.Euler(pose.Hand, 0f, pose.Tilt);

        float idle = 1f - _walk;
        Body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Cos(_phase)) * Bob * _walk + pose.Lift, pose.Ahead);
        Torso.localPosition = _torsoRest + Vector3.up * (Mathf.Sin(t * 2.5f) * 0.01f * idle);
        Torso.localRotation = Quaternion.Euler(lean + WalkLean * _walk, pose.Twist, 0f);
        Swell(dt);
        // The eyes stay on the foe however the body turns.
        Head.localRotation = Quaternion.Euler(Holding == Hold.Pound ? -lean * 0.75f : butt ? Mathf.Max(0f, lean) * ButtHeadTuck : 0f, -pose.Twist, Mathf.Sin(t * 1.3f) * 3f * idle);
        if (Tail != null) Tail.localRotation = _tailRest * Quaternion.Euler(0f, Mathf.Sin(t * 3f) * 25f, 0f);
        Posing?.Invoke(this);
    }

    // Overrides the arms and the torso lean while a blow plays out; leaves the walk pose alone otherwise.
    void SwingPose(float dt, ref Pose pose)
    {
        if (_swing == Swing.None) return;
        _swingT += dt * SwingRate;
        Pose rest = pose;
        Pose windUp, strike;
        switch (Holding)
        {
            case Hold.Slam: windUp = SlamWindUp; strike = SlamStrike; break;
            case Hold.Slap: windUp = SlapWindUp; strike = SlapStrike; break;
            case Hold.Bat when _heavy: windUp = HeavyBatWindUp; strike = HeavyBatStrike; break;
            case Hold.Bat: windUp = BatWindUp; strike = BatStrike; break;
            case Hold.Pound: windUp = PoundWindUp; strike = PoundStrike; break;
            case Hold.Cast: windUp = CastWindUp; strike = CastStrike; break;
            case Hold.Butt: windUp = ButtWindUp; strike = ButtStrike; break;
            case Hold.Club when _heavy: windUp = HeavyClubWindUp; strike = HeavyClubStrike; break;
            default: windUp = ClubWindUp; strike = ClubStrike; break;
        }
        windUp = windUp.Over(rest);
        strike = strike.Over(rest);

        switch (_swing)
        {
            // These come down over the wind-up's last moment, so they land just as the blow counts.
            case Swing.WindUp when LandsOnTime:
            {
                float fall = Holding == Hold.Butt ? ButtTime : _heavy ? HeavyFall : SlamTime;
                float up = Mathf.Max(0.01f, _windTime - fall), down = Mathf.Clamp01((_swingT - up) / fall);
                pose = down > 0f ? Pose.Lerp(windUp, strike, down * down)
                    : Pose.Lerp(rest, windUp, Mathf.SmoothStep(0f, 1f, _swingT / (up * (_heavy ? HeavyRaise : 0.8f))));
                if (_heavy) pose.Lift += HeavyLeap * Mathf.Sin(Mathf.PI * Mathf.Clamp01((_swingT - _windTime + LeapTime) / LeapTime));
                if (_swingT > _windTime + StaleWindUp) Recover(strike);
                return;
            }
            case Swing.WindUp:
            {
                pose = Pose.Lerp(rest, windUp, Mathf.SmoothStep(0f, 1f, _swingT / (_heavy ? _windTime * HeavyRaise : _windTime)));
                // The blow never came: its target went before it landed.
                if (_swingT > _windTime + StaleWindUp) Recover(windUp);
                return;
            }
            case Swing.Strike when Holding == Hold.Crossbow:
            {
                float k = Mathf.Clamp01(_swingT / RecoilTime);
                pose = Pose.Lerp(rest, new Pose(RecoilArm, rest.L, 0f, RecoilLean).Over(rest), k);
                if (k >= 1f) Recover(pose);
                return;
            }
            case Swing.Strike:
            {
                if (_swingT < SlamTime && !LandsOnTime)
                {
                    pose = Pose.Lerp(windUp, strike, _swingT / SlamTime);
                    return;
                }
                pose = strike;
                if (_swingT >= (_heavy ? HeavyHold : Holding == Hold.Pound ? PoundHold : Holding == Hold.Cast ? CastHold : Holding == Hold.Butt ? ButtHold : SlamTime + HoldTime)) Recover(strike);
                return;
            }
            case Swing.Recover:
            {
                float back = Holding == Hold.Butt ? ButtRecover : RecoverTime;
                pose = Pose.Lerp(_from, rest, Mathf.SmoothStep(0f, 1f, _swingT / back));
                if (_swingT >= back) _swing = Swing.None;
                return;
            }
        }
    }

    bool LandsOnTime => Holding == Hold.Bat || Holding == Hold.Pound || Holding == Hold.Cast || Holding == Hold.Butt;

    void Recover(Pose from)
    {
        _swing = Swing.Recover;
        _swingT = 0f;
        _from = from;
    }

    void Falling(float dt)
    {
        _falling += dt;
        float height = _fallPos.y - _ground, dropping = Mathf.Max(0f, _falling - Hangs);
        float drop = Mathf.Min(height, 0.5f * DropGravity * dropping * dropping);
        Dropped = dropping <= 0f ? 0f : height > 0f ? drop / height : 1f;
        if (Ending != null)
        {
            transform.position = _fallPos - Vector3.up * Mathf.Max(0f, drop);
            if (Ending(_falling)) Destroy(gameObject);
            return;
        }
        float k = Mathf.Clamp01(_falling / FallTime);
        k *= k;   // gathers speed as it goes over
        transform.rotation = _fallFrom * Quaternion.Euler(FallTurn * k);
        // Caught in the middle of a step or a blow, it still ends stretched out flat.
        foreach (var joint in new[] { Torso, Head, ArmL, ArmR, LegL, LegR })
            if (joint != null) joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.identity, k);
        Body.localPosition = Vector3.Lerp(Body.localPosition, Vector3.zero, k);
        Settling?.Invoke(k);
        // Lying down, half the body's depth would be under the ground: lift it as it tips.
        transform.position = _fallPos + Vector3.up * (LieLift * _height * k - Mathf.Max(0f, drop));

        float gone = (_falling - FallTime - LieTime) / FadeTime;
        if (gone <= 0f) return;
        if (!_fading) StartFade();
        if (gone >= 1f) { Destroy(gameObject); return; }

        Fade = 1f - gone;
    }

    // 1 solid, 0 gone.
    public float Fade
    {
        set
        {
            _faded = value;
            foreach (var model in _models) model.Fade = value;
            Tint();
        }
    }

    float _faded = 1f;

    void StartFade() => _fading = true;

    // In its own colours, or the ice's.
    void Paint()
    {
        for (int i = 0; i < _renderers.Count; i++)
            if (_renderers[i] != null) _renderers[i].sharedMaterial = _frozen ? Material(IceCrust.Ice, false) : _paint[i];
        Tint();
    }

    // A colour cast over all of it while something lasts on it (poison), share 0 for none; ice goes over it.
    internal void Stain(Color color, float share)
    {
        if (_stain == color && _stainShare == share) return;
        (_stain, _stainShare) = (color, share);
        Tint();
    }

    Color _stain = Color.white;
    float _stainShare;

    // One part of it fading on its own (pieces it sheds), 1 solid, 0 gone; the whole figure's fade goes over it.
    internal void FadePart(Transform part, float fade)
    {
        foreach (var r in _renderers)
            if (r != null && r.transform.IsChildOf(part))
            {
                if (fade >= 1f) _partFade.Remove(r);
                else _partFade[r] = fade;
            }
        Tint();
    }

    readonly Dictionary<Renderer, float> _partFade = new Dictionary<Renderer, float>();

    // How far it has faded, how white the last hit still leaves it, and what colour is cast over it.
    void Tint()
    {
        float white = FlashWhite * _flash / FlashTime;
        foreach (var model in _models)
        {
            model.FlashColor = _frozen ? IceCrust.Ice : _stain;
            model.Flash = _frozen ? 1f : _stainShare;
            model.Hit = white;
        }
        float stain = _frozen ? 0f : _stainShare;
        if (_block == null) _block = new MaterialPropertyBlock();
        _block.SetFloat(HitId, white);
        _block.SetFloat(FlashId, stain);
        _block.SetColor(FlashColorId, _stain);
        foreach (var r in _renderers)
        {
            if (r == null) continue;
            float fade = _partFade.TryGetValue(r, out float part) ? _faded * part : _faded;
            _block.SetFloat(FadeId, fade);
            r.SetPropertyBlock(white > 0f || fade < 1f || stain > 0f ? _block : null);
        }
    }

    // The colour a box material was made for.
    internal static Color ColorOf(Material material)
    {
        foreach (var pair in Materials)
            if (pair.Value == material) return pair.Key;
        foreach (var pair in NoShadowMaterials)
            if (pair.Value == material) return pair.Key;
        return Color.magenta;
    }

    // The box material of a colour, on Look/Block, or on Look/BlockNoShadows for one that takes no shadows; a colour with
    // alpha is seen through, on Look/BlockClear.
    internal static Material Material(Color color, bool takesShadows)
    {
        var made = takesShadows ? Materials : NoShadowMaterials;
        if (made.TryGetValue(color, out var m) && m != null) return m;
        m = new Material(AssetService.Get<Material>(color.a < 1f ? "Look/BlockClear" : takesShadows ? "Look/Block" : "Look/BlockNoShadows"));
        m.SetColor("_BaseColor", color);
        made[color] = m;
        return m;
    }
}
