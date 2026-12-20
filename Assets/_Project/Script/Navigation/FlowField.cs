using System;
using UnityEngine;
using VContainer.Unity;

// Which way to walk to reach a goal, from anywhere on the map. One breadth-first sweep out from the goal, and
// every body heading there reads the node it is standing on. The goal is a position handed in by whoever binds
// the field (the player in an arena, a base in a card battle), so one field serves one shared goal.
//
// ONE FIELD FOR THE WHOLE HORDE, NOT A PATH EACH. In a survivors-like every monster is chasing the same
// target, so eighty A* searches would be eighty near-identical answers to one question. A sweep costs the
// same whether one creature reads it or two hundred — the price is set by the size of the map.
//
// FINER THAN THE TERRAIN GRID, and this is the one thing the field cannot compromise on: its nodes have to be
// small enough to REPRESENT the narrowest thing a body can walk on. A terrain cell is two units and a bridge
// deck is two units wide, so sampling cell centres meant most of the deck fell between samples — the field
// came out with no bridge in it at all and the horde piled up at the bank. Quarter-cell nodes put several
// samples across any deck worth building.
//
// (Resolution is NOT where smoothness comes from — that is the straight-line test and the gradient below. It
// is where REPRESENTATION comes from, which is a different problem and the one that was actually broken.)
//
// FOUR NEIGHBOURS TO BUILD IT, EIGHT TO READ IT. Building on four keeps the sweep a plain BFS with every step
// the same length — no weights, no priority queue, no chance of a diagonal being quietly wrong. Reading on
// eight is what makes the result smooth: the direction is the whole downhill GRADIENT over the neighbourhood,
// so it comes out as a heading rather than as one of eight.
//
// NO CORNER CUTTING. A diagonal only counts if both of the orthogonals beside it are open — otherwise bodies
// clip the inside of every corner and walk through the join between two walls.
//
// IT IS NOT A PATH AND CANNOT BE ONE. No route to follow, no waypoint to reach, nothing per-monster to store
// or invalidate. A body knocked across the map is following the field correctly on the very next frame.
//
// IT ASKS TerrainQuery, NOT THE TILEMAP. A bridge is not terrain — it is a deck laid over water that adds
// walkable ground without changing a single cell (see Docs/archive/old-adventure/DESIGN.md). The same query is what the collision
// uses, so what the field believes and what a body can actually do cannot disagree.
//
// REBUILT ON A TIMER, and only while a run is bound. Four times a second is far more often than a walking
// player can invalidate it, and between sweeps the field is stale in the one direction that does not matter:
// the node the player was on is next to the one they are on now.
public class FlowField : ITickable
{
    // How often the sweep runs. Not authored: it is a property of how fast a person walks, not of any arena.
    const float RebuildInterval = 0.25f;

    // Nodes per terrain cell, per axis. FOUR nodes across a two-unit cell puts a sample every half unit, which
    // is fine enough for any deck or gap worth building and still leaves the sweep trivial: a 32x32 map is
    // 16k nodes, swept four times a second.
    const int Subdivide = 4;

    TerrainGrid _grid;
    TerrainQuery _query;   // the REAL walkability: terrain plus every deck laid over it
    Func<Vector3?> _goal;   // where the sweep starts; a null answer keeps the last field

    int _builtGoal = -1;   // node the current field was swept from
    int[] _dist;        // steps from the goal, -1 = unreachable or not walkable
    int[] _queue;       // BFS frontier, reused
    int _width, _height;   // in NODES, not cells

    // The node lattice in world space, taken from the grid rather than assumed: a map may be moved or turned,
    // and a field built on the wrong axes would be wrong everywhere and obviously so nowhere.
    Vector3 _origin;    // world position of node (0,0)
    Vector3 _stepX, _stepZ;
    float _invX, _invZ;   // 1 / |step|^2, for turning a world point back into a node

    float _age;
    int _walkVersion = -1;   // the world's walkable shape when the field was last built
    int _blockVersion = -1;  // the set of walls when the field was last built

    public bool Ready => _grid != null && _query != null && _dist != null;

