using System.Collections.Generic;
using UnityEngine;

// What is on the battlefield and the rules for putting more on it. Built from the map's BattleMarkers.
public class BattleWorld
{
    const int EnemyTeam = Teams.FirstMonster;

    readonly CardBattleConfig _config;
    readonly MatchEconomy _economy;
    readonly Transform _root;
    // One field per enemy structure: attackers head for whichever is the shortest walk away, so where a card is
    // dropped decides which bridge it takes and what it hits first.
    readonly FlowField _toPlayerBase = new FlowField();
    readonly FlowField _toEnemyBase = new FlowField();
    readonly List<(Vector3 exit, FlowField field)> _routes = new List<(Vector3, FlowField)>();
    const float ExitBeyondDeck = 1.5f;
    // A wall card fences one cell in: four thin, low fences on the lines it shares with its neighbours, north,
    // south, east, west, each standing and falling on its own. A line between two cells is one fence for both.
    // Pedestals: raised plinths where the map's BattlePedestals puts them, free of the cell grid. Towers go only on
    // them. A pedestal is ground nobody walks over, and no troop attacks the tower on it.
    public const float PedestalHeight = 0.12f;
    const float PedestalRadius = 0.55f;
    readonly List<Vector3> _pedestals = new List<Vector3>();
    readonly Dictionary<int, BattleStructure> _pedestalTowers = new Dictionary<int, BattleStructure>();
    readonly Dictionary<int, (TowerDef def, int level, GameObject model)> _ruins =
        new Dictionary<int, (TowerDef, int, GameObject)>();

    // One tile of the map in world units. Sight and attack ranges in the config are written in tiles.
    public static float Tile { get; private set; } = 2f;

    const float WallThickness = 0.12f, WallHeight = 0.45f, WallBarGap = 0.08f;
    const float WallStackShare = 0.5f, WallStorey = 0.15f;   // per wall stacked on: share of its health, added height
    (Vector2 offset, Vector2 size)[] _wallPieces;

    // A camp is a floor over its whole cell with its hut standing in the cell's north-west corner.
    public float CampFloorSide => (_terrain != null ? _terrain.CellSize : 2f) * 0.9f;
    public Vector3 CampHutOffset
    {
        get
        {
            Footprint(CardKind.Camp, out _, out var hut);
            float d = CampFloorSide * 0.5f - hut.x * 0.5f - 0.1f;
            return new Vector3(-d, 0f, d);
        }
    }

    public (Vector2 offset, Vector2 size)[] WallPieces
    {
        get
        {
            if (_wallPieces != null) return _wallPieces;
            float side = _terrain != null ? _terrain.CellSize : 2f, h = side * 0.5f;
            return _wallPieces = new[]
            {
                (new Vector2(0f, h), new Vector2(side + WallThickness, WallThickness)),
                (new Vector2(0f, -h), new Vector2(side + WallThickness, WallThickness)),
                (new Vector2(h, 0f), new Vector2(WallThickness, side - WallThickness)),
                (new Vector2(-h, 0f), new Vector2(WallThickness, side - WallThickness)),
            };
        }
    }

    // The cell lines round a cell, in WallPieces order: a horizontal line is keyed by the cell above it (z 0), a
    // vertical one by the cell east of it (z 1).
    static Vector3Int[] EdgesOf(Vector2Int c) => new[]
    {
        new Vector3Int(c.x, c.y + 1, 0), new Vector3Int(c.x, c.y, 0),
        new Vector3Int(c.x + 1, c.y, 1), new Vector3Int(c.x, c.y, 1),
    };

    public static Vector3 WallPieceSize(Vector2 size) => new Vector3(size.x, WallHeight, size.y);

    // Towers and walls stand on whole cells: a tower in the middle of one, a wall round its edge.
    public Vector3 SnapToCell(Vector3 at)
        => _terrain != null && _terrain.WorldToCell(at, out int x, out int y) ? _terrain.CellToWorld(x, y) : at;
    readonly List<BattleStructure> _structures = new List<BattleStructure>();
    readonly List<BattleStructure> _walls = new List<BattleStructure>();

