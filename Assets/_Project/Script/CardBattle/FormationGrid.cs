using UnityEngine;

// The places one side is drawn up in before a formation battle: rows one behind another from the front, each of so
// many columns, one troop to a place. Counted row by row, the front one first, each from the left as that side looks.
public sealed class FormationGrid
{
    readonly Vector3 _front, _ahead, _right;

    public int Columns { get; }
    public int Rows { get; }
    public int Count => Columns * Rows;
    public Vector2 Place { get; }   // one place's size, across and along

    // front: the middle of the front edge. ahead: the way the side looks.
    public FormationGrid(Vector3 front, Vector3 ahead, int columns, int rows, Vector2 place)
    {
        _front = front;
        _ahead = ahead;
        _right = Vector3.Cross(Vector3.up, ahead);
        Columns = columns;
        Rows = rows;
        Place = place;
    }

    public Vector3 Ahead => _ahead;
    public Vector3 Middle => _front - _ahead * (Rows * Place.y * 0.5f);

    public int Index(int row, int column) => row >= 0 && row < Rows && column >= 0 && column < Columns ? row * Columns + column : -1;
    public (int row, int column) Of(int place) => (place / Columns, place % Columns);

    public Vector3 At(int place) => At(Of(place).row, Of(place).column);

    // The row this kind does best in: the front one for a tank, the rear one for who strikes from afar, the middle one for a fighter.
    public int BestRow(TroopClass kind) => kind switch
    {
        TroopClass.Tank => 0,
        TroopClass.Fighter => (Rows - 1) / 2,
        _ => Rows - 1
    };

    // The row someone coming from behind on foot sets foot in first: the rearmost still ahead of him, the front one when none is.
    public int FirstRow(Vector3 from)
    {
        for (int row = Rows - 1; row > 0; row--)
            if (Vector3.Dot(At(row, 0) - from, _ahead) >= -0.05f) return row;
        return 0;
    }

    // A row below 0 is that many ahead of the front one.
    public Vector3 At(int row, int column)
    {
        return _front + _right * ((column + 0.5f - Columns * 0.5f) * Place.x) - _ahead * ((row + 0.5f) * Place.y);
    }
}
