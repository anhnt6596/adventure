using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

// Forming: a formation battle's drawing up, before the fight. Resting: between two of its rounds.
public enum MatchState { Lobby, Preparing, Forming, Starting, Playing, Resting, Won, Lost }

// One card-battle match: loads the map, runs mana and the hand, turns clicks into deployments, and decides
// the result when a base falls.
public partial class CardBattleMatch : IStartable, ITickable
{
    const float PanThreshold = 12f;   // screen pixels a press must travel before it pans instead of tapping

    readonly CardBattleConfig _config;
    readonly IObjectResolver _resolver;
    readonly BattleCamera _camera;

    Transform _root;
    Vector2 _pressScreen;
    public bool Panning => _camera.Dragged;
    GameObject _preview;
    readonly System.Collections.Generic.Dictionary<CardKind, GameObject> _ghosts =
        new System.Collections.Generic.Dictionary<CardKind, GameObject>();
    readonly Camera _view;
    // The camera the battle is seen by.
    public Camera View => _view;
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
    public CardBattleMatch(CardBattleConfig config, IObjectResolver resolver, BattleCamera camera, CardCollection collection,
        SettingsService settings)
    {
        _settings = settings;
        _config = config;
        _resolver = resolver;
        _camera = camera;
        _view = camera.View;
        Collection = collection;
        Economy = new MatchEconomy(config.startGold);
    }

    // The match waits in the lobby (the home screen) until the player takes the chosen deck into battle.
    public void Start() { }

    // The level being played, by index into the config's levels; and whether winning it opened the next.
    public int LevelIndex { get; private set; } = -1;
    // The level being played: a stage level, or the game's first match (Intro, LevelIndex -1).
    public LevelDef Level { get; private set; }
    public System.Collections.Generic.List<int> Opened { get; private set; } = new System.Collections.Generic.List<int>();   // the levels the win opened
    public string GrantedCard { get; private set; }   // the card the win just gave, if any
    // The level's own prizes and card shards the win just gave, a random card's as the card it was.
    public System.Collections.Generic.List<Prize> PrizesWon { get; } = new System.Collections.Generic.List<Prize>();
    public int DogCoinsWon { get; private set; }
    public int StarsWon { get; private set; }   // the stars a win earned, 0 for a loss
    public readonly System.Collections.Generic.List<string> ItemsWon = new System.Collections.Generic.List<string>();
    public int GemsWon { get; private set; }
    public int XpWon { get; private set; }

    // A level's own cards when it names them, else the deck from the collection.
    float _giantBone, _giantBoneDamage, _poison, _poisonSeconds;
    CardDef _treasure;   // the passive card that rains treasure chests, if the deck has one
    CardDef _fishing;    // the passive Fishing Dog card, if the deck has it
    CardDef _baseCamp;   // the passive card whose troop the base turns out on a timer, if the deck has one
    TeamGain _team;
    readonly System.Collections.Generic.Dictionary<string, float> _armorUp = new System.Collections.Generic.Dictionary<string, float>();
    CardDef _garrison;   // the passive card whose garrison guards the base, if the deck has one
    float _baseHealth;   // the player's base's extra health from passive cards, as a share of its own

    public void Begin(int level)
    {
        if (State != MatchState.Lobby || level < 0 || level >= _config.levels.Length || !Collection.LevelOpen(level)) return;
        Begin(_config.levels[level], level);
    }

    // The game's first match, outside the stage; won, it is not played again.
    public bool Intro { get; private set; }

    // A hunt's ring being run, outside the stage (LevelIndex -1); null in any other match.
    public HuntDef Hunt { get; private set; }
    // Its rounds still to come are fought on in the same run: how many were cleared.
    public int HuntCleared => State == MatchState.Won ? Rounds : Round;

    // A run of a hunt's ring, while it has a run left today: that run goes once its first fight is on.
    public void BeginHunt(int ring)
    {
        if (State != MatchState.Lobby || ring < 0 || ring >= _config.hunts.Length) return;
        var hunt = _config.hunts[ring];
        if (!Collection.HuntOpen(hunt) || Collection.HuntTurnsLeft(hunt) <= 0 || hunt.rounds.Length == 0) return;
        Hunt = hunt;
        Begin(hunt.Level(_config), -1);
        if (Hand == null) Hunt = null;
    }

    // The hour and weather fought in: the chapter's.
    string Scene => Hunt != null ? _config.chapters[Hunt.Chapter(_config)].scene : _config.SceneOf(LevelIndex);
    public bool DialogueActive { get; set; }

