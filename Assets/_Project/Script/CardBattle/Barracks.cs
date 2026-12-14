using System.Collections.Generic;
using UnityEngine;

// Produces offensive troops on a timer while alive, up to a cap of living ones; every so many raiders, a brute. Given an exit, its troops go out
// that way (the far end of its bridge) before heading for the player base.
public class Barracks : MonoBehaviour
{
    readonly List<Troop> _alive = new List<Troop>();
    BattleWorld _world;
    TroopStats _troop, _brute;
    int _bruteEvery, _sinceBrute;
    float _interval;
    int _cap;
    float _timer;
    float _spawnOffset;
    Vector3? _exit;

    public float TimeToNext => Mathf.Max(0f, _interval - _timer);
    public float Progress => Mathf.Clamp01(_timer / _interval);
    public int AliveCount { get { _alive.RemoveAll(t => t == null); return _alive.Count; } }
    public int Cap => _cap;

    public static Barracks Attach(BattleStructure structure, BattleWorld world, TroopStats troop, float interval,
                                  int cap, float spawnOffset, Vector3? exit, TroopStats brute, int bruteEvery)
    {
        var b = structure.gameObject.AddComponent<Barracks>();
        b._world = world;
        b._troop = troop;
        b._interval = interval;
        b._cap = cap;
        b._spawnOffset = spawnOffset;
        b._exit = exit;
        b._brute = brute;
        b._bruteEvery = bruteEvery;
        return b;
    }

    void Update()
    {
        if (!_world.Playing) return;
        if (AliveCount >= _cap) { _timer = 0f; return; }

        _timer += Time.deltaTime;
        if (_timer < _interval) return;
        _timer = 0f;

        Vector3 aim = _exit ?? _world.PlayerBasePosition;
        Vector3 toward = aim - transform.position;
        toward.y = 0f;
        Vector3 at = transform.position + (toward.sqrMagnitude > 1e-6f ? toward.normalized : Vector3.forward) * _spawnOffset;
        bool brute = _brute != null && _sinceBrute >= _bruteEvery;
        _sinceBrute = brute ? 0 : _sinceBrute + 1;
        var raider = _world.SpawnTroop(brute ? "Brute" : "Raider", at, brute ? _brute : _troop, Teams.FirstMonster,
            TroopRole.Offensive);
        raider.BeginDeploy(_world.DeployTime);
        if (_exit.HasValue) raider.SetWaypoint(_exit.Value);
        _alive.Add(raider);
    }
}
