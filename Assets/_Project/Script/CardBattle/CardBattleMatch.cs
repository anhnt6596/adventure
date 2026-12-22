using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

public enum MatchState { Lobby, Preparing, Starting, Playing, Won, Lost }

// One card-battle match: loads the map, runs mana and the hand, turns clicks into deployments, and decides
// the result when a base falls.
public class CardBattleMatch : IStartable, ITickable
{
    const float PanSpeed = 12f;
    const float PanThreshold = 12f;   // screen pixels a press must travel before it pans instead of tapping
    const float ZoomStep = 1.15f;     // distance factor per scroll notch
    const float GlideDamping = 5f;    // how fast a released drag slows down, per second
    const float GlideSampling = 0.4f; // weight of the newest frame in the release velocity

    readonly CardBattleConfig _config;
    readonly IObjectResolver _resolver;
    readonly CameraRig _camera;

    Transform _root;
    Transform _pivot;
    Bounds _bounds;
    bool _fieldPress;
    Vector2 _pressScreen;
    Vector3 _grab;   // the ground point the current press took hold of
    Vector3 _glide;  // pivot velocity carried past the release of a drag
    public bool Panning { get; private set; }
    GameObject _preview;
    readonly System.Collections.Generic.Dictionary<CardKind, GameObject> _ghosts =
        new System.Collections.Generic.Dictionary<CardKind, GameObject>();
    Camera _view;

    readonly SettingsService _settings;

    public MatchEconomy Economy { get; private set; }
    public Hand Hand { get; private set; }
    public CardCollection Collection { get; }
    public BattleWorld World { get; private set; }
    public MatchState State { get; private set; } = MatchState.Lobby;
    public int Selected { get; private set; } = -1;

    // Set by the HUD so a click on a card is not also read as a click on the ground.
    public Func<Vector2, bool> IsOverUi { get; set; }

    [Inject]
    public CardBattleMatch(CardBattleConfig config, IObjectResolver resolver, CameraRig camera, CardCollection collection,
        SettingsService settings)
    {
        _settings = settings;
        _config = config;
        _resolver = resolver;
        _camera = camera;
        Collection = collection;
        Economy = new MatchEconomy(config.startGold);
    }

    // The match waits in the lobby (the home screen) until the player takes the chosen deck into battle.
    public void Start() { }

    // The level being played, by index into the config's levels; and whether winning it opened the next.
    public int LevelIndex { get; private set; } = -1;
    // The level being played: a stage level, or the practice match (Training, LevelIndex -1).
    public LevelDef Level { get; private set; }
    public bool Training { get; private set; }
    public bool UnlockedNext { get; private set; }
    public string GrantedCard { get; private set; }   // the card the win just gave, if any
    public ChestDef GrantedChest { get; private set; }   // the chest the win just gave, if any
    // The level's own first-win prizes the win just gave, with the card each card prize gave.
    public System.Collections.Generic.List<(Prize prize, string card)> FirstWinPrizes { get; } =
        new System.Collections.Generic.List<(Prize, string)>();
    public int DogCoinsWon { get; private set; }
    public int StarsWon { get; private set; }   // the stars a win earned, 0 for a loss
    public readonly System.Collections.Generic.List<string> ItemsWon = new System.Collections.Generic.List<string>();
    public int GemsWon { get; private set; }
    public int XpWon { get; private set; }
    public int PlayerLevelsGained { get; private set; }
    // The prizes the player levels just gained gave, with the card each card prize gave.
    public System.Collections.Generic.List<(Prize prize, string card)> LevelRewards { get; } =
        new System.Collections.Generic.List<(Prize, string)>();

    // A level's own cards when it names them, else the deck from the collection.
    float _giantBone, _giantBoneDamage, _poison, _poisonSeconds;
    CardDef _treasure;   // the passive card that rains treasure chests, if the deck has one
    CardDef _fishing;    // the passive Fishing Dog card, if the deck has it
    CardDef _baseCamp;   // the passive card whose troop the base turns out on a timer, if the deck has one
    readonly System.Collections.Generic.Dictionary<string, float> _armorUp = new System.Collections.Generic.Dictionary<string, float>();
    CardDef _garrison;   // the passive card whose garrison guards the base, if the deck has one
    float _baseHealth;   // the player's base's extra health from passive cards, as a share of its own

    public void Begin(int level)
    {
        if (State != MatchState.Lobby || level < 0 || level >= _config.levels.Length || !Collection.LevelOpen(level)) return;
        Begin(_config.levels[level], level);
    }

    // The practice match: played from the towers lesson, outside the stage.
    public void BeginTraining()
    {
        if (State != MatchState.Lobby || _config.training == null) return;
        Begin(_config.training, -1);
    }

    // The game's first match, outside the stage like the practice match; won, it is not played again.
    public bool Intro { get; private set; }
    public bool DialogueActive { get; set; }
    // The admiral's skill is on the screen, to be used.
    public bool SkillShown { get; set; }

    public void BeginIntro()
    {
        if (State != MatchState.Lobby || _config.intro == null) return;
        Intro = true;   // before the map loads: it decides how the ship comes in
        Begin(_config.intro, -1);
    }

