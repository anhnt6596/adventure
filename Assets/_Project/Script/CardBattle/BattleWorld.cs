using System.Collections.Generic;
using UnityEngine;

// What is on the battlefield and the rules for putting more on it. Built from the map's BattleMarkers.
public class BattleWorld
{
    const int EnemyTeam = Teams.FirstMonster;

    readonly CardBattleConfig _config;
    readonly MatchEconomy _economy;
    readonly Transform _root;
    const float ExitBeyondDeck = 1.5f;
    const float BastionRangeBonus = 1.2f;   // an enemy tower up on a bridge's bastion reaches further

    // One tile of the map in world units. Sight and attack ranges in the config are written in tiles.
    public static float Tile { get; private set; } = 2f;

    // A camp is a floor over its whole cell with its hut standing in the cell's north-west corner.
    public float CampFloorSide => CellSide * 0.9f;
    public Vector3 CampHutOffset
    {
        get
        {
            Footprint(CardKind.Camp, out _, out var hut);
            float d = CampFloorSide * 0.5f - hut.x * 0.5f - 0.1f;
            return new Vector3(-d, 0f, d);
        }
    }


    // Towers and camps stand on whole cells, in the middle of one.
    public Vector3 SnapToCell(Vector3 at)
        => _terrain != null && _terrain.WorldToCell(at, out int x, out int y) ? _terrain.CellToWorld(x, y) : at;
    readonly List<BattleStructure> _structures = new List<BattleStructure>();

    // Building slots: every cell splits into SlotsPerSide x SlotsPerSide small slots; a camp takes all of one cell's.
    // Nothing is built over a taken slot. A bastion and the base hold whole cells (_heldMiddles).
    public const int SlotsPerSide = 3;
    readonly Dictionary<Vector2Int, BattleStructure> _slots = new Dictionary<Vector2Int, BattleStructure>();
    readonly HashSet<Vector2Int> _heldMiddles = new HashSet<Vector2Int>();

    // A cell of the map as it lies in the world. Not Tile, what every range and speed is counted in: the land may be laid
    // smaller than its map.
    float CellSide => _terrain != null ? _terrain.CellSize * _terrain.transform.lossyScale.x : 2f;
    float SlotSize => CellSide / SlotsPerSide;
    // The outer corner of cell (0, 0), where slot (0, 0) starts.
    Vector3 SlotOrigin => _terrain != null
        ? _terrain.CellToWorld(0, 0) - new Vector3(CellSide, 0f, CellSide) * 0.5f
        : Vector3.zero;
    Vector3 SlotCentre(Vector2Int s) => SlotOrigin + new Vector3((s.x + 0.5f) * SlotSize, 0f, (s.y + 0.5f) * SlotSize);

    bool SlotFree(Vector2Int s)
    {
        Vector3 at = SlotCentre(s);
        if (!CellAt(at, out var cell) || _heldMiddles.Contains(cell) || !OnBuildGround(at)) return false;
        return !(_slots.TryGetValue(s, out var on) && Standing(on));
    }

    // The block of slots a building covers: side x side of them from its lower-left one.
    static IEnumerable<Vector2Int> Block(Vector2Int lowerLeft, int side)
    {
        for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
            yield return lowerLeft + new Vector2Int(x, y);
    }

    bool BlockFree(Vector2Int lowerLeft, int side)
    {
        foreach (var s in Block(lowerLeft, side)) if (!SlotFree(s)) return false;
        return true;
    }

    void Take(Vector2Int lowerLeft, int side, BattleStructure by)
    {
        foreach (var s in Block(lowerLeft, side)) _slots[s] = by;
    }

    // The block of side x side slots nearest a point: the one whose middle the point is closest to.
    Vector2Int BlockAt(Vector3 at, int side)
    {
        Vector3 local = (at - SlotOrigin) / SlotSize - Vector3.one * (side * 0.5f);
        return new Vector2Int(Mathf.RoundToInt(local.x), Mathf.RoundToInt(local.z));
    }

    Vector3 BlockMiddle(Vector2Int lowerLeft, int side) =>
        SlotOrigin + new Vector3(lowerLeft.x + side * 0.5f, 0f, lowerLeft.y + side * 0.5f) * SlotSize;

    // Where a building card's ghost sits: a camp on its cell; a shooter on its cell, or on a bridge at the nearest
    // tile's step along the middle of the deck.
    public Vector3 SnapBuilding(CardKind kind, Vector3 at)
    {
        if (kind == CardKind.Shooter && DeckUnder(at) is Bridge bridge)
        {
            Vector3 local = bridge.transform.InverseTransformPoint(at);
            var snapped = bridge.transform.TransformPoint(new Vector3(0f, 0f, Mathf.Round(local.z / Tile) * Tile));
            snapped.y = 0f;
            return snapped;
        }
        return SnapToCell(at);
    }

    // How far a spot is from the nearest bridge's deck, 0 on it.
    public float ToBridge(Vector3 at)
    {
        float nearest = float.MaxValue;
        foreach (var b in _bridges)
        {
            if (b == null || !(b.Shape is DeckRect deck)) continue;
            Vector3 local = b.transform.InverseTransformPoint(at);
            float x = Mathf.Max(0f, Mathf.Abs(local.x) - deck.width * 0.5f), z = Mathf.Max(0f, Mathf.Abs(local.z) - deck.length * 0.5f);
            nearest = Mathf.Min(nearest, Mathf.Sqrt(x * x + z * z));
        }
        return nearest;
    }

    Bridge DeckUnder(Vector3 at)
    {
        foreach (var b in _bridges)
            if (b != null && b.VolumeActive && b.Shape is DeckRect && b.Contains(at)) return b;
        return null;
    }

    Vector2Int CellBlock(Vector2Int cell) => cell * SlotsPerSide;

    bool CellAt(Vector3 at, out Vector2Int cell)
    {
        cell = default;
        if (_terrain == null || !_terrain.WorldToCell(at, out int x, out int y)) return false;
        cell = new Vector2Int(x, y);
        return true;
    }

    static bool Standing(BattleStructure s) => s != null && s.Health.IsAlive;
    TerrainGrid _terrain;
    int _enemyRegion = -1;
    GameObject _forbidden;

    Vector3 _playerBaseAt, _enemyBaseAt;

    // Each base fills 2x2 cells, centred on the road that runs out of it: a little short of two tiles a side.
    float BaseSide => CellSide * 1.8f;
    // The enemy's base, as much smaller as the land it stands on.
    float EnemyBaseRadius => _config.enemyBase.radius * CellSide / Tile;

    // The island's ship, standing in for the player's keep on the island (BattleIsland); null on the flat maps. Set
    // before Build.
    public DogShip Ship { get; set; }
    // The squares of a formation battle, the island's (CatIsland.Field). Set before Build.
    public BattleField Field { get; set; }
    // The cat base's look on a mixed island (BattleIsland); the cardboard fort by default.
    public CatFort.Style FortStyle { get; set; }
    public CatFort Fort { get; private set; }   // the cats' base itself, once built

    // The level being played: its enemy waves. Set before Build.
    public LevelDef Level { get; set; } = new LevelDef();
    public bool IsBase(GameObject go) =>
        go != null && (PlayerBase != null && go == PlayerBase.gameObject || EnemyBase != null && go == EnemyBase.gameObject);
    public BattleStructure PlayerBase { get; private set; }
    public BattleStructure EnemyBase { get; private set; }
    public IReadOnlyList<BattleStructure> Structures => _structures;
    public bool Playing { get; set; }

    // The fight holds its breath: every troop ends the blow it is at, then stands where it is, still alive to look at.
    public bool AtEase { get; set; }
    public EnemyWaves Waves { get; private set; }

    public Vector3 PlayerBasePosition => PlayerBase != null ? PlayerBase.transform.position : _playerBaseAt;
    public Vector3 EnemyBasePosition => EnemyBase != null ? EnemyBase.transform.position : _enemyBaseAt;

    public BattleWorld(CardBattleConfig config, MatchEconomy economy, Transform root)
    {
        _config = config;
        _economy = economy;
        _root = root;
    }

    // On an island the player's base is wherever the ship lies.
    Vector3 PlayerBaseOn(BattleMarker marker) => Ship != null ? Vector3.Scale(Ship.transform.position, new Vector3(1f, 0f, 1f)) : marker.Position;

