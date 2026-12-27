using System.Collections.Generic;
using UnityEngine;

// The ground of a battle as squares, the size of the places troops are drawn up in. A troop always has a square of its
// own, and takes the next one before it sets foot in it, so no two are ever in one place and none is pushed. Nobody sees
// the squares: a body moves smoothly from one to the next. Flyers have squares of their own above the others.
public sealed class BattleBoard
{
    public const int None = -1;
    const int Straight = 100, Diagonal = 141;
    const int Queue = 150;         // what waiting for one who walks on slower is worth, against going round
    const int MaxLooked = 2000;

    readonly System.Func<Vector3, int, bool> _open;   // whether a side's troops can stand at a spot
    readonly System.Func<int> _version;               // changes when any of that does
    readonly Vector3 _origin;                         // the corner of the first square
    readonly int _width, _height;
    readonly Troop[] _ground, _air;
    readonly Component[] _bodies;                     // the beaten who stay where they fell: nobody walks there, though one may fly over
    readonly Dictionary<int, byte[]> _known = new Dictionary<int, byte[]>();   // by side: 0 not asked yet, 1 open, 2 shut
    int _knownVersion;

    readonly int[] _cost, _from, _guess, _seen;
    readonly List<int> _heap = new List<int>();
    readonly int[] _toldIn;                           // the search a square was last told in to be spoken for
    readonly float[] _spoken;                         // and when whoever has it will be there
    int _search;

    public float Side { get; }

    public BattleBoard(Vector3 origin, int width, int height, float side, System.Func<Vector3, int, bool> open, System.Func<int> version)
    {
        (_origin, _width, _height, Side, _open, _version) = (origin, width, height, side, open, version);
        int n = width * height;
        (_ground, _air, _bodies) = (new Troop[n], new Troop[n], new Component[n]);
        (_cost, _from, _guess, _seen, _toldIn, _spoken) = (new int[n], new int[n], new int[n], new int[n], new int[n], new float[n]);
    }

    public Vector3 At(int cell) => _origin + new Vector3((cell % _width + 0.5f) * Side, 0f, (cell / _width + 0.5f) * Side);

    public int CellOf(Vector3 at)
    {
        int x = Mathf.FloorToInt((at.x - _origin.x) / Side), y = Mathf.FloorToInt((at.z - _origin.z) / Side);
        return x >= 0 && y >= 0 && x < _width && y < _height ? y * _width + x : None;
    }

    // Next to each other, corner to corner too, or one above the other.
    public bool Beside(int a, int b) =>
        a != None && b != None && Mathf.Abs(a % _width - b % _width) <= 1 && Mathf.Abs(a / _width - b / _width) <= 1;

    public bool SameColumn(int a, int b) => a != None && b != None && a % _width == b % _width;

    Troop[] Layer(Troop who) => who.Flying ? _air : _ground;

    bool Open(int cell, int team)
    {
        int version = _version();
        if (version != _knownVersion)
        {
            _knownVersion = version;
            foreach (var side in _known.Values) System.Array.Clear(side, 0, side.Length);
        }
        if (!_known.TryGetValue(team, out var known)) _known[team] = known = new byte[_ground.Length];
        if (known[cell] == 0) known[cell] = (byte)(_open(At(cell), team) ? 1 : 2);
        return known[cell] == 1;
    }

    // The square is this body's for as long as it is there.
    public void Lay(Component body, int cell)
    {
        if (cell != None) _bodies[cell] = body;
    }

    bool Lies(Troop[] layer, int cell) => layer == _ground && _bodies[cell] != null;

    public bool Take(Troop who, int cell)
    {
        var layer = Layer(who);
        if (Lies(layer, cell) || layer[cell] != null && layer[cell] != who && !layer[cell].MakesWay(cell, who)) return false;
        layer[cell] = who;
        return true;
    }

    public void Leave(Troop who, int cell)
    {
        if (cell == None) return;
        var layer = Layer(who);
        if (ReferenceEquals(layer[cell], who)) layer[cell] = null;
    }

