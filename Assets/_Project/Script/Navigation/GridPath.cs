using System.Collections.Generic;
using UnityEngine;

// Point-to-point paths for a body chasing a moving target, on the same node grid the flow fields use (each
// terrain cell cut into Subdivide x Subdivide nodes) and asking the same TerrainQuery, so decks over water count
// as ground. A flow field answers "how do I reach this one goal from anywhere"; this answers "how do I reach that
// thing from here", which is what a troop needs when its target is across a river.
//
// Walkability is cached per node and refreshed when the world's WalkVersion changes. A search is A* with an
// octile heuristic and no corner cutting; the answer is not the whole path but the furthest point along it the
// body can walk to in a straight line, so the walk does not zigzag from node to node.
public class GridPath
{
    public static GridPath Instance { get; private set; }

    const int Subdivide = 4;
    const int MaxPulled = 48;      // how far down the path to look for a straight shot
    const int StraightCost = 10, DiagonalCost = 14;

    TerrainGrid _grid;
    TerrainQuery _query;
    int _width, _height, _walkVersion = -1, _blockVersion = -1;
    Vector3 _origin, _stepX, _stepZ;
    float _invX, _invZ;

    bool[] _walkable;
    int[] _g, _parent, _stamp;
    int _search;
    readonly List<int> _heap = new List<int>();
    readonly List<int> _path = new List<int>();

    public static void Bind(TerrainGrid grid)
    {
        var query = grid != null ? CollisionSystem.Instance?.Query : null;
        if (grid == null || query == null) { Instance = null; return; }

        var p = new GridPath { _grid = grid, _query = query };
        p._width = grid.Width * Subdivide;
        p._height = grid.Height * Subdivide;
        Vector3 c00 = grid.CellToWorld(0, 0);
        p._stepX = (grid.CellToWorld(1, 0) - c00) / Subdivide;
        p._stepZ = (grid.CellToWorld(0, 1) - c00) / Subdivide;
        p._origin = c00 - (p._stepX + p._stepZ) * (Subdivide - 1) * 0.5f;
        p._invX = 1f / Mathf.Max(1e-6f, p._stepX.sqrMagnitude);
        p._invZ = 1f / Mathf.Max(1e-6f, p._stepZ.sqrMagnitude);
        int n = p._width * p._height;
        p._walkable = new bool[n];
        p._g = new int[n];
        p._parent = new int[n];
        p._stamp = new int[n];
        Instance = p;
    }

    // walker: the side walking, which goes through the walls that let it.
    public bool CanWalkStraight(Vector3 from, Vector3 to, float radius, int walker = 0)
        => _query.CanMove(from, to, radius) && !NavBlockers.Crosses(from, to, radius, walker);

    // Where to head next to reach the target: the target itself when the way is clear, otherwise the furthest
    // point along the path that can be walked to straight. False when there is no way there at all.
    public bool Steer(Vector3 from, Vector3 to, float radius, out Vector3 toward)
    {
        toward = to;
        if (CanWalkStraight(from, to, radius)) return true;
        RefreshWalkable();
        if (!ToNode(from, out int s) || !ToNode(to, out int g)) return false;
        _hasGoalRect = NavBlockers.RectAt(to, out _goalRect);
        if (!Search(s, g)) return false;

        toward = ToWorld(_path[0]);
        int last = Mathf.Min(_path.Count - 1, MaxPulled);
        for (int i = last; i > 0; i--)
        {
            Vector3 p = ToWorld(_path[i]);
            if (CanWalkStraight(from, p, radius)) { toward = p; break; }
        }
        return true;
    }

    void RefreshWalkable()
    {
        if (_query.WalkVersion == _walkVersion && NavBlockers.Version == _blockVersion) return;
        _walkVersion = _query.WalkVersion;
        _blockVersion = NavBlockers.Version;
        for (int y = 0; y < _height; y++)
            for (int x = 0; x < _width; x++)
            {
                Vector3 p = ToWorld(y * _width + x);
                _walkable[y * _width + x] = _query.IsWalkable(p) && !NavBlockers.Contains(p);
            }
    }