    // Building slots: the middle of every cell, and every line between two cells. Nothing is built over a taken
    // one. A tower or camp takes a middle, a wall the four lines round its cell; a deposit holds its middle and
    // leaves the lines for walls; the base holds its middle and its lines.
    readonly Dictionary<Vector2Int, BattleStructure> _middles = new Dictionary<Vector2Int, BattleStructure>();
    readonly HashSet<Vector2Int> _heldMiddles = new HashSet<Vector2Int>();
    readonly Dictionary<Vector3Int, BattleStructure> _fences = new Dictionary<Vector3Int, BattleStructure>();
    readonly HashSet<Vector3Int> _heldLines = new HashSet<Vector3Int>();

    bool CellAt(Vector3 at, out Vector2Int cell)
    {
        cell = default;
        if (_terrain == null || !_terrain.WorldToCell(at, out int x, out int y)) return false;
        cell = new Vector2Int(x, y);
        return true;
    }

    BattleStructure FenceOn(Vector3Int line) => _fences.TryGetValue(line, out var f) ? f : null;

    static bool Standing(BattleStructure s) => s != null && s.Health.IsAlive;
    readonly List<ResourceNode> _nodes = new List<ResourceNode>();
    TerrainGrid _terrain;
    int _enemyRegion = -1;
    GameObject _forbidden;

    Vector3 _playerBaseAt, _enemyBaseAt;

    public BattleStructure PlayerBase { get; private set; }
    public BattleStructure EnemyBase { get; private set; }
    public IReadOnlyList<ResourceNode> Nodes => _nodes;
    public IReadOnlyList<BattleStructure> Structures => _structures;
    public bool Playing { get; set; }
    public EnemyWaves Waves { get; private set; }

    public Vector3 PlayerBasePosition => PlayerBase != null ? PlayerBase.transform.position : _playerBaseAt;
    public Vector3 EnemyBasePosition => EnemyBase != null ? EnemyBase.transform.position : _enemyBaseAt;

    public BattleWorld(CardBattleConfig config, MatchEconomy economy, Transform root)
    {
        _config = config;
        _economy = economy;
        _root = root;
    }

