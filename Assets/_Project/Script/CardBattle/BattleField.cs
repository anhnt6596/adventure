using UnityEngine;

// The squares a battle on an island is fought on, one strip of them: the dogs' rows on the deck, two on the ship's plank, where
// nobody is drawn up, for it is a loose way across, and the cats' on the bridge. Straight ahead is +z.
public sealed class BattleField
{
    public const float Side = 0.72f;
    public const int Columns = 5, DeckRows = 3, PlankRows = 2, BridgeRows = 3;
    public const int Rows = DeckRows + PlankRows + BridgeRows;
    // What a heavy blow brings down flat: how wide it is, and how far from the middle of whoever strikes its end comes.
    public static Vector2 Slam => new Vector2(0.75f, 2f) * Side;

    readonly Vector3 _bridgeFoot;

    // bridgeFoot: the middle of the bridge's end at sea.
    public BattleField(Vector3 bridgeFoot) => _bridgeFoot = new Vector3(bridgeFoot.x, 0f, bridgeFoot.z);

    public Vector3 Corner => _bridgeFoot - new Vector3(Columns * 0.5f, 0f, DeckRows + PlankRows) * Side;
    public static Vector2 Size => new Vector2(Columns, Rows) * Side;
    public Vector3 Middle => Corner + new Vector3(Size.x, 0f, Size.y) * 0.5f;

    public bool Contains(Vector3 at)
    {
        Vector3 p = at - Corner;
        return p.x >= 0f && p.z >= 0f && p.x < Size.x && p.z < Size.y;
    }

    // Where each side is drawn up, its front row first.
    public FormationGrid Deck => new FormationGrid(_bridgeFoot + Vector3.back * (PlankRows * Side), Vector3.forward, Columns, DeckRows, Vector2.one * Side);
    public FormationGrid Enemy => new FormationGrid(_bridgeFoot, Vector3.back, Columns, BridgeRows, Vector2.one * Side);
}
