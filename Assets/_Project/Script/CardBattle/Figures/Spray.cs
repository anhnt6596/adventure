using System.Collections.Generic;
using UnityEngine;

// Loose bits thrown out by something bursting: shards of crystal, drops of water, puffs of smoke. Each flies off with
// its own velocity, tumbles, falls under the spray's gravity (or rises, given less than none) and shrinks away
// over the spray's life; then the spray rests, bits and all, for the next one made. Stands on its own in the world, so it
// outlives what made it; add its bits right after Create and keep no hold on it.
public class Spray : MonoBehaviour
{
    static readonly LoosePool<Spray> Pool = new LoosePool<Spray>("Spray");

    readonly List<Renderer> _cubes = new List<Renderer>();   // every one it has made; the first _bits.Count are flying
    readonly List<(Transform t, Vector3 v, Vector3 spin, float size)> _bits = new List<(Transform, Vector3, Vector3, float)>();
    float _life, _gravity, _age, _floor;
    int _layer;

    // floor: what its bits come to rest on, a height in the world; layer: of the camera that sees them.
    public static Spray Create(float life, float gravity, float floor = 0f, int layer = 0)
    {
        var s = Pool.Take(out _);
        s._age = 0f;
        s._life = life;
        s._gravity = gravity;
        s._floor = floor;
        s._layer = layer;
        return s;
    }

    // Bits of one colour thrown out every way from a spot.
    public static void Burst(Vector3 at, int count, float size, Color color, float speed, float life, float gravity = 5f)
    {
        var bits = Create(life, gravity);
        for (int i = 0; i < count; i++)
            bits.Add(at, Random.onUnitSphere * speed * Random.Range(0.5f, 1f), size * Random.Range(0.6f, 1.2f), color);
    }

    public void Add(Vector3 at, Vector3 velocity, float size, Color color, bool tumble = true)
    {
        if (_bits.Count == _cubes.Count)
            _cubes.Add(BlockFigure.Cube(transform, Vector3.zero, Vector3.one, color, shadow: false, solo: true));
        var cube = _cubes[_bits.Count];
        cube.sharedMaterial = BlockFigure.Material(color, false);
        cube.gameObject.SetActive(true);
        cube.gameObject.layer = _layer;
        var t = cube.transform;
        t.position = at;
        t.localScale = Vector3.one * size;
        t.rotation = tumble ? Random.rotation : Quaternion.identity;
        _bits.Add((t, velocity, tumble ? Random.onUnitSphere * 720f : Vector3.zero, size));
    }

    void Rest()
    {
        foreach (var bit in _bits) bit.t.gameObject.SetActive(false);
        _bits.Clear();
        Pool.Rest(this);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        _age += dt;
        if (_age >= _life) { Rest(); return; }
        float scale = 1f - _age / _life;
        for (int i = 0; i < _bits.Count; i++)
        {
            var (t, v, spin, size) = _bits[i];
            v.y -= _gravity * dt;
            Vector3 p = t.position + v * dt;
            if (p.y < _floor) { p.y = _floor; v = new Vector3(v.x * 0.5f, 0f, v.z * 0.5f); }   // lands and slides to a stop
            t.position = p;
            t.Rotate(spin * dt, Space.World);
            t.localScale = Vector3.one * (size * scale);
            _bits[i] = (t, v, spin, size);
        }
    }
}
