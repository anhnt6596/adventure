using UnityEngine;

// Lady Frost in a battle: her ice rain, cast by the player, and her beam, her passive, which goes off by itself while
// Beaming, both freezing the enemy's troops. FrostSkills shows them; here is who they touch and for how long.
public sealed class IceRain : IFrostTargets
{
    readonly BattleWorld _world;
    readonly CardDef _card;
    readonly FrostSkills _skills;
    readonly System.Collections.Generic.HashSet<Troop> _rained = new System.Collections.Generic.HashSet<Troop>();
    int _cast = -1;

    // Null when she does not sit on the ship.
    public static IceRain For(BattleWorld world, CardDef card)
    {
        if (world.Ship == null || card == null) return null;
        var actor = world.Ship.Officer("Frost");
        return actor != null ? new IceRain(world, card, actor) : null;
    }

    IceRain(BattleWorld world, CardDef card, AdmiralFigure actor)
    {
        _world = world;
        _card = card;
        _skills = actor.gameObject.AddComponent<FrostSkills>();
        _skills.Setup(world.Ship.transform.parent, this);
        _skills.BeamEvery = card.frost.beamEvery;
    }

    public bool Casting => _skills.Busy;
    public bool Cast(Camera follow) => _skills.Cast(follow);

    // Off until set: a passive works only once unlocked, and from a back seat.
    public bool Beaming { set => _skills.BeamAuto = value; }

    // Shorter for one of a higher level than hers; her stars lengthen it.
    void Freeze(Troop troop, float seconds)
    {
        var frost = _card.frost;
        int above = Mathf.Max(0, troop.EnemyLevel - _world.LevelOf(_card));
        float share = Mathf.Max(frost.leastShare, 1f - frost.lessPerLevel * above);
        troop.Freeze(seconds * share * _world.StarBoost(_card), frost.extraDamage);
    }

    // Once a cast, however long it stays under the rain.
    public void Rained(Vector3 at, float radius, int cast)
    {
        if (cast != _cast) { _cast = cast; _rained.Clear(); }
        foreach (var troop in _world.Enemies)
        {
            if (troop == null) continue;
            Vector3 off = troop.transform.position - at;
            if (new Vector2(off.x, off.z).magnitude <= radius && _rained.Add(troop)) Freeze(troop, _card.frost.freeze);
        }
    }

    // The one nearest the bridge, the furthest across of those on it.
    public Transform BeamTarget()
    {
        if (!_world.Playing) return null;
        Troop best = null;
        float nearest = float.MaxValue;
        foreach (var troop in _world.Enemies)
        {
            if (troop == null || troop.Frozen) continue;
            Vector3 at = troop.transform.position;
            float score = _world.ToBridge(at) * 100f + Vector3.Distance(at, _world.PlayerBasePosition);
            if (score < nearest) (best, nearest) = (troop, score);
        }
        return best != null ? best.transform : null;
    }

    public Vector3 Chest(Transform target)
    {
        var troop = target.GetComponent<Troop>();
        return target.position + Vector3.up * (troop.Height * .5f + (troop.Flying ? Troop.FlyHeight : 0f));
    }

    public void Beamed(Transform target) => Freeze(target.GetComponent<Troop>(), _card.frost.beamFreeze);
}
