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

    // As many places of about a side as fit an area of the ground, sharing it out between them; rows at most.
    public static FormationGrid Fit(Vector3 front, Vector3 ahead, Vector2 area, float side, int rows)
    {
        const float Slack = 0.05f;   // a place may be this much of itself narrower
        int columns = Mathf.Max(1, Mathf.FloorToInt(area.x / side + Slack));
        rows = Mathf.Clamp(Mathf.FloorToInt(area.y / side + Slack), 1, rows);
        return new FormationGrid(front, ahead, columns, rows, new Vector2(area.x / columns, area.y / rows));
    }

    public Vector3 Middle => _front - _ahead * (Rows * Place.y * 0.5f);

    public int Index(int row, int column) => row >= 0 && row < Rows && column >= 0 && column < Columns ? row * Columns + column : -1;
    public (int row, int column) Of(int place) => (place / Columns, place % Columns);

    public Vector3 At(int place)
    {
        var (row, column) = Of(place);
        return _front + _right * ((column + 0.5f - Columns * 0.5f) * Place.x) - _ahead * ((row + 0.5f) * Place.y);
    }
}
