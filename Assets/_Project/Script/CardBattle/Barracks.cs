using UnityEngine;

// Turns out offensive troops while it stands: on its own timer (a camp of the player's), or in the waves it is
// handed (an enemy barracks, see EnemyWaves), let out one after another so they march as a pack. Given an exit,
// its troops go out that way (the far end of a bridge) before heading for the hostile base.
public class Barracks : MonoBehaviour
{
    const float Spacing = 1.2f;   // seconds between the troops of one wave, so they walk in a file, not a clump

    BattleWorld _world;
    EnemyWaves _waves;
    TroopStats _troop, _brute, _archer;
    float _interval, _timer, _gap, _spawnOffset;
    int _team, _pending, _archerEvery, _sent;
    bool _pendingBrute;
    Vector3? _exit, _entry;

    // Where its troops will be seen coming from: the enemy's end of its bridge, or the barracks itself.
    public Vector3 Gate => _entry ?? transform.position;

    // How close the next troop or wave is, 0 to 1.
    public float Progress => _waves != null ? _waves.Progress : _interval > 0f ? Mathf.Clamp01(_timer / _interval) : 0f;

    public static Barracks AttachTimed(BattleStructure structure, BattleWorld world, TroopStats troop, float interval,
                                       float spawnOffset, int team)
    {
        var b = Attach(structure, world, troop, spawnOffset, null, team);
        b._interval = interval;
        return b;
    }

    public static Barracks AttachToWaves(BattleStructure structure, BattleWorld world, EnemyWaves waves, TroopStats troop,
                                         TroopStats brute, TroopStats archer, int archerEvery, float spawnOffset,
                                         Vector3? exit, Vector3? entry, int team)
    {
        var b = Attach(structure, world, troop, spawnOffset, exit, team);
        b._entry = entry;
        b._waves = waves;
        b._brute = brute;
        b._archer = archer;
        b._archerEvery = archerEvery;
        waves.Add(b);
        return b;
    }

    static Barracks Attach(BattleStructure structure, BattleWorld world, TroopStats troop, float spawnOffset,
                           Vector3? exit, int team)
    {
        var b = structure.gameObject.AddComponent<Barracks>();
        b._world = world;
        b._troop = troop;
        b._spawnOffset = spawnOffset;
        b._exit = exit;
        b._team = team;
        return b;
    }

    // A wave: this many troops, led by a brute when asked.
    public void Release(int count, bool brute)
    {
        _pending += count;
        _pendingBrute |= brute && _brute != null;
    }

    void Update()
    {
        if (!_world.Playing) return;
        float dt = Time.deltaTime;

        if (_interval > 0f)
        {
            _timer += dt;
            if (_timer >= _interval) { _timer = 0f; Spawn(_troop, "Mob"); }
        }

        if (_pending <= 0 && !_pendingBrute) return;
        _gap -= dt;
        if (_gap > 0f) return;
        _gap = Spacing;
        if (_pendingBrute) { _pendingBrute = false; Spawn(_brute, "Brute"); }
        else
        {
            _pending--;
            // Every so many troops out of this barracks is an archer, so the packs come mixed.
            bool archer = _archer != null && _archerEvery > 0 && ++_sent % _archerEvery == 0;
            if (archer) Spawn(_archer, "Archer");
            else Spawn(_troop, "Raider");
        }
    }

    void Spawn(TroopStats stats, string name)
    {
        Vector3 aim = _exit ?? (_team == Teams.Player ? _world.EnemyBasePosition : _world.PlayerBasePosition);
        Vector3 toward = aim - transform.position;
        toward.y = 0f;
        Vector3 at = transform.position + (toward.sqrMagnitude > 1e-6f ? toward.normalized : Vector3.forward) * _spawnOffset;
        var troop = _world.SpawnTroop(name, at, stats, _team, TroopRole.Offensive);
        troop.BeginDeploy(_world.DeployTime);
        if (_exit.HasValue) troop.SetWaypoint(_exit.Value);
    }
}