    // The world stands still and takes no orders while something is said or shown.
    // still: time itself stops; without it only the match does, and the troops play on (see BattleWorld.AtEase).
    public async UniTask Hold(Func<UniTask> scene, bool still = true)
    {
        float previousScale = Time.timeScale;
        DialogueActive = true;
        if (still) Time.timeScale = 0f;
        try { await scene(); }
        finally
        {
            DialogueActive = false;
            if (still) Time.timeScale = previousScale;
        }
    }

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
        _team = default;
        // On the ship the Fishing Dog is played into the fishing row, a card in the hand; elsewhere it stays passive.
        bool shipMap = OnShip(def);
        foreach (var c in _config.deck)
        {
            if (c == null) continue;
            bool officer = c.kind == CardKind.Admiral;
            bool troop = c.kind == CardKind.Troop;
            if (officer && Hunt != null) continue;   // a hunt is fought without the admiral: no skill, nothing of his team
            // A formation battle is drawn up from every troop card the player has, not the deck's; nothing else is placed.
            if (def.mode == LevelMode.Formation && !officer && !troop && c.kind != CardKind.Passive) continue;
            if (!(def.mode == LevelMode.Formation && troop ? Collection.Owns(c.id) : Collection.InDeck(c.id))) continue;
            int cardLevel = Mathf.Max(1, Collection.Level(c.id));
            if (officer) _team.Add(c, Collection.Color(c.id));
            if (officer) deck.Insert(0, c.AsSkill());
            if (c.kind == CardKind.Fishing && !shipMap)
            {
                fishing = c; // Legacy maps without a ship have no fishing row.
                continue;
            }
            if (InHand(def, c)) { deck.Add(c); continue; }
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
        Economy = new MatchEconomy(gold);
        // Preserve the commander's slot for the tutorial and match the briefing order for all actions.
        var ordered = Collection.CardOrder(deck.Where(c => c.id != Collection.Admiral));
        Hand = new Hand(deck.Where(c => c.id == Collection.Admiral).Concat(ordered).ToArray(), CooldownOf);
        _cardsPlayed = 0;
        Hand.Played += _ => _cardsPlayed++;
        State = MatchState.Preparing;
        Load().Forget();
    }

    bool OnShip(LevelDef def) => BattleIsland.For(!string.IsNullOrEmpty(def.mapId) ? def.mapId : _config.mapId);

    // The cards that are played, each a card in the hand. An admiral's skill has its own slot; a passive card does its
    // part from the start of the match.
    bool InHand(LevelDef def, CardDef card) =>
        card.kind != CardKind.Admiral && card.kind != CardKind.Passive &&
        (def.mode != LevelMode.Formation || card.kind == CardKind.Troop) && (card.kind != CardKind.Fishing || OnShip(def));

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
        if (BattleIsland.For(MapId)) BattleIsland.Fit(map, Level.fortSize);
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
        World.LevelOf = card => Mathf.Max(1, Collection.Level(card.id));
        World.Gear = card => (Collection.RankStats(card), Collection.Gear(card), Collection.Color(card.id));
        World.SkillCamera = SkillCamera;
        World.HeavyBlow += _ => _camera.Shake(JoltSize, JoltTime);
        World.GiantBone = _giantBone;
        World.GiantBoneDamage = _giantBoneDamage;
        World.Fishing = _fishing;
        World.FishStray = !Intro && !Formation;   // there is no meat to spend in one
        World.BaseCamp = _baseCamp;
        World.ArmorUp = _armorUp;
        World.Team = _team;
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
        BattleLights.Look light = BattleLights.Of(Scene);
        World.Hour = light != null && light.night ? BattleHour.Night : BattleHour.Day;
        CatIsland island = BattleIsland.For(MapId) ? BattleIsland.Build(map, Level.island, light) : null;
        World.Ship = island != null ? island.Ship : null;
        World.Field = island != null ? island.Field : null;
        if (island != null)
        {
            var fort = BattleIsland.Fort(Level.island, light);
            if (Level.fort > 0) fort.Number = Level.fort;
            fort.Vacant = Level.bossAway;
            fort.Size = Level.fortSize;
            if (!string.IsNullOrEmpty(Level.boss)) fort.Boss = World.TroopById(Level.boss).stats.enemyFigure;
            World.FortStyle = fort;
        }
        if (World.Ship != null)
            World.Ship.SeatOfficers(Hunt != null ? null : AdmiralFigure.NameOf(Collection.Admiral));   // his chair stands empty in a hunt
        if (!World.Build(map, terrain)) return;
        Bounds bounds = default;   // what the camera's view stays on
        if (terrain != null)
        {
            var tf = terrain.transform;
            bounds = new Bounds(tf.position, Vector3.zero);
            bounds.Encapsulate(tf.TransformPoint(new Vector3(terrain.Width * terrain.CellSize, 0f, terrain.Height * terrain.CellSize)));
            // The view is kept this far inside the map's border, so the camera sees less round it.
            float inset = _config != null ? _config.cameraBorderInset : 0f;
            bounds.Expand(new Vector3(-2f * inset, 0f, -2f * inset));
            // On the island, its own per side: more behind the ship's stern and to the left and right.
            if (island != null)
            {
                Vector3 min = bounds.min, max = bounds.max;
                min.x += CatIsland.CameraInsetLeft - inset; max.x -= CatIsland.CameraInsetRight - inset;
                min.z += CatIsland.CameraInsetStern - inset; max.z -= CatIsland.CameraInsetCats - inset;
                bounds.SetMinMax(min, max);
            }
        }

