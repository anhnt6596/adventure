using System.Collections.Generic;
using UnityEngine;

// A card's picture, shot from a model: built alone far below the world, lit as every model in the UI is
// (StudioLight), and rendered once into a
// texture the menus and the hand bar show. A troop card shows its troop whole, every figure drawn at one size. A structure card shows its most
// telling part close up, seen as the battle camera sees it (a camp's kennel), since a whole building reads as nothing on a card. A card with nothing
// on the field of its own shows an emblem (CardEmblem).
public static class CardPortrait
{
    const int Size = 256;
    const float Height = 1f;                                  // a figure's height while it sits for the shot
    const float FigureYaw = 210f;                             // three-quarters to the camera, the way a card shows its unit
    const float FigureRise = 5.5f;                            // degrees the camera looks down on a figure
    const float ModelRise = 22f;                              // and on any model turned round in the UI, at least
    const float BattleYaw = 45f;                              // turns a structure to stand as the battle camera sees it
    const float BattleRise = 25f;
    const float Fov = 30f;
    // What a picture of any figure takes in, from its feet: the tallest hat and the widest arms, its body in the middle.
    static readonly Bounds FigureFrame = new Bounds(new Vector3(0f, .57f, 0f), new Vector3(1.1f, 1.5f, 1.1f));
    // What the view of a live one takes in, in the battle's units, each at its standard scale (ModelScales): the biggest
    // troop (the barrel dog) fills it. An admiral, with his staff or parasol, has a bigger one.
    static readonly Bounds LifeFrame = new Bounds(new Vector3(0f, .3f, 0f), new Vector3(.5f, .7f, .5f)),
        AdmiralFrame = new Bounds(new Vector3(0f, .513f, 0f), new Vector3(.855f, 1.102f, .855f));
    const float ShownRod = .5f, LiveRod = .42f;               // the fisher's rod, cut short to stay in the picture, and in the live view
    const float FisherYaw = 235f;                             // more from the side: his rod reaches ahead of him
    static readonly Vector3 Studio = new Vector3(0f, -500f, 0f);   // out of sight of the battle camera
    static readonly Dictionary<string, Texture2D> Shots = new Dictionary<string, Texture2D>();

    // Each picture is named by the id of what it shows. A card's drawn art comes first, then its picture exported from the
    // gallery (Export portraits), then one shot at run time.
    const string ArtFolder = "CardArt", CharacterArtFolder = "SpeakerArt";
    public const string CardFolder = "CardPortraits", FigureFolder = "FigurePortraits";

    public static Texture2D Art(string cardId) => Baked(ArtFolder, cardId);
    // The drawn art of who has no card: a story character by its speaker id, one of the cats by its figure. Null when not drawn yet.
    public static Texture2D CharacterArt(string id) => Baked(CharacterArtFolder, id);
    public static Texture2D Art(TroopFigure figure) => CharacterArt(figure.ToString());
    public static bool HasIllustration(CardDef card) => card != null && Art(card.id) != null;

    public static Texture2D For(CardDef card)
    {
        if (card == null) return null;
        if (Shots.TryGetValue(card.id, out var shot) && shot != null) return shot;
        shot = Art(card.id) ?? Baked(CardFolder, card.id) ?? Fresh(card);
        if (shot != null) Shots[card.id] = shot;
        return shot;
    }

    // A card's picture shot now from its model, never the exported one: what the export writes.
    public static Texture2D Fresh(CardDef card)
    {
        var setup = card != null ? Stage(card) : null;
        return setup == null ? null : Shot(setup.Value);
    }

    public static Texture2D FreshFigure(TroopFigure figure) => Shot(Figure(figure));

    static Texture2D Baked(string folder, string id) => AssetService.Get<Texture2D>(folder + "/" + id);

    // What a card's portrait shows, built under parent for whatever else shows it (the model gallery); false when it
    // has none.
    public static bool Build(CardDef card, Transform parent, out Bounds bounds)
    {
        var setup = card != null ? Stage(card) : null;
        bounds = default;
        if (setup == null) return false;
        bounds = setup.Value.Set(parent);
        return true;
    }