    public bool Build(GameObject map, TerrainGrid terrain)
    {
        NavBlockers.Clear();
        _middles.Clear();
        _heldMiddles.Clear();
        _pedestals.Clear();
        _pedestalTowers.Clear();
        _ruins.Clear();
        _fences.Clear();
        _heldLines.Clear();
        _wallPieces = null;
        _terrain = terrain;
        if (terrain != null) Tile = terrain.CellSize;
        Waves = new EnemyWaves(_config);
        var bridges = map.GetComponentsInChildren<Bridge>(true);
        var markers = map.GetComponentsInChildren<BattleMarker>(true);
        foreach (var m in markers)   // bridge exits are told apart by which end faces away from the enemy base
            if (m.kind == BattleMarkerKind.EnemyBase) _enemyBaseAt = m.Position;
        var deposits = new List<(BattleMarker marker, ResourceKind kind)>();
        foreach (var m in markers)
        {
            switch (m.kind)
            {
                case BattleMarkerKind.PlayerBase:
                    _playerBaseAt = m.Position;
                    PlayerBase = Track(BattleStructure.Build("PlayerBase", m.Position, _config.playerBase, Teams.Player,
                        PrimitiveType.Cube, new Vector3(1.8f, 0.55f, 1.8f), BattleColors.PlayerStructure, _root, "Base"));
                    break;
                case BattleMarkerKind.EnemyBase:
                    _enemyBaseAt = m.Position;
                    EnemyBase = Track(BattleStructure.Build("EnemyBase", m.Position, _config.enemyBase, EnemyTeam,
                        PrimitiveType.Cube, new Vector3(2.4f, 1.6f, 2.4f), BattleColors.EnemyStructure, _root, "Enemy Base"));
                    break;
                case BattleMarkerKind.EnemyBarracks:
                    var barracks = Track(BattleStructure.Build("Barracks", m.Position, _config.barracks, EnemyTeam,
                        PrimitiveType.Cube, new Vector3(1.8f, 1.1f, 1.8f), BattleColors.EnemyStructure, _root));
                    Barracks.AttachToWaves(barracks, this, Waves, Card(_config.raiderCard).troop, Card(_config.bruteCard).troop,
                        Card(_config.archerCard).troop, _config.archerEvery, _config.barracks.radius + 0.8f, BridgeExit(bridges, m.Position), BridgeEntry(bridges, m.Position),
                        EnemyTeam);
                    break;
                case BattleMarkerKind.EnemyDefender:
                    SpawnTroop("Defender", m.Position, Card(_config.defenderCard).troop, EnemyTeam, TroopRole.Defensive);
                    break;
                case BattleMarkerKind.EnemyRangedDefender:
                    SpawnTroop("Archer", m.Position, Card(_config.archerCard).troop, EnemyTeam, TroopRole.Defensive);
                    break;
                case BattleMarkerKind.GoldNode: deposits.Add((m, ResourceKind.Gold)); break;
                case BattleMarkerKind.SteelNode: deposits.Add((m, ResourceKind.Steel)); break;
                case BattleMarkerKind.SpiritNode: deposits.Add((m, ResourceKind.Spirit)); break;
                case BattleMarkerKind.EnemyTower:
                    BuildTower(Tower(_config.enemyTower), m.Position, EnemyTeam);
                    break;
            }
        }

        bool ok = true;
        if (PlayerBase == null) { Debug.LogError("[CardBattle] map has no PlayerBase marker.", map); ok = false; }
        if (EnemyBase == null) { Debug.LogError("[CardBattle] map has no EnemyBase marker.", map); ok = false; }

        BuildDeposits(deposits);
        BuildPedestals(map.GetComponentInChildren<BattlePedestals>());
        if (CellAt(_playerBaseAt, out var baseCell))
        {
            _heldMiddles.Add(baseCell);
            foreach (var line in EdgesOf(baseCell)) _heldLines.Add(line);
        }
        if (terrain != null && EnemyBase != null && terrain.WorldToCell(_enemyBaseAt, out int ex, out int ey))
        {
            _enemyRegion = terrain.RegionOf(ex, ey);
            _forbidden = TerritoryOverlay.Build(terrain, _enemyRegion, BattleColors.Forbidden, _root);
            _forbidden.SetActive(false);
        }

        _toEnemyBase.Bind(terrain, () => EnemyBase != null ? EnemyBase.transform.position : (Vector3?)null);
        _toPlayerBase.Bind(terrain, () => PlayerBase != null ? PlayerBase.transform.position : (Vector3?)null);
        foreach (var r in _routes)
        {
            Vector3 exit = r.exit;
            r.field.Bind(terrain, () => exit);
        }
        GridPath.Bind(terrain);
        return ok;
    }

    public void Tick()
    {
        if (Playing) Waves.Tick(UnityEngine.Time.deltaTime);
        _toEnemyBase.Tick();
        foreach (var r in _routes) r.field.Tick();
        _toPlayerBase.Tick();
    }

    // Shown while a troop card is picked: where it may not go.
    public void ShowForbidden(bool show)
    {
        if (_forbidden != null) _forbidden.SetActive(show);
    }

    // Toward the hostile base, whatever else stands on the way (a troop only turns aside for what it sees):
    // straight when the way is clear, by the flow field when something is in the way.
    public Vector2 AdvanceDirection(int team, Vector3 from, float radius) => team == Teams.Player
        ? Steer(_toEnemyBase, from, EnemyBasePosition, radius)
        : Steer(_toPlayerBase, from, PlayerBasePosition, radius);

