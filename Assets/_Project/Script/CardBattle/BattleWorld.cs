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
    readonly List<(BattleStructure target, FlowField field)> _assault = new List<(BattleStructure, FlowField)>();
    readonly FlowField _toPlayerBase = new FlowField();
    readonly List<(Vector3 exit, FlowField field)> _routes = new List<(Vector3, FlowField)>();
    const float ExitBeyondDeck = 1.5f;
    // A wall card fences one cell in: four thin, low fences along its sides, each standing and falling on its own.
    const float WallThickness = 0.2f, WallHeight = 0.45f;
    (Vector2 offset, Vector2 size)[] _wallPieces;

    public (Vector2 offset, Vector2 size)[] WallPieces
    {
        get
        {
            if (_wallPieces != null) return _wallPieces;
            float side = _terrain != null ? _terrain.CellSize : 2f;
            float edge = (side - WallThickness) * 0.5f, inner = side - 2f * WallThickness;
            return _wallPieces = new[]
            {
                (new Vector2(0f, edge), new Vector2(side, WallThickness)),
                (new Vector2(0f, -edge), new Vector2(side, WallThickness)),
                (new Vector2(edge, 0f), new Vector2(WallThickness, inner)),
                (new Vector2(-edge, 0f), new Vector2(WallThickness, inner)),
            };
        }
    }

    public static Vector3 WallPieceSize(Vector2 size) => new Vector3(size.x, WallHeight, size.y);

    // Towers and walls stand on whole cells: a tower in the middle of one, a wall round its edge.
    public Vector3 SnapToCell(Vector3 at)
        => _terrain != null && _terrain.WorldToCell(at, out int x, out int y) ? _terrain.CellToWorld(x, y) : at;
    readonly List<BattleStructure> _structures = new List<BattleStructure>();
    readonly List<BattleStructure> _walls = new List<BattleStructure>();
    readonly Dictionary<Vector2Int, BattleStructure[]> _wallCells = new Dictionary<Vector2Int, BattleStructure[]>();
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
        _wallCells.Clear();
        _wallPieces = null;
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
                        PrimitiveType.Cube, new Vector3(2.4f, 1.6f, 2.4f), BattleColors.PlayerStructure, _root, "Base"));
                    break;
                case BattleMarkerKind.EnemyBase:
                    _enemyBaseAt = m.Position;
                    EnemyBase = Track(BattleStructure.Build("EnemyBase", m.Position, _config.enemyBase, EnemyTeam,
                        PrimitiveType.Cube, new Vector3(2.4f, 1.6f, 2.4f), BattleColors.EnemyStructure, _root, "Enemy Base"));
                    break;
                case BattleMarkerKind.EnemyBarracks:
                    var barracks = Track(BattleStructure.Build("Barracks", m.Position, _config.barracks, EnemyTeam,
                        PrimitiveType.Cube, new Vector3(1.8f, 1.1f, 1.8f), BattleColors.EnemyStructure, _root));
                    Barracks.Attach(barracks, this, _config.enemyOffensive, _config.barracksInterval,
                        _config.barracksCap, _config.barracks.radius + 0.8f, BridgeExit(bridges, m.Position),
                        _config.enemyBrute, _config.bruteEvery);
                    break;
                case BattleMarkerKind.EnemyStorage:
                    var storage = Track(BattleStructure.Build("Storage", m.Position, _config.storage, EnemyTeam,
                        PrimitiveType.Cylinder, new Vector3(1f, 0.45f, 1f), BattleColors.ManaStorage, _root,
                        "Mana Storage"));
                    storage.Health.Died += _ => _economy.Add(ResourceKind.Mana, _config.storageMana);
                    break;
                case BattleMarkerKind.EnemyDefender:
                    SpawnTroop("Defender", m.Position, _config.enemyDefender, EnemyTeam, TroopRole.Defensive);
                    break;
                case BattleMarkerKind.EnemyRangedDefender:
                    SpawnTroop("Archer", m.Position, _config.enemyRangedDefender, EnemyTeam, TroopRole.Defensive);
                    break;
                case BattleMarkerKind.ManaNode: deposits.Add((m, ResourceKind.Mana)); break;
                case BattleMarkerKind.SteelNode: deposits.Add((m, ResourceKind.Steel)); break;
                case BattleMarkerKind.SpiritNode: deposits.Add((m, ResourceKind.Spirit)); break;
                case BattleMarkerKind.EnemyTower:
                    var tower = Track(BattleStructure.Build("Watchtower", m.Position, _config.watchtower.structure, EnemyTeam,
                        PrimitiveType.Cylinder, new Vector3(1.2f, 0.6f, 1.2f), BattleColors.EnemyStructure, _root));
                    Watchtower.Attach(tower, _config.watchtower);
                    break;
            }
        }

        bool ok = true;
        if (PlayerBase == null) { Debug.LogError("[CardBattle] map has no PlayerBase marker.", map); ok = false; }
        if (EnemyBase == null) { Debug.LogError("[CardBattle] map has no EnemyBase marker.", map); ok = false; }

        _terrain = terrain;
        BuildDeposits(deposits);
        if (terrain != null && EnemyBase != null && terrain.WorldToCell(_enemyBaseAt, out int ex, out int ey))
        {
            _enemyRegion = terrain.RegionOf(ex, ey);
            _forbidden = TerritoryOverlay.Build(terrain, _enemyRegion, BattleColors.Forbidden, _root);
            _forbidden.SetActive(false);
        }

        foreach (var s in _root.GetComponentsInChildren<BattleStructure>())
        {
            if (s.Health == null || s.Health.Team != EnemyTeam) continue;
            var target = s;
            var field = new FlowField();
            field.Bind(terrain, () => target != null ? target.transform.position : (Vector3?)null);
            _assault.Add((target, field));
        }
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
        _assault.RemoveAll(a => a.target == null);
        foreach (var a in _assault) a.field.Tick();
        foreach (var r in _routes) r.field.Tick();
        _toPlayerBase.Tick();
    }

    // Shown while a troop card is picked: where it may not go.
    public void ShowForbidden(bool show)
    {
        if (_forbidden != null) _forbidden.SetActive(show);
    }

    // Toward the hostile base: straight when the way is clear, by the flow field when something is in the way.
    public Vector2 AdvanceDirection(int team, Vector3 from, float radius)
    {
        Vector3 goal = PlayerBasePosition;
        FlowField field = _toPlayerBase;
        if (team == Teams.Player)
        {
            goal = EnemyBasePosition;
            field = null;
            int best = int.MaxValue;
            foreach (var (target, f) in _assault)
            {
                if (target == null) continue;
                int steps = f.StepsAt(from);
                if (steps < 0 || steps >= best) continue;
                best = steps;
                field = f;
                goal = target.transform.position;
            }
            if (field == null) return Flat(goal - from);
        }

        return Steer(field, from, goal, radius);
    }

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
    Vector3? BridgeExit(Bridge[] bridges, Vector3 near)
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
        Vector3 exit = (a - _enemyBaseAt).sqrMagnitude > (b2 - _enemyBaseAt).sqrMagnitude ? a : b2;
        exit.y = 0f;

        foreach (var r in _routes) if (r.exit == exit) return exit;
        _routes.Add((exit, new FlowField()));
        return exit;
    }

    static Vector2 Flat(Vector3 v) => v.sqrMagnitude > 1e-6f ? new Vector2(v.x, v.z).normalized : Vector2.zero;

    public float DeployTime => _config.deployTime;

    public Troop SpawnTroop(string name, Vector3 at, TroopStats stats, int team, TroopRole role)
        => Troop.Spawn(name, at, stats, team, role, this, _root);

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

    // A building card's spot: a free brick cell, or for a wall also a fenced cell with something to repair.
    public bool CanBuild(CardKind kind, Vector3 at)
    {
        if (kind == CardKind.Wall && _terrain != null && _terrain.WorldToCell(at, out int x, out int y)
            && _wallCells.TryGetValue(new Vector2Int(x, y), out var fences))
        {
            foreach (var f in fences)
                if (f == null || !f.Health.IsAlive || f.Health.Hp < f.Health.MaxHp) return true;
            return false;
        }
        return CanBuildStructure(at);
    }

    public bool CanBuildStructure(Vector3 at)
    {
        if (!CanDeployTroop(at) || _terrain == null || _terrain.Set == null) return false;
        if (!_terrain.WorldToCell(at, out int x, out int y)) return false;
        byte id = _terrain.Map.Get(x, y);
        if (id >= _terrain.Set.Count || _terrain.Set.layers[id].name != BuildGround) return false;

        // One building per cell: no deposit on it and nothing standing on it already, a wall's fences included.
        Vector3 centre = _terrain.CellToWorld(x, y);
        foreach (var node in _nodes)
            if (node != null && node.Contains(centre)) return false;
        if (_wallCells.TryGetValue(new Vector2Int(x, y), out var fences))
            foreach (var f in fences)
                if (f != null && f.Health.IsAlive) return false;

        // Anything else whose body reaches into the cell, the base over its four cells included.
        float half = _terrain.CellSize * 0.5f;
        foreach (var st in _structures)
        {
            if (st == null || !st.Health.IsAlive || st.GetComponent<Wall>() != null) continue;
            Vector3 d = st.transform.position - centre;
            float ox = Mathf.Max(0f, Mathf.Abs(d.x) - half), oz = Mathf.Max(0f, Mathf.Abs(d.z) - half);
            float r = st.Health.HitRadius - 0.05f;
            if (ox * ox + oz * oz < r * r) return false;
        }
        return true;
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

    public ResourceNode FreeNodeAt(Vector3 at)
    {
        foreach (var node in _nodes)
        {
            if (node == null || !node.Free) continue;
            if (node.Contains(at)) return node;
        }
        return null;
    }

    // A deposit fills the cell its marker stands in; deposits whose markers share a cell split it into strips, west
    // to east in marker order of x.
    void BuildDeposits(List<(BattleMarker marker, ResourceKind kind)> deposits)
    {
        var byCell = new Dictionary<Vector2Int, List<(BattleMarker marker, ResourceKind kind)>>();
        foreach (var d in deposits)
        {
            var key = Vector2Int.zero;
            if (_terrain != null && _terrain.WorldToCell(d.marker.Position, out int x, out int y)) key = new Vector2Int(x, y);
            if (!byCell.TryGetValue(key, out var list)) byCell[key] = list = new List<(BattleMarker, ResourceKind)>();
            list.Add(d);
        }

        float side = _terrain != null ? _terrain.CellSize : 2f;
        foreach (var pair in byCell)
        {
            var group = pair.Value;
            group.Sort((a, b) => a.marker.Position.x.CompareTo(b.marker.Position.x));
            Vector3 centre = _terrain != null ? _terrain.CellToWorld(pair.Key.x, pair.Key.y) : group[0].marker.Position;
            float strip = side / group.Count;
            for (int i = 0; i < group.Count; i++)
            {
                Vector3 at = centre + Vector3.right * ((i + 0.5f) * strip - side * 0.5f);
                _nodes.Add(ResourceNode.Build(group[i].kind, _config.nodeStock, group[i].marker.slots, at,
                    new Vector2(strip, side), _root));
            }
        }
    }

    // The body each buildable card puts up; the placement ghost is drawn from the same numbers.
    public static bool Footprint(CardKind kind, out PrimitiveType shape, out Vector3 size)
    {
        switch (kind)
        {
            case CardKind.Tower: shape = PrimitiveType.Cylinder; size = new Vector3(1.2f, 0.6f, 1.2f); return true;
            case CardKind.Wall: shape = PrimitiveType.Cube; size = default; return true;   // drawn from WallPieces
            case CardKind.Extractor: shape = PrimitiveType.Cylinder; size = new Vector3(0.9f, 0.5f, 0.9f); return true;
            default: shape = default; size = default; return false;
        }
    }

    // A building takes up its ground: paths and flow fields go round it until it falls.
    BattleStructure BuildPlayer(string name, CardKind kind, Vector3 at, StructureStats stats)
    {
        Footprint(kind, out var shape, out var size);
        var s = Track(BattleStructure.Build(name, at, stats, Teams.Player, shape, size, BattleColors.PlayerStructure, _root));
        NavBlockers.Add(at, new Vector2(size.x, size.z));
        s.Health.Died += _ => NavBlockers.Remove(at);
        return s;
    }

    public void BuildTower(CardDef card, Vector3 at)
    {
        var s = BuildPlayer("Tower", CardKind.Tower, at, card.tower.structure);
        Watchtower.Attach(s, card.tower);
    }

    // A wall card on a cell already fenced repairs it: standing fences back to full, fallen ones put up again.
    public void BuildWall(CardDef card, Vector3 at)
    {
        var pieces = WallPieces;
        var key = Vector2Int.zero;
        if (_terrain != null && _terrain.WorldToCell(at, out int cx, out int cy)) key = new Vector2Int(cx, cy);
        if (!_wallCells.TryGetValue(key, out var fences)) _wallCells[key] = fences = new BattleStructure[pieces.Length];

        for (int i = 0; i < pieces.Length; i++)
        {
            if (fences[i] != null && fences[i].Health.IsAlive) { fences[i].Health.Heal(fences[i].Health.MaxHp); continue; }
            var (offset, size) = pieces[i];
            Vector3 p = at + new Vector3(offset.x, 0f, offset.y);
            var s = Track(BattleStructure.Build("Wall", p, card.wall, Teams.Player, PrimitiveType.Cube,
                WallPieceSize(size), BattleColors.PlayerStructure, _root));
            s.GetComponent<CollisionBody>().SetRect(size);
            s.gameObject.AddComponent<Wall>();
            _walls.Add(s);
            fences[i] = s;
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
        if (team != Teams.Player) return !_toPlayerBase.Ready || _toPlayerBase.StepsNear(from) >= 0;
        foreach (var (target, field) in _assault)
            if (target != null && (!field.Ready || field.StepsNear(from) >= 0)) return true;
        return _assault.Count == 0;
    }

    BattleStructure Track(BattleStructure s)
    {
        _structures.Add(s);
        return s;
    }

    // On the deposit's free slot nearest the point.
    public void BuildExtractor(ResourceNode node)
    {
        int slot = node.FirstFreeSlot();
        if (slot < 0) return;
        var s = BuildPlayer("Extractor", CardKind.Extractor, node.SlotPosition(slot), _config.extractor);
        Extractor.Attach(s, node, slot, this, _economy, _config.extractPerSecond, _config.manaNodeBonus);
    }
}