    // A card's model as it is shown live and turned round (ModelView): an admiral himself on his feet or a troop, each as
    // big as in battle against the others; any other card what its picture is shot from. yaw and rise: how it first stands and how far above level it is seen from.
    public static bool BuildModel(CardDef card, Transform parent, out Bounds bounds, out float yaw, out float rise)
    {
        yaw = FigureYaw;
        rise = ModelRise;
        bounds = default;
        if (card.kind == CardKind.Admiral)
        {
            string who = AdmiralFigure.NameOf(card.id);
            if (who == null) return false;
            var admiral = AdmiralFigure.Create(who, parent);
            if (admiral == null) return false;
            admiral.StandHere();
            bounds = Framed(parent, AdmiralFrame);
            return true;
        }
        if (card.kind is CardKind.Troop or CardKind.Haggler && card.troop.playerFigure != TroopFigure.Capsule)
        {
            BlockFigure.Create(card.troop.playerFigure, parent, ModelScales.Of(card.troop.playerFigure));
            bounds = Framed(parent, LifeFrame);
            return true;
        }
        if (card.kind == CardKind.Fishing)
        {
            yaw = FisherYaw;
            Fisher(parent, ModelScales.Of("Fisher"), LiveRod);
            bounds = Framed(parent, LifeFrame);
            return true;
        }
        if (Stage(card) is not Setup setup) return false;
        (yaw, rise) = (setup.Yaw, Mathf.Max(ModelRise, setup.Rise));
        bounds = setup.Set(parent);
        return true;
    }

    // How a picture is made: what is built on the stage (answering the part to frame), the stage's turn, how far
    // above level the camera looks down, and the room left round the part.
    readonly struct Setup
    {
        public readonly System.Func<Transform, Bounds> Set;
        public readonly float Yaw, Rise, Margin;
        public Setup(System.Func<Transform, Bounds> set, float yaw, float rise, float margin = 1.15f)
        {
            Set = set;
            Yaw = yaw;
            Rise = rise;
            Margin = margin;
        }
    }

    // A figure's picture on its own, for whatever shows a character (a tutorial's speaker).
    public static Texture2D Of(TroopFigure figure)
    {
        string key = "figure:" + figure;
        if (Shots.TryGetValue(key, out var shot) && shot != null) return shot;
        shot = Baked(FigureFolder, figure.ToString()) ?? FreshFigure(figure);
        Shots[key] = shot;
        return shot;
    }

    // As above for a character that is no troop, built by build: turned by yaw, seen from rise degrees above level.
    public static Texture2D Of(string name, System.Action<Transform> build, float yaw = FigureYaw, float rise = FigureRise, float margin = 1.15f)
    {
        string key = "character:" + name;
        if (Shots.TryGetValue(key, out var shot) && shot != null) return shot;
        return Shots[key] = Shot(new Setup(s => { build(s); return All(s); }, yaw, rise, margin));
    }

