using UnityEngine;

// The Chieftain in a battle: each hound his staff calls is a troop of the player's like any other, with the card's
// troop stats, from the moment it appears on the deck. ChiefSkills shows the call.
public sealed class HoundPack : IHoundPack
{
    readonly BattleWorld _world;
    readonly CardDef _card;
    readonly ChiefSkills _skills;

    // Null when he does not sit on the ship.
    public static HoundPack For(BattleWorld world, CardDef card)
    {
        if (world.Ship == null || card == null) return null;
        var actor = world.Ship.Officer("Chief");
        return actor != null ? new HoundPack(world, card, actor) : null;
    }

    HoundPack(BattleWorld world, CardDef card, AdmiralFigure actor)
    {
        _world = world;
        _card = card;
        _skills = actor.gameObject.AddComponent<ChiefSkills>();
        _skills.Setup(world.Ship.transform.parent, this);
    }

    public bool Cast(Camera follow) => _skills.Cast(_card.troop.count, follow);

    public Transform Appear(int i, Vector3 at) => _world.Playing ? _world.CallTroop(_card, at).transform : null;
}
