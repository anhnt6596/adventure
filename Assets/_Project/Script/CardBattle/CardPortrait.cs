using System.Collections.Generic;
using UnityEngine;

// A card's picture, shot from a model: built alone far below the world, lit as in battle, and rendered once into a
// texture the menus and the hand bar show. A troop card shows its troop whole. A structure card shows its most
// telling part close up, seen as the battle camera sees it (the archer hut's lookout and its crossbow dogs, one
// corner of the gold mine with its miner), since a whole building reads as nothing on a card. A card with nothing
// on the field of its own shows an emblem (CardEmblem).
public static class CardPortrait
{
    const int Size = 256;
    const float Height = 1f;                                  // a figure's height while it sits for the shot
    const float FigureYaw = 210f;                             // three-quarters to the camera, the way a card shows its unit
    const float FigureRise = 5.5f;                            // degrees the camera looks down on a figure
    const float BattleYaw = 45f;                              // turns a structure to stand as the battle camera sees it
    const float BattleRise = 25f;
    const float Fov = 30f;
    static readonly Vector3 Studio = new Vector3(0f, -500f, 0f);   // out of sight of the battle camera
    static readonly Dictionary<string, Texture2D> Shots = new Dictionary<string, Texture2D>();

    // Tower definitions by id, for a tower card to know which tower it shows; set by whoever holds the config.
    public static System.Func<string, TowerDef> Towers { get; set; }

    // Pictures exported from the gallery (Export portraits) live here, under Resources, by these names. One that is
    // there is used as it is; one that is not is shot at run time, as before there were any.
    public const string BakedFolder = "CardPortraits";
    public static string CardFile(CardDef card) => "card_" + Safe(card.id);
    public static string FigureFile(TroopFigure figure) => "figure_" + figure;
    public static string ItemFile(string id) => "item_" + Safe(id);

    public static Texture2D For(CardDef card)
    {
        if (card == null) return null;
        if (Shots.TryGetValue(card.id, out var shot) && shot != null) return shot;
        shot = Baked(CardFile(card)) ?? Fresh(card);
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

    public static Texture2D FreshItem(string id)
    {
        var setup = string.IsNullOrEmpty(id) ? null : Item(id);
        return setup == null ? null : Shot(setup.Value);
    }

    static Texture2D Baked(string file) => Resources.Load<Texture2D>(BakedFolder + "/" + file);

    static string Safe(string id)
    {
        var chars = (id ?? "").ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '-' && chars[i] != '_') chars[i] = '_';
        return new string(chars);
    }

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
        shot = Baked(FigureFile(figure)) ?? FreshFigure(figure);
        Shots[key] = shot;
        return shot;
    }

    // A gear item's icon, by its id; null for an id with no model.
    public static Texture2D ItemIcon(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        string key = "item:" + id;
        if (Shots.TryGetValue(key, out var shot) && shot != null) return shot;
        shot = Baked(ItemFile(id)) ?? FreshItem(id);
        if (shot == null) return null;
        Shots[key] = shot;
        return shot;
    }

    // A gear item's model built under parent, for the gallery; false for an id with no model.
    public static bool BuildItem(string id, Transform parent, out Bounds bounds)
    {
        var setup = Item(id);
        bounds = default;
        if (setup == null) return false;
        bounds = setup.Value.Set(parent);
        return true;
    }

    static Setup? Item(string id)
    {
        var build = ItemModel.For(id);
        if (build == null) return null;
        return new Setup(s => { build(s); return All(s); }, 0f, 15f, 1.05f);
    }

    static Setup? Stage(CardDef card)
    {
        Color side = BattleColors.PlayerStructure;
        switch (card.kind)
        {
            case CardKind.Troop:
                return card.troop.playerFigure == TroopFigure.Capsule ? (Setup?)null : Figure(card.troop.playerFigure);
            case CardKind.Shooter:
                return Figure(TroopFigure.PeaDog);
            case CardKind.Tower:
                var def = Towers?.Invoke(card.tower);
                if (def == null) return null;
                switch (def.stats.kind)
                {
                    case TowerKind.Mortar:
                        return new Setup(s => Part(MortarPit.Build(Stand(s), 0.5f, side).transform, "Top"), BattleYaw, BattleRise);
                    case TowerKind.Gatling:
                        return new Setup(s => Part(GatlingPost.Build(Stand(s), 0.5f, side, 0.5f).transform, "Turn"),
                            BattleYaw, BattleRise);
                    default:
                        return new Setup(s => Dogs(ArcherHut.Build(Stand(s), 0.5f, side).transform), BattleYaw, BattleRise, 1.4f);
                }
            case CardKind.Guard:
                // The base's sentry behind its parapet.
                return new Setup(s =>
                {
                    BlockFigure.Create(TroopFigure.ThrowingDog, Turned(s, 180f), Height);
                    CardEmblem.Parapet(s, side);
                    return All(s);
                }, 20f, 12f);
            case CardKind.Roller:
                return new Setup(s =>
                {
                    SpikeWheel.Launch(s.position, Vector3.forward, 0f, card.roller, Teams.Player, s);
                    // Launch puts it on the ground; back into the studio, out of the battle's sight.
                    foreach (Transform t in s) t.position = s.position;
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
            case CardKind.Passive:
                return Passive(card, side);
            default:
                return null;
        }
    }

    // A passive card's picture, by what it does.
    static Setup? Passive(CardDef card, Color side)
    {
        if (card.startMine)
            // One corner of the mine: the miner at the rock's right, and the face he works.
            return new Setup(s =>
            {
                var mine = GoldMine.Build(Stand(s), 1f, side).transform;
                var frame = Of(Find(mine, "Spot"));
                frame.Encapsulate(Find(mine, "Face").position);
                return frame;
            }, BattleYaw, BattleRise, 1.3f);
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

    static Setup Figure(TroopFigure kind) =>
        new Setup(s => { BlockFigure.Create(kind, s, Height); return All(s); }, FigureYaw, FigureRise);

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

    static Bounds All(Transform t) => Of(t);
    static Bounds Part(Transform root, string name) => Of(Find(root, name) ?? root);

    // The dogs on a structure, with room round them for what they stand at.
    static Bounds Dogs(Transform root)
    {
        var figures = root.GetComponentsInChildren<BlockFigure>();
        if (figures.Length == 0) return Of(root);
        var b = Of(figures[0].transform);
        foreach (var f in figures) b.Encapsulate(Of(f.transform));
        return b;
    }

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
