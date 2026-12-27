using UnityEngine;

// The Chieftain in a battle: each hound his staff calls is a troop of the player's like any other, with the card's
// troop stats, from the moment it appears on the deck; it stays only for their life. ChiefSkills shows the call.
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

    public bool Casting => _skills.Busy;
    public bool Cast(Camera follow) => _skills.Cast(_card.troop.count, follow);

    // On the front row of the deck's squares, spread about its middle.
    public Vector3 Place(int i, int count, Vector3 usual)
    {
        if (_world.Field == null) return usual;
        var deck = _world.DeckFormation;
        int middle = deck.Columns / 2;
        return deck.At(0, count == 2 ? middle - 1 + 2 * i : middle - count / 2 + i);
    }

    public void Appear(int i, Vector3 at)
    {
        if (_world.Playing) _world.CallTroop(_card, at);
    }
}