    // The side that walks this field: it goes through the walls that let its side pass. 0 for none.
    public int Walker { get; set; }

    // Bound by ArenaRunner when a run opens, unbound when it closes. Not resolved from the scene: the field
    // must stop existing the moment the map it describes does, and "the runner says so" is a clearer rule than
    // "it noticed the terrain changed".
    public void Bind(TerrainGrid grid, Func<Vector3?> goal)
    {
        _grid = grid;
        _goal = goal;
        _query = grid != null ? CollisionSystem.Instance?.Query : null;

        if (_grid == null || _query == null) { _dist = null; return; }

        _width = _grid.Width * Subdivide;
        _height = _grid.Height * Subdivide;

        // Cell centres give the axes; a node is a fraction of a cell along each. Deriving the basis this way
        // costs three CellToWorld calls once and survives the map being rotated.
        Vector3 c00 = _grid.CellToWorld(0, 0);
        _stepX = (_grid.CellToWorld(1, 0) - c00) / Subdivide;
        _stepZ = (_grid.CellToWorld(0, 1) - c00) / Subdivide;

        // Cell (0,0)'s CENTRE is half a cell in, so node (0,0)'s centre is half a NODE in from the corner.
        _origin = c00 - (_stepX + _stepZ) * (Subdivide - 1) * 0.5f;

        _invX = 1f / Mathf.Max(1e-6f, _stepX.sqrMagnitude);
        _invZ = 1f / Mathf.Max(1e-6f, _stepZ.sqrMagnitude);

        int n = _width * _height;
        if (_dist == null || _dist.Length != n)
        {
            _dist = new int[n];
            _queue = new int[n];
        }
        Rebuild();
    }

    public void Unbind() => Bind(null, null);

    // Force the next Tick to sweep. Rarely needed: the world announces its own changes through WalkVersion, so
    // a bridge lowering or a wall going up is picked up without anybody remembering to say so.
    public void MarkDirty() => _age = RebuildInterval;

    public void Tick()
    {
        if (!Ready || _goal == null) return;

        // A DECK LOWERED OR A WALL BROKEN CHANGES THE ANSWER EVERYWHERE, so it earns a sweep the instant it
        // happens rather than up to a quarter of a second later — that is exactly the moment a player is
        // watching to see whether the horde takes the new route.
        if (_query.WalkVersion != _walkVersion) { Rebuild(); return; }

        // A wall placed or broken: re-sweep, but take turns with the other fields so they do not all land on
        // one frame.
        if (NavBlockers.Version != _blockVersion)
        {
            if (NavBlockers.TakeRebuildBudget()) Rebuild();
            return;
        }

        _age += Time.deltaTime;
        if (_age < RebuildInterval) return;
        _age = 0f;

        // A goal that has not left its node gives the same field again; a sweep is tens of thousands of terrain
        // queries, and a map with several fixed goals (buildings) re-sweeping them all on the same frame is a
        // visible hitch every interval.
        var goal = _goal();
        if (goal != null && ToNode(goal.Value, out int gx, out int gy) && gy * _width + gx == _builtGoal) return;

        Rebuild();
    }

    void Rebuild()
    {
        if (!Ready || _goal == null) return;
        var goal = _goal();
        if (goal == null || !ToNode(goal.Value, out int px, out int py)) return;

        // The player standing on something unwalkable (mid-knockback over a pit, a spawn point a tile out) is
        // not worth a special case: the field keeps the last good one and the next sweep fixes it.
        if (!Walkable(px, py)) return;

        _age = 0f;
        _walkVersion = _query.WalkVersion;
        _blockVersion = NavBlockers.Version;
        for (int i = 0; i < _dist.Length; i++) _dist[i] = -1;

        int start = py * _width + px;
        _dist[start] = 0;
        _builtGoal = start;

        int head = 0, tail = 0;
        _queue[tail++] = start;

        while (head < tail)
        {
            int at = _queue[head++];
            int x = at % _width, y = at / _width;
            int next = _dist[at] + 1;

            Step(x + 1, y, next, ref tail);
            Step(x - 1, y, next, ref tail);
            Step(x, y + 1, next, ref tail);
            Step(x, y - 1, next, ref tail);
        }
    }