    void Begin(LevelDef def, int level)
    {
        // Passive cards stay out of the hand: they give the match its start gold and the bones their giant throws.
        var deck = new System.Collections.Generic.List<CardDef>();
        float gold = def.startGold >= 0 ? def.startGold : _config.startGold;
        _giantBone = 0f;
        _giantBoneDamage = 1f;
        _poison = _poisonSeconds = 0f;
        CardDef garrison = null, treasure = null, fishing = null, baseCamp = null;
        float baseHealth = 0f;
        _armorUp.Clear();
        // On the ship the Fishing Dog is played into the fishing row, a card in the hand; elsewhere it stays passive.
        bool shipMap = BattleIsland.For(!string.IsNullOrEmpty(def.mapId) ? def.mapId : _config.mapId);
        foreach (var c in _config.deck)
        {
            if (c == null) continue;
            bool officer = c.kind == CardKind.Admiral;
            if (!Collection.InDeck(c.id) && !(officer &&
                (c.id == Collection.Officer(Collection.ActiveDeck, CardCollection.Seat.Left) ||
                 c.id == Collection.Officer(Collection.ActiveDeck, CardCollection.Seat.Right)))) continue;
            int cardLevel = Mathf.Max(1, Collection.Level(c.id));
            if (c.kind == CardKind.Guard) continue;   // mans a post of the keep (World.PlayerBaseGuards), not in the hand
            // All three seats contribute configured passives. Only the commander gets an active skill.
            if (officer && c.id == Collection.Admiral) deck.Insert(0, c.AsSkill());
            if (c.kind == CardKind.Fishing && !shipMap)
            {
                fishing = c; // Legacy maps without a ship have no fishing row.
                continue;
            }
            if (!officer && c.kind != CardKind.Passive) { deck.Add(c); continue; }
            gold += c.StartGoldAt(cardLevel);
            if (c.giantBone > 0f)
            {
                _giantBone = 1f - (1f - _giantBone) * (1f - c.GiantBoneAt(cardLevel));
                _giantBoneDamage = Mathf.Max(_giantBoneDamage, c.GiantBoneDamageAt(cardLevel));
            }
            if (c.PoisonAt(cardLevel) > 0f)
            {
                _poison += c.PoisonAt(cardLevel);
                _poisonSeconds = Mathf.Max(_poisonSeconds, c.poisonSeconds);
            }
            if (c.GarrisonAt(cardLevel) > 0) garrison = c;
            if (c.treasureEvery > 0f) treasure = c;
            if (!string.IsNullOrEmpty(c.baseCamp)) baseCamp = c;
            foreach (var id in c.armorFor)
                _armorUp[id] = (_armorUp.TryGetValue(id, out float had) ? had : 0f) + c.ArmorUpAt(cardLevel);
            baseHealth += c.BaseHealthAt(cardLevel);
        }
        if (deck.Count == 0) return;
        _garrison = garrison;
        _treasure = treasure;
        _fishing = fishing;
        _baseCamp = baseCamp;
        _baseHealth = baseHealth;
        LevelIndex = level;
        Level = def;
        Training = level < 0;
        Economy = new MatchEconomy(gold);
        // Preserve the commander's slot for the tutorial and match the briefing order for all actions.
        var ordered = Collection.CardOrder(deck.Where(c => c.id != Collection.Admiral));
        Hand = new Hand(deck.Where(c => c.id == Collection.Admiral).Concat(ordered).ToArray(), CooldownOf);
        _cardsPlayed = 0;
        Hand.Played += _ => _cardsPlayed++;
        State = MatchState.Preparing;
        Load().Forget();
    }

    // The level's own map, or the config's.
    string MapId => Level != null && !string.IsNullOrEmpty(Level.mapId) ? Level.mapId : _config.mapId;

    async UniTaskVoid Load()
    {
        string key = $"Maps/{MapId}";
        await AssetService.Preload<GameObject>(key);
        var prefab = AssetService.Get<GameObject>(key);
        if (prefab == null)
        {
            Debug.LogError($"[CardBattle] no map prefab at Resources/Maps/{MapId}.");
            return;
        }

        var map = UnityEngine.Object.Instantiate(prefab);
        _resolver.InjectGameObject(map);

        var descriptor = map.GetComponent<Map>();
        DayNightLighting.MapPalette = descriptor != null ? descriptor.Lighting : null;
        var terrain = map.GetComponentInChildren<TerrainGrid>(true);
        DayNightLighting.Terrain = terrain;
        if (terrain != null) CollisionSystem.Instance?.SetTerrain(terrain);
        else Debug.LogWarning($"[CardBattle] map '{MapId}' has no TerrainGrid — no tile collision.", map);

        _root = new GameObject("Battle").transform;
        World = new BattleWorld(_config, Economy, _root);
        World.Level = Level;
        var guards = new System.Collections.Generic.List<CardDef>();
        foreach (var id in Collection.Guards)
            foreach (var c in _config.deck)
                if (c != null && c.id == id) guards.Add(c);
        World.PlayerBaseGuards = guards;
        World.LevelOf = card => Mathf.Max(1, Collection.Level(card.id));
        World.Gear = card => (Collection.GearStats(card) + Collection.RankStats(card), Collection.Color(card.id));
        World.SkillCamera = card => _settings.FollowSkills || !Collection.SkillCast(card.id) ? Camera.main : null;
        World.SkillCast += card => Collection.MarkSkillCast(card.id);
        World.GiantBone = _giantBone;
        World.GiantBoneDamage = _giantBoneDamage;
        World.Fishing = _fishing;
        World.BaseCamp = _baseCamp;
        World.ArmorUp = _armorUp;
        if (_treasure != null)
        {
            int lv = Mathf.Max(1, Collection.Level(_treasure.id)), more = _treasure.TreasureGoldAt(lv);
            World.TreasureEvery = _treasure.TreasureEveryAt(lv);
            World.TreasureGold = new Vector2Int(_treasure.treasureGoldMin + more, _treasure.treasureGoldMax + more);
        }
        World.ArrowPoison = _poison;
        World.ArrowPoisonSeconds = _poisonSeconds;
        World.Garrison = _garrison;
        World.BaseHealthBoost = _baseHealth;
        // The cats' first island in the new 3D look, its ship the player's base (BattleIsland).
        CatIsland island = BattleIsland.For(MapId) ? BattleIsland.Build(map, World.GuardHeight, Level.island) : null;
        World.Ship = island != null ? island.Ship : null;
        if (island != null) World.FortStyle = BattleIsland.Fort(Level.island);
        if (World.Ship != null)
            World.Ship.SeatOfficers(AdmiralFigure.NameOf(Collection.Admiral),
                AdmiralFigure.NameOf(Collection.Officer(Collection.ActiveDeck, CardCollection.Seat.Left)),
                AdmiralFigure.NameOf(Collection.Officer(Collection.ActiveDeck, CardCollection.Seat.Right)));
        if (!World.Build(map, terrain)) return;
        if (terrain != null)
        {
            var tf = terrain.transform;
            _bounds = new Bounds(tf.position, Vector3.zero);
            _bounds.Encapsulate(tf.TransformPoint(new Vector3(terrain.Width * terrain.CellSize, 0f, terrain.Height * terrain.CellSize)));
            // The view is kept this far inside the map's border, so the camera sees less round it.
            float inset = _config != null ? _config.cameraBorderInset : 0f;
            _bounds.Expand(new Vector3(-2f * inset, 0f, -2f * inset));
            // On the island, its own per side: more behind the ship's stern and to the left and right.
            if (island != null)
            {
                Vector3 min = _bounds.min, max = _bounds.max;
                min.x += CatIsland.CameraInsetLeft - inset; max.x -= CatIsland.CameraInsetRight - inset;
                min.z += CatIsland.CameraInsetStern - inset; max.z -= CatIsland.CameraInsetCats - inset;
                _bounds.SetMinMax(min, max);
            }
        }

        _pivot = new GameObject("CameraPivot").transform;
        // The camera opens a little ahead of the player's base, toward the enemy; on the island at the Gallery's own
        // battle focus, the same point (the ship's base + cameraLead).
        _pivot.position = island != null ? island.transform.TransformPoint(CatIsland.BattleFocus)
            : World.PlayerBasePosition + Vector3.forward * _config.cameraLead;
        if (_camera != null)
        {
            _camera.Pitch = _config.cameraPitch;
            _camera.Yaw = Mathf.Repeat(_config.cameraYaw, 360f);
            _camera.Distance = _config.cameraDistance;
            // On the island the camera looks at the ground itself, as the Gallery's battle view and the arrival shot's
            // end do: no lift on the pivot, so the shot hands over without a jump.
            if (island != null) _camera.PivotOffset = Vector3.zero;
            var view = _camera.GetComponent<Camera>();
            if (view != null)
            {
                view.fieldOfView = _config.cameraFov;
                view.farClipPlane = Mathf.Max(view.farClipPlane, _config.cameraMaxDistance * 3f);
            }
            _pivot.position = Framed(_pivot.position);
            _camera.Target = _pivot;
            _camera.SetMode(new BattleCameraMode());
            _camera.SnapToTarget();
        }

        _preview = BattleVisual.Disc(_root, 0.6f, BattleColors.Valid);
        _preview.SetActive(false);

        var cam = _camera != null ? _camera.GetComponent<Camera>() : null;
        if (island != null)
        {
            BattleIsland.Light(cam);
            // Every match but the game's first: the ship lies at the dock, sails set, and lands (sails in, anchors
            // down, ramp out) under the battle camera; the Ready comes at a set time, as its sails come in.
            if (!Intro)
            {
                _landing = island.Ship;
                _landing.Landed = false;
                _landing.Settle();
                _landIn = ShipHold;
                _readyIn = ReadyAt;
                HeadStart(ReadyAt + StartCountdown);
                return;
            }
            // The game's first match (the tutorial): the ship sails in with the camera riding it, ending on the battle
            // camera; the match is on as it ends, with no Ready or Go.
            if (cam != null)
            {
                _camera.enabled = false;
                island.ShotDone += () =>
                {
                    // Take over from right where the shot left the camera, so nothing moves.
                    var eye = cam.transform;
                    Vector3 at = eye.position + eye.forward * _camera.Distance;
                    _pivot.position = new Vector3(at.x, 0f, at.z);
                    _camera.enabled = true;
                    _camera.SnapToTarget();
                    if (State == MatchState.Preparing) BeginPlay();
                };
                island.PlayShot(cam, _config.cameraPitch, _config.cameraYaw, _config.cameraDistance, _config.cameraFov, _pivot.position);
                HeadStart(CatIsland.ShotLength);
                return;
            }
        }
        HeadStart(StartCountdown);
        Countdown = StartCountdown;
        State = MatchState.Starting;
    }