    // A goal inside a building is reached by walking into the building's own rect.
    bool _hasGoalRect;
    Rect _goalRect;

    bool InGoalRect(int node)
    {
        if (!_hasGoalRect) return false;
        Vector3 p = ToWorld(node);
        return _goalRect.Contains(new Vector2(p.x, p.z));
    }

    // Path from start to goal, start excluded, into _path. The start node may itself be unwalkable (a body
    // pressed against a shore); the goal may be too (a target standing on an edge), so neither is tested.
    bool Search(int start, int goal)
    {
        _search++;
        _heap.Clear();
        _path.Clear();
        Open(start, 0, -1, goal);

        while (_heap.Count > 0)
        {
            int at = Pop(goal);
            if (at == goal)
            {
                for (int n = goal; n != start; n = _parent[n]) _path.Add(n);
                _path.Reverse();
                return _path.Count > 0;
            }
            int ax = at % _width, ay = at / _width;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = ax + dx, ny = ay + dy;
                    if ((uint)nx >= (uint)_width || (uint)ny >= (uint)_height) continue;
                    int next = ny * _width + nx;
                    if (next != goal && !_walkable[next] && !InGoalRect(next)) continue;
                    if (dx != 0 && dy != 0 && (!_walkable[ay * _width + nx] || !_walkable[ny * _width + ax])) continue;
                    int cost = _g[at] + (dx != 0 && dy != 0 ? DiagonalCost : StraightCost);
                    if (_stamp[next] == _search && _g[next] <= cost) continue;
                    Open(next, cost, at, goal);
                }
        }
        return false;
    }

    void Open(int node, int g, int parent, int goal)
    {
        _stamp[node] = _search;
        _g[node] = g;
        _parent[node] = parent;
        _heap.Add(node);
        int i = _heap.Count - 1;
        while (i > 0)
        {
            int up = (i - 1) / 2;
            if (F(_heap[up], goal) <= F(_heap[i], goal)) break;
            (_heap[up], _heap[i]) = (_heap[i], _heap[up]);
            i = up;
        }
    }

    // Stale entries (a node reopened at a lower cost) are left in the heap and simply popped again later; they
    // cost a re-expansion that finds nothing cheaper, which is cheaper than a decrease-key.
    int Pop(int goal)
    {
        int top = _heap[0];
        int last = _heap.Count - 1;
        _heap[0] = _heap[last];
        _heap.RemoveAt(last);
        int i = 0;
        while (true)
        {
            int l = i * 2 + 1, r = l + 1, best = i;
            if (l < _heap.Count && F(_heap[l], goal) < F(_heap[best], goal)) best = l;
            if (r < _heap.Count && F(_heap[r], goal) < F(_heap[best], goal)) best = r;
            if (best == i) break;
            (_heap[best], _heap[i]) = (_heap[i], _heap[best]);
            i = best;
        }
        return top;
    }

    int F(int node, int goal)
    {
        int dx = Mathf.Abs(node % _width - goal % _width), dy = Mathf.Abs(node / _width - goal / _width);
        return _g[node] + StraightCost * Mathf.Max(dx, dy) + (DiagonalCost - StraightCost) * Mathf.Min(dx, dy);
    }

    Vector3 ToWorld(int node) => _origin + _stepX * (node % _width) + _stepZ * (node / _width);

    bool ToNode(Vector3 world, out int node)
    {
        Vector3 d = world - _origin;
        int x = Mathf.RoundToInt(Vector3.Dot(d, _stepX) * _invX);
        int y = Mathf.RoundToInt(Vector3.Dot(d, _stepZ) * _invZ);
        node = y * _width + x;
        return (uint)x < (uint)_width && (uint)y < (uint)_height;
    }
}