        // The camera opens a little ahead of the player's base, toward the enemy; on the island at the Gallery's own
        // battle focus, the same point (the ship's base + cameraLead).
        _openingAt = island != null ? island.transform.TransformPoint(CatIsland.BattleFocus)
            : World.PlayerBasePosition + Vector3.forward * _config.cameraLead;
        var opening = _config.openingView;
        _camera.Open(_config, bounds, LookOf(BattleView.Opening), opening);

        _preview = BattleVisual.Disc(_root, 0.6f, BattleColors.Valid);
        _preview.SetActive(false);

        if (island != null)
        {
            var cam = _view;
            island.Ship.Struck += hard => _camera.Shake(JoltSize * hard, JoltTime);
            BattleIsland.Light(cam, light, Level.sunAt);
            BattleSky.Open(_root, cam, light);
            if (light != null) Downfall.Open(_root, cam, light);
            // Every match but the game's first: the ship sails straight in under the battle camera, which stays where
            // it is; the Ready comes as it lands (sails in, anchors and plank down), the drawing up once it has.
            if (!Intro)
            {
                _readyIn = island.SailIn(cam);
                HeadStart(_readyIn + StartCountdown);
                if (Formation) _readyIn += DogShip.LandTime;
                return;
            }
            // The game's first match (the tutorial): the ship sails in with the camera riding it, ending on the battle
            // camera; the match is on as it ends, with no Ready or Go.
            _camera.enabled = false;
            island.ShotDone += () =>
            {
                _camera.TakeOver();
                if (State != MatchState.Preparing) return;
                if (Formation) BeginForming();
                else BeginPlay();
            };
            island.PlayShot(cam, opening.pitch, opening.yaw, opening.distance, _config.cameraFov, _camera.At);
            HeadStart(CatIsland.ShotLength);
            return;
        }
        HeadStart(StartCountdown);
        Arrived();
    }

    // The field is there and the ship is in: to be drawn up on, or to fight on after the Ready.
    void Arrived()
    {
        if (Formation) BeginForming();
        else GetReady();
    }

    void GetReady()
    {
        Countdown = StartCountdown;
        Hand.Hold(StartCountdown);
        State = MatchState.Starting;
    }

    // Before the fight a short Ready: the field can be looked over, nothing moves, no card is played. Then Go, and
    // everything starts at once: the enemy's waves, the towers, the cards' cooldowns.
    const float StartCountdown = 1.5f;
    public float Countdown { get; private set; }

    // How long the Go stays up once the match is on (CardBattleHUD).
    public const float GoShown = 0.8f;

    float _readyIn = -1f;      // seconds until the Ready; -1: none

    // The match is on: the enemy's waves, the towers, the cards' cooldowns.
    // The level's energy, or the hunt's run, goes the moment its first fight is on, however it ends; until then the player may still turn back.
    public bool EnergySpent { get; private set; }

    void BeginPlay()
    {
        if (!Intro && !EnergySpent)
        {
            EnergySpent = true;
            if (Hunt != null) Collection.SpendHuntTurn(Hunt);
            else Collection.SpendEnergy(Collection.EnergyCost(LevelIndex));
        }
        SetOut();
        State = MatchState.Playing;
    }

    float _setOutIn = float.MaxValue;   // seconds until the enemy sets out, when it has a head start on the match

    void SetOut()
    {
        if (World.Playing) return;
        World.Playing = true;
        if (!Formation) World.Waves.Start();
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
        if (_finale > 0f) { Finale(Time.deltaTime); return; }
        if (Paused) return;
        if (DialogueActive) return;
        if (World != null && (State == MatchState.Preparing || State == MatchState.Starting))
        {
            if ((_setOutIn -= Time.deltaTime) <= 0f) SetOut();
            if (State == MatchState.Preparing && World.Playing) World.Tick();
        }
        if (State == MatchState.Preparing && _readyIn >= 0f && (_readyIn -= Time.deltaTime) <= 0f)
        {
            _readyIn = -1f;
            Arrived();
        }
        if (State == MatchState.Forming)
        {
            World.Tick();
            ReadKeys();
            if (State == MatchState.Forming) Form();
            MoveCamera();
            return;
        }
        if (State == MatchState.Resting)
        {
            World.Tick();
            return;
        }
        if (State == MatchState.Starting)
        {
            Countdown -= Time.deltaTime;
            Hand.Tick(Time.deltaTime);
            World.Tick();
            MoveCamera();
            if (Countdown > 0f) return;
            BeginPlay();
        }
        if (State != MatchState.Playing) return;

        Hand.Tick(Time.deltaTime);
        World.Tick();
        if (_focusRing != null && (Focused == null || !Focused.Health.IsAlive)) Focus(null);   // it fell

        if (Formation)
        {
            if (World.EnemiesStanding == 0 && !BossComing)
            {
                if (!RoundSettled()) { }   // a moment on the winners first
                else if (Round + 1 < Rounds) Rest();
                else End(MatchState.Won);
            }
            // Not while an admiral's skill is under way: it may still bring down the last of them, which wins.
            else if (World.AlliesStanding == 0 && !ChampionComing && !World.Casting) Beaten();
        }
        else if (World.PlayerBase == null) End(MatchState.Lost);
        else if (World.EnemyBase == null || World.Level.mode == LevelMode.Defend && World.Waves.Spent && World.EnemiesStanding == 0)
            End(MatchState.Won);
        if (State != MatchState.Playing) return;

        ReadKeys();
        MoveCamera();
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
        if (Formation && card != null && card.kind == CardKind.Troop) return State == MatchState.Forming && CanStand(card);
        return card != null && Hand.Ready(slot) && Economy.CanAfford(CostOf(card));
    }

    // A troop, spike wheel, wind, Dragon Palm, ice rain or hounds card is played the moment it is tapped: a troop comes out of the
    // base, a wheel rolls out of it, a wind blows from it, the rain crosses the lane, the hounds race down it, the dragon flies at the enemy's thickest spot (dragged, it lands
    // where it is dropped). Every other card is picked up and then placed on the map. On the ship a
    // troop card can be dragged too (BeginDrag): onto the fore deck, or a ranged one onto a hut; the fishing card is
    // picked up and placed into a free slot of the ship's fishing row.
    static bool PlayedOnTap(CardDef card) =>
        card.kind == CardKind.Troop || card.kind == CardKind.Roller || card.kind == CardKind.Wind ||
        card.kind == CardKind.DragonPalm || card.kind == CardKind.IceRain || card.kind == CardKind.Hounds;

    // While a guide teaches the huts, the slot of the card that may only be dragged onto one; -1 otherwise.
    public int HutOnly { get; set; } = -1;

    public void Select(int slot)
    {
        if (State == MatchState.Forming) { PickCard(slot); return; }
        if (slot >= 0 && slot == HutOnly) return;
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
                else if (tapped.kind == CardKind.IceRain || tapped.kind == CardKind.Hounds) played = World.CastSkill(tapped);
                else
                    World.DeployFromBase(tapped);
                if (played) Hand.Play(slot, once: Formation);
            }
            return;
        }
        Selected = Selected == slot || !Playable(slot) ? -1 : slot;
        if (Selected >= 0) Focus(null);
        var card = Hand?.Get(Selected);
        World?.ShowForbidden(card != null && card.kind == CardKind.Troop);
        World?.ShowBuildGrid(card != null && card.kind == CardKind.Camp);
    }

    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    // Test cheat, from the editor's card window: whether a card had now can join the match under way, and it doing so.
    public bool DebugCanDeal(CardDef card) => Hand != null && InHand(Level, card) && (Formation
        ? State == MatchState.Preparing || State == MatchState.Forming
        : State != MatchState.Won && State != MatchState.Lost);

    public void DebugDeal(CardDef card)
    {
        if (!DebugCanDeal(card)) return;
        Hand.Deal(card);
        Restand(card);
    }

    public void DebugAddGold(float amount) => Economy.Add(ResourceKind.Gold, amount);
    // Every enemy of the round falls.
    public void DebugClearRound()
    {
        if (State != MatchState.Playing) return;
        foreach (var enemy in World.Enemies.ToArray()) enemy.GetComponent<Damageable>().TakeDamage(1e9f, null);
    }

    // As it would come about: the losing base falls. A level won by outlasting the waves just ends.
    public void DebugEnd(bool won)
    {
        if (State != MatchState.Playing) return;
        if (Formation) { if (won) End(MatchState.Won); else Beaten(); return; }
        var loser = won ? World.EnemyBase : World.PlayerBase;
        if (won && Level.mode == LevelMode.Defend || loser == null) End(won ? MatchState.Won : MatchState.Lost);
        else loser.Health.TakeDamage(1e9f, null);
    }

    // The match is decided and saved; before the results are shown the base that fell is seen coming down.
    const float Aftermath = 1.2f;         // seconds the camera stays on what is left
    const float JoltSize = 0.05f, JoltTime = 0.18f;   // a troop's heavy blow, felt lightly
    // Won or fallen back, the camera stays as it is; after falling back it then glides over to the admiral. The game's first
    // battle won, it goes to the cats' base blowing up, and from there to the admiral; a duel won, to the beaten boss, if he has a word to say.
    const float StayFor = 1.4f, StayWon = 0.6f /* on top of WinnersFor */, StayAfterBlast = 0.5f, GlideToAdmiral = 0.6f, AdmiralSettles = 1.7f;
    float _finale;
    float _blastAt = -1f;       // what is left of the finale as the base that fell goes down; below 0 for none
    bool _toAdmiral, _toBeaten;
    public bool FinaleOver => _finale <= 0f;

    // Lost, but for a boss's battle: the player's side only falls back, and its admiral has a word to say about it.
    public bool Retreats => State == MatchState.Lost && Level.mode != LevelMode.Boss && Hunt == null;   // the admiral calls his side back; a hunt has none

    void BeginFinale(bool won)
    {
        bool first = Intro && won;
        if (first)
        {
            World.EnemyBase.Health.Invulnerable = false;
            World.EnemyBase.Health.TakeDamage(World.EnemyBase.Health.MaxHp, null);
        }
        bool fell = first || (won ? World.EnemyBase == null : World.PlayerBase == null);
        _toAdmiral = first || Formation && Retreats;
        _toBeaten = won && HasDuel && Level.talk.Any(t => t.won);
        if (Formation && !first && (_toAdmiral || won))
        {
            _finale = fell ? Collapse.Crumble + Collapse.Sink + StayAfterBlast : won ? StayWon : StayFor;
            if (_toAdmiral || _toBeaten) _finale += AdmiralSettles;
            _camera.Stay();
        }
        else
        {
            _finale = fell ? Collapse.Crumble + Collapse.Sink + Aftermath : Aftermath;
            if (_toAdmiral) _finale += AdmiralSettles;
            if (fell) HoldCamera(BattleView.BaseFalls, won ? LookOf(BattleView.BaseFalls) : World.PlayerBasePosition);
        }
        _blastAt = fell ? _finale - Collapse.Crumble : -1f;
        if (fell) _camera.Shake(.12f, 2f * Collapse.Crumble);
    }

    void Finale(float dt)
    {
        _finale -= dt;
        if (_finale <= _blastAt)
        {
            _blastAt = -1f;
            _camera.Shake(.4f, .8f);
        }
        if (_finale > AdmiralSettles) return;
        if (_toAdmiral) FaceAdmiral(GlideToAdmiral);
        else if (_toBeaten) FaceBeaten(GlideToAdmiral);
        _toAdmiral = _toBeaten = false;
    }

    int _cardsPlayed;

    void End(MatchState result)
    {
        State = result;
        bool won = result == MatchState.Won;
        DogCoinsWon = GemsWon = XpWon = 0;
        PrizesWon.Clear();
        Opened.Clear();
        GrantedCard = null;
        StarsWon = 0;
        ItemsWon.Clear();
        if (Intro && won) Collection.MarkTutorial(IntroScript.Id);
        // A hunt gives for the rounds cleared, and opens nothing.
        if (Hunt != null)
        {
            foreach (var prize in Collection.EndHunt(Hunt, HuntCleared))
                if (prize.kind == PrizeKind.Gems) GemsWon += prize.amount;
                else Prize.Gather(PrizesWon, prize);
            Collection.CountBattle(won, World.EnemiesDowned, _cardsPlayed);
        }
        // The intro gives nothing and opens nothing.
        else if (!Intro)
        {
            bool wonBefore = Collection.Won(LevelIndex), firstWin = won && !wonBefore;
            // Winning is starred by how many troops fell, in all its rounds.
            if (won)
            {
                CountFallen();
                StarsWon = CardCollection.StarsFor(_fell.Count);
                FirstClear = Collection.Stars(LevelIndex) == 0;
                Collection.RecordStars(LevelIndex, StarsWon);
            }
            DogCoinsWon = Collection.Reward(LevelIndex, won, firstWin, out int gems);
            GemsWon = gems;
            // A level not won yet teaches something even when lost; one won before does not.
            XpWon = firstWin ? _config.FirstWinXp(LevelIndex) : won ? _config.WinAgainXp(LevelIndex) : wonBefore ? 0 : _config.LossXp(LevelIndex);
            Collection.AddXp(XpWon);
            if (won) Opened = Collection.CompleteLevel(LevelIndex);
            // The first win of a level that gives a card hands it over, into the deck.
            string gift = Level.unlockCard;
            GrantedCard = firstWin && !string.IsNullOrEmpty(gift) ? gift : null;
            if (GrantedCard != null && !Collection.Grant(GrantedCard)) GrantedCard = null;
            if (won) ItemsWon.AddRange(Collection.DropItems(Level, firstWin));
            if (won)
                foreach (var shard in Collection.DropShards(Level, firstWin)) Prize.Gather(PrizesWon, shard);
            if (firstWin)
                foreach (var prize in Level.firstWinPrizes)
                {
                    Prize.Gather(PrizesWon, prize.Settled(Collection.GivePrize(prize)));
                }
            Collection.CountBattle(won, World.EnemiesDowned, _cardsPlayed);
        }
        World.Playing = false;
        PutDown();
        BeginFinale(won);
    }

    // Whatever the player was about to play goes back.
    void PutDown()
    {
        Select(-1);
        ShowSlots(null, null);
        if (_preview != null) ShowPreview(null, false, default, false);
        PoseTroop(null);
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

    // The player's hand on the camera (BattleCamera): dragging the field, unless the press took up a card. A press that
    // never travels far is a tap (see UpdatePlacement).
    void MoveCamera()
    {
#if UNITY_EDITOR
        DebugTurn();
#endif
        _camera.Hand(!Dragging && _pressed < 0, IsOverUi);
    }

    // A level's script shows what it wants seen, until it lets go.
    public void FollowWithCamera(Func<Vector3?> target, float distance) => _camera.Hold(target, distance);

    public void ReleaseCamera()
    {
        if (FinaleOver) _camera.Release();   // the finale keeps it, whoever had it before
    }

    // The camera for a skill's own shot: always in the game's first match, after it if the player wants it, and only a skill with a shot of its own (SkillShot)
    // takes it. The shot ends on the battle's view, so that view
    // is first moved, unseen behind the shot, to have in it where the skill lands.
    Camera SkillCamera(Vector3? landing)
    {
        if (!Intro && !_settings.FollowSkills) return null;
        if (landing is Vector3 at && !_camera.Held) _camera.BringIntoView(at);
        return _view;
    }

    // A card is played two ways: tap it and then tap the ground, or drag it from the hand onto the ground.
    // Either way the selected card shows where it would land until it is placed or cancelled.
    public bool Dragging { get; private set; }

    public bool BeginDrag(int slot)
    {
        if (State == MatchState.Forming)
        {
            if (!CanStand(Hand.Get(slot))) return false;
            LetGo();
            Selected = slot;
            return Dragging = true;
        }
        if (State != MatchState.Playing || !Playable(slot)) return false;
        var card = Hand.Get(slot);
        if (PlayedOnTap(card))
        {
            // Played by the tap itself (see Select); a troop card on the ship and the Dragon Palm are also dragged,
            // picked here without being played: the troop to the fore deck or a hut, the palm to any spot. In the game's
            // first match the palm always finds its own mark.
            bool drags = card.kind == CardKind.DragonPalm && !Intro || card.kind == CardKind.Troop && World != null && World.DeckDrops;
            if (!drags) return false;
            Selected = slot;
            Focus(null);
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
        if (State == MatchState.Forming) { DropCard(); return; }
        Dragging = false;
        var pointer = Pointer.current;
        if (pointer == null || !TryPlace(pointer.position.ReadValue())) Select(-1);
    }

    void UpdatePlacement()
    {
        var card = Hand.Get(Selected);
        var pointer = Pointer.current;
        bool onSlot = ShowSlots(card, pointer?.position.ReadValue());
        WatchFishRow(BattleWorld.GoesInFishSlot(card));
        if (card == null || pointer == null)
        {
            ShowPreview(null, false, default, false);
            PoseTroop(null);
            if (pointer != null && _camera.Pressed && !Panning && pointer.press.wasReleasedThisFrame
                && Ground(pointer.position.ReadValue(), out Vector3 tapped))
            {
                var guard = GuardUnder(pointer.position.ReadValue());
                if (StrayFishUnder(pointer.position.ReadValue())) World.TakeStrayFish();
                else if (guard != null) Focus(guard.GetComponent<BattleStructure>(), guard);
                else Focus(StructureUnder(pointer.position.ReadValue(), tapped));
            }
            return;
        }

        Vector2 screen = pointer.position.ReadValue();
        bool shown = Resolve(card, screen, out Vector3 at, out bool legal);
        bool ok = shown && legal && Hand.Ready(Selected) && Economy.CanAfford(CostOf(card));
        bool troop = ok && card.kind == CardKind.Troop && World.DeckDrops;
        ShowPreview(card, shown && !onSlot && !troop, at, ok);
        int hut = troop ? HutUnder(card, screen) : -1;
        if (hut >= 0) PoseTroop(card, World.DefenderPlace(hut), World.DefenderReach(card));
        else PoseTroop(troop ? card : null, new Vector3(at.x, 0f, at.z));

        if (Dragging) return;
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) { Select(-1); return; }
        if (shown && _camera.Pressed && !Panning && pointer.press.wasReleasedThisFrame) TryPlace(screen);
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
            _rangeRing.SetActive(active != null && card.Strikes);
        if (active == null) return;

        active.transform.position = at + (active == _preview ? Vector3.up * 0.06f : Vector3.zero);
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

    // An artillery shell's blast shows while it is being placed, a ring round where it would fall; so does a defender's reach.
    GameObject _rangeRing;
    float _rangeShown = -1f;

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
            case CardKind.Camp: World.BuildCamp(card, at); break;
            case CardKind.Shooter: World.BuildShooter(card, at); break;
            case CardKind.Barrier: World.BuildBarrier(card, at); break;
            case CardKind.Artillery:
            case CardKind.DragonPalm: World.Strike(card, at); break;
            case CardKind.Troop when World.DeckDrops:
                // Dragged onto the ship: up on a hut as a defender, or down on the fore deck where it was dropped.
                int hut = HutUnder(card, screen);
                if (hut >= 0) World.PostDefender(card, hut);
                else World.DeployOnDeck(card, at);
                break;
            case CardKind.Fishing: World.FillFishSlot(card, FishSlotUnder(screen)); break;
            default: World.DeployTroops(card, at); break;
        }

        Hand.Play(Selected, once: Formation);
        Select(-1);
        return true;
    }

    // Where the card would land under this screen point, and whether it may. False when the point is over the
    // HUD or off the ground.
    bool Resolve(CardDef card, Vector2 screen, out Vector3 at, out bool legal)
    {
        legal = false;
        if ((IsOverUi != null && IsOverUi(screen)) || !Ground(screen, out at)) { at = default; return false; }

        if (card.kind == CardKind.Troop && World.DeckDrops)
        {
            // On the ship: a hut takes a ranged troop that does not fly while it has room; the fore deck takes any
            // troop, let go anywhere aboard. Nowhere else does.
            int hut = HutUnder(card, screen);
            if (hut >= 0)
            {
                legal = World.CanPostDefender(card, hut);
                at = World.HutTop(hut);
            }
            else legal = Selected != HutOnly && World.CanDeployOnDeck(at = World.SnapToDeck(at));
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

    const float PickPixels = 30f;   // how near a finger must be to a thing standing on the field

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
        Watchtower best = null;
        float bestDist = PickPixels * 0.7f;
        foreach (var b in new[] { World.PlayerBase, World.EnemyBase })
        {
            if (b == null || !b.Health.IsAlive) continue;
            foreach (var w in b.GetComponents<Watchtower>())
            {
                if (w.Post == null || !w.Post.gameObject.activeInHierarchy) continue;
                float dist = OnScreen(screen, w.Post.position, GuardPickHeight);
                if (dist < bestDist) { bestDist = dist; best = w; }
            }
        }
        return best;
    }

    BattleStructure StructureUnder(Vector2 screen, Vector3 ground)
    {
        BattleStructure best = null;
        float bestDist = PickPixels;
        foreach (var s in World.Structures)
        {
            if (s == null || !s.Health.IsAlive) continue;
            bool isBase = s == World.PlayerBase || s == World.EnemyBase;
            if (!isBase && s.GetComponent<Watchtower>() == null) continue;
            Vector3 foot = s.transform.position;
            Vector3 flat = ground - foot;
            flat.y = 0f;
            if (flat.magnitude <= s.Health.HitRadius) return s;
            float dist = OnScreen(screen, foot, Mathf.Max(0.5f, s.Height));
            if (dist < bestDist) { bestDist = dist; best = s; }
        }
        return best;
    }

    // A card built into the fishing row brings the camera over the row as it is picked, unless a script has the camera.
    bool _overFishRow;

    void WatchFishRow(bool picked)
    {
        if (picked && !_overFishRow && !_camera.Held && World.FishSlotCount > 0)
            _camera.Go((FishPadAt(0) + FishPadAt(World.FishSlotCount - 1)) / 2f);
        _overFishRow = picked;
    }

    // How far a point on the screen is from something standing on the field, from its foot up to its height: picked on
    // screen, not on the ground, since a tap on a body lands on the ground well behind it.
    float OnScreen(Vector2 screen, Vector3 foot, float height)
    {
        Vector3 a = _view.WorldToScreenPoint(foot), b = _view.WorldToScreenPoint(foot + Vector3.up * height);
        if (a.z <= 0f) return float.MaxValue;
        Vector2 ab = (Vector2)(b - a), ap = screen - (Vector2)a;
        float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude) : 0f;
        return (ap - ab * t).magnitude;
    }

    // The nearest of a row of places within reach (screen pixels), each from its floor up past the head of who stands
    // there; -1 for none.
    int Nearest(Vector2 screen, int count, Func<int, Vector3> foot, float height, float reach)
    {
        int best = -1;
        for (int i = 0; i < count; i++)
        {
            float dist = OnScreen(screen, foot(i), height);
            if (dist < reach) { reach = dist; best = i; }
        }
        return best;
    }

    // The fish that leapt onto the deck, small and never still: a wide reach.
    bool StrayFishUnder(Vector2 screen) => World.Ship != null && World.Ship.FishAboard
        && OnScreen(screen, World.Ship.FishAboardAt, 0.3f) < Mathf.Max(PickPixels, Screen.height * 0.07f);

    // The hut pointed at, for a card that can go up on one: anywhere from its foot to the head of who stands on it.
    const float HutBody = 0.16f;   // its floor over the deck
    int HutUnder(CardDef card, Vector2 screen) => World == null || !BattleWorld.CanDefend(card) ? -1
        : Nearest(screen, World.HutCount, i => World.HutTop(i) + Vector3.down * HutBody, HutBody + 0.9f, Mathf.Max(PickPixels, Screen.height * 0.07f));

    // The slot of the ship's fishing row pointed at. The card goes nowhere else, so the finger may be well off it.
    int FishSlotUnder(Vector2 screen) =>
        World == null ? -1 : Nearest(screen, World.FishSlotCount, FishPadAt, 0.6f, Mathf.Max(PickPixels, Screen.height * 0.09f));

    // While a card that goes into a place of its own is picked, those places are marked. Huts, for a dragged ranged troop
    // that does not fly: open while there is room for one more defender. The fishing row, for a card built into it: the
    // free slots only.
    static readonly Vector2 HutPad = new Vector2(0.7f, 0.7f), FishPad = new Vector2(1.5f, 0.74f);
    const float HutArrow = 1.2f, FishArrow = 0.62f;
    readonly System.Collections.Generic.List<SlotMark> _hutMarks = new System.Collections.Generic.List<SlotMark>();
    readonly System.Collections.Generic.List<SlotMark> _fishMarks = new System.Collections.Generic.List<SlotMark>();

    // The middle of a fishing slot's pad: it runs from the rail to well behind the fisher.
    Vector3 FishPadAt(int slot) => World.FishSlotAt(slot) + World.Ship.transform.right * 0.3f;

    // screen: where the finger is, if there is one. True when it is on one of them.
    bool ShowSlots(CardDef card, Vector2? screen)
    {
        bool huts = World != null && card != null && Dragging && BattleWorld.CanDefend(card);
        bool fish = World != null && BattleWorld.GoesInFishSlot(card);
        int hut = huts && screen is Vector2 a ? HutUnder(card, a) : -1, slot = fish && screen is Vector2 b ? FishSlotUnder(b) : -1;
        bool playable = card != null && Hand.Ready(Selected) && Economy.CanAfford(CostOf(card));
        Mark(_hutMarks, HutPad, HutArrow, huts ? World.HutCount : 0, i => World.HutTop(i),
            i => World.CanPostDefender(card, i) && (i != hut || playable), hut);
        ShowForeDeck(World != null && World.DeckDrops && Dragging && card != null && card.kind == CardKind.Troop && Selected != HutOnly);
        Mark(_fishMarks, FishPad, FishArrow, fish ? World.FishSlotCount : 0, FishPadAt,
            i => World.CanFillFishSlot(card, i) ? i != slot || playable : (bool?)null, slot);
        return hut >= 0 || slot >= 0 && World.CanFillFishSlot(card, slot);
    }

    // The fore deck, open to any troop, while one is dragged.
    SlotMark _deckMark;

    void ShowForeDeck(bool shown)
    {
        if (!shown) { if (_deckMark != null) _deckMark.Hide(); return; }
        if (_deckMark == null) _deckMark = SlotMark.Create(_root, World.Ship.ForeDeckSize, HutArrow, _view.transform, fill: 0.35f);
        _deckMark.Show(World.Ship.ForeDeckAt, open: true, aimed: false, arrow: _posed == null);
    }

    // The troop a drop here would put down stands there already, with a ring at its reach when it is to stay there (0 for
    // none); no card for nobody.
    readonly System.Collections.Generic.Dictionary<TroopFigure, BlockFigure> _posing = new System.Collections.Generic.Dictionary<TroopFigure, BlockFigure>();
    BlockFigure _posed;

    void PoseTroop(CardDef card, Vector3 at = default, float reach = 0f)
    {
        BlockFigure figure = null;
        if (card != null)
        {
            var kind = card.troop.playerFigure;
            if (!_posing.TryGetValue(kind, out figure))
                _posing[kind] = figure = BlockFigure.Create(kind, _root, ModelScales.Of(kind));   // it faces the enemy's side, as the field does
            figure.transform.position = at;
            if (reach > 0f) ShowRing(reach, at);
        }
        if (_posed == figure) return;
        if (_posed != null) _posed.gameObject.SetActive(false);
        if (figure != null) figure.gameObject.SetActive(true);
        _posed = figure;
    }

    // open: whether there is room; null for a place not to be shown.
    void Mark(System.Collections.Generic.List<SlotMark> marks, Vector2 pad, float arrow, int count, Func<int, Vector3> at, Func<int, bool?> open, int aimed)
    {
        while (marks.Count < count) marks.Add(SlotMark.Create(_root, pad, arrow, _view.transform));
        for (int i = 0; i < marks.Count; i++)
        {
            if (i < count && open(i) is bool room) marks[i].Show(at(i), room, i == aimed);
            else marks[i].Hide();
        }
    }

    bool Ground(Vector2 screen, out Vector3 point)
    {
        point = default;

        var ray = _view.ScreenPointToRay(screen);
        var plane = new Plane(Vector3.up, Vector3.zero);
        if (!plane.Raycast(ray, out float t)) return false;
        point = ray.GetPoint(t);
        return true;
    }
}