    // Toward a fixed point (a barracks' exit), by its own field when something is in the way.
    public Vector2 RouteDirection(Vector3 exit, Vector3 from, float radius)
    {
        foreach (var r in _routes)
            if (r.exit == exit) return Steer(r.field, from, exit, radius);
        return Flat(exit - from);
    }

    Vector2 Steer(FlowField field, Vector3 from, Vector3 goal, float radius)
    {
        Vector3 straight = goal - from;
        straight.y = 0f;
        Vector2 direct = straight.sqrMagnitude > 1e-6f ? new Vector2(straight.x, straight.z).normalized : Vector2.zero;
        if (!field.Ready || field.CanWalkStraight(from, goal, radius)) return direct;
        Vector3 downhill = field.DirectionAt(from);
        return downhill.sqrMagnitude > 1e-6f ? new Vector2(downhill.x, downhill.z) : direct;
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

        bool known = false;
        foreach (var r in _routes) if (r.exit == exit) known = true;
        if (!known) _routes.Add((exit, new FlowField()));
        return (exit, entry);
    }

    static Vector2 Flat(Vector3 v) => v.sqrMagnitude > 1e-6f ? new Vector2(v.x, v.z).normalized : Vector2.zero;

    public float DeployTime => _config.deployTime;

    // A deck card by id; the enemy's units are drawn from these too.
    CardDef Card(string id)
    {
        foreach (var c in _config.deck)
            if (c != null && c.id == id) return c;
        throw new System.ArgumentException($"[CardBattle] no deck card '{id}'");
    }

    public TowerDef Tower(string id)
    {
        foreach (var t in _config.towers)
            if (t != null && t.id == id) return t;
        throw new System.ArgumentException($"[CardBattle] no tower '{id}'");
    }

    // An enemy troop pays a bounty in gold when it falls; a brute pays more.
    public Troop SpawnTroop(string name, Vector3 at, TroopStats stats, int team, TroopRole role)
    {
        var troop = Troop.Spawn(name, at, stats, team, role, this, _root);
        if (team == EnemyTeam)
        {
            float bounty = stats == Card(_config.bruteCard).troop ? _config.bruteBounty : _config.killBounty;
            troop.GetComponent<Damageable>().Died += _ => _economy.Add(ResourceKind.Gold, bounty);
        }
        return troop;
    }

    public bool CanDeployTroop(Vector3 at)
    {
        if (CollisionSystem.Instance != null && !CollisionSystem.Instance.IsWalkable(at)) return false;
        if (_terrain == null) return true;
        // The enemy's island is the land the enemy base stands on, as the tilemap joins it: bridges are decks
        // over water, not tiles, so they do not join it to the outer land. Decks themselves refuse placement.
        if (!_terrain.WorldToCell(at, out int x, out int y) || !_terrain.IsWalkable(x, y)) return false;
        return _terrain.RegionOf(x, y) != _enemyRegion;
    }

    // Towers and walls go only on the build ground the map paints for them: its terrain layer is named for it.
    const string BuildGround = "Brick";

    // A building card's spot: brick, with the slots it needs free. A wall card also goes on a fenced cell with
    // something to repair.
    public bool CanBuild(CardKind kind, Vector3 at)
    {
        if (!CellAt(at, out var cell)) return false;
        if (!OnBuildGround(at)) return false;
        switch (kind)
        {
            case CardKind.Camp:
                return !_heldMiddles.Contains(cell) && !Standing(_middles.TryGetValue(cell, out var m) ? m : null);
            case CardKind.Wall:
                // Any line the base does not hold: put up where empty, stacked where a fence stands.
                foreach (var line in EdgesOf(cell))
                    if (!_heldLines.Contains(line)) return true;
                return false;
            default:
                return false;
        }
    }