    // Before the fight a short Ready: the field can be looked over, nothing moves, no card is played. Then Go, and
    // everything starts at once: the enemy's waves, the towers, the cards' cooldowns.
    const float StartCountdown = 1.5f;
    public float Countdown { get; private set; }

    // Every match but the first: on coming into the scene, how long the ship stays still before it lands, and when
    // the Ready comes (when the sails start coming in). Two plain times, not tied to each other.
    const float ShipHold = 0.5f;
    const float ReadyAt = 0.5f;

    // How long the Go stays up once the match is on (CardBattleHUD).
    public const float GoShown = 0.8f;

    DogShip _landing;          // the island's ship, to land during the Ready (every match but the first)
    float _landIn;             // seconds until it lands
    float _readyIn = -1f;      // seconds until the Ready; -1: none

    // The match is on: the enemy's waves, the towers, the cards' cooldowns.
    void BeginPlay()
    {
        SetOut();
        State = MatchState.Playing;
    }

    float _setOutIn = float.MaxValue;   // seconds until the enemy sets out, when it has a head start on the match

    void SetOut()
    {
        if (World.Playing) return;
        World.Playing = true;
        World.Waves.Start();
    }

    // The match is on in so many seconds: the enemy sets out its head start before that.
    void HeadStart(float beginsIn)
    {
        if (Level.enemyHeadStart > 0f) _setOutIn = beginsIn - Level.enemyHeadStart;
    }

    public bool FirstClear { get; private set; }
    public bool Paused { get; set; }

    public void Tick()
    {
        if (Paused) return;
        if (DialogueActive)
        {
            CameraHeld();   // it comes to rest softly while they talk
            return;
        }
        if (_landing != null && (_landIn -= Time.deltaTime) <= 0f)
        {
            _landing.Landed = true;
            _landing = null;
        }
        if (World != null && (State == MatchState.Preparing || State == MatchState.Starting))
        {
            if ((_setOutIn -= Time.deltaTime) <= 0f) SetOut();
            if (State == MatchState.Preparing && World.Playing) World.Tick();
        }
        if (State == MatchState.Preparing && _readyIn >= 0f && (_readyIn -= Time.deltaTime) <= 0f)
        {
            _readyIn = -1f;
            Countdown = StartCountdown;
            State = MatchState.Starting;
        }
        if (State == MatchState.Starting)
        {
            Countdown -= Time.deltaTime;
            World.Tick();
            Pan();
            if (Countdown > 0f) return;
            BeginPlay();
        }
        if (State != MatchState.Playing) return;

        Hand.Tick(Time.deltaTime);
        World.Tick();
        if (_focusRing != null && (Focused == null || !Focused.Health.IsAlive)) Focus(null);   // it fell

        if (World.PlayerBase == null) End(MatchState.Lost);
        else if (World.EnemyBase == null || World.Level.mode == LevelMode.Defend && World.Waves.Spent && World.EnemiesStanding == 0)
            End(MatchState.Won);
        if (State != MatchState.Playing) return;

        ReadKeys();
        Pan();
        UpdatePlacement();
    }

    // Only a card that can be paid for and is off cooldown can be picked up; tapping the selected card again, or
    // any unplayable one, drops the selection.
    // What a card costs: its cost at the player's level of it.
    // A card's cost and cooldown at its level, after what its colors take off.
    public int CostOf(CardDef card) => Collection.CostOf(card);

    float CooldownOf(CardDef card) =>
        Mathf.Max(0f, card.CooldownAt(Collection.Level(card.id)) + card.ColorPerk(Collection.Color(card.id), PerkKind.Cooldown));

