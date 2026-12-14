using System.Collections.Generic;
using UnityEngine;

public enum TroopRole
{
    Offensive,   // heads for the hostile base, fighting whatever it meets on the way
    Defensive,   // holds its post, fights what comes near, returns when the threat is gone
}

// One fighting body in a card battle. Movement and collision come from DynamicUnit; this only decides
// where to go and what to hit.
public class Troop : DynamicUnit
{
    const float RescanInterval = 0.25f;
    const float LeashFactor = 1.5f;   // a defender gives up a target this many sight-radii from its post
    const float ProvokedReach = 3f;   // sight multiple it will still chase whoever hit it
    const float MuzzleHeight = 0.5f;

    static readonly List<IDamageable> Buffer = new List<IDamageable>();

    TroopStats _stats;
    BattleHealth _health;
    TroopRole _role;
    Vector3 _post;
    BattleWorld _world;
    Damageable _self;
    IDamageable _target;
    AttackRunner _attack;
    Vector3? _waypoint;
    float _deploying;
    BattleVisual _visual;
    bool _locked;             // in reach and striking its target: keeps it
    float _rescan;
    IDamageable _provoker;    // whoever hit it or its group: chased even from beyond its sight, past its leash
    IDamageable _breach;      // a wall shutting off its way: broken through whatever the distance

    static readonly List<Troop> All = new List<Troop>();
    const float GroupLink = 4f;        // defenders posted this close to one another fight as one group
    const float WalledInReach = 8f;    // a wall further than this is not what is shutting it in
    Vector3 _chaseStep;
    float _repath;

    const float RepathInterval = 0.3f;

    const float WaypointReach = 1.5f;

    // Just placed: shows at once, but stands where it landed for a moment before it moves or attacks.
    public void BeginDeploy(float seconds)
    {
        _deploying = seconds;
    }

    // An offensive troop walks here first, then on toward the hostile base.
    public void SetWaypoint(Vector3 at) => _waypoint = at;

    public override int Team => _health != null ? _health.Team : Teams.Universal;
    public override IDamageableConfig DamageableConfig => _health;
    protected override float MoveSpeed => _stats != null ? _stats.speed : 0f;
    protected override float AttackSpeed => 1f;
    protected override float Mass => _stats != null ? _stats.mass : 1f;
    public override float Recovery => 0f;
    public override float AttackPower => _stats != null ? _stats.damage : 0f;

    public TroopStats Stats => _stats;

    public static Troop Spawn(string name, Vector3 at, TroopStats stats, int team, TroopRole role,
                              BattleWorld world, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = at;

        var troop = go.AddComponent<Troop>();
        troop._stats = stats;
        troop._health = new BattleHealth(stats.hp, team);
        troop._role = role;
        troop._post = at;
        troop._world = world;

        var body = go.AddComponent<CollisionBody>();
        body.SetRadius(stats.bodyRadius);

        troop._self = go.AddComponent<Damageable>();
        troop._self.SetHitRadius(stats.bodyRadius);

        float r = stats.bodyRadius;
        Color color = BattleColors.ForTeam(stats.color, team);
        var visual = BattleVisual.Attach(go, PrimitiveType.Capsule, new Vector3(r * 2f, r * 1.6f, r * 2f), color);
        troop._self.Damaged += _ => visual.Flash();
        troop._visual = visual;
        troop._self.Damaged += troop.HitBy;
        All.Add(troop);
        troop._attack = new AttackRunner(stats.timing, stats.damage, stats.attackInterval, color, troop,
            go.transform, () => troop.transform.position + Vector3.up * (MuzzleHeight + r), visual);
        troop._self.Died += _ => Destroy(go);
        HealthBar.Attach(troop._self);
        return troop;
    }

    protected override void Update()
    {
        if (_stats != null && _self != null && _self.IsAlive && _world != null && _world.Playing)
            Think();
        base.Update();
    }

    void Think()
    {
        float dt = Time.deltaTime;
        if (_deploying > 0f) { _deploying -= dt; return; }

        // Mid-swing it stands its ground and finishes the blow.
        if (_attack.Swinging)
        {
            _attack.Tick(_target, true, dt);
            return;
        }

        // Heading for a target is not a lock: until it is in reach and striking, the troop keeps looking and takes
        // whatever is nearer. Once it strikes, it keeps that target until the target is gone or out of reach.
        _rescan -= dt;
        bool free = !_locked && _target != _breach && _target != _provoker;
        if (!Valid(_target) || (free && _rescan <= 0f))
        {
            var next = FindTarget();
            if (next != _target) { _locked = false; _repath = 0f; }
            _target = next;
            _rescan = RescanInterval;
        }

        if (_target != null)
        {
            Vector3 to = _target.Position - transform.position;
            to.y = 0f;
            float gap = to.magnitude - _target.HitRadius - BodyRadius;
            bool inReach = gap <= _stats.range * BattleWorld.Tile;

            _attack.Tick(_target, inReach, dt);
            if (inReach) { _locked = true; Face(to); }
            else
            {
                Move(Chase(_target.Position, dt, out bool noWay));
                if (noWay && _target != _breach) BreachToward(_target.Position);
            }
            return;
        }
        _attack.Tick(null, false, dt);

        if (_role == TroopRole.Offensive)
        {
            if (_waypoint.HasValue)
            {
                Vector3 left = _waypoint.Value - transform.position;
                left.y = 0f;
                if (left.sqrMagnitude <= WaypointReach * WaypointReach) _waypoint = null;
            }
            Move(_waypoint.HasValue
                ? _world.RouteDirection(_waypoint.Value, transform.position, BodyRadius)
                : _world.AdvanceDirection(Team, transform.position, BodyRadius));
            if (!_world.CanReachGoal(Team, transform.position, _waypoint)) BreachToward(transform.position);
        }
        else
        {
            Vector3 home = _post - transform.position;
            home.y = 0f;
            if (home.sqrMagnitude > 0.25f) Move(Flat(home));
        }
    }