    bool OnBuildGround(Vector3 at)
    {
        if (!CanDeployTroop(at) || _terrain == null || _terrain.Set == null) return false;
        if (!_terrain.WorldToCell(at, out int x, out int y)) return false;
        byte id = _terrain.Map.Get(x, y);
        return id < _terrain.Set.Count && _terrain.Set.layers[id].name == BuildGround;
    }

    public void DeployTroops(CardDef card, Vector3 at)
    {
        int n = card.troop.count;
        float spread = card.troop.bodyRadius * 2.2f;
        for (int i = 0; i < n; i++)
        {
            Vector3 offset = n == 1 ? Vector3.zero
                : Quaternion.Euler(0f, 360f * i / n, 0f) * Vector3.forward * spread;
            // Near a shore part of the ring can fall in the water: pull that one in toward the tapped point.
            for (int k = 0; k < 4 && !CanDeployTroop(at + offset); k++) offset *= 0.5f;
            if (!CanDeployTroop(at + offset)) offset = Vector3.zero;
            SpawnTroop(card.displayName, at + offset, card.troop, Teams.Player, TroopRole.Offensive)
                .BeginDeploy(_config.deployTime);
        }
    }

    // The deposit whose share of a cell a point falls on, full or not.
    public ResourceNode NodeAt(Vector3 at)
    {
        foreach (var node in _nodes)
            if (node != null && node.Contains(at)) return node;
        return null;
    }