    void Step(int x, int y, int cost, ref int tail)
    {
        if ((uint)x >= (uint)_width || (uint)y >= (uint)_height) return;

        int at = y * _width + x;
        if (_dist[at] >= 0 || !Walkable(x, y)) return;

        _dist[at] = cost;
        _queue[tail++] = at;
    }

    // Downhill, on the ground plane. Zero when there is nothing to read — off the map, on an unreachable
    // island, or already standing on the player's own node — and the caller falls back to heading straight.
    public Vector3 DirectionAt(Vector3 world)
    {
        if (!Ready || !ToNode(world, out int x, out int y)) return Vector3.zero;

        int here = Here(x, y);
        if (here < 0) return Vector3.zero;

        // THE WHOLE NEIGHBOURHOOD, WEIGHTED BY HOW MUCH CLOSER IT IS. Summing the downhill steps rather than
        // picking the single lowest is what turns eight headings into one smooth direction — two neighbours a
        // step closer pull equally and the body leaves between them, which is the diagonal a person would walk.
        Vector3 sum = Vector3.zero;
        for (int oy = -1; oy <= 1; oy++)
        for (int ox = -1; ox <= 1; ox++)
        {
            if (ox == 0 && oy == 0) continue;

            // No corner cutting: a diagonal is only open if you could have walked round it either way.
            if (ox != 0 && oy != 0 && (Here(x + ox, y) < 0 || Here(x, y + oy) < 0)) continue;

            int there = Here(x + ox, y + oy);
            if (there < 0) continue;

            int drop = here - there;
            if (drop <= 0) continue;

            Vector3 step = _stepX * ox + _stepZ * oy;
            sum += step.normalized * drop;
        }

        sum.y = 0f;
        return sum.sqrMagnitude > 1e-6f ? sum.normalized : Vector3.zero;
    }

    // Walking distance to the goal in field steps, or -1 when there is no way there from this point.
    public int StepsAt(Vector3 world)
        => Ready && ToNode(world, out int x, out int y) ? Here(x, y) : -1;

    // As StepsAt, but forgiving a body pressed against a wall, whose own node may fall inside the wall's margin:
    // the best of its node and the eight around it.
    public int StepsNear(Vector3 world)
    {
        if (!Ready || !ToNode(world, out int x, out int y)) return -1;
        int best = -1;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int s = Here(x + dx, y + dy);
                if (s >= 0 && (best < 0 || s < best)) best = s;
            }
        return best;
    }

    int Here(int x, int y)
        => (uint)x < (uint)_width && (uint)y < (uint)_height ? _dist[y * _width + x] : -1;

    bool Walkable(int x, int y)
    {
        Vector3 p = ToWorld(x, y);
        return _query.IsWalkable(p) && !NavBlockers.Contains(p, Walker);
    }

    Vector3 ToWorld(int x, int y) => _origin + _stepX * x + _stepZ * y;

    // World point back to the node containing it. Projected onto the lattice axes rather than handed to
    // TerrainGrid.WorldToCell, because that one only knows about cells and the field is finer than a cell.
    bool ToNode(Vector3 world, out int x, out int y)
    {
        Vector3 d = world - _origin;
        x = Mathf.RoundToInt(Vector3.Dot(d, _stepX) * _invX);
        y = Mathf.RoundToInt(Vector3.Dot(d, _stepZ) * _invZ);
        return (uint)x < (uint)_width && (uint)y < (uint)_height;
    }

    // Could a body of this width walk straight there? Handed to TerrainQuery rather than sampled here: it is
    // the same test the collision runs, so a monster can never decide on a line its own body will then refuse
    // — and it accounts for how wide that body is, so nothing tries to squeeze down a gap narrower than it.
    //
    // This is what keeps a hunter from looking like it is on rails. In an open arena the answer is yes almost
    // always and it walks straight at you; the field only takes over when something is genuinely in the way.
    public bool CanWalkStraight(Vector3 from, Vector3 to, float radius)
        => _query != null && _query.CanMove(from, to, radius) && !NavBlockers.Crosses(from, to, radius, Walker);
}