    // The free square nearest a spot that it could stand in.
    public int Free(Vector3 near, Troop who)
    {
        const int Rings = 8;
        var layer = Layer(who);
        int cx = Mathf.FloorToInt((near.x - _origin.x) / Side), cy = Mathf.FloorToInt((near.z - _origin.z) / Side), best = None;
        float bestSq = float.MaxValue;
        // A ring past the first find is looked at too: a corner of the nearer one is further off than its middle.
        for (int ring = 0, last = Rings; ring <= last; ring++)
            for (int y = cy - ring; y <= cy + ring; y++)
                for (int x = cx - ring; x <= cx + ring; x++)
                {
                    if (Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(y - cy)) != ring || x < 0 || y < 0 || x >= _width || y >= _height) continue;
                    int cell = y * _width + x;
                    if (layer[cell] != null && layer[cell] != who || Lies(layer, cell) || !Open(cell, who.Team)) continue;
                    Vector3 off = At(cell) - near;
                    float sq = off.x * off.x + off.z * off.z;
                    if (sq >= bestSq) continue;
                    if (best == None) last = Mathf.Min(last, ring + 1);
                    (best, bestSq) = (cell, sq);
                }
        return best;
    }

    // The next square on its way to the nearest one that will do (Troop.There), round whoever stands in the way. Those
    // walking on at its own pace or faster will be gone when it gets there, and are simply followed; unless patience is out. The square a
    // friend is walking to, to stand there, is that friend's if he gets there first: one further behind goes to another, and round
    // it, from afar. had: the one it was walking to itself. to: that square, so many seconds away; None when there is no way, and then it
    // is led as near as it can get. The square itself may still be held, or be its own: then there is nothing to do but wait.
    public int Next(Troop who, int start, Vector3 goal, bool patient, int had, out int to, out float seconds)
    {
        var layer = Layer(who);
        int team = who.Team;
        float gx = (goal.x - _origin.x) / Side - 0.5f, gy = (goal.z - _origin.z) / Side - 0.5f;
        float sx = start % _width, sy = start / _width;
        _search++;
        _heap.Clear();
        Reach(start, 0, None);
        foreach (var other in Troop.All)
        {
            if (other == null || other == who || other.Team != team || other.Flying != who.Flying || other.Heading == None) continue;
            int his = other.Heading;
            _spoken[his] = _toldIn[his] == _search ? Mathf.Min(_spoken[his], other.HeadingAt) : other.HeadingAt;
            _toldIn[his] = _search;
        }
        float pace = Side / (Straight * Mathf.Max(0.01f, who.MoveSpeed)), now = Time.time;   // seconds for one of cost

        int best = start, looked = 0;
        (to, seconds) = (None, 0f);
        while (_heap.Count > 0 && looked++ < MaxLooked)
        {
            int at = Pop();
            if (who.There(at)) { (best, to, seconds) = (at, at, _cost[at] * pace); break; }
            if (_guess[at] < _guess[best] || _guess[at] == _guess[best] && _cost[at] < _cost[best]) best = at;

            int ax = at % _width, ay = at / _width;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = ax + dx, ny = ay + dy;
                    if (dx == 0 && dy == 0 || nx < 0 || ny < 0 || nx >= _width || ny >= _height) continue;
                    int next = ny * _width + nx;
                    if (!Open(next, team) || Stands(next)) continue;
                    if (dx != 0 && dy != 0)
                    {
                        int a = ay * _width + nx, b = ny * _width + ax;
                        // Not across the corner of water or a building, nor squeezed through between two, nor across the way
                        // of one who is just going from the one to the other.
                        if (!Open(a, team) || !Open(b, team) || Stands(a) && Stands(b) || layer[a] != null && layer[a] == layer[b]) continue;
                    }
                    int cost = _cost[at] + (dx != 0 && dy != 0 ? Diagonal : Straight) + (Slower(layer[next]) ? Queue : 0);
                    if (_seen[next] == _search && _cost[next] <= cost || Spoken(next, now + cost * pace)) continue;
                    Reach(next, cost, at);
                }
        }
        while (best != start && _from[best] != start) best = _from[best];
        return best;

        bool Stands(int cell)
        {
            var other = layer[cell];
            return Lies(layer, cell) || other != null && other != who && !(patient && other.Marching);
        }

        // The one who has it keeps it unless another is there sooner: two do not change about.
        bool Spoken(int cell, float there) => _toldIn[cell] == _search && (cell == had ? _spoken[cell] < there : _spoken[cell] <= there);

        bool Slower(Troop other) => other != null && other != who && other.MoveSpeed < who.MoveSpeed - 0.01f;

        void Reach(int cell, int cost, int from)
        {
            float x = cell % _width, y = cell / _width;
            if (_seen[cell] != _search)
            {
                float dx = Mathf.Abs(x - gx), dy = Mathf.Abs(y - gy);
                // Of ways as long, the one nearest the straight line there.
                float aside = Mathf.Abs((x - sx) * (gy - sy) - (y - sy) * (gx - sx)) / Mathf.Max(1f, Mathf.Abs(gx - sx) + Mathf.Abs(gy - sy));
                _guess[cell] = (int)(Straight * Mathf.Max(dx, dy) + (Diagonal - Straight) * Mathf.Min(dx, dy) + aside * 4f);
            }
            _seen[cell] = _search;
            _cost[cell] = cost;
            _from[cell] = from;
            Push(cell);
        }
    }

    int Worth(int cell) => _cost[cell] + _guess[cell];

    void Push(int cell)
    {
        _heap.Add(cell);
        int i = _heap.Count - 1;
        while (i > 0)
        {
            int up = (i - 1) / 2;
            if (Worth(_heap[up]) <= Worth(_heap[i])) break;
            (_heap[up], _heap[i]) = (_heap[i], _heap[up]);
            i = up;
        }
    }

    // One reached again more cheaply stays in twice and is looked at twice: cheaper than finding its old place.
    int Pop()
    {
        int top = _heap[0], last = _heap.Count - 1;
        _heap[0] = _heap[last];
        _heap.RemoveAt(last);
        for (int i = 0; ;)
        {
            int l = i * 2 + 1, r = l + 1, least = i;
            if (l < _heap.Count && Worth(_heap[l]) < Worth(_heap[least])) least = l;
            if (r < _heap.Count && Worth(_heap[r]) < Worth(_heap[least])) least = r;
            if (least == i) return top;
            (_heap[least], _heap[i]) = (_heap[i], _heap[least]);
            i = least;
        }
    }
}