    public bool Build(GameObject map, TerrainGrid terrain)
    {
        NavBlockers.Clear();
        _slots.Clear();
        _shooters.Clear();
        _barrierSlots.Clear();
        _heldMiddles.Clear();
        _terrain = terrain;
        if (terrain != null) Tile = terrain.CellSize;
        if (TroopsOnly && Field == null) { Debug.LogError("[CardBattle] a formation battle needs an island.", map); return false; }
        Board = TroopsOnly ? new BattleBoard(Field.Corner, BattleField.Columns, BattleField.Rows, BattleField.Side, OpenTo, GroundVersion)
            : new BattleBoard(SlotOrigin, (terrain != null ? terrain.Width : 40) * SlotsPerSide, (terrain != null ? terrain.Height : 40) * SlotsPerSide,
            SlotSize, OpenTo, GroundVersion);
        Waves = new EnemyWaves(Level.waves);
        EnemyLevel = Level.enemyLevel;
        EnemyColor = Level.enemyColor;
        var bridges = map.GetComponentsInChildren<Bridge>(true);
        _bridges = bridges;
        _chestsLaid = false;
        _bridgeFarEnd = null;
        var markers = map.GetComponentsInChildren<BattleMarker>(true);
        foreach (var m in markers)   // bridge exits are told apart by which end faces away from the enemy base
        {
            if (m.kind == BattleMarkerKind.EnemyBase) _enemyBaseAt = m.Position;
            if (m.kind == BattleMarkerKind.PlayerBase) _playerBaseAt = PlayerBaseOn(m);   // each base faces the other
        }
        foreach (var m in markers)
        {
            switch (m.kind)
            {
                case BattleMarkerKind.PlayerBase:
                    _playerBaseAt = PlayerBaseOn(m);
                    var keepStats = _config.playerBase.WithHp(_config.playerBase.hp * (1f + BaseHealthBoost));
                    if (Ship != null)
                    {
                        // On the island the base is the dogs' ship docked at the bridge's foot (BattleIsland).
                        var ship = Ship;
                        PlayerBase = Track(BattleStructure.Build("PlayerBase", _playerBaseAt, keepStats, Teams.Player, _root,
                            b => ship.Defend(b), ""));
                        ShipFootprint(ship);
                        WatchGarrison();
                    }
                    else
                    {
                        PlayerBase = Track(BattleStructure.Build("PlayerBase", m.Position, keepStats, Teams.Player, _root,
                            b => DogKeep.Build(b, BaseSide, BattleColors.PlayerStructure, _enemyBaseAt - m.Position).Height, ""));
                        PlayerBase.MakeSquare(_config.playerBase.radius);
                        WatchGarrison();
                    }
                    break;
                case BattleMarkerKind.EnemyBase when Level.mode == LevelMode.Boss:
                    _enemyBaseAt = m.Position;
                    var bossStats = Level.enemyBaseHp > 0f ? _config.boss.body.WithHp(Level.enemyBaseHp) : _config.boss.body;
                    BossCat boss = null;
                    EnemyBase = Track(BattleStructure.Build("Boss", m.Position, bossStats, EnemyTeam, _root,
                        b => (boss = BossCat.Build(b, this, _config.boss, Foe(_config.raiderCard), _playerBaseAt - m.Position)).Height, ""));
                    Barracks.AttachToWaves(EnemyBase, this, Waves, Foe(_config.raiderCard), Foe(_config.bruteCard),
                        TroopById(_config.archerTroop).stats, Level.waves.archerEvery, _config.bomber, Level.waves.bomberEvery, TroopById(_config.flyerTroop).stats, Level.waves.flyerEvery,
                        bossStats.radius + GateStep, BridgeExit(bridges, m.Position), EnemyTeam).Extras(ArmoredRaider, ArmoredBrute, Foe(_config.wizardCard), FlyingWizard);
                    break;
                case BattleMarkerKind.EnemyBase:
                    _enemyBaseAt = m.Position;
                    CatFort fort = null;
                    var baseStats = _config.enemyBase.WithHp(Level.enemyBaseHp > 0f ? Level.enemyBaseHp : _config.enemyBase.hp);
                    baseStats.radius = EnemyBaseRadius;
                    EnemyBase = Track(BattleStructure.Build("EnemyBase", m.Position,
                        baseStats, EnemyTeam, _root,
                        b => (fort = CatFort.Build(b, BaseSide, BattleColors.EnemyStructure, _playerBaseAt - m.Position, FortStyle)).Height, ""));
                    EnemyBase.MakeSquare(EnemyBaseRadius);
                    // In a level without them the guards are not there at all, not just idle.
                    if (!Level.enemyBaseGuards) fort.SendGuardsAway();
                    Fort = fort;
                    var catPosts = fort.Guards;
                    var catSpots = fort.GuardSpots;
                    for (int i = 0; i < catPosts.Length; i++)
                        Watchtower.Attach(this, EnemyBase, Tower(_config.baseGuard), 1f, catPosts[i], catSpots[i]);
                    // The enemy's waves march out of its base, as the player's troops do out of the player's.
                    Barracks.AttachToWaves(EnemyBase, this, Waves, Foe(_config.raiderCard), Foe(_config.bruteCard),
                        TroopById(_config.archerTroop).stats, Level.waves.archerEvery, _config.bomber, Level.waves.bomberEvery, TroopById(_config.flyerTroop).stats, Level.waves.flyerEvery,
                        EnemyBaseRadius + GateStep, BridgeExit(bridges, m.Position),
                        EnemyTeam).Extras(ArmoredRaider, ArmoredBrute, Foe(_config.wizardCard), FlyingWizard);
                    break;
                case BattleMarkerKind.EnemyTower:
                    BuildTower(Tower(_config.enemyTower), m.Position, EnemyTeam);
                    NavBlockers.Add(m.Position, Vector2.one * Tower(_config.enemyTower).stats.structure.radius * 2f);
                    break;
            }
        }

        bool ok = true;
        if (PlayerBase == null) { Debug.LogError("[CardBattle] map has no PlayerBase marker.", map); ok = false; }
        if (EnemyBase == null) { Debug.LogError("[CardBattle] map has no EnemyBase marker.", map); ok = false; }

        // Troops alone win or lose a formation battle: what bursts by a base does it nothing, and brings up no health bar over whoever sits there.
        if (TroopsOnly)
            foreach (var side in new[] { PlayerBase, EnemyBase })
                if (side != null) side.Health.Invulnerable = true;
        BuildBastions(map.GetComponentsInChildren<BattleBridgeArt>());
        if (!TroopsOnly) _bridgeFarEnd = BridgeEntry(bridges, _enemyBaseAt);   // in a formation battle they go for each other, in no lanes
        LayBattlefield();
        // A base stands on the corner its marker sits on and covers the 2x2 cells round it.
        foreach (var (ox, oz) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) })
        {
            if (!CellAt(_playerBaseAt + new Vector3(ox, 0f, oz) * (CellSide * 0.5f), out var baseCell)) continue;
            _heldMiddles.Add(baseCell);
        }
        if (terrain != null && EnemyBase != null && terrain.WorldToCell(_enemyBaseAt, out int ex, out int ey))
        {
            _enemyRegion = terrain.RegionOf(ex, ey);
            _forbidden = TerritoryOverlay.Build(terrain, _enemyRegion, BattleColors.Forbidden, _root);
            _forbidden.SetActive(false);
        }

        _frost = IceRain.For(this, AdmiralWith(CardKind.IceRain));
        _hounds = HoundPack.For(this, AdmiralWith(CardKind.Hounds));
        // The Fishing Dog is at his post from the start, before the Ready; he only counts once the match is on.
        StartFishing();
        if (ok && Level.mode == LevelMode.Formation) DrawUpEnemy(Level.formation);
        return ok;
    }

    // A formation battle: only troops are fought. The enemy's base falls by itself once they are all down.
    public bool TroopsOnly => Level.mode == LevelMode.Formation;

    // Where the player's troops are drawn up: the ship's fore deck, for its bow faces the enemy.
    public FormationGrid DeckFormation => Field.Deck;

    // The enemy stands on the bridge, from the moment the island is seen.
    // Returns the last of them.
    public Troop DrawUpEnemy(FormationSpot[] spots)
    {
        var ground = Field.Enemy;
        Troop last = null;
        foreach (var spot in spots)
        {
            Vector3 at = ground.At(spot.row, spot.column);
            bool behind = spot.row == ground.Rows && spot.column < ground.Columns;   // on the free row before the base: it walks on when the fight is its own
            if (!behind && !Field.Contains(at))
            {
                Debug.LogError($"[CardBattle] formation spot {spot.row}, {spot.column} is off the board.");
                continue;
            }
            var def = TroopById(spot.id);
            last = SpawnTroop(def.displayName, at, def.stats, EnemyTeam, TroopRole.Offensive, spot.level);
        }
        return last;
    }

    // The middle of the squares the two sides fight on, or of the bridge they meet on; without either, midway between the bases.
    public Vector3 FieldMiddle
    {
        get
        {
            if (Field != null) return Field.Middle;
            foreach (var b in _bridges) if (b != null) return b.transform.position;
            return (PlayerBasePosition + EnemyBasePosition) * 0.5f;
        }
    }

    // A troop of the player's put somewhere else before the fight, its lane going with it.
    public void Station(Troop troop, Vector3 at)
    {
        troop.PutAt(at);
        Gate(out Vector3 gate, out _, out Vector3 across);
        SetLane(troop, at, gate, across);
        SpawnSmoke.At(at);
    }

    // ...or taken off the field.
    public void Dismiss(Troop troop)
    {
        if (troop == null) return;
        _allies.Remove(troop);
        if (_enemies.Remove(troop)) _enemiesUp--;
        SpawnSmoke.At(troop.transform.position);
        Object.Destroy(troop.gameObject);
    }

    // Player troops standing.
    public IReadOnlyList<Troop> Allies => _allies;
    readonly List<Troop> _allies = new List<Troop>();
    // How many of them the fight goes on with: those too that are about to come out of one that died.
    public int AlliesStanding => _allies.Count + _unborn[0];

    // What a dead troop leaves (TroopStats.leaves): counted as standing from its death on. Answers the call that brings
    // them out where it burst, springing off to either side, to go on as it was going.
    readonly int[] _unborn = new int[2];   // the player's, the enemy's
    const float BroodGap = 0.72f;          // between two of them as they land, world units

    public System.Action<Vector3> Brood(Troop parent)
    {
        var stats = parent.Stats;
        var origin = parent.Origin;
        int team = parent.Team, side = team == EnemyTeam ? 1 : 0, count = stats.leavesCount;
        var role = parent.Role;
        var waypoint = parent.Waypoint;
        Vector3 ahead = parent.FacingDir, across = Vector3.Cross(Vector3.up, ahead).normalized;
        _unborn[side] += count;
        return at =>
        {
            _unborn[side] -= count;
            at.y = 0f;
            var def = TroopById(stats.leaves);
            if (def == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 off = across * ((i - (count - 1) * 0.5f) * BroodGap);
                for (int k = 0; k < 4 && !Walkable(at + off); k++) off *= 0.5f;   // near the water's edge
                var troop = SpawnTroop(def.displayName, at + off, stats.young ?? def.stats, team, role);
                troop.CameOutOf(origin);
                troop.Face(ahead);
                if (waypoint.HasValue) troop.SetWaypoint(waypoint.Value);
                troop.SpringFrom(at);
            }
        };
    }

    // Left standing where a troop was, in its place (Troop.SlipAway). It is no troop to be counted, and goes with the one
    // it stands for.
    public Troop SetDoll(Troop of, string id, float hp)
    {
        var def = TroopById(id);
        var stats = def.stats.Copy();
        stats.hp = hp;
        var doll = Troop.Spawn(def.displayName, of.transform.position, stats, of.Team, of.Role, this, _root);
        doll.StandFor(of);
        return doll;
    }

    // Whether a troop of the team's can stand there: ground or deck, and nothing built on it.
    public static bool Stands(Vector3 at, int team) => Walkable(at) && !NavBlockers.Contains(at, team);

    // How far along that way, up to length, the ground goes on without a break or anything built on it, a little short of
    // the edge.
    public static float ClearWay(Vector3 from, Vector3 way, float length, int team)
    {
        const float Step = 0.1f, Rim = 0.2f;
        float clear = 0f;
        while (clear < length && Stands(from + way * (clear + Rim), team)) clear += Step;
        return Mathf.Min(clear, length);
    }

    // The squares troops stand on and walk by.
    public BattleBoard Board { get; private set; }

    // As Stands, the two bases counted in: the player's own troops walk through theirs.
    bool OpenTo(Vector3 at, int team) => Stands(at, team) && !On(EnemyBase, at) && (team == Teams.Player || !On(PlayerBase, at));

    static bool On(BattleStructure s, Vector3 at) => Standing(s)
        && Mathf.Abs(at.x - s.transform.position.x) < s.RectHalf.x && Mathf.Abs(at.z - s.transform.position.z) < s.RectHalf.y;

    int GroundVersion() => ((CollisionSystem.Instance != null ? CollisionSystem.Instance.Query.WalkVersion : 0), NavBlockers.Version,
        Standing(EnemyBase), Standing(PlayerBase)).GetHashCode();

    // Ground or deck, not water.
    public static bool Walkable(Vector3 at) => CollisionSystem.Instance == null || CollisionSystem.Instance.IsWalkable(at);

    public float HurtManaCap => _config.hurtManaCap;
    public ManaRate ManaRateOf(TroopClass troop)
    {
        foreach (var rate in _config.mana) if (rate.troop == troop) return rate;
        return default;
    }

    // A troop's skill came down here.
    public event System.Action<Vector3> HeavyBlow;
    const float HeavyScar = 0.45f;   // tiles its cracks run
    public void LandHeavyBlow(Vector3 at)
    {
        GroundScar.Show(at, HeavyScar * Tile);
        Jolt(at);
    }

    // The same from something long brought down flat, lying from one spot to the other.
    const float LongWide = BattleField.Side * 0.9f;      // a touch less than what it hurts, a square: to be hit is never a surprise
    const float LongCracks = BattleField.Side * 0.35f;   // how far its cracks reach
    public void LandHeavyBlow(Vector3 at, Vector3 from, Vector3 to)
    {
        GroundScar.Show(from, to, LongWide, LongCracks);
        Jolt(at);
    }

    void Jolt(Vector3 at)
    {
        HitSpark.Heavy(at);
        HeavyBlow?.Invoke(at);
    }

    public void Tick()
    {
        if (Playing)
        {
            Waves.Tick(UnityEngine.Time.deltaTime);
            RainTreasure(UnityEngine.Time.deltaTime);
            StrayFish(UnityEngine.Time.deltaTime);
        }
        LayChests();
        StartFishing();
        OpenBaseCamp();
    }

    // Gold chests on the bridge, laid once as the field comes up, before the countdown ends, and not replaced. The deck, clear of its ends,
    // is cut along its length into as many stretches as there are chests, one chest somewhere in each, so they lie
    // apart: with two, one on either half. Counted as the enemy's, so the enemy leaves them be and the player's
    // troops may break them open, as loot (see Loot).
    Bridge[] _bridges = new Bridge[0];
    bool _chestsLaid;

    void LayChests()
    {
        if (_chestsLaid || _bridges.Length == 0) return;
        _chestsLaid = true;
        _chestBridge = _bridges[Random.Range(0, _bridges.Length)];
        if (!(_chestBridge.Shape is DeckRect deck)) return;
        float halfL = Mathf.Max(0f, deck.length * 0.5f - BattleBridgeArt.BastionSize - 0.5f);
        int n = Level.chests >= 0 ? Level.chests : _config.chestCount;
        int gold = Level.chestGold >= 0 ? Level.chestGold : _config.chestGold;
        if (n > 0 && Level.chestSpot >= 0f)
        {
            SpawnChest(OnBridge(Level.chestSpot), gold);
            return;
        }
        var bridge = _chestBridge;
        // In the middle of each even stretch of the deck: one chest sits mid-bridge, two each on their own half.
        for (int i = 0; i < n; i++)
        {
            Vector3 at = bridge.transform.TransformPoint(new Vector3(0f, 0f, -halfL + 2f * halfL * (i + 0.5f) / n));
            at.y = 0f;
            SpawnChest(at, gold);
        }
    }

    Bridge _chestBridge;   // the bridge the chests lie on

    // A point along the chests' bridge, from the player's end (0) to the enemy's (1), clear of its ends.
    Vector3 OnBridge(float spot) => OnBridge(_chestBridge, spot);

    Vector3 OnBridge(Bridge bridge, float spot)
    {
        var deck = (DeckRect)bridge.Shape;
        float halfL = Mathf.Max(0f, deck.length * 0.5f - BattleBridgeArt.BastionSize - 0.5f);
        Vector3 a = bridge.transform.TransformPoint(new Vector3(0f, 0f, -halfL));
        Vector3 b = bridge.transform.TransformPoint(new Vector3(0f, 0f, halfL));
        if ((a - _enemyBaseAt).sqrMagnitude < (b - _enemyBaseAt).sqrMagnitude) (a, b) = (b, a);
        Vector3 at = Vector3.Lerp(a, b, Mathf.Clamp01(spot));
        at.y = 0f;
        return at;
    }

    // Treasure chests from a passive card: one falls on a random spot of a random bridge every TreasureEvery
    // seconds of play, holding gold between TreasureGold's bounds.
    public float TreasureEvery { get; set; }
    public Vector2Int TreasureGold { get; set; }
    float _treasureIn = -1f;

    void RainTreasure(float dt)
    {
        if (TreasureEvery <= 0f || _bridges.Length == 0) return;
        if (_treasureIn < 0f) _treasureIn = TreasureEvery;
        _treasureIn -= dt;
        if (_treasureIn > 0f) return;
        _treasureIn += TreasureEvery;
        var bridge = _bridges[Random.Range(0, _bridges.Length)];
        if (bridge.Shape is DeckRect)
            DropChest(OnBridge(bridge, Random.Range(0.15f, 0.85f)), Random.Range(TreasureGold.x, TreasureGold.y + 1));
    }

    // For a level's script: a gold chest dropped from the sky mid-match, holding gold, on a spot of the field.
    public void DropChest(Vector3 at, int gold)
    {
        at.y = 0f;
        SpawnChest(at, gold).gameObject.AddComponent<FallIn>();
    }

    BattleStructure SpawnChest(Vector3 at, int gold)
    {
        GoldChest box = null;
        var chest = Track(BattleStructure.Build("GoldChest", at, _config.goldChest, EnemyTeam, _root,
            b => (box = GoldChest.Build(b, _config.goldChest.radius * 2f)).Height, "Gold Chest"));
        chest.Loot = true;
        // Its body stops troops, so the paths go round it rather than walking into it.
        NavBlockers.Add(at, Vector2.one * _config.goldChest.radius * 2f);
        chest.Health.Died += _ =>
        {
            NavBlockers.Remove(at);
            box.Shatter();
            MakeGold(at + Vector3.up * 0.4f, gold);
        };
        return chest;
    }

    // Shown while a troop card is picked: where it may not go.
    public void ShowForbidden(bool show)
    {
        if (_forbidden != null) _forbidden.SetActive(show);
    }

    // Shown while a building card is picked: every slot of the build ground, the free ones green and the taken ones
    // red, a gap between slots drawing the grid. Drawn afresh each time, as buildings come and go.
    const float GridCellShare = 0.9f;
    GameObject _gridFree, _gridTaken;

    public void ShowBuildGrid(bool show)
    {
        if (_gridFree != null) Object.Destroy(_gridFree);
        if (_gridTaken != null) Object.Destroy(_gridTaken);
        _gridFree = _gridTaken = null;
        if (!show || _terrain == null) return;

        var free = new List<Vector3>();
        var taken = new List<Vector3>();
        for (int y = 0; y < _terrain.Height * SlotsPerSide; y++)
        for (int x = 0; x < _terrain.Width * SlotsPerSide; x++)
        {
            var slot = new Vector2Int(x, y);
            Vector3 at = SlotCentre(slot);
            if (!OnBuildGround(at)) continue;
            (SlotFree(slot) ? free : taken).Add(at);
        }
        float side = SlotSize * GridCellShare;
        _gridFree = TerritoryOverlay.Cells(free, side, BattleColors.BuildFree, _root);
        _gridTaken = TerritoryOverlay.Cells(taken, side, BattleColors.BuildTaken, _root);
    }

    // The far end of the bridge nearest a point: the end away from the enemy base, a little past the deck.
    Vector3? BridgeExit(Bridge[] bridges, Vector3 near) => BridgeEnds(bridges, near)?.exit;

    // The near end of the same bridge: where troops from that side step onto it.
    Vector3? BridgeEntry(Bridge[] bridges, Vector3 near) => BridgeEnds(bridges, near)?.entry;

    (Vector3 exit, Vector3 entry)? BridgeEnds(Bridge[] bridges, Vector3 near)
    {
        Bridge best = null;
        float bestSq = float.MaxValue;
        foreach (var b in bridges)
        {
            float sq = (b.transform.position - near).sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; best = b; }
        }
        if (best == null) return null;

        var bounds = new Bounds(best.transform.position, Vector3.zero);
        foreach (var r in best.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
        Vector3 along = best.transform.forward;
        along.y = 0f;
        along.Normalize();
        float half = Mathf.Abs(along.x) * bounds.extents.x + Mathf.Abs(along.z) * bounds.extents.z;
        Vector3 a = bounds.center + along * (half + ExitBeyondDeck);
        Vector3 b2 = bounds.center - along * (half + ExitBeyondDeck);
        bool aFar = (a - _enemyBaseAt).sqrMagnitude > (b2 - _enemyBaseAt).sqrMagnitude;
        Vector3 exit = aFar ? a : b2, entry = aFar ? b2 : a;
        exit.y = entry.y = 0f;

        return (exit, entry);
    }

    static Vector2 Flat(Vector3 v) => v.sqrMagnitude > 1e-6f ? new Vector2(v.x, v.z).normalized : Vector2.zero;

    public float DeployTime => _config.deployTime;

    // A deck card by id; the enemy's units are drawn from these too, and from the cards put away as well.
    CardDef Card(string id)
    {
        foreach (var c in _config.deck)
            if (c != null && c.id == id) return c;
        foreach (var c in _config.shelved)
            if (c != null && c.id == id) return c;
        throw new System.ArgumentException($"[CardBattle] no deck card '{id}'");
    }

    public System.Collections.Generic.IReadOnlyList<TroopDef> Troops => _config.troops;

    public TroopDef TroopById(string id)
    {
        foreach (var t in _config.troops)
            if (t != null && t.id == id) return t;
        throw new System.ArgumentException($"[CardBattle] no troop '{id}'");
    }

    public TowerDef Tower(string id)
    {
        foreach (var t in _config.towers)
            if (t != null && t.id == id) return t;
        throw new System.ArgumentException($"[CardBattle] no tower '{id}'");
    }

    // A spike wheel card: the wheel sets off from the front of the player's base, down the road and over the bridge.
    public void RollWheel(CardDef card)
    {
        Vector3 toward = EnemyBasePosition - PlayerBasePosition;
        toward.y = 0f;
        Vector3 dir = toward.sqrMagnitude > 1e-6f ? toward.normalized : Vector3.forward;
        Vector3 from = GateOf(PlayerBasePosition, dir);
        from.y = 0f;
        // As far as the bridge's far end, measured along the way it rolls; with no bridge, to the enemy base.
        Vector3 end = _bridgeFarEnd ?? EnemyBasePosition;
        float length = Mathf.Max(0.5f, Vector3.Dot(end - from, dir));
        var roller = card.roller;
        if (Boost(card) != 1f)
            roller = new RollerStats { damage = roller.damage * Boost(card), speed = roller.speed, width = roller.width };
        SpikeWheel.Launch(from, dir, length, roller, Teams.Player, _root);
    }

    Vector3? _bridgeFarEnd;   // the enemy's end of the bridge

    // Enemy troops standing, in the order they came out.
    public IReadOnlyList<Troop> Enemies => _enemies;
    readonly List<Troop> _enemies = new List<Troop>();

    // An admiral's strike played on a tap: at the enemy troops' thickest spot, the one whose burst would catch the most
    // of them (nearest the player's base among equals); at the enemy's base when none is out. It takes a while to land, so
    // the spot is where they will be by then, not where they are.
    public void StrikeCrowd(CardDef card, bool filmed = true)
    {
        float reach = card.artillery.radius * Tile;
        Vector3 best = EnemyBasePosition;
        int most = 0;
        float nearest = float.MaxValue;
        var ahead = new List<(Vector3 at, float body)>();
        foreach (var enemy in _enemies)
        {
            if (enemy == null) continue;
            Vector3 there = enemy.PositionIn(StrikeDelay(card, enemy.transform.position));
            ahead.Add((enemy.PositionIn(StrikeDelay(card, there)), enemy.BodyRadius));   // a nearer spot is reached sooner
        }
        foreach (var (at, _) in ahead)
        {
            if (!CanStrike(at)) continue;
            int caught = 0;
            foreach (var other in ahead)
                if ((other.at - at).magnitude <= reach + other.body) caught++;
            float home = (at - PlayerBasePosition).sqrMagnitude;
            if (caught < most || caught == most && home >= nearest) continue;
            (best, most, nearest) = (at, caught, home);
        }
        Strike(card, best, filmed);
    }

    IceRain _frost;
    HoundPack _hounds;

    // The player's admiral, down among his troops for a duel (LevelDef); null while he sits aboard, and once he has fallen.
    public Troop Champion { get; private set; }
    // ...his figure, there after his fall too.
    public BlockFigure ChampionFigure { get; private set; }

    // His skill is cast from there on from where he stands. He walked up to the spot: no puff of smoke.
    public Troop CallChampion(CardDef card, Vector3 at)
    {
        var stats = Leveled(card, card.troop);
        stats.skill = card.troopSkill;   // an admiral has his skill from the first, whatever his color
        _championCard = card;
        Champion = SpawnTroop(card.displayName, at, stats, Teams.Player, TroopRole.Offensive);
        ChampionFigure = Champion.Figure;
        Gate(out Vector3 gate, out _, out Vector3 across);
        SetLane(Champion, at, gate, across);
        if (ChampionFigure.Moves is AdmiralOnFoot foot && card.kind == CardKind.DragonPalm) _caster = DragonPalmVisual.OnFoot(foot, _root);
        return Champion;
    }

    CardDef _championCard;

    // The Guild Master on his feet casts his palm where his foes are thickest, the camera staying where it is. False while the last one is on its way.
    public bool ChampionPalms()
    {
        if (_caster == null || _caster.Casting) return false;
        StrikeCrowd(_championCard, filmed: false);
        return true;
    }

    // Whoever casts the Dragon Palm; null when he is not here.
    DragonPalmVisual GuildMaster => _caster != null ? _caster : _caster = DragonPalm.Seated(Ship);
    DragonPalmVisual _caster;

    CardDef AdmiralWith(CardKind skill) =>
        System.Array.Find(_config.deck, c => c != null && c.kind == CardKind.Admiral && c.skill == skill);

    // An admiral's skill that needs no aim: the ice rain, the hounds. False when he is not there to cast it, or still at
    // his last cast.
    public bool CastSkill(CardDef card)
    {
        var follow = SkillCamera?.Invoke(null);
        return card.kind == CardKind.IceRain ? _frost != null && _frost.Cast(follow) : _hounds != null && _hounds.Cast(follow);
    }

    // An admiral's skill is under way: what it does may still decide the battle.
    public bool Casting => _caster != null && _caster.Casting || _frost != null && _frost.Casting || _hounds != null && _hounds.Casting;

    // A wind card: it blows from the player's base toward the enemy's for its seconds.
    public void Blow(CardDef card)
    {
        var wind = card.wind;
        if (Boost(card) != 1f) wind = new WindStats { seconds = wind.seconds, strength = wind.strength * Boost(card) };
        Wind.Blow(this, wind, _root);
    }

    // The way the wind carries the enemy: back from the player's base to its own.
    public Vector3 Downwind
    {
        get
        {
            Vector3 toward = EnemyBasePosition - PlayerBasePosition;
            toward.y = 0f;
            return toward.sqrMagnitude > 1e-6f ? toward.normalized : Vector3.forward;
        }
    }

    // Enemy troops standing, counted from spawn to fall: not by IsAlive, which a body only reads true from its first
    // frame.
    public int EnemiesStanding => _enemiesUp + _unborn[1];
    int _enemiesUp;
    // Enemy troops downed this match.
    public int EnemiesDowned { get; private set; }

    // Every enemy troop as it comes out, for a level's script to watch.
    public event System.Action<Troop> EnemySpawned;
    // An enemy troop that has a card's numbers has that troop's skill too, which the level's color opens (EnemyColor).
    TroopStats Foe(string cardId)
    {
        if (_foes.TryGetValue(cardId, out var foe)) return foe;
        var card = Card(cardId);
        foe = card.troop.Copy();
        foe.skill = card.troopSkill;
        return _foes[cardId] = foe;
    }
    readonly Dictionary<string, TroopStats> _foes = new Dictionary<string, TroopStats>();

    // The raider and the brute in armor: the same but for the armor, a little slower, and dressed for it.
    TroopStats ArmoredRaider => Armored(Foe(_config.raiderCard));
    TroopStats ArmoredBrute => Armored(Foe(_config.bruteCard));

    // The witch on a broomstick: the witch's own troop, up in the air.
    TroopStats FlyingWizard
    {
        get
        {
            var flying = Foe(_config.wizardCard).Copy();
            flying.flying = true;
            flying.enemyFigure = TroopFigure.FlyingWizardCat;
            return flying;
        }
    }

    TroopStats Armored(TroopStats plain)
    {
        var armored = plain.Copy();
        armored.armor = _config.armoredArmor;
        armored.speed = plain.speed * _config.armoredSpeed;
        armored.enemyFigure = BlockFigure.ArmoredLook(plain.enemyFigure);
        return armored;
    }

    // The level the enemy's troops come out at: the stage level's own, from Build.
    public int EnemyLevel
    {
        get => _enemyLevel;
        set
        {
            _enemyLevel = Mathf.Max(1, value);
            _grown.Clear();
        }
    }
    int _enemyLevel = 1;

    // The main color they come out at, the stage level's own too: it opens their skills and passives.
    public int EnemyColor
    {
        get => _enemyColor;
        set
        {
            _enemyColor = value;
            _grown.Clear();
        }
    }
    int _enemyColor;
    readonly Dictionary<(TroopStats plain, int level), TroopStats> _grown = new Dictionary<(TroopStats plain, int level), TroopStats>();   // by its level-1 stats and its level

    // An enemy troop's stats at that level and color, the same object every time.
    TroopStats AtEnemyLevel(TroopStats plain, int level)
    {
        if (_grown.TryGetValue((plain, level), out var grown)) return grown;
        var open = plain.Opened(_enemyColor, _config.skillGrade);
        if (level == 1) return _grown[(plain, level)] = open;
        float factor = Mathf.Pow(1f + _config.enemyLevelStats, level - 1);
        grown = open.Scaled(factor);
        grown.deathBlast *= factor;
        return _grown[(plain, level)] = grown;
    }

    // level: an enemy's own; 0 for EnemyLevel.
    public Troop SpawnTroop(string name, Vector3 at, TroopStats stats, int team, TroopRole role, int level = 0)
    {
        if (level <= 0) level = EnemyLevel;
        if (team == EnemyTeam) stats = AtEnemyLevel(stats, level);
        var troop = Troop.Spawn(name, at, stats, team, role, this, _root);
        if (team == EnemyTeam) troop.EnemyLevel = level;
        if (team == EnemyTeam)
        {
            _enemiesUp++;
            _enemies.Add(troop);
            troop.GetComponent<Damageable>().Died += _ =>
            {
                _enemiesUp--;
                EnemiesDowned++;
                _enemies.Remove(troop);
            };
            EnemySpawned?.Invoke(troop);
        }
        else
        {
            _allies.Add(troop);
            troop.GetComponent<Damageable>().Died += _ => _allies.Remove(troop);
        }
        return troop;
    }

    // The player's card levels, from the collection outside the match: a card above level 1 puts out stronger
    // troops, walls and wheels, and its towers start on the matching upgrade. The enemy's troops go by EnemyLevel.
    public System.Func<CardDef, int> LevelOf { get; set; } = _ => 1;
    // Chance each bone the player's troops throw flies giant, and the times an ordinary bone's damage it does,
    // from passive cards.
    public float GiantBone { get; set; }
    public float GiantBoneDamage { get; set; } = 1f;
    // The player's arrows' poison, from passive cards: the share of full health a second takes, and for how long.
    public float ArrowPoison { get; set; }
    public float ArrowPoisonSeconds { get; set; }

    // The player's garrison, from a passive card: troops of the card it names, at the player's level of that card,
    // sent out of the base the first time its health falls below each of the card's thresholds. Plain troops of
    // that card once out, the same as if it had been played.
    public CardDef Garrison { get; set; }
    // The player's base's extra health from passive cards, as a share of its own.
    public float BaseHealthBoost { get; set; }
    int _garrisonCalled;   // thresholds passed so far, highest first

    void WatchGarrison()
    {
        if (Garrison == null || PlayerBase == null) return;
        var health = PlayerBase.Health;
        health.HealthChanged += () =>
        {
            if (!health.IsAlive || health.MaxHp <= 0f) return;
            var at = Garrison.garrisonAt;
            float share = health.Hp / health.MaxHp;
            while (_garrisonCalled < at.Length && share < at[_garrisonCalled])
            {
                _garrisonCalled++;
                CallGarrison();
            }
        };
    }

    void CallGarrison()
    {
        var card = Card(Garrison.garrison);
        if (card == null) return;
        int n = Garrison.GarrisonAt(LevelOf(Garrison));
        Vector3 at = TroopSpawnPoint;
        float spread = card.troop.bodyRadius * 3f;
        for (int i = 0; i < n; i++)
        {
            Vector3 offset = n == 1 ? Vector3.zero : Quaternion.Euler(0f, 360f * i / n, 0f) * Vector3.forward * spread;
            if (!CanDeployTroop(at + offset)) offset = Vector3.zero;
            SpawnTroop(card.displayName, at + offset, Leveled(card, card.troop), Teams.Player, TroopRole.Offensive)
                .BeginDeploy(_config.deployTime);
        }
    }

    // How much stronger what a card fields is: its level's, times its stars'.
    public float Boost(CardDef card) => card.StatsAt(LevelOf(card)) * StarBoost(card);
    public float StarBoost(CardDef card) => 1f + (Gear != null ? Gear(card).stars : 0f);

    // A card's troops as they go out: scaled to its level and its gear, tougher and harder on buildings for its
    // colors. They look the same at every level, star and color.
    TroopStats Leveled(CardDef card, TroopStats stats)
    {
        var leveled = Raised(card, stats);
        leveled.skill = card.troopSkill;
        leveled = leveled.Opened(card.Grade(Gear != null ? Gear(card).color : 0), _config.skillGrade);
        if (!string.IsNullOrEmpty(leveled.leaves) && TroopById(stats.leaves) is TroopDef young) leveled.young = Raised(card, young.stats);
        return leveled;
    }

    TroopStats Raised(CardDef card, TroopStats stats)
    {
        var (_, gear, color) = Gear != null ? Gear(card) : default;
        var leveled = stats.Scaled(Boost(card));
        leveled.Wear(gear);
        leveled.Follow(Team);
        leveled.armor += card.ColorPerk(color, PerkKind.Armor) + (ArmorUp.TryGetValue(card.id, out float up) ? up : 0f);
        leveled.structureDamage *= 1f + card.ColorPerk(color, PerkKind.StructureDamage);
        return leveled;
    }

    // What the player has made of a card: how much stronger its stars make it, as a share, what its items give, and its color.
    public System.Func<CardDef, (float stars, GearGain gear, int color)> Gear { get; set; }

    // The camera that goes with a skill's cast, if it is to follow this one, given where the skill lands when it was
    // aimed.
    public System.Func<Vector3?, Camera> SkillCamera { get; set; }

    // What the player's admirals give all of their troops.
    public TeamGain Team { get; set; }

    // Day or night, for the whole battle: some troops' passives go by it.
    public BattleHour Hour { get; set; }

    // Armor the passive cards add to troop cards' troops, by card id.
    public IReadOnlyDictionary<string, float> ArmorUp { get; set; } = new Dictionary<string, float>();

    // The fishers landing meat, and every sum of meat made, by a catch or a chest. Whoever listens counts it (the
    // HUD, which also pops it up where it was made); with nobody listening it counts here.
    readonly List<Fisher> _fishers = new List<Fisher>();
    public event System.Action<Vector3, int> GoldMade;
    public void AddFisher(Fisher fisher) => _fishers.Add(fisher);
    public void RemoveFisher(Fisher fisher) => _fishers.Remove(fisher);
    public IReadOnlyList<Fisher> Fishers => _fishers;

    public float GoldRate
    {
        get
        {
            float rate = 0f;
            foreach (var f in _fishers) if (f != null) rate += f.Amount / f.Interval;
            return rate;
        }
    }

    public void MakeGold(Vector3 at, int amount)
    {
        if (amount <= 0) return;
        if (GoldMade != null) GoldMade(at, amount);
        else _economy.Add(ResourceKind.Gold, amount);
    }

    public bool CanDeployTroop(Vector3 at)
    {
        if (!Walkable(at)) return false;
        if (_terrain == null) return true;
        // The enemy's island is the land the enemy base stands on, as the tilemap joins it: bridges are decks
        // over water, not tiles, so they do not join it to the outer land. Decks themselves refuse placement.
        if (!_terrain.WorldToCell(at, out int x, out int y) || !_terrain.IsWalkable(x, y)) return false;
        return _terrain.RegionOf(x, y) != _enemyRegion;
    }

    // Towers and camps go only on the build ground the map paints for them: its terrain layer is named for it.
    const string BuildGround = "Brick";

    // A building card's spot: brick, with the slot it needs free.
    public bool CanBuild(CardKind kind, Vector3 at)
    {
        if (kind == CardKind.Shooter) return CanPlant(at);
        if (!CellAt(at, out var cell)) return false;
        if (!OnBuildGround(at)) return false;
        switch (kind)
        {
            case CardKind.Camp:
                return BlockFree(CellBlock(cell), SlotsPerSide);
            default:
                return false;
        }
    }

    // Shooters and barriers go on the road, or on the player's half of a bridge: a shooter one to a tile, clear of
    // barriers; a barrier on build slots clear of shooters, putting fresh pieces in place of any it is laid over.
    const string ShooterGround = "Road";
    const float ShooterClearance = 0.3f;   // world units between a shooter and a barrier's edge
    readonly List<BattleStructure> _shooters = new List<BattleStructure>();
    readonly Dictionary<Vector2Int, BattleStructure> _barrierSlots = new Dictionary<Vector2Int, BattleStructure>();

    bool CanPlant(Vector3 at)
    {
        foreach (var s in _shooters)
            if (Standing(s) && (s.transform.position - at).sqrMagnitude < Tile * Tile * 0.25f) return false;
        float clear = SlotSize * 0.5f + ShooterClearance;
        foreach (var piece in _barrierSlots.Values)
            if (Standing(piece) && (piece.transform.position - at).sqrMagnitude < clear * clear) return false;
        return OnRoadSide(at);
    }

    // A barrier may go where every piece of it is on the way and clear of shooters.
    public bool CanBarrier(BarrierStats stats, Vector3 at)
    {
        float clear = SlotSize * 0.5f + ShooterClearance;
        foreach (var p in BarrierPieces(stats, at))
        {
            if (!OnRoadSide(p)) return false;
            foreach (var s in _shooters)
                if (Standing(s) && (s.transform.position - p).sqrMagnitude < clear * clear) return false;
        }
        return true;
    }

    Vector2Int SlotOf(Vector3 at)
    {
        Vector3 local = (at - SlotOrigin) / SlotSize;
        return new Vector2Int(Mathf.FloorToInt(local.x), Mathf.FloorToInt(local.z));
    }

    static Rect Grown(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + by * 2f, r.height + by * 2f);

    // The road, or the player's half of a bridge.
    bool OnRoadSide(Vector3 at)
    {
        if (DeckUnder(at) is Bridge bridge)
        {
            // The player's half: nearer the end away from the enemy's base.
            Vector3 local = bridge.transform.InverseTransformPoint(at);
            Vector3 end = bridge.transform.TransformPoint(new Vector3(0f, 0f, Mathf.Sign(local.z)));
            Vector3 other = bridge.transform.TransformPoint(new Vector3(0f, 0f, -Mathf.Sign(local.z)));
            return (end - _enemyBaseAt).sqrMagnitude > (other - _enemyBaseAt).sqrMagnitude;
        }
        if (!CanDeployTroop(at) || !CellAt(at, out var cell) || _heldMiddles.Contains(cell) || _terrain.Set == null)
            return false;
        byte id = _terrain.Map.Get(cell.x, cell.y);
        return id < _terrain.Set.Count && _terrain.Set.layers[id].name == ShooterGround;
    }

    bool OnBuildGround(Vector3 at)
    {
        if (!CanDeployTroop(at) || _terrain == null || _terrain.Set == null) return false;
        if (!_terrain.WorldToCell(at, out int x, out int y)) return false;
        byte id = _terrain.Map.Get(x, y);
        return id < _terrain.Set.Count && _terrain.Set.layers[id].name == BuildGround;
    }

    // Troops come out of a base's gate, the middle of its front: a little to either side of the middle, so a stream
    // of them does not walk single file, never out at the corners. World units.
    public const float SpawnSpread = 0.15f;

    // Right out of the gate: just past the base's body, which sits just clear of the walls its model draws, so a
    // troop comes out touching the base and never inside it.
    const float GateStep = 0.25f;
    Vector3 GateOf(Vector3 basePosition, Vector3 dir) => basePosition + dir * (PlayerFrontReach + GateStep);

    // How far the player's base reaches out in front, world units: its square's half side, or on the ship out to the
    // foot of the keep's steps (ShipFootprint).
    float _shipFrontReach;
    float PlayerFrontReach => _shipFrontReach > 0f ? _shipFrontReach : _config.playerBase.radius;

    // The ship's footprint: its keep's sides as the square's, its front out at the foot of the keep's steps, so
    // the cats stand and strike there and never walk up them. The oblong is the same length behind
    // as in front (only the stern is there, where no cat goes). Our own troops pass through it: they come out at
    // the steps' head and run down them (DeployFromBase).
    void ShipFootprint(DogShip ship)
    {
        float side = Mathf.Max(_config.playerBase.radius, ship.WallSideReach);
        _shipFrontReach = Mathf.Max(_config.playerBase.radius, ship.WallFrontReach);
        Vector3 bow = -ship.transform.forward;   // the ship is turned so its bow (local -z) faces the island
        if (Mathf.Abs(bow.z) >= Mathf.Abs(bow.x)) PlayerBase.MakeRect(side, _shipFrontReach);
        else PlayerBase.MakeRect(_shipFrontReach, side);
    }

    // On the ship a summoned troop stays this far (world units) inside the way down the keep's steps.
    const float GateMargin = 0.25f;

    // A troop card's troops come out of the player's base, at its front edge, facing the enemy, somewhere across it.
    // The middle of where a troop card's troops come out: the front of the player's base.
    public Vector3 TroopSpawnPoint
    {
        get
        {
            Vector3 toward = EnemyBasePosition - PlayerBasePosition;
            toward.y = 0f;
            Vector3 dir = toward.sqrMagnitude > 1e-6f ? toward.normalized : Vector3.forward;
            return GateOf(PlayerBasePosition, dir);
        }
    }

    // Summoning: every tap of a troop card puts out one troop (the card's troop count is left unread here), out of
    // the base's door: DoorCentreChance of the time right in its middle, else somewhere round it, up to
    // DoorSpreadAcross to either side and DoorSpreadOut ahead (world units), where a troop may stand.
    public const float DoorCentreChance = 0.4f;
    const float DoorSpreadAcross = 0.5f;
    const float DoorSpreadOut = 0.4f;

    // On the ship the door is the head of the keep's steps: a troop comes out there, or round it on the steps, and runs
    // down them to the deck.
    public List<Troop> DeployFromBase(CardDef card)
    {
        Gate(out Vector3 gate, out Vector3 dir, out Vector3 across);
        if (Ship != null) gate = Ship.InnerDoor;
        Vector3 at = gate;
        if (Random.value >= DoorCentreChance)
        {
            float spread = Ship != null ? Mathf.Min(DoorSpreadAcross, Ship.GateHalfWidth - GateMargin) : DoorSpreadAcross;
            Vector3 spot = gate + across * Random.Range(-spread, spread) + dir * Random.Range(0f, DoorSpreadOut);
            if (Ship != null ? Ship.InYard(spot, GateMargin) : CanDeployTroop(spot)) at = spot;
        }
        return new List<Troop> { CallTroop(card, at, gate, across) };
    }

    // On the steps of the ship's keep, on the way out.
    public bool InYard(Vector3 at) => Ship != null && Ship.InYard(at, 0f);
    public float StepHeight(Vector3 at) => Ship != null ? Ship.StepHeight(at) : 0f;

    // The middle of the base's door, the way out of it toward the enemy and the way across it.
    void Gate(out Vector3 gate, out Vector3 dir, out Vector3 across)
    {
        Vector3 toward = EnemyBasePosition - PlayerBasePosition;
        toward.y = 0f;
        dir = toward.sqrMagnitude > 1e-6f ? toward.normalized : Vector3.forward;
        across = new Vector3(dir.z, 0f, -dir.x);
        gate = GateOf(PlayerBasePosition, dir);
    }

    // One of a card's troops called up at a spot on the deck.
    public Troop CallTroop(CardDef card, Vector3 at)
    {
        Gate(out var gate, out _, out var across);
        return CallTroop(card, at, gate, across);
    }

    // One summoned troop, in a light puff of smoke. It keeps the lane it came out in down the road and over the
    // bridge, instead of all closing on the one line the way to the enemy base takes; past the bridge they go their
    // own ways.
    Troop CallTroop(CardDef card, Vector3 at, Vector3 gate, Vector3 across)
    {
        var troop = SpawnTroop(card.displayName, at, Leveled(card, card.troop), Teams.Player, TroopRole.Offensive);
        troop.BeginDeploy(_config.deployTime);
        SetLane(troop, at, gate, across);
        SpawnSmoke.At(at + Vector3.up * StepHeight(at));
        return troop;
    }

    void SetLane(Troop troop, Vector3 at, Vector3 gate, Vector3 across)
    {
        if (_bridgeFarEnd.HasValue) troop.SetWaypoint(_bridgeFarEnd.Value + across * Vector3.Dot(at - gate, across));
    }

    // On the ship a troop card may also be dragged onto the fore deck, between the keep's steps and the bow (short of
    // the ramp), clear of the base's own body: its one troop is put down right where it is dropped.
    public bool DeckDrops => Ship != null;

    public bool CanDeployOnDeck(Vector3 at)
    {
        if (Ship == null || !Ship.OnForeDeck(at)) return false;
        Vector3 off = at - PlayerBasePosition;
        if (PlayerBase == null) return Mathf.Max(Mathf.Abs(off.x), Mathf.Abs(off.z)) > _config.playerBase.radius;
        return Mathf.Abs(off.x) > PlayerBase.RectHalf.x || Mathf.Abs(off.z) > PlayerBase.RectHalf.y;
    }

    // Where a troop let go at a spot goes down: anywhere aboard will do, the nearest open spot of the fore deck is taken.
    public Vector3 SnapToDeck(Vector3 at)
    {
        if (CanDeployOnDeck(at) || !Ship.Aboard(at)) return at;
        Vector3 spot = Ship.NearestOnForeDeck(at);
        if (PlayerBase == null || CanDeployOnDeck(spot)) return spot;
        // The base's own body reaches in over the deck: just past its front.
        Gate(out _, out Vector3 dir, out _);
        float front = Mathf.Abs(dir.x) > Mathf.Abs(dir.z) ? PlayerBase.RectHalf.x : PlayerBase.RectHalf.y;
        return spot + dir * (front + 0.02f - Vector3.Dot(spot - PlayerBasePosition, dir));
    }

    public List<Troop> DeployOnDeck(CardDef card, Vector3 at)
    {
        Gate(out Vector3 gate, out _, out Vector3 across);
        at.y = 0f;
        return new List<Troop> { CallTroop(card, at, gate, across) };
    }

    // Defenders on the huts (the ship's raised bow corners, DogShip.HutPlace): a ranged troop card that does not fly, dragged
    // onto a hut, puts its troop up there for good, its reach DefenderRangeBonus times its own. At most HutPlaces
    // stand on a hut. They can still be shot down.
    public const int HutPlaces = 2;
    public const float DefenderRangeBonus = 1.5f;
    const float MaxSight = 4f;   // tiles: what a troop's sight is capped at (the combat index's cell)
    readonly Dictionary<int, Troop[]> _defenders = new Dictionary<int, Troop[]>();

    public int HutCount => Ship != null ? Ship.HutCount : 0;
    public Vector3 HutTop(int hut) => Ship.HutTop(hut);

    public static bool CanDefend(CardDef card) =>
        card != null && card.kind == CardKind.Troop && card.troop.timing.projectileSpeed > 0f && !card.troop.flying;

    int FreePlace(int hut)
    {
        if (!_defenders.TryGetValue(hut, out var on)) _defenders[hut] = on = new Troop[HutPlaces];
        for (int i = 0; i < HutPlaces; i++)
            if (on[i] == null) return i;   // a fallen defender's object is destroyed, so Unity reads it as null
        return -1;
    }

    public bool CanPostDefender(CardDef card, int hut) =>
        CanDefend(card) && hut >= 0 && hut < HutCount && FreePlace(hut) >= 0;

    int Standing(int hut)
    {
        int n = 0;
        if (_defenders.TryGetValue(hut, out var on))
            foreach (var t in on) if (t != null) n++;
        return n;
    }

    // Where the next one up on a hut with room will stand (alone in the middle, else its side of the one already
    // there), and how far it will shoot from there.
    public Vector3 DefenderPlace(int hut) =>
        Standing(hut) == 0 ? Ship.HutPlace(hut, 0, alone: true) : Ship.HutPlace(hut, FreePlace(hut));

    // A lone defender stands in the middle of its hut, two stand either side: whenever one goes up or falls.
    void ArrangeHut(int hut)
    {
        if (Ship == null || !_defenders.TryGetValue(hut, out var on)) return;
        bool alone = Standing(hut) == 1;
        for (int i = 0; i < on.Length; i++)
            if (on[i] != null) on[i].transform.position = Ship.HutPlace(hut, i, alone);
    }
    public float DefenderReach(CardDef card)
    {
        return DefenderStats(card).range * BattleField.Side;
    }

    TroopStats DefenderStats(CardDef card)
    {
        var stats = Leveled(card, card.troop);   // already a copy of the card's own
        stats.range *= DefenderRangeBonus;
        return stats;
    }

    public List<Troop> PostDefender(CardDef card, int hut)
    {
        var troops = new List<Troop>();
        if (!CanPostDefender(card, hut)) return troops;
        int place = FreePlace(hut);
        var stats = DefenderStats(card);
        // It must see as far as it reaches, or what is in reach would never be chosen.
        stats.sight = Mathf.Min(MaxSight, Mathf.Max(stats.sight, stats.range * BattleField.Side / Tile));
        Vector3 at = DefenderPlace(hut);
        var troop = SpawnTroop(card.displayName, at, stats, Teams.Player, TroopRole.Defensive);
        troop.Perch();
        troop.BeginDeploy(_config.deployTime);
        _defenders[hut][place] = troop;
        troop.GetComponent<Damageable>().Died += _ =>
        {
            if (_defenders[hut][place] == troop) _defenders[hut][place] = null;
            ArrangeHut(hut);
        };
        ArrangeHut(hut);
        SpawnSmoke.At(at);
        troops.Add(troop);
        return troops;
    }

    // Centre to centre between troops coming out side by side, world units: wide enough that their models never touch.
    public const float AbreastGap = 0.8f;

    // A card's troops round a point; given a direction across, side by side along it instead, so they set off
    // abreast rather than one behind another.
    public List<Troop> DeployTroops(CardDef card, Vector3 at, Vector3? across = null)
    {
        var troops = new List<Troop>();
        int n = card.troop.count;
        float spread = card.troop.bodyRadius * 2.2f;
        for (int i = 0; i < n; i++)
        {
            Vector3 offset = n == 1 ? Vector3.zero
                : across.HasValue ? across.Value * (i - (n - 1) * 0.5f) * Mathf.Max(spread * 1.6f, AbreastGap)
                : Quaternion.Euler(0f, 360f * i / n, 0f) * Vector3.forward * spread;
            // Near a shore part of the ring can fall in the water: pull that one in toward the tapped point.
            for (int k = 0; k < 4 && !CanDeployTroop(at + offset); k++) offset *= 0.5f;
            if (!CanDeployTroop(at + offset)) offset = Vector3.zero;
            var troop = SpawnTroop(card.displayName, at + offset, Leveled(card, card.troop), Teams.Player, TroopRole.Offensive);
            troop.BeginDeploy(_config.deployTime);
            troops.Add(troop);
        }
        return troops;
    }

    // The body each buildable card puts up; the placement ghost is drawn from the same numbers.
    public static bool Footprint(CardKind kind, out PrimitiveType shape, out Vector3 size)
    {
        switch (kind)
        {
            case CardKind.Camp: shape = PrimitiveType.Cube; size = new Vector3(0.5f, 0.3f, 0.5f); return true;
            case CardKind.Shooter: shape = PrimitiveType.Cube; size = new Vector3(0.5f, 0.45f, 0.5f); return true;
            case CardKind.Barrier: shape = PrimitiveType.Cube; size = new Vector3(1f, 0.25f, 1f); return true;   // resized to the spot as it is placed
            default: shape = default; size = default; return false;
        }
    }

    // A building takes up its ground: paths and flow fields go round it until it falls.
    // body: puts up a model of the caller's own over the footprint's width and answers its height, in place of
    // the footprint's primitive.
    BattleStructure BuildPlayer(string name, CardKind kind, Vector3 at, StructureStats stats, bool blocks = true,
                                System.Func<BattleStructure, float, float> body = null)
    {
        Footprint(kind, out var shape, out var size);
        var s = Track(body != null
            ? BattleStructure.Build(name, at, stats, Teams.Player, _root, b => body(b, size.x))
            : BattleStructure.Build(name, at, stats, Teams.Player, shape, size, BattleColors.PlayerStructure, _root));
        if (!blocks) return s;
        NavBlockers.Add(at, new Vector2(size.x, size.z));
        s.Health.Died += _ => NavBlockers.Remove(at);
        return s;
    }

    // The bastions at the ends of a bridge take up their ground; on the enemy's end each carries a tower, out of melee
    // reach and open to shots.
    void BuildBastions(BattleBridgeArt[] bridges)
    {
        foreach (var bridge in bridges)
            foreach (var at in bridge.Bastions)
            {
                Vector3 ground = new Vector3(at.x, 0f, at.z);
                NavBlockers.Add(ground, Vector2.one * BattleBridgeArt.BastionSize);
                if ((ground - _playerBaseAt).sqrMagnitude < (ground - _enemyBaseAt).sqrMagnitude)
                {
                    if (CellAt(ground, out var cell)) _heldMiddles.Add(cell);
                    continue;
                }
                BuildTower(Tower(_config.enemyTower), at, EnemyTeam, BastionRangeBonus).Raised = true;
            }
    }

    // Each kind of tower has its own body, so they tell apart at a glance.
    BattleStructure BuildTower(TowerDef def, Vector3 at, int team, float rangeScale = 1f)
    {
        if (def.stats.kind == TowerKind.Arrow)
        {
            // The same hut on either side: dogs on the player's, cats on the enemy's.
            bool mine = team == Teams.Player;
            ArcherHut hut = null;
            var built = Track(BattleStructure.Build(def.displayName, at, def.stats.structure, team, _root,
                b => (hut = ArcherHut.Build(b, def.stats.structure.radius,
                    mine ? BattleColors.PlayerStructure : BattleColors.EnemyStructure,
                    mine ? TroopFigure.CrossbowDog : TroopFigure.CrossbowCat)).Height));
            Watchtower.Attach(this, built, def, rangeScale, hut);
            return built;
        }
        if (def.stats.kind == TowerKind.Mortar && team == Teams.Player)
        {
            MortarPit pit = null;
            var built = Track(BattleStructure.Build(def.displayName, at, def.stats.structure, team, _root,
                b => (pit = MortarPit.Build(b, def.stats.structure.radius, BattleColors.PlayerStructure)).Height));
            Watchtower.Attach(this, built, def, rangeScale, pit);
            return built;
        }
        if (def.stats.kind == TowerKind.Gatling && team == Teams.Player)
        {
            GatlingPost post = null;
            var built = Track(BattleStructure.Build(def.displayName, at, def.stats.structure, team, _root,
                b => (post = GatlingPost.Build(b, def.stats.structure.radius, BattleColors.PlayerStructure, ModelScales.Of(TroopFigure.PlainDog))).Height));
            Watchtower.Attach(this, built, def, rangeScale, post);
            return built;
        }

        var (shape, size) = def.stats.kind switch
        {
            TowerKind.Mortar => (PrimitiveType.Cube, new Vector3(0.7f, 0.45f, 0.7f)),
            TowerKind.Gatling => (PrimitiveType.Capsule, new Vector3(0.45f, 0.45f, 0.45f)),
            _ => (PrimitiveType.Cylinder, new Vector3(0.6f, 0.4f, 0.6f)),
        };
        var s = Track(BattleStructure.Build(def.displayName, at, def.stats.structure, team, shape, size,
            team == Teams.Player ? BattleColors.PlayerStructure : BattleColors.EnemyStructure, _root));
        Watchtower.Attach(this, s, def, rangeScale, null);
        return s;
    }

    // A camp of the player's: a troop of its card's kind out on a timer, off to the enemy, with no cap.
    public void BuildCamp(CardDef card, Vector3 at)
    {
        var s = BuildPlayer(card.displayName, CardKind.Camp, at + CampHutOffset, card.camp.structure,
            body: (b, width) => Kennel.Build(b, width, at, CampFloorSide, BattleColors.PlayerStructure).Height);
        if (CellAt(at, out var cell)) Take(CellBlock(cell), SlotsPerSide, s);
        Barracks.AttachTimed(s, this, Leveled(card, card.camp.troop), card.camp.interval, card.camp.structure.radius + 0.4f,
            Teams.Player);
    }

    // A barrier stands across the way the enemies walk there, on the build slots: one row of them along the way.
    // Half as tall as a melee troop: low enough that one climbing over, or standing on top to fight, stays near the
    // ground.
    public float BarrierHeight => ModelScales.Of(Card(_config.raiderCard).troop.playerFigure) * 0.5f;

    // The way at a spot: its middle, the way along it (one fixed grid axis for the whole field: the nearer one to the
    // line from the player's base to the enemy's), and how wide it is. On a bridge, the deck; on land, the road.
    void Passage(Vector3 at, out Vector3 middle, out Vector3 along, out float width)
    {
        if (DeckUnder(at) is Bridge bridge)
        {
            middle = bridge.transform.position;
            along = BaseAxis;
            width = ((DeckRect)bridge.Shape).width;
        }
        else
        {
            middle = SnapToCell(at);
            along = BaseAxis;
            width = Tile;
            // Across the road: the run of road tiles either side of this one.
            if (CellAt(at, out var cell))
            {
                var side = Across(along) == Vector3.right ? Vector2Int.right : Vector2Int.up;
                int lo = 0, hi = 0;
                while (lo < RoadSearch && IsRoad(cell - side * (lo + 1))) lo++;
                while (hi < RoadSearch && IsRoad(cell + side * (hi + 1))) hi++;
                var from = cell - side * lo;
                var to = cell + side * hi;
                middle = (_terrain.CellToWorld(from.x, from.y) + _terrain.CellToWorld(to.x, to.y)) * 0.5f;
                width = (lo + hi + 1) * Tile;
            }
        }
        middle.y = 0f;
    }

    const int RoadSearch = 4;   // tiles either side looked at for the road's edge

    bool IsRoad(Vector2Int cell)
    {
        if (_terrain == null || _terrain.Set == null || cell.x < 0 || cell.y < 0 || cell.x >= _terrain.Width
            || cell.y >= _terrain.Height) return false;
        byte id = _terrain.Map.Get(cell.x, cell.y);
        return id < _terrain.Set.Count && _terrain.Set.layers[id].name == ShooterGround;
    }

    static Vector3 Axis(Vector3 v) => Mathf.Abs(v.x) >= Mathf.Abs(v.z) ? Vector3.right : Vector3.forward;
    Vector3 BaseAxis => Axis(EnemyBasePosition - PlayerBasePosition);
    static Vector3 Across(Vector3 along) => along == Vector3.right ? Vector3.forward : Vector3.right;

    // On whole build slots: along the way, the row it was dropped in; across, the slots centred nearest where it was
    // dropped, kept within the way's edges.
    public Vector3 SnapBarrier(BarrierStats stats, Vector3 at)
    {
        Passage(at, out var middle, out var along, out float width);
        var across = Across(along);
        float slot = SlotSize;
        Vector3 origin = SlotOrigin;
        float a = (Mathf.Floor(Vector3.Dot(at - origin, along) / slot) + 0.5f) * slot;
        float length = stats.length * slot;
        float edge = Vector3.Dot(middle - origin, across) - width * 0.5f;
        float lo = Mathf.Ceil(edge / slot - 0.01f) * slot, hi = Mathf.Floor((edge + width) / slot + 0.01f) * slot - length;
        float start = Mathf.Round((Vector3.Dot(at - origin, across) - length * 0.5f) / slot) * slot;
        start = Mathf.Clamp(start, lo, Mathf.Max(lo, hi));
        Vector3 snapped = origin + along * a + across * (start + length * 0.5f);
        snapped.y = 0f;
        return snapped;
    }

    // The slots a barrier covers where it stands, world units across x and z: one row along the way.
    public Vector2 BarrierSize(BarrierStats stats, Vector3 at)
    {
        Passage(at, out _, out var along, out _);
        float length = stats.length * SlotSize;
        return along == Vector3.right ? new Vector2(SlotSize, length) : new Vector2(length, SlotSize);
    }

    // The middles of a barrier's pieces, one to a slot, in a row across the way.
    List<Vector3> BarrierPieces(BarrierStats stats, Vector3 at)
    {
        Passage(at, out _, out var along, out _);
        var across = Across(along);
        var pieces = new List<Vector3>(stats.length);
        for (int i = 0; i < stats.length; i++)
            pieces.Add(at + across * ((i - (stats.length - 1) * 0.5f) * SlotSize));
        return pieces;
    }

    // A barrier goes up as pieces, a slot each, each with health of its own; one laid over a standing piece puts it
    // back to full health. Each piece is a thin wall across the middle of its slot that stops the enemy only:
    // the player's troops climb over it, and fight across it.
    public void BuildBarrier(CardDef card, Vector3 at)
    {
        var stats = Boost(card) == 1f ? card.barrier.structure : card.barrier.structure.WithHp(card.barrier.structure.hp * Boost(card));
        Passage(at, out _, out var along, out _);
        var across = Across(along);
        float thin = card.barrier.wall * SlotSize;
        var size = along == Vector3.right ? new Vector2(thin, SlotSize) : new Vector2(SlotSize, thin);
        foreach (var p in BarrierPieces(card.barrier, at))
        {
            var slot = SlotOf(p);
            // A piece already standing there is made whole again rather than pulled down: whatever is biting it
            // keeps a live target.
            if (_barrierSlots.TryGetValue(slot, out var old) && Standing(old))
            {
                old.Health.Heal(old.Health.MaxHp);
                continue;
            }
            Vector3 home = along * Mathf.Sign(Vector3.Dot(PlayerBasePosition - p, along));
            var piece = Track(BattleStructure.Build(card.displayName, p, stats, Teams.Player, _root,
                b => Palisade.Build(b.transform, across, home, SlotSize, BarrierHeight), ""));
            piece.Barrier = true;
            piece.Health.SetHitRadius(SlotSize * 0.5f);
            _barrierSlots[slot] = piece;
            NavBlockers.Add(p, size, BarrierInflate, Teams.Player);
            piece.Health.Died += _ =>
            {
                NavBlockers.Remove(p);
                if (_barrierSlots.TryGetValue(slot, out var now) && now == piece) _barrierSlots.Remove(slot);
            };
        }
    }

    // Barely grown for the paths: a gap between barriers that a slim troop fits through reads as open.
    const float BarrierInflate = 0.05f;

    // The battlefield: where the two sides fight, one rectangle of whole cells along the main axis, as wide as the
    // bridge, from the front of the player's base (on the ship, the fore deck before the keep's door) over the ramp
    // and the bridge to the front of the enemy's base. Laid once the map is built (LayBattlefield); every rule about
    // where the fighting is asks this.
    public RectInt Battlefield { get; private set; }

    public bool OnBattlefield(Vector3 at) => TroopsOnly ? Field.Contains(at) :
        _terrain != null && _terrain.WorldToCell(at, out int x, out int y)
        && x >= Battlefield.xMin && x < Battlefield.xMax && y >= Battlefield.yMin && y < Battlefield.yMax;

    void LayBattlefield()
    {
        Battlefield = default;
        if (_terrain == null) return;
        Vector3 toward = EnemyBasePosition - PlayerBasePosition;
        toward.y = 0f;
        if (toward.sqrMagnitude < 1e-6f) return;
        Vector3 dir = toward.normalized, across = Vector3.Cross(Vector3.up, dir);
        float laneHalf = CellSide * 0.5f;
        foreach (var b in _bridges)
            if (b != null && b.Shape is DeckRect deck) laneHalf = Mathf.Max(laneHalf, deck.width * 0.5f);
        float enemyHalf = EnemyBase != null ? EnemyBase.RectHalf.y : _config.enemyBase.radius;
        Vector3 near = PlayerBasePosition + dir * PlayerFrontReach, far = EnemyBasePosition - dir * enemyHalf;
        // Each corner a hair inside, so a side lying on a cell's edge takes the cell within and not the one past it.
        const float Inside = 0.01f;
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
        foreach (var end in new[] { near + dir * Inside, far - dir * Inside })
        foreach (float side in new[] { -1f, 1f })
        {
            if (!_terrain.WorldToCell(end + across * side * (laneHalf - Inside), out int x, out int y)) continue;
            (x0, y0, x1, y1) = (Mathf.Min(x0, x), Mathf.Min(y0, y), Mathf.Max(x1, x), Mathf.Max(y1, y));
        }
        if (x0 <= x1) Battlefield = new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    // Seen in a match through the cheat window: the battlefield's cells, tinted on the ground.
    GameObject _battlefieldShown;
    public void ShowBattlefield(bool on)
    {
        var tint = new Color(1f, 0.55f, 0.1f, 0.35f);
        if (on && _battlefieldShown == null && TroopsOnly)
        {
            _battlefieldShown = BattleVisual.Plate(_root, BattleField.Size, tint);
            _battlefieldShown.transform.position = Field.Middle + Vector3.up * 0.08f;
        }
        else if (on && _battlefieldShown == null && _terrain != null && Battlefield.width > 0)
        {
            Vector3 a = _terrain.CellToWorld(Battlefield.xMin, Battlefield.yMin), b = _terrain.CellToWorld(Battlefield.xMax - 1, Battlefield.yMax - 1);
            _battlefieldShown = BattleVisual.Plate(_root, new Vector2(Mathf.Abs(b.x - a.x) + CellSide, Mathf.Abs(b.z - a.z) + CellSide), tint);
            _battlefieldShown.transform.position = (a + b) * 0.5f + Vector3.up * 0.05f;
        }
        if (_battlefieldShown != null) _battlefieldShown.SetActive(on);
    }
    public bool BattlefieldShown => _battlefieldShown != null && _battlefieldShown.activeSelf;

    // An artillery card or an admiral's strike lands on the battlefield, and only there. Its colors add shrapnel and
    // smoke.
    public bool CanStrike(Vector3 at) => OnBattlefield(at);

    // Seconds from the play to the blow.
    float StrikeDelay(CardDef card, Vector3 at) =>
        card.kind == CardKind.DragonPalm && GuildMaster is DragonPalmVisual master ? master.Delay(at) : card.artillery.fallTime;

    // filmed: with the skill's own camera, if the player has it on.
    public void Strike(CardDef card, Vector3 at, bool filmed = true)
    {
        int color = Gear != null ? Gear(card).color : 0;
        int shrapnel = Mathf.RoundToInt(card.ColorPerk(color, PerkKind.Shrapnel));
        float scale = card.kind == CardKind.DragonPalm ? Raised(card, card.troop).damage : Boost(card);
        // The Guild Master casts from his chair, or on foot once he has left it, his colors breaking the dragon into small ones as they break a shell
        // into shrapnel; on a map without the ship there is nobody to, and the shell falls.
        if (card.kind == CardKind.DragonPalm && GuildMaster is DragonPalmVisual master && DragonPalm.Cast(master, at, card.artillery, shrapnel, scale, Teams.Player, _root,
                filmed ? SkillCamera?.Invoke(at) : null))
        {
            if (Champion != null) Champion.Perform(at);
            return;
        }
        Artillery.Fire(at, card.artillery, scale, shrapnel, card.ColorPerk(color, PerkKind.Smoke), Teams.Player, _root);
    }

    // A shooter card's dog, planted where it was dropped. It stands in the way rather than blocking the road: the
    // enemy walk up to it and bite.
    public void BuildShooter(CardDef card, Vector3 at)
    {
        var stats = Boost(card) == 1f ? card.shooter : card.shooter.Scaled(Boost(card));
        Vector3 facing = EnemyBasePosition - at;
        var s = BuildPlayer(card.displayName, CardKind.Shooter, at, stats.structure, blocks: false,
            body: (b, width) => PeaDog.Attach(b, this, stats, width, facing).Height);
        _shooters.Add(s);
    }

    BattleStructure Track(BattleStructure s)
    {
        _structures.Add(s);
        return s;
    }

    // The ship's fishing row (DogShip's Fish0-3): slots of their own that a card is built into, all empty until one is.
    // What a card brings into its slot is its own; so far only the Fishing Dog (played on the ship as CardKind.Fishing)
    // goes there, seating a fisher who lands meat from it. The more fishers, the less each lands (FishShare).
    readonly Dictionary<int, CardDef> _fishSlotCards = new Dictionary<int, CardDef>();
    readonly Dictionary<int, Fisher> _slotFishers = new Dictionary<int, Fisher>();

    public int FishSlotCount => Ship != null ? Ship.FishSlotCount : 0;
    public Vector3 FishSlotAt(int slot) => Ship.FishSlotAt(slot);
    public bool FishSlotFree(int slot) => slot >= 0 && slot < FishSlotCount && !_fishSlotCards.ContainsKey(slot);

    // Whether a card is built into a slot of the fishing row rather than anywhere else.
    public static bool GoesInFishSlot(CardDef card) => card != null && card.kind == CardKind.Fishing;

    public bool CanFillFishSlot(CardDef card, int slot) => GoesInFishSlot(card) && PlayerBase != null && FishSlotFree(slot);

    // The card built into the slot, in a puff of smoke.
    public void FillFishSlot(CardDef card, int slot)
    {
        if (!CanFillFishSlot(card, slot)) return;
        _fishSlotCards[slot] = card;
        switch (card.kind)
        {
            case CardKind.Fishing:
                int level = LevelOf(card);
                var fisher = Fisher.Attach(PlayerBase, this, FishInterval(card), _config.fishMeat,
                    card.Perk(level, PerkKind.DoubleYield), slot, () => Ship.BucketTop(slot), DogShip.CatchLands);
                _slotFishers[slot] = fisher;
                Ship.Man(slot, fisher);
                Recrowd();
                break;
        }
        SpawnSmoke.At(FishSlotAt(slot));
    }

    // A fisher's time between catches, alone, at his card's level.
    float FishInterval(CardDef card) => _config.fishInterval * (1f - card.Perk(LevelOf(card), PerkKind.Interval));

    // How much of a lone fisher's catch each one lands with this many fishing: 1 alone, less with every one more.
    public static float FishShare(int fishers, float crowding) =>
        1f / (1f + Mathf.Max(0f, crowding) * Mathf.Max(0, fishers - 1));

    // Every slot's fisher slowed to his share now that their number changed.
    void Recrowd()
    {
        float share = FishShare(_slotFishers.Count, _config.fishCrowding);
        foreach (var kv in _slotFishers)
            if (kv.Value != null) kv.Value.SetInterval(FishInterval(_fishSlotCards[kv.Key]) / share);
    }

    // Now and then a fish leaps out of the sea onto the ship, worth a catch, or more if it is a big one, to
    // whoever takes it before it leaps back.
    public bool FishStray { get; set; }
    float _strayIn = -1f;
    int _strayed;   // how many have leapt aboard this match

    void StrayFish(float dt)
    {
        if (!FishStray || Ship == null || PlayerBase == null || Ship.FishLeaping) return;
        if (_strayIn < 0f)
        {
            Vector2 every = _strayed < _config.strayFishEarly ? _config.strayFishEarlyEvery : _config.strayFishEvery;
            _strayIn = Random.Range(every.x, every.y);
        }
        if ((_strayIn -= dt) > 0f) return;
        _strayIn = -1f;
        _strayed++;
        Ship.FishLeapsIn(_config.strayFishStays, Random.value < _config.strayBigChance);
    }

    public void TakeStrayFish()
    {
        if (Ship == null || !Ship.FishAboard) return;
        Vector3 at = Ship.FishAboardAt;
        Ship.TakeFish();
        SpawnSmoke.At(at, Ship.BigFish ? 0.8f : 0.5f);
        MakeGold(at + Vector3.up * 0.4f, Ship.BigFish ? _config.strayBigMeat : _config.fishMeat);
    }

    // The passive Fishing Dog card, if the deck holds it: its fisher starts at the player's base once the base stands.
    // Only on maps without the ship: there the card is played into the fishing row instead (FillFishSlot).
    public CardDef Fishing { get; set; }
    bool _fishing;

    void StartFishing()
    {
        if (_fishing || Fishing == null || PlayerBase == null) return;
        _fishing = true;
        int level = LevelOf(Fishing);
        Fisher.Attach(PlayerBase, this, _config.fishInterval * (1f - Fishing.Perk(level, PerkKind.Interval)),
            _config.fishMeat, Fishing.Perk(level, PerkKind.DoubleYield));
    }

    // The passive card whose troop card's troop the player's base turns out on a timer, as a camp would; set up once both bases
    // stand, so the troops come out of the gate facing the enemy.
    public CardDef BaseCamp { get; set; }
    bool _baseCampOpen;

    void OpenBaseCamp()
    {
        if (_baseCampOpen || BaseCamp == null || PlayerBase == null || EnemyBase == null) return;
        _baseCampOpen = true;
        var troopCard = Card(BaseCamp.baseCamp);
        if (troopCard == null) return;
        Vector3 gate = TroopSpawnPoint - PlayerBasePosition;
        gate.y = 0f;
        float interval = BaseCamp.camp.interval * (1f - BaseCamp.Perk(LevelOf(BaseCamp), PerkKind.Interval));
        Barracks.AttachTimed(PlayerBase, this, Leveled(troopCard, troopCard.troop), interval, gate.magnitude,
            Teams.Player);
    }
}