    public bool Playable(int slot)
    {
        var card = Hand?.Get(slot);
        return card != null && Hand.Ready(slot) && Economy.CanAfford(CostOf(card));
    }

    // The troops a troop card just put out, for whatever wants to watch them (a level's script).
    public event Action<CardDef, System.Collections.Generic.IReadOnlyList<Troop>> TroopsDeployed;

    // A troop, spike wheel, wind, Dragon Palm or ice rain card is played the moment it is tapped: a troop comes out of the
    // base, a wheel rolls out of it, a wind blows from it, the rain crosses the lane, the dragon flies at the enemy's thickest spot (dragged, it lands
    // where it is dropped). Every other card is picked up and then placed on the map. On the ship a
    // troop card can be dragged too (BeginDrag): onto the fore deck, or a ranged one onto a hut; the fishing card is
    // picked up and placed into a free slot of the ship's fishing row.
    static bool PlayedOnTap(CardDef card) =>
        card.kind == CardKind.Troop || card.kind == CardKind.Roller || card.kind == CardKind.Wind ||
        card.kind == CardKind.DragonPalm || card.kind == CardKind.IceRain;

    public void Select(int slot)
    {
        Dragging = false;
        var tapped = Hand?.Get(slot);
        if (tapped != null && PlayedOnTap(tapped))
        {
            Selected = -1;
            World?.ShowForbidden(false);
            World?.ShowBuildGrid(false);
            if (State == MatchState.Playing && Playable(slot) && Economy.TrySpend(CostOf(tapped)))
            {
                bool played = true;
                if (tapped.kind == CardKind.Roller) World.RollWheel(tapped);
                else if (tapped.kind == CardKind.Wind) World.Blow(tapped);
                else if (tapped.kind == CardKind.DragonPalm) World.StrikeCrowd(tapped);
                else if (tapped.kind == CardKind.IceRain) played = World.RainIce(tapped);
                else
                {
                    var troops = World.DeployFromBase(tapped);
                    TroopsDeployed?.Invoke(tapped, troops);
                }
                if (played) Hand.Play(slot);
            }
            return;
        }
        Selected = Selected == slot || !Playable(slot) ? -1 : slot;
        if (Selected >= 0) Focus(null);
        var card = Hand?.Get(Selected);
        if (card != null) PickedPedestal = -1;
        World?.ShowForbidden(card != null && card.kind == CardKind.Troop);
        World?.ShowBuildGrid(card != null && (card.kind == CardKind.Tower || card.kind == CardKind.Camp));
    }

    // A tapped pedestal opens a panel of the tower cards brought to the match: one played there puts its tower up,
    // or upgrades the same tower standing on it.
    public int PickedPedestal { get; private set; } = -1;
    public Vector3 PickedPedestalAt => World.PedestalPosition(PickedPedestal)
        + Vector3.up * (World.TowerOn(PickedPedestal) != null ? PedestalPickHeight : 0.2f);

    public bool CanPlayOnPedestal(int slot)
    {
        var card = Hand.Get(slot);
        return !Paused && State == MatchState.Playing && card != null && card.kind == CardKind.Tower && Hand.Ready(slot)
               && PickedPedestal >= 0 && World.CanPlayTower(card, PickedPedestal) && Economy.CanAfford(CostOf(card));
    }

    public void PlayOnPedestal(int slot)
    {
        if (!CanPlayOnPedestal(slot) || !Economy.TrySpend(CostOf(Hand.Get(slot)))) return;
        World.PlayTower(Hand.Get(slot), PickedPedestal);
        Hand.Play(slot);
        PickedPedestal = -1;
    }

    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    public void DebugAddGold(float amount) => Economy.Add(ResourceKind.Gold, amount);
    public void DebugEnd(bool won) { if (State == MatchState.Playing) End(won ? MatchState.Won : MatchState.Lost); }

    int _cardsPlayed;

    void End(MatchState result)
    {
        State = result;
        bool won = result == MatchState.Won;
        DogCoinsWon = GemsWon = XpWon = PlayerLevelsGained = 0;
        LevelRewards.Clear();
        FirstWinPrizes.Clear();
        UnlockedNext = false;
        GrantedCard = null;
        GrantedChest = null;
        StarsWon = 0;
        ItemsWon.Clear();
        if (Intro && won) Collection.MarkTutorial(IntroScript.Id);
        // The practice match and the intro give nothing and open nothing.
        if (!Training)
        {
            // Winning costs the level's energy and is starred by how much of its health the base kept.
            if (won)
            {
                Collection.SpendEnergy(Collection.EnergyCost(LevelIndex));
                var keep = World.PlayerBase != null ? World.PlayerBase.Health : null;
                StarsWon = Collection.StarsFor(keep != null && keep.MaxHp > 0f ? keep.Hp / keep.MaxHp : 0f);
                FirstClear = Collection.Stars(LevelIndex) == 0;
                Collection.RecordStars(LevelIndex, StarsWon);
            }
            bool firstWin = won && !Collection.LevelOpen(LevelIndex + 1);
            DogCoinsWon = Collection.Reward(won, firstWin, out int gems);
            GemsWon = gems;
            XpWon = won ? (firstWin ? _config.firstWinXp : _config.winXp)
                : Mathf.RoundToInt(_config.lossXp * World.Waves.ShareCome);
            PlayerLevelsGained = Collection.AddXp(XpWon, LevelRewards);
            UnlockedNext = won && Collection.CompleteLevel(LevelIndex, _config.stageSize);
            // The first win of a level that gives a card hands it over, into the deck.
            string gift = Level.unlockCard;
            GrantedCard = UnlockedNext && !string.IsNullOrEmpty(gift) ? gift : null;
            if (GrantedCard != null && !Collection.Grant(GrantedCard)) GrantedCard = null;
            string chest = Level.rewardChest;
            GrantedChest = UnlockedNext && !string.IsNullOrEmpty(chest) ? _config.chests.FirstOrDefault(c => c != null && c.id == chest) : null;
            if (GrantedChest != null) Collection.StoreChest(GrantedChest.id);
            if (won) ItemsWon.AddRange(Collection.DropItems(Level, firstWin));
            if (UnlockedNext)
                foreach (var prize in Level.firstWinPrizes)
                    FirstWinPrizes.Add((prize, Collection.GivePrize(prize)));
            Collection.CountBattle(won, World.EnemiesDowned, _cardsPlayed);
        }
        World.Playing = false;
        Select(-1);
        PickedPedestal = -1;
        if (_preview != null) _preview.SetActive(false);
        foreach (var g in _ghosts.Values) g.SetActive(false);
        ShowHuts(null);
        ShowFishSlots(null);
    }

