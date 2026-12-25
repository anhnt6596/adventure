using UnityEngine;

// The squares a battle on an island is fought on, one strip of them from the ship to the cats' base: the deck's rows,
// one for the bow with the plank before it, the bridge's and the shore's. Straight ahead is +z.
public sealed class BattleField
{
    public const float Side = 0.72f;
    public const int Columns = 5, DeckRows = 3, PlankRows = 1, BridgeRows = 5, ShoreRows = 3;
    public const int Rows = DeckRows + PlankRows + BridgeRows + ShoreRows;
    // What a heavy blow brings down flat: how wide it is, and how far from the middle of whoever strikes its end comes.
    public static Vector2 Slam => new Vector2(0.75f, 2f) * Side;
    const int BridgeHeld = 2;   // the bridge's rows the enemy may be drawn up on, behind them the shore's

    readonly Vector3 _bridgeFoot;

    // bridgeFoot: the middle of the bridge's end at sea.
    public BattleField(Vector3 bridgeFoot) => _bridgeFoot = new Vector3(bridgeFoot.x, 0f, bridgeFoot.z);

    public Vector3 Corner => _bridgeFoot - new Vector3(Columns * 0.5f, 0f, DeckRows + PlankRows) * Side;
    public static Vector2 Size => new Vector2(Columns, Rows) * Side;
    public Vector3 Middle => Corner + new Vector3(Size.x, 0f, Size.y) * 0.5f;
    public Vector3 BridgeMiddle => _bridgeFoot + Vector3.forward * (BridgeRows * 0.5f * Side);

    public bool Contains(Vector3 at)
    {
        Vector3 p = at - Corner;
        return p.x >= 0f && p.z >= 0f && p.x < Size.x && p.z < Size.y;
    }

    // Where each side is drawn up, its front row first.
    public FormationGrid Deck => new FormationGrid(_bridgeFoot + Vector3.back * (PlankRows * Side), Vector3.forward, Columns, DeckRows, Vector2.one * Side);
    public FormationGrid Enemy => new FormationGrid(_bridgeFoot + Vector3.forward * ((BridgeRows - BridgeHeld) * Side), Vector3.back,
        Columns, BridgeHeld + ShoreRows, Vector2.one * Side);
}
