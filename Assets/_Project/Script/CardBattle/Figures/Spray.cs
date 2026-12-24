using System.Collections.Generic;
using UnityEngine;

// Loose bits thrown out by something bursting: shards of crystal, drops of water, puffs of smoke. Each flies off with
// its own velocity, tumbles, falls under the spray's gravity (or rises, given less than none) and shrinks away
// over the spray's life; then the spray rests, bits and all, for the next one made. Stands on its own in the world, so it
// outlives what made it; add its bits right after Create and keep no hold on it.
public class Spray : MonoBehaviour
{
    static readonly Stack<Spray> Resting = new Stack<Spray>();

    readonly List<Renderer> _cubes = new List<Renderer>();   // every one it has made; the first _bits.Count are flying
    readonly List<(Transform t, Vector3 v, Vector3 spin, float size)> _bits = new List<(Transform, Vector3, Vector3, float)>();
    float _life, _gravity, _age;

    public static Spray Create(float life, float gravity)
    {
        Spray s = null;
        while (s == null && Resting.Count > 0) s = Resting.Pop();   // one resting in a scene since unloaded is gone
        if (s == null) s = new GameObject("Spray") { layer = BattleVisual.Layer }.AddComponent<Spray>();
        else s.gameObject.SetActive(true);
        s._age = 0f;
        s._life = life;
        s._gravity = gravity;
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
        gameObject.SetActive(false);
        Resting.Push(this);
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
            if (p.y < 0f) { p.y = 0f; v = new Vector3(v.x * 0.5f, 0f, v.z * 0.5f); }   // lands and slides to a stop
            t.position = p;
            t.Rotate(spin * dt, Space.World);
            t.localScale = Vector3.one * (size * scale);
            _bits[i] = (t, v, spin, size);
        }
    }
}
