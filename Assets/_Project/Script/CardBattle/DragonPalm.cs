using UnityEngine;

// The Guild Master's skill: the dragon flies from his palms to the spot, hurts every hostile in its burst, flyers too;
// the small dragons it breaks into burst where each comes down.
public static class DragonPalm
{
    static readonly Color Gold = new Color(1f, .65f, .08f);

    // The Guild Master in his chair, who casts from it; null when he does not sit on the ship.
    public static DragonPalmVisual Seated(DogShip ship)
    {
        var actor = ship != null ? ship.Officer("Bang") : null;
        if (actor == null) return null;
        return actor.TryGetComponent(out DragonPalmVisual visual) ? visual : actor.gameObject.AddComponent<DragonPalmVisual>();
    }

    // False when he is still at his last cast. follow: a camera to go with the dragon and come back.
    public static bool Cast(DragonPalmVisual visual, Vector3 at, ArtilleryStats stats, int split, float scale, int team, Transform parent,
                            Camera follow = null)
    {
        at.y = 0f;
        float radius = stats.radius * BattleWorld.Tile, small = stats.shrapnelRadius * BattleWorld.Tile;
        LineRenderer mark = null;
        bool cast = visual.Cast(at + Vector3.up * .07f, split, follow, landed: (spot, main) =>
        {
            if (main && mark != null) Object.Destroy(mark.gameObject);
            spot.y = 0f;
            Harm.Area(spot, main ? radius : small, team, (main ? stats.damage : stats.shrapnelDamage) * scale, DamageKind.Physical,
                full: main ? stats.fullDamageWithin : 1f);
        }, radius: radius);
        if (!cast) return false;
        mark = BattleVisual.Ring(parent, radius, Gold);
        mark.transform.position = at + Vector3.up * .04f;
        return true;
    }
}