    void ReadKeys()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        for (int i = 0; i < Hand.BarSlots.Count && i < 9; i++)
            if (kb[UnityEngine.InputSystem.Key.Digit1 + i].wasPressedThisFrame
                && (SkillShown || Hand.Get(Hand.BarSlots[i]).id != Collection.Admiral)) Select(Hand.BarSlots[i]);
        if (kb.escapeKey.wasPressedThisFrame) Select(-1);
    }

    // Drag the field to move the camera; a press that never travels far is a tap (see UpdatePlacement).
    // The pan is measured on the ground under the pointer, so the grabbed spot stays under the finger.
    // The camera can be handed over: put on a spot at a distance at once, or set to follow a point at a distance
    // until let go. Let go, it stays just where it is and the player has it again. A level's script uses this to
    // show what it wants seen.
    Func<Vector3?> _follow;
    float _followDistance;
    Vector3 _followAt, _followSpeed;
    float _followZoom;
    const float FollowTime = 0.5f;   // seconds it trails what it follows; it never starts, turns or stops at once

    public void FocusCamera(Vector3 at, float distance)
    {
        if (_camera == null || _pivot == null) return;
        _glide = Vector3.zero;
        _pivot.position = Framed(new Vector3(at.x, 0f, at.z));
        _camera.Distance = distance;
        _camera.SnapToTarget();
    }

    public void FollowWithCamera(Func<Vector3?> target, float distance)
    {
        if (_camera == null) return;
        _follow = target;
        _followDistance = distance;
        _followAt = _pivot.position;
        _followSpeed = _glide = Vector3.zero;
        _followZoom = 0f;
    }

    public void ReleaseCamera()
    {
        if (_follow == null) return;
        _follow = null;
        _glide = _followSpeed;   // slides to a stop, as after a drag
    }

    // True while the camera is held by a follow.
    bool CameraHeld()
    {
        if (_follow == null) return false;
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return true;
        if (_follow() is Vector3 at) _followAt = new Vector3(at.x, 0f, at.z);
        _pivot.position = Framed(Vector3.SmoothDamp(_pivot.position, _followAt, ref _followSpeed, FollowTime, Mathf.Infinity, dt));
        _camera.Distance = Mathf.SmoothDamp(_camera.Distance, _followDistance, ref _followZoom, FollowTime, Mathf.Infinity, dt);
        return true;
    }

    void Pan()
    {
        if (_pivot == null || _camera == null) return;
        if (CameraHeld()) return;

        var pointer = Pointer.current;
        if (pointer != null && !Dragging)
        {
            Vector2 screen = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                _fieldPress = (IsOverUi == null || !IsOverUi(screen)) && PanGround(screen, out _grab);
                _pressScreen = screen;
                _glide = Vector3.zero;
                Panning = false;
            }
            else if (_fieldPress && pointer.press.isPressed)
            {
                if (!Panning && (screen - _pressScreen).sqrMagnitude > PanThreshold * PanThreshold) Panning = true;
                if (Panning && PanGround(screen, out Vector3 under))
                {
                    var step = _grab - under;
                    MovePivot(step);
                    if (Time.unscaledDeltaTime > 0f)
                        _glide = Vector3.Lerp(_glide, step / Time.unscaledDeltaTime, GlideSampling);
                }
            }
            else if (pointer.press.wasReleasedThisFrame && !Panning) _glide = Vector3.zero;
        }

        // Let go mid-drag and the field keeps sliding, slowing to a stop.
        if (!(pointer != null && pointer.press.isPressed) && _glide.sqrMagnitude > 0.01f)
        {
            float dt = Time.unscaledDeltaTime;
            MovePivot(_glide * dt);
            _glide *= Mathf.Exp(-GlideDamping * dt);
        }

        var mouse = Mouse.current;
        float scroll = mouse != null ? mouse.scroll.ReadValue().y : 0f;
        if (scroll != 0f && (IsOverUi == null || !IsOverUi(mouse.position.ReadValue())))
            _camera.Distance = Mathf.Clamp(_camera.Distance * Mathf.Pow(ZoomStep, -Mathf.Sign(scroll)),
                _config.cameraMinDistance, _config.cameraMaxDistance);
        MovePivot(Vector3.zero);                                  // a zoom or turn can push the view off the map

        var kb = Keyboard.current;
        if (kb == null) return;

        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed) input.y += 1f;
        if (kb.sKey.isPressed) input.y -= 1f;
        if (kb.dKey.isPressed) input.x += 1f;
        if (kb.aKey.isPressed) input.x -= 1f;
        if (input == Vector2.zero) return;

        var yaw = Quaternion.Euler(0f, _camera.Yaw, 0f);
        MovePivot(yaw * new Vector3(input.x, 0f, input.y).normalized * (PanSpeed * Time.deltaTime));
    }

    void MovePivot(Vector3 delta) => _pivot.position = Framed(_pivot.position + new Vector3(delta.x, 0f, delta.z));

    // The pivot moved, if need be, so the whole view stays on the map: the ground under each screen corner, at the
    // rig's pitch, yaw and distance, is kept inside the map's bounds. A view wider than the map is centred on it.
    Vector3 Framed(Vector3 pivot)
    {
        var view = _camera != null ? _camera.GetComponent<Camera>() : null;
        if (_bounds.size == Vector3.zero || view == null) return pivot;

        var rot = Quaternion.Euler(_camera.Pitch, _camera.Yaw, 0f);
        Vector3 ground = new Vector3(pivot.x, 0f, pivot.z) + _camera.PivotOffset;
        Vector3 eye = rot * new Vector3(0f, 0f, -_camera.Distance) + (ground - pivot);
        float tanV = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad), tanH = tanV * view.aspect;
        float minX = 0f, maxX = 0f, minZ = 0f, maxZ = 0f;
        for (int c = 0; c < 4; c++)
        {
            var ray = rot * new Vector3((c & 1) == 0 ? -tanH : tanH, (c & 2) == 0 ? -tanV : tanV, 1f);
            if (ray.y > -0.01f) ray.y = -0.01f;                  // a corner above the horizon: clamp to far ground
            Vector3 hit = eye + ray * ((-pivot.y - eye.y) / ray.y);
            minX = Mathf.Min(minX, hit.x); maxX = Mathf.Max(maxX, hit.x);
            minZ = Mathf.Min(minZ, hit.z); maxZ = Mathf.Max(maxZ, hit.z);
        }
        pivot.x = Fit(pivot.x, _bounds.min.x - minX, _bounds.max.x - maxX);
        pivot.z = Fit(pivot.z, _bounds.min.z - minZ, _bounds.max.z - maxZ);
        return pivot;
    }

    static float Fit(float v, float lo, float hi) => lo <= hi ? Mathf.Clamp(v, lo, hi) : (lo + hi) * 0.5f;

    // A card is played two ways: tap it and then tap the ground, or drag it from the hand onto the ground.
    // Either way the selected card shows where it would land until it is placed or cancelled.
    public bool Dragging { get; private set; }

    public bool BeginDrag(int slot)
    {
        if (State != MatchState.Playing || !Playable(slot)) return false;
        var card = Hand.Get(slot);
        if (PlayedOnTap(card))
        {
            // Played by the tap itself (see Select); a troop card on the ship and the Dragon Palm are also dragged,
            // picked here without being played: the troop to the fore deck or a hut, the palm to any spot.
            bool drags = card.kind == CardKind.DragonPalm || card.kind == CardKind.Troop && World != null && World.DeckDrops;
            if (!drags) return false;
            Selected = slot;
            Focus(null);
            PickedPedestal = -1;
            World.ShowForbidden(false);
            World.ShowBuildGrid(false);
            Dragging = true;
            return true;
        }
        if (Selected != slot) Select(slot);
        Dragging = true;
        return true;
    }

    // Released over the field: place it there. Released over the hand: put it back.
    public void EndDrag()
    {
        if (!Dragging) return;
        Dragging = false;
        var pointer = Pointer.current;
        if (pointer == null || !TryPlace(pointer.position.ReadValue())) Select(-1);
    }

    void UpdatePlacement()
    {
        var card = Hand.Get(Selected);
        var pointer = Pointer.current;
        ShowHuts(card != null && pointer != null && Dragging ? card : null);
        ShowFishSlots(card);
        if (card == null || pointer == null)
        {
            ShowPreview(null, false, default, false);
            if (pointer != null && _fieldPress && !Panning && pointer.press.wasReleasedThisFrame
                && Ground(pointer.position.ReadValue(), out Vector3 tapped))
            {
                var guard = GuardUnder(pointer.position.ReadValue());
                if (guard != null) Focus(guard.GetComponent<BattleStructure>(), guard);
                else Focus(StructureUnder(pointer.position.ReadValue(), tapped));
                if (Focused != null) { PickedPedestal = -1; return; }
                PickedPedestal = PedestalUnder(pointer.position.ReadValue());
            }
            return;
        }

        Vector2 screen = pointer.position.ReadValue();
        bool shown = Resolve(card, screen, out Vector3 at, out bool legal);
        ShowPreview(card, shown, at, legal && Hand.Ready(Selected) && Economy.CanAfford(CostOf(card)));

        if (Dragging) return;
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) { Select(-1); return; }
        if (shown && _fieldPress && !Panning && pointer.press.wasReleasedThisFrame) TryPlace(screen);
    }

    // A troop card marks its drop point with a disc; a building card shows the finished building, see-through.
    void ShowPreview(CardDef card, bool shown, Vector3 at, bool ok)
    {
        GameObject active = null;
        if (card != null && shown)
            active = BattleWorld.Footprint(card.kind, out _, out _) ? Ghost(card.kind) : _preview;

        _preview.SetActive(active == _preview);
        foreach (var g in _ghosts.Values) g.SetActive(g == active);
        if (_rangeRing != null)
            _rangeRing.SetActive(active != null && (card.kind == CardKind.Tower || card.Strikes));
        if (active == null) return;

        active.transform.position = at + (active == _preview ? Vector3.up * 0.03f : Vector3.zero);
        if (card.kind == CardKind.Tower) ShowRange(card, at);
        if (card.Strikes) ShowRing(card.artillery.radius * BattleWorld.Tile, at);
        if (card.kind == CardKind.Barrier && active != _preview)
        {
            var size = World.BarrierSize(card.barrier, at);
            active.transform.GetChild(0).localScale = new Vector3(size.x, World.BarrierHeight, size.y);
        }
        Color tint = ok ? BattleColors.Valid : BattleColors.Invalid;
        if (active == _preview) BattleVisual.Recolor(_preview, tint);
        else foreach (var part in active.GetComponentsInChildren<Renderer>()) BattleVisual.Recolor(part.gameObject, tint);
    }

    // A tower's reach shows only while it is being placed: a ring round the ghost, wider on a pedestal. An artillery
    // shell's blast shows the same way, round where it would fall.
    GameObject _rangeRing;
    float _rangeShown = -1f;

    void ShowRange(CardDef card, Vector3 at)
    {
        bool raised = at.y > 0.01f;   // a pedestal spot comes back lifted onto its plinth
        ShowRing(World.Tower(card.tower).stats.range * BattleWorld.Tile * (raised ? BattleWorld.PedestalRangeBonus : 1f), at);
    }

    void ShowRing(float reach, Vector3 at)
    {
        if (_rangeRing == null || !Mathf.Approximately(reach, _rangeShown))
        {
            if (_rangeRing != null) UnityEngine.Object.Destroy(_rangeRing);
            _rangeRing = BattleVisual.Ring(_root, reach, new Color(0.3f, 0.6f, 1f, 0.8f)).gameObject;
            _rangeShown = reach;
        }
        _rangeRing.SetActive(true);
        _rangeRing.transform.position = new Vector3(at.x, 0.04f, at.z);
    }

    GameObject Ghost(CardKind kind)
    {
        if (_ghosts.TryGetValue(kind, out var ghost)) return ghost;
        ghost = new GameObject($"{kind}Ghost");
        ghost.transform.SetParent(_root, false);
        BattleWorld.Footprint(kind, out var shape, out var size);
        var model = BattleVisual.Model(ghost.transform, shape, size, BattleColors.Valid);
        if (kind == CardKind.Camp)
        {
            model.transform.localPosition += World.CampHutOffset;
            BattleVisual.Plate(ghost.transform, Vector2.one * World.CampFloorSide, BattleColors.Valid);
        }
        _ghosts[kind] = ghost;
        return ghost;
    }

    bool TryPlace(Vector2 screen)
    {
        var card = Hand.Get(Selected);
        if (card == null || !Resolve(card, screen, out Vector3 at, out bool legal)) return false;
        if (!legal || !Hand.Ready(Selected) || !Economy.TrySpend(CostOf(card)))
        {
            RejectMark.Show(at);
            return false;
        }

        switch (card.kind)
        {
            case CardKind.Tower:
                int pedestal = PedestalUnder(screen);
                if (pedestal >= 0) World.PlayTower(card, pedestal);
                else World.PlayTowerOnCell(card, at);
                break;
            case CardKind.Camp: World.BuildCamp(card, at); break;
            case CardKind.Shooter: World.BuildShooter(card, at); break;
            case CardKind.Barrier: World.BuildBarrier(card, at); break;
            case CardKind.Artillery:
            case CardKind.DragonPalm: World.Strike(card, at); break;
            case CardKind.Troop when World.DeckDrops:
                // Dragged onto the ship: up on a hut as a defender, or down on the fore deck where it was dropped.
                int hut = HutUnder(screen);
                TroopsDeployed?.Invoke(card, hut >= 0 ? World.PostDefender(card, hut) : World.DeployOnDeck(card, at));
                break;
            case CardKind.Fishing: World.FillFishSlot(card, FishSlotUnder(screen)); break;
            default: World.DeployTroops(card, at); break;
        }

        Hand.Play(Selected);
        Select(-1);
        return true;
    }

    // Where the card would land under this screen point, and whether it may. False when the point is over the
    // HUD or off the ground.
    bool Resolve(CardDef card, Vector2 screen, out Vector3 at, out bool legal)
    {
        legal = false;
        if ((IsOverUi != null && IsOverUi(screen)) || !Ground(screen, out at)) { at = default; return false; }

        if (card.kind == CardKind.Tower)
        {
            // A tower card goes on a pedestal or on the brick: on an empty spot, or on the same tower to upgrade it.
            int pedestal = PedestalUnder(screen);
            if (pedestal >= 0)
            {
                legal = World.CanPlayTower(card, pedestal);
                at = World.PedestalPosition(pedestal) + Vector3.up * BattleWorld.PedestalHeight;
            }
            else legal = World.CanPlayTowerOnCell(card, at = World.SnapTower(at));
            return true;
        }
        if (card.kind == CardKind.Troop && World.DeckDrops)
        {
            // On the ship: a hut takes a ranged troop that does not fly while it has room; the fore deck takes any
            // troop. Nowhere else does.
            int hut = HutUnder(screen);
            if (hut >= 0)
            {
                legal = World.CanPostDefender(card, hut);
                at = World.HutTop(hut);
            }
            else legal = World.CanDeployOnDeck(at);
            return true;
        }
        if (BattleWorld.GoesInFishSlot(card))
        {
            // Into a free slot of the ship's fishing row, and nowhere else.
            int fishSlot = FishSlotUnder(screen);
            if (fishSlot >= 0)
            {
                legal = World.CanFillFishSlot(card, fishSlot);
                at = World.FishSlotAt(fishSlot);
            }
            return true;
        }
        legal = card.kind == CardKind.Troop ? World.CanDeployTroop(at)
            : card.kind == CardKind.Barrier ? World.CanBarrier(card.barrier, at = World.SnapBarrier(card.barrier, at))
            : card.Strikes ? World.CanStrike(at)
            : World.CanBuild(card.kind, at = World.SnapBuilding(card.kind, at));
        return true;
    }

    // The ground under a screen point as seen from where the camera is heading rather than where it is drawn
    // this frame, so a held drag does not chase the camera's easing.
    bool PanGround(Vector2 screen, out Vector3 point)
    {
        point = default;
        if (_view == null) _view = Camera.main;
        if (_view == null) return false;

        var (pos, rot) = BattleCameraMode.Target(_camera);
        var toTarget = Matrix4x4.TRS(pos, rot, Vector3.one) * _view.transform.worldToLocalMatrix;
        var ray = _view.ScreenPointToRay(screen);
        ray = new Ray(toTarget.MultiplyPoint3x4(ray.origin), toTarget.MultiplyVector(ray.direction));
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float t)) return false;
        point = ray.GetPoint(t);
        return true;
    }

    // The pedestal pointed at: one whose column, from the plinth up past the top of a tower on it, passes within a
    // finger's width of the point. Picked on screen, not on the ground, since a tap on a tower's body lands on
    // the ground well behind it.
    const float PedestalPickPixels = 30f;
    const float PedestalPickHeight = 1.3f;

    // A tower or a base tapped on the field is in focus: its reach shows as a ring round it until something else
    // is tapped or a card picked. A base's reach is its guards', a ring round each guard; one with none shows none.
    public BattleStructure Focused { get; private set; }
    GameObject _focusRing;   // a parent holding the rings
    static readonly Color FocusRingColor = new Color(1f, 0.85f, 0.3f, 0.85f);

    // only: one guard of a base, tapped on its own: its ring alone.
    void Focus(BattleStructure s, Watchtower only = null)
    {
        Focused = s;
        if (_focusRing != null) UnityEngine.Object.Destroy(_focusRing);
        _focusRing = null;
        if (s == null) return;
        var towers = only != null ? new[] { only } : s.GetComponents<Watchtower>();
        if (towers.Length == 0) return;
        _focusRing = new GameObject("FocusRings");
        _focusRing.transform.SetParent(_root, false);
        foreach (var w in towers)
        {
            var ring = BattleVisual.Ring(_focusRing.transform, w.Reach, FocusRingColor);
            Vector3 at = w.Origin;
            ring.transform.position = new Vector3(at.x, 0.04f, at.z);
        }
    }

    // The tower or base under a tap: on its footprint on the ground, or on its body up the screen.
    // A guard on a base tapped on its own: its figure, up on its post, under the finger.
    const float GuardPickHeight = 0.5f;

    Watchtower GuardUnder(Vector2 screen)
    {
        if (_view == null) _view = Camera.main;
        if (_view == null) return null;
        Watchtower best = null;
        float bestDist = PedestalPickPixels * 0.7f;
        foreach (var b in new[] { World.PlayerBase, World.EnemyBase })
        {
            if (b == null || !b.Health.IsAlive) continue;
            foreach (var w in b.GetComponents<Watchtower>())
            {
                if (w.Post == null || !w.Post.gameObject.activeInHierarchy) continue;
                Vector3 foot = w.Post.position;
                Vector3 a = _view.WorldToScreenPoint(foot), top = _view.WorldToScreenPoint(foot + Vector3.up * GuardPickHeight);
                if (a.z <= 0f) continue;
                Vector2 ab = (Vector2)(top - a), ap = screen - (Vector2)a;
                float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude) : 0f;
                float dist = (ap - ab * t).magnitude;
                if (dist < bestDist) { bestDist = dist; best = w; }
            }
        }
        return best;
    }

    BattleStructure StructureUnder(Vector2 screen, Vector3 ground)
    {
        if (_view == null) _view = Camera.main;
        BattleStructure best = null;
        float bestDist = PedestalPickPixels;
        foreach (var s in World.Structures)
        {
            if (s == null || !s.Health.IsAlive) continue;
            bool isBase = s == World.PlayerBase || s == World.EnemyBase;
            if (!isBase && s.GetComponent<Watchtower>() == null) continue;
            Vector3 foot = s.transform.position;
            Vector3 flat = ground - foot;
            flat.y = 0f;
            if (flat.magnitude <= s.Health.HitRadius) return s;
            if (_view == null) continue;
            Vector3 a = _view.WorldToScreenPoint(foot), b = _view.WorldToScreenPoint(foot + Vector3.up * Mathf.Max(0.5f, s.Height));
            if (a.z <= 0f) continue;
            Vector2 ab = (Vector2)(b - a), ap = screen - (Vector2)a;
            float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude) : 0f;
            float dist = (ap - ab * t).magnitude;
            if (dist < bestDist) { bestDist = dist; best = s; }
        }
        return best;
    }

    int PedestalUnder(Vector2 screen)
    {
        if (_view == null) _view = Camera.main;
        if (_view == null) return -1;
        int best = -1;
        float bestDist = PedestalPickPixels;
        for (int i = 0; i < World.PedestalCount; i++)
        {
            Vector3 foot = World.PedestalPosition(i);
            Vector3 a = _view.WorldToScreenPoint(foot), b = _view.WorldToScreenPoint(foot + Vector3.up * PedestalPickHeight);
            if (a.z <= 0f) continue;
            Vector2 ab = (Vector2)(b - a), ap = screen - (Vector2)a;
            float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude) : 0f;
            float dist = (ap - ab * t).magnitude;
            if (dist < bestDist) { bestDist = dist; best = i; }
        }
        return best;
    }

    // The hut pointed at: one whose top, from its floor up past a defender's head, passes within a finger's width of the
    // point, picked on screen as a pedestal is.
    const float HutPickHeight = 0.9f;

    int HutUnder(Vector2 screen)
    {
        if (_view == null) _view = Camera.main;
        if (_view == null || World == null) return -1;
        int best = -1;
        float bestDist = PedestalPickPixels;
        for (int i = 0; i < World.HutCount; i++)
        {
            Vector3 foot = World.HutTop(i);
            Vector3 a = _view.WorldToScreenPoint(foot), b = _view.WorldToScreenPoint(foot + Vector3.up * HutPickHeight);
            if (a.z <= 0f) continue;
            Vector2 ab = (Vector2)(b - a), ap = screen - (Vector2)a;
            float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude) : 0f;
            float dist = (ap - ab * t).magnitude;
            if (dist < bestDist) { bestDist = dist; best = i; }
        }
        return best;
    }

    // While a ranged troop card that does not fly is dragged, each hut shows a disc on its floor: the legal colour
    // while it has room for one more defender, the illegal one when full. Hidden otherwise.
    const float HutMarkRadius = 0.35f;
    const float HutMarkLift = 0.015f;   // under the drop preview's own disc, should the two meet
    readonly System.Collections.Generic.List<GameObject> _hutMarks = new System.Collections.Generic.List<GameObject>();

    void ShowHuts(CardDef card)
    {
        bool show = card != null && World != null && BattleWorld.CanDefend(card);
        int huts = show ? World.HutCount : 0;
        while (_hutMarks.Count < huts) _hutMarks.Add(BattleVisual.Disc(_root, HutMarkRadius, BattleColors.Valid));
        for (int i = 0; i < _hutMarks.Count; i++)
        {
            bool on = i < huts;
            _hutMarks[i].SetActive(on);
            if (!on) continue;
            _hutMarks[i].transform.position = World.HutTop(i) + Vector3.up * HutMarkLift;
            BattleVisual.Recolor(_hutMarks[i], World.CanPostDefender(card, i) ? BattleColors.Valid : BattleColors.Invalid);
        }
    }

    // The slot of the ship's fishing row pointed at: one whose spot, from the deck up past a seated fisher's head,
    // passes within a finger's width of the point, picked on screen as a hut is.
    const float FishSlotPickHeight = 0.6f;

    int FishSlotUnder(Vector2 screen)
    {
        if (_view == null) _view = Camera.main;
        if (_view == null || World == null) return -1;
        int best = -1;
        float bestDist = PedestalPickPixels;
        for (int i = 0; i < World.FishSlotCount; i++)
        {
            Vector3 foot = World.FishSlotAt(i);
            Vector3 a = _view.WorldToScreenPoint(foot), b = _view.WorldToScreenPoint(foot + Vector3.up * FishSlotPickHeight);
            if (a.z <= 0f) continue;
            Vector2 ab = (Vector2)(b - a), ap = screen - (Vector2)a;
            float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude) : 0f;
            float dist = (ap - ab * t).magnitude;
            if (dist < bestDist) { bestDist = dist; best = i; }
        }
        return best;
    }

    // While a card that is built into the fishing row is picked up (dragged, or tapped and waiting for its spot),
    // each free slot shows a disc on the deck, as the huts do for a defender; taken slots show nothing.
    const float FishSlotMarkRadius = 0.3f;
    readonly System.Collections.Generic.List<GameObject> _fishSlotMarks = new System.Collections.Generic.List<GameObject>();

    void ShowFishSlots(CardDef card)
    {
        bool show = World != null && BattleWorld.GoesInFishSlot(card);
        int slots = show ? World.FishSlotCount : 0;
        while (_fishSlotMarks.Count < slots) _fishSlotMarks.Add(BattleVisual.Disc(_root, FishSlotMarkRadius, BattleColors.Valid));
        for (int i = 0; i < _fishSlotMarks.Count; i++)
        {
            bool on = i < slots && World.CanFillFishSlot(card, i);
            _fishSlotMarks[i].SetActive(on);
            if (on) _fishSlotMarks[i].transform.position = World.FishSlotAt(i) + Vector3.up * HutMarkLift;
        }
    }

    bool Ground(Vector2 screen, out Vector3 point)
    {
        point = default;
        if (_view == null) _view = Camera.main;
        if (_view == null) return false;

        var ray = _view.ScreenPointToRay(screen);
        var plane = new Plane(Vector3.up, Vector3.zero);
        if (!plane.Raycast(ray, out float t)) return false;
        point = ray.GetPoint(t);
        return true;
    }
}
