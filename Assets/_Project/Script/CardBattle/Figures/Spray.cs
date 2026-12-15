using System.Collections.Generic;
using UnityEngine;

// Loose bits thrown out by something bursting: shards of crystal, drops of water, puffs of smoke. Each flies off with
// its own velocity, tumbles, falls under the spray's gravity (or rises, given less than none) and shrinks away
// over the spray's life; then the spray is gone. Stands on its own in the world, so it outlives what made it.
public class Spray : MonoBehaviour
{
    readonly List<(Transform t, Vector3 v, Vector3 spin, float size)> _bits = new List<(Transform, Vector3, Vector3, float)>();
    float _life, _gravity, _age;

    public static Spray Create(float life, float gravity)
    {
        var s = new GameObject("Spray") { layer = BattleVisual.Layer }.AddComponent<Spray>();
        s._life = life;
        s._gravity = gravity;
        return s;
    }

    public void Add(Vector3 at, Vector3 velocity, float size, Color color, bool tumble = true)
    {
        var t = BlockFigure.Cube(transform, Vector3.zero, Vector3.one, color, shadow: false).transform;
        t.position = at;
        t.localScale = Vector3.one * size;
        if (tumble) t.rotation = Random.rotation;
        _bits.Add((t, velocity, tumble ? Random.onUnitSphere * 720f : Vector3.zero, size));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        _age += dt;
        if (_age >= _life) { Destroy(gameObject); return; }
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