    void OnDestroy() => All.Remove(this);

    // Hit: an idle troop turns on the attacker. A defender rouses its whole group, every defender posted near it.
    void HitBy(object source)
    {
        var attacker = (source as Component)?.GetComponent<Damageable>();
        if (attacker == null || !attacker.IsAlive || attacker.Team == Team) return;
        if (_role == TroopRole.Defensive && _provoker != (IDamageable)attacker) RouseGroup(attacker);
        else Provoke(attacker);
    }

    // Hit while striking a target: it keeps that target. Hit otherwise, idle or still on its way to something: it
    // turns on the attacker, even one shooting from beyond its sight.
    void Provoke(IDamageable attacker)
    {
        if (_locked && Valid(_target)) return;
        _provoker = attacker;
        if (!Valid(attacker)) return;
        if (_target != attacker) { _locked = false; _repath = 0f; }
        _target = attacker;
    }

    void RouseGroup(IDamageable attacker)
    {
        var group = new List<Troop> { this };
        for (int i = 0; i < group.Count; i++)
            foreach (var t in All)
            {
                if (t == null || group.Contains(t) || t.Team != Team || t._role != TroopRole.Defensive) continue;
                if ((t._post - group[i]._post).sqrMagnitude <= GroupLink * GroupLink) group.Add(t);
            }
        foreach (var t in group) t.Provoke(attacker);
    }

    // Walls are never picked as targets. Only when what a troop is after is fenced off from it, its target or its
    // way to the enemy base, does it break the fence nearest that goal.
    void BreachToward(Vector3 goal)
    {
        if (Team == Teams.Player) return;
        var wall = _world.NearestWall(goal, WalledInReach);
        if (wall != null) Breach(wall);
    }

    void Breach(IDamageable wall)
    {
        _breach = wall;
        if (_target != wall) { _locked = false; _repath = 0f; }
        _target = wall;
    }

    // Straight at the target when nothing is in the way; otherwise along a path, so a river is walked round by
    // its bridge instead of stared across.
    Vector2 Chase(Vector3 goal, float dt, out bool noWay)
    {
        noWay = false;
        var path = GridPath.Instance;
        Vector3 from = transform.position;
        if (path == null || path.CanWalkStraight(from, goal, BodyRadius)) { _repath = 0f; return Flat(goal - from); }

        _repath -= dt;
        if (_repath <= 0f)
        {
            _repath = RepathInterval;
            if (!path.Steer(from, goal, BodyRadius, out _chaseStep)) { _chaseStep = goal; noWay = true; }
        }
        return Flat(_chaseStep - from);
    }

    float Sight => _stats.sight * BattleWorld.Tile;

    // Nothing up on a pedestal is a troop's to attack, as in a tower defence: towers are only ever shot at by towers.
    static bool Reachable(IDamageable t) =>
        !(t is Component c && c.GetComponentInParent<BattleStructure>() is BattleStructure s && s.Raised);

    bool Valid(IDamageable t)
    {
        if (t == null || !t.IsAlive || !Reachable(t)) return false;
        if (t == _breach) return true;
        float keep = Sight * (t == _provoker ? ProvokedReach : 1.2f);
        if ((t.Position - transform.position).sqrMagnitude > keep * keep) return false;
        if (_role == TroopRole.Defensive && t != _provoker)
        {
            float leash = Sight * LeashFactor;
            if ((t.Position - _post).sqrMagnitude > leash * leash) return false;
        }
        return true;
    }

    IDamageable FindTarget()
    {
        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.Overlap(transform.position, Sight, Team, Buffer);

        IDamageable best = null;
        float bestScore = float.MaxValue;
        foreach (var d in Buffer)
        {
            if (d == null || !d.IsAlive || d.Team == Teams.Universal) continue;
            if (!Valid(d) || IsWall(d)) continue;

            float score = (d.Position - transform.position).sqrMagnitude;
            bool structure = IsStructure(d);
            if (_stats.priority == TargetPriority.UnitsFirst && structure) score += 10000f;
            if (_stats.priority == TargetPriority.StructuresFirst && !structure) score += 10000f;

            if (score < bestScore) { bestScore = score; best = d; }
        }
        return best;
    }

    static bool IsWall(IDamageable d) => d is Component c && c.GetComponent<Wall>() != null;

    static bool IsStructure(IDamageable d) => (d as Component) != null && ((Component)d).GetComponentInParent<BattleStructure>() != null;

    static Vector2 Flat(Vector3 v) => v.sqrMagnitude > 1e-6f ? new Vector2(v.x, v.z).normalized : Vector2.zero;
}