    // Each marker is one cell of a deposit; markers of a kind on touching cells make one deposit between them.
    void BuildDeposits(List<(BattleMarker marker, ResourceKind kind)> deposits)
    {
        float side = _terrain != null ? _terrain.CellSize : 2f;
        var cells = new Dictionary<Vector2Int, ResourceKind>();
        foreach (var d in deposits)
            if (CellAt(d.marker.Position, out var c)) cells[c] = d.kind;

        var seen = new HashSet<Vector2Int>();
        foreach (var start in cells.Keys)
        {
            if (!seen.Add(start)) continue;
            var kind = cells[start];
            var group = new List<Vector2Int> { start };
            for (int i = 0; i < group.Count; i++)
                foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var n = group[i] + step;
                    if (cells.TryGetValue(n, out var k) && k == kind && seen.Add(n)) group.Add(n);
                }

            var centres = new List<Vector3>();
            foreach (var c in group)
            {
                centres.Add(_terrain.CellToWorld(c.x, c.y));
                _heldMiddles.Add(c);
            }
            _nodes.Add(ResourceNode.Build(kind, _config.nodeStock, centres, side, _root));
        }
    }

    static readonly Vector3 TowerSize = new Vector3(0.6f, 0.4f, 0.6f);   // cylinder: two units tall at scale 1

    // The body each buildable card puts up; the placement ghost is drawn from the same numbers.
    public static bool Footprint(CardKind kind, out PrimitiveType shape, out Vector3 size)
    {
        switch (kind)
        {
            case CardKind.Wall: shape = PrimitiveType.Cube; size = default; return true;   // drawn from WallPieces
            case CardKind.Extractor: shape = PrimitiveType.Cylinder; size = new Vector3(0.9f, 0.4f, 0.9f); return true;
            case CardKind.Camp: shape = PrimitiveType.Cube; size = new Vector3(0.5f, 0.3f, 0.5f); return true;
            default: shape = default; size = default; return false;
        }
    }

    // A building takes up its ground: paths and flow fields go round it until it falls.
    BattleStructure BuildPlayer(string name, CardKind kind, Vector3 at, StructureStats stats, bool blocks = true)
    {
        Footprint(kind, out var shape, out var size);
        var s = Track(BattleStructure.Build(name, at, stats, Teams.Player, shape, size, BattleColors.PlayerStructure, _root));
        if (!blocks) return s;
        NavBlockers.Add(at, new Vector2(size.x, size.z));
        s.Health.Died += _ => NavBlockers.Remove(at);
        return s;
    }

    void BuildPedestals(BattlePedestals pedestals)
    {
        if (pedestals == null) return;
        foreach (var p in pedestals.points) BuildPedestal(pedestals.transform.TransformPoint(p));
    }

    // Where a pedestal stands, and the tower on it, if any.
    public Vector3 PedestalPosition(int i) => _pedestals[i];
    public int PedestalCount => _pedestals.Count;
    public bool PedestalFree(int i) => i >= 0 && i < _pedestals.Count && TowerOn(i) == null && !_ruins.ContainsKey(i);
    public Watchtower TowerOn(int i) =>
        _pedestalTowers.TryGetValue(i, out var s) && Standing(s) ? s.GetComponent<Watchtower>() : null;

    // A plinth, raised and walled off from walking; a tower may go on top.
    void BuildPedestal(Vector3 at)
    {
        at.y = 0f;
        _pedestals.Add(at);
        float side = PedestalRadius * 2f;
        var go = new GameObject("Pedestal");
        go.transform.SetParent(_root, false);
        go.transform.position = at;
        // Unity's cylinder is two units tall, so half the height on y.
        BattleVisual.Model(go.transform, PrimitiveType.Cylinder, new Vector3(side, PedestalHeight * 0.5f, side), BattleColors.Pedestal);
        NavBlockers.Add(go.transform.position, new Vector2(side, side));
    }

    public void BuildTowerOnPedestal(TowerDef def, int pedestal)
    {
        if (!PedestalFree(pedestal)) return;
        PutTower(def, 0, pedestal);
    }

    void PutTower(TowerDef def, int level, int pedestal)
    {
        var s = BuildTower(def, _pedestals[pedestal] + Vector3.up * PedestalHeight, Teams.Player);
        s.Raised = true;
        _pedestalTowers[pedestal] = s;
        var tower = s.GetComponent<Watchtower>();
        for (int i = 0; i < level; i++) tower.Upgrade();
        s.Health.Died += _ => Ruin(pedestal, def, tower.Level);
    }

    // A fallen tower is not gone for nothing: its ruin stays on the pedestal and can be rebuilt as it was, upgrades
    // and all, for part of what it cost.
    void Ruin(int pedestal, TowerDef def, int level)
    {
        var go = new GameObject("Ruin");
        go.transform.SetParent(_root, false);
        go.transform.position = _pedestals[pedestal] + Vector3.up * PedestalHeight;
        BattleVisual.Model(go.transform, PrimitiveType.Cylinder, new Vector3(0.6f, 0.08f, 0.6f), BattleColors.Ruin);
        _ruins[pedestal] = (def, level, go);
    }

    public bool Ruined(int pedestal, out TowerDef def, out int level, out int repairCost)
    {
        def = null; level = 0; repairCost = 0;
        if (!_ruins.TryGetValue(pedestal, out var ruin)) return false;
        def = ruin.def;
        level = ruin.level;
        float spent = def.cost;
        for (int i = 0; i < level && i < def.upgrades.Length; i++) spent += def.upgrades[i].cost;
        repairCost = Mathf.RoundToInt(spent * _config.repairShare);
        return true;
    }

    public void RepairTower(int pedestal)
    {
        if (!_ruins.TryGetValue(pedestal, out var ruin)) return;
        _ruins.Remove(pedestal);
        Object.Destroy(ruin.model);
        PutTower(ruin.def, ruin.level, pedestal);
    }

    // Each kind of tower has its own body, so they tell apart at a glance.
    BattleStructure BuildTower(TowerDef def, Vector3 at, int team)
    {
        var (shape, size) = def.stats.kind switch
        {
            TowerKind.Mortar => (PrimitiveType.Cube, new Vector3(0.7f, 0.45f, 0.7f)),
            TowerKind.Beam => (PrimitiveType.Capsule, new Vector3(0.45f, 0.45f, 0.45f)),
            _ => (PrimitiveType.Cylinder, TowerSize),
        };
        var s = Track(BattleStructure.Build(def.displayName, at, def.stats.structure, team, shape, size,
            team == Teams.Player ? BattleColors.PlayerStructure : BattleColors.EnemyStructure, _root));
        Watchtower.Attach(s, def);
        return s;
    }

    // A camp of the player's: a troop of its card's kind out on a timer, off to the enemy, with no cap.
    public void BuildCamp(CardDef card, Vector3 at)
    {
        var s = BuildPlayer(card.displayName, CardKind.Camp, at + CampHutOffset, card.camp.structure);
        if (CellAt(at, out var cell)) _middles[cell] = s;
        var floor = BattleVisual.Plate(s.transform, Vector2.one * CampFloorSide, BattleColors.PlayerStructure * new Color(1f, 1f, 1f, 0.5f));
        floor.transform.position = at + Vector3.up * 0.02f;
        Barracks.AttachTimed(s, this, card.camp.troop, card.camp.interval, card.camp.structure.radius + 0.4f, Teams.Player);
    }

    // A wall card on a cell already fenced stacks onto its standing fences and puts fallen ones up again.
    public void BuildWall(CardDef card, Vector3 at)
    {
        if (!CellAt(at, out var cell)) return;
        var pieces = WallPieces;
        var lines = EdgesOf(cell);

        for (int i = 0; i < pieces.Length; i++)
        {
            if (_heldLines.Contains(lines[i])) continue;
            var standing = FenceOn(lines[i]);
            if (Standing(standing))
            {
                // Stacking adds half a fresh fence's health, now and at most, and a storey of height.
                var layered = standing.GetComponent<Wall>();
                layered.Layers++;
                float grow = (1f + WallStorey * (layered.Layers - 1)) / (1f + WallStorey * (layered.Layers - 2));
                standing.Reinforce(card.wall.hp * WallStackShare, grow);
                continue;
            }
            var (offset, size) = pieces[i];
            Vector3 p = at + new Vector3(offset.x, 0f, offset.y);
            var s = Track(BattleStructure.Build("Wall", p, card.wall, Teams.Player, PrimitiveType.Cube,
                WallPieceSize(size), BattleColors.PlayerStructure, _root, barGap: WallBarGap));
            s.GetComponent<CollisionBody>().SetRect(size);
            s.gameObject.AddComponent<Wall>();
            _walls.Add(s);
            _fences[lines[i]] = s;
            NavBlockers.Add(p, size);
            s.Health.Died += _ => NavBlockers.Remove(p);
        }
    }

    // The living wall nearest a point, within a distance.
    public Damageable NearestWall(Vector3 from, float within)
    {
        Damageable best = null;
        float bestSq = within * within;
        foreach (var w in _walls)
        {
            if (w == null || !w.Health.IsAlive) continue;
            float sq = (w.transform.position - from).sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; best = w.Health; }
        }
        return best;
    }

    // Is there still a way on from here: to the waypoint if it has one, else to whatever it is marching on?
    // True when the fields are not built yet, so a troop never decides it is walled in on a guess.
    public bool CanReachGoal(int team, Vector3 from, Vector3? waypoint)
    {
        if (waypoint.HasValue)
        {
            foreach (var r in _routes)
                if (r.exit == waypoint.Value) return !r.field.Ready || r.field.StepsNear(from) >= 0;
            return true;
        }
        var field = team == Teams.Player ? _toEnemyBase : _toPlayerBase;
        return !field.Ready || field.StepsNear(from) >= 0;
    }

    BattleStructure Track(BattleStructure s)
    {
        _structures.Add(s);
        return s;
    }

    // On the deposit's free slot nearest the point.
    public void BuildExtractor(ResourceNode node, Vector3 near)
    {
        int slot = node.FreeSlotNear(near);
        if (slot < 0) return;
        var s = BuildPlayer("Extractor", CardKind.Extractor, node.SlotPosition(slot), _config.extractor);
        Extractor.Attach(s, node, slot, this, _economy, _config.extractPerSecond, _config.goldPerExtractor);
    }
}