    static Setup? Stage(CardDef card)
    {
        Color side = BattleColors.PlayerStructure;
        switch (card.kind)
        {
            case CardKind.Troop:
            case CardKind.Hounds:
            case CardKind.Haggler:
                return card.troop.playerFigure == TroopFigure.Capsule ? (Setup?)null : Figure(card.troop.playerFigure);
            case CardKind.Shooter:
                return Figure(TroopFigure.PeaDog);
            case CardKind.Roller:
                return new Setup(s =>
                {
                    SpikeWheel.Launch(s.position, Vector3.forward, 0f, card.roller, Teams.Player, s);
                    // Launch puts it on the ground; back into the studio, out of the battle's sight.
                    foreach (Transform t in s) t.position = s.position;
                    foreach (var wheel in s.GetComponentsInChildren<SpikeWheel>()) wheel.enabled = false;
                    return All(s);
                }, 30f, 15f);
            case CardKind.Wind:
                return new Setup(s => { CardEmblem.Gust(s); return All(s); }, 0f, 0f);
            case CardKind.Barrier:
                return new Setup(s =>
                {
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var piece = Turned(s, 0f);
                        piece.localPosition = new Vector3(i * 0.4f, 0f, 0f);
                        Palisade.Build(piece, Vector3.right, Vector3.back, 0.8f, 0.7f);
                    }
                    return All(s);
                }, 25f, 15f);
            case CardKind.Artillery:
                return new Setup(s => { CardEmblem.Shell(s); return All(s); }, 0f, 25f);
            case CardKind.DragonPalm:
                return new Setup(s => { AdmiralFigure.Model("DragonHead", Turned(s, 180f)); return All(s); }, 25f, 15f);
            case CardKind.IceRain:
                return new Setup(s => { AdmiralFigure.Model("AdmiralFrostProp", s); return All(s); }, 25f, 15f);
            case CardKind.Wheel:
                return new Setup(s => { CardEmblem.LuckyWheel(s); return All(s); }, 20f, 12f);
            case CardKind.Fishing:
                return new Setup(s => { Fisher(s, Height); return Framed(s, FigureFrame); }, FisherYaw, FigureRise);
            case CardKind.Passive:
                return Passive(card, side);
            case CardKind.Admiral:
                return Stage(card.AsSkill());   // its skill's picture until admirals have their own
            default:
                return null;
        }
    }

    // A passive card's picture, by what it does.
    static Setup? Passive(CardDef card, Color side)
    {
        if (!string.IsNullOrEmpty(card.baseCamp))
            return new Setup(s => Part(Kennel.Build(Stand(s), 1f, s.position, 1.5f, side).transform, "House"),
                BattleYaw, BattleRise);
        if (card.startGold > 0) return new Setup(s => { CardEmblem.Coins(s); return All(s); }, 15f, 20f);
        if (card.giantBone > 0f) return new Setup(s => { CardEmblem.GiantBone(s); return All(s); }, 0f, 0f);
        if (card.treasureEvery > 0f)
            return new Setup(s =>
            {
                GoldChest.Build(Stand(s), 1f);
                CardEmblem.FallingCoins(s, 0.6f);
                return All(s);
            }, BattleYaw, 15f);
        if (card.poison > 0f) return new Setup(s => { CardEmblem.PoisonBolt(s); return All(s); }, 0f, 0f);
        if (card.armorUp > 0f) return new Setup(s => { CardEmblem.Helmet(s); return All(s); }, 20f, 8f);
        if (!string.IsNullOrEmpty(card.garrison))
            // The troops the base calls out, coming through its gate.
            return new Setup(s =>
            {
                CardEmblem.Gate(s);
                for (int i = -1; i <= 1; i += 2)
                {
                    var spot = Turned(s, 180f + i * 15f);
                    spot.localPosition = new Vector3(i * 0.22f, 0f, -0.15f);
                    BlockFigure.Create(TroopFigure.BoneDog, spot, Height * 0.8f);
                }
                return All(s);
            }, 15f, 8f);
        return null;
    }

    static void Fisher(Transform parent, float height, float rod = ShownRod) => Dog.SeatFisher(Dog.Fisher(parent, height), rod);

    static Setup Figure(TroopFigure kind) =>
        new Setup(s => { BlockFigure.Create(kind, s, Height).Settle(); return Framed(s, FigureFrame); }, FigureYaw, FigureRise);

    // Builds the model on a stage in the studio turned by yaw, frames the part set answers and shoots it from rise
    // degrees above level, margin leaving room round the part.
    static Texture2D Shot(Setup setup)
    {
        var stage = new GameObject("PortraitStudio") { layer = BattleVisual.Layer }.transform;
        stage.position = Studio;
        stage.rotation = Quaternion.Euler(0f, setup.Yaw, 0f);
        var bounds = setup.Set(stage);

        float fit = Mathf.Max(bounds.extents.y, Mathf.Max(bounds.extents.x, bounds.extents.z)) * setup.Margin;
        float distance = fit / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
        float rise = setup.Rise * Mathf.Deg2Rad;
        var cam = new GameObject("PortraitCamera").AddComponent<Camera>();
        cam.transform.position = bounds.center + new Vector3(0f, Mathf.Sin(rise), -Mathf.Cos(rise)) * distance;
        cam.transform.LookAt(bounds.center);
        cam.fieldOfView = Fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = distance * 3f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.cullingMask = 1 << BattleVisual.Layer;
        cam.enabled = false;
        cam.gameObject.AddComponent<StudioLight>();

        var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();

        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var shot = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "CardPortrait" };
        shot.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        shot.Apply();
        RenderTexture.active = previous;

        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        // Gone now, not at the frame's end: the next card shot in the same frame would have this model in its picture.
        Object.DestroyImmediate(cam.gameObject);
        Object.DestroyImmediate(stage.gameObject);
        return shot;
    }

    // A structure to build a body on, with nothing of a battle about it.
    static BattleStructure Stand(Transform stage) => BattleStructure.Stand(stage);

    static Transform Turned(Transform stage, float yaw)
    {
        var t = new GameObject("Spot") { layer = stage.gameObject.layer }.transform;
        t.SetParent(stage, false);
        t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return t;
    }

    static Bounds Framed(Transform stage, Bounds frame) => new Bounds(stage.position + frame.center, frame.size);
    static Bounds All(Transform t) => Of(t);
    static Bounds Part(Transform root, string name) => Of(Find(root, name) ?? root);

    static Bounds Of(Transform t)
    {
        var renderers = t.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(t.position, Vector3.one * 0.5f);
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    static Transform Find(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            var found = Find(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
