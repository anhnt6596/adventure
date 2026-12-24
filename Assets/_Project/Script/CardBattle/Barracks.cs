using UnityEngine;

// Turns out offensive troops while it stands: on its own timer (a camp of the player's), or in the waves it is
// handed (an enemy barracks, see EnemyWaves), let out one after another so they march as a pack. Given an exit,
// its troops go out that way (the far end of a bridge) before heading for the hostile base.
public class Barracks : MonoBehaviour
{
    const float Spacing = 1.2f;   // seconds between the troops of one wave, so they walk in a file, not a clump

    BattleWorld _world;
    EnemyWaves _waves;
    TroopStats _troop, _brute, _archer, _bomber, _flyer, _armoredRaider, _armoredBrute, _wizard, _flyingWizard;
    float _interval, _timer, _gap, _spawnOffset;
    int _team, _pending, _archerEvery, _bomberEvery, _flyerEvery, _sent;
    bool _pendingBrute;
    Vector3? _exit;

    // Sending the enemy's waves rather than troops on its own timer.
    public bool OnWaves => _waves != null;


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
                                         TroopStats brute, TroopStats archer, int archerEvery, TroopStats bomber,
                                         int bomberEvery, TroopStats flyer, int flyerEvery, float spawnOffset,
                                         Vector3? exit, int team)
    {
        var b = Attach(structure, world, troop, spawnOffset, exit, team);
        b._waves = waves;
        b._brute = brute;
        b._archer = archer;
        b._archerEvery = archerEvery;
        b._bomber = bomber;
        b._bomberEvery = bomberEvery;
        b._flyer = flyer;
        b._flyerEvery = flyerEvery;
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

    // The armored raider and brute, and the witch on foot and on a broomstick, it can let out as well.
    public void Extras(TroopStats armoredRaider, TroopStats armoredBrute, TroopStats wizard, TroopStats flyingWizard)
    {
        _armoredRaider = armoredRaider;
        _armoredBrute = armoredBrute;
        _wizard = wizard;
        _flyingWizard = flyingWizard;
    }

    // A group of a wave all out at once, side by side across the way out: brutes in the middle, armored before
    // plain, raiders either side of them, the armored nearer the middle, then those named by id, witches, flyers on
    // the outside.
    public void SendGroup(int raiders, int brutes, int flyers, int armoredRaiders = 0, int armoredBrutes = 0,
                          int wizards = 0, int flyingWizards = 0, TroopCount[] troops = null)
    {
        if (_brute == null) brutes = 0;
        if (_flyer == null) flyers = 0;
        if (_armoredRaider == null) armoredRaiders = 0;
        if (_armoredBrute == null) armoredBrutes = 0;
        if (_wizard == null) wizards = 0;
        if (_flyingWizard == null) flyingWizards = 0;
        var row = new System.Collections.Generic.List<(TroopStats stats, string name)>();
        for (int i = 0; i < flyers / 2; i++) row.Add((_flyer, "Flyer"));
        for (int i = 0; i < flyingWizards / 2; i++) row.Add((_flyingWizard, "Flying Witch"));
        for (int i = 0; i < wizards / 2; i++) row.Add((_wizard, "Witch"));
        AddHalf(row, troops, first: true);
        for (int i = 0; i < raiders / 2; i++) row.Add((_troop, "Raider"));
        for (int i = 0; i < armoredRaiders / 2; i++) row.Add((_armoredRaider, "Armored Raider"));
        for (int i = 0; i < armoredBrutes; i++) row.Add((_armoredBrute, "Armored Brute"));
        for (int i = 0; i < brutes; i++) row.Add((_brute, "Brute"));
        for (int i = armoredRaiders / 2; i < armoredRaiders; i++) row.Add((_armoredRaider, "Armored Raider"));
        for (int i = raiders / 2; i < raiders; i++) row.Add((_troop, "Raider"));
        AddHalf(row, troops, first: false);
        for (int i = wizards / 2; i < wizards; i++) row.Add((_wizard, "Witch"));
        for (int i = flyingWizards / 2; i < flyingWizards; i++) row.Add((_flyingWizard, "Flying Witch"));
        for (int i = flyers / 2; i < flyers; i++) row.Add((_flyer, "Flyer"));
        for (int i = 0; i < row.Count; i++)
            Spawn(row[i].stats, row[i].name, (i - (row.Count - 1) * 0.5f) * BattleWorld.AbreastGap);
    }

    void AddHalf(System.Collections.Generic.List<(TroopStats stats, string name)> row, TroopCount[] troops, bool first)
    {
        if (troops == null) return;
        foreach (var t in troops)
        {
            int half = t.count / 2;
            for (int i = first ? half : t.count - half; i > 0; i--) row.Add((_world.TroopById(t.id).stats, t.id));
        }
    }

    // The creatures it can be asked for by id.
    public System.Collections.Generic.IReadOnlyList<TroopDef> Known => _world.Troops;

    // The level its troops come out at from now on.
    public int EnemyLevel { get => _world.EnemyLevel; set => _world.EnemyLevel = value; }
    // ...and the main color, which opens their skills.
    public int EnemyColor { get => _world.EnemyColor; set => _world.EnemyColor = value; }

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
            // Every so many troops out of this barracks is a bomber, a flyer or an archer, so the packs come mixed.
            _sent++;
            if (_bomber != null && _bomberEvery > 0 && _sent % _bomberEvery == 0) Spawn(_bomber, "Bomber");
            else if (_flyer != null && _flyerEvery > 0 && _sent % _flyerEvery == 0) Spawn(_flyer, "Flyer");
            else if (_archer != null && _archerEvery > 0 && _sent % _archerEvery == 0) Spawn(_archer, "Archer");
            else Spawn(_troop, "Raider");
        }
    }

    // The kinds of troop an enemy barracks sends, for the cheat window to call up one at a time.
    public enum Kind { Raider, Archer, Brute, Bomber, Flyer }

    // Test cheat: one troop of a kind out now, as the waves would send it. False for a barracks that sends none.
    public bool DebugSpawn(Kind kind)
    {
        var stats = kind switch
        {
            Kind.Archer => _archer,
            Kind.Brute => _brute,
            Kind.Bomber => _bomber,
            Kind.Flyer => _flyer,
            _ => _waves != null ? _troop : null,
        };
        if (stats == null) return false;
        Spawn(stats, kind.ToString());
        return true;
    }

    void Spawn(TroopStats stats, string name, float? across = null)
    {
        Vector3 aim = _exit ?? (_team == Teams.Player ? _world.EnemyBasePosition : _world.PlayerBasePosition);
        Vector3 toward = aim - transform.position;
        toward.y = 0f;
        Vector3 dir = toward.sqrMagnitude > 1e-6f ? toward.normalized : Vector3.forward;
        // Somewhere across the way out, and the same lane over the bridge, so a wave comes as a pack, not a file.
        Vector3 side = new Vector3(dir.z, 0f, -dir.x) * (across ?? Random.Range(-BattleWorld.SpawnSpread, BattleWorld.SpawnSpread));
        Vector3 at = transform.position + dir * _spawnOffset + side;
        var troop = _world.SpawnTroop(name, at, stats, _team, TroopRole.Offensive);
        troop.BeginDeploy(_world.DeployTime);
        if (_exit.HasValue) troop.SetWaypoint(_exit.Value + side);
    }
}
