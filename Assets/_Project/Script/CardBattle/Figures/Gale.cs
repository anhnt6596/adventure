using System;
using System.Collections.Generic;
using UnityEngine;

// How a figure's wind looks and goes, in world units: z ahead of the middle of whoever sends it, on the ground.
public sealed class GaleLook
{
    public float Starts;               // where its front is as it leaves
    public float Flight = 0.3f;        // seconds to the end of its way
    public float Slows = 1f;           // 1: at one pace; more: fast out, slow to its end
    public Action<Transform> Build;    // once for each: they are used again
    public Func<Gale, bool> Draw;      // every frame; false once nothing of it is left
}

// An ordinary blow that is a wind: it goes straight ahead as far as it goes, whoever it was aimed at, and strikes each foe it
// comes over once; one that does not go through is spent on the first.
public sealed class Gale : MonoBehaviour
{
    const float Wide = 0.2f;   // to each side

    static readonly LoosePool<Gale> Pool = new LoosePool<Gale>("Gale");

    readonly HashSet<IDamageable> _struck = new HashSet<IDamageable>();
    GaleLook _look;
    Blow _blow;
    float _length;
    int _team;
    bool _through, _air;
    object _source;

    public float Front { get; private set; }        // how far it has come
    public float Age { get; private set; }          // seconds since it left
    public float Over { get; private set; }         // ...since it ended or was stopped; below 0 on its way
    public int Drawn;                               // for its look to count by

    // air: thrown at one in the air, so it meets those; the others otherwise.
    public static void Launch(Vector3 from, Vector3 way, float length, bool through, Blow blow, int team, object source, GaleLook look, bool air)
    {
        var g = Pool.Take(out bool fresh, look);
        if (fresh) look.Build(g.transform);
        g.transform.SetPositionAndRotation(from + (air ? Vector3.up * Troop.FlyHeight : Vector3.zero), Quaternion.LookRotation(way));
        (g._look, g._length, g._through, g._blow, g._team, g._source, g._air) = (look, length, through, blow, team, source, air);
        (g.Front, g.Age, g.Over, g.Drawn) = (0f, 0f, -1f, 0);
        g._struck.Clear();
        g.Go(0f);
    }

    void Update() => Go(Time.deltaTime);

    void Go(float dt)
    {
        Age += dt;
        if (Over >= 0f) Over += dt;
        else
        {
            float u = Mathf.Clamp01(Age / _look.Flight), was = Front;
            Front = Mathf.Lerp(_look.Starts, _length, 1f - Mathf.Pow(1f - u, _look.Slows));
            // The first time from right before whoever sends it.
            float met = Harm.Strip(transform.position, transform.forward, was, Front, Wide, _team, _struck, _blow, _source, _air, !_air, _through);
            if (met < Front) (Front, Over) = (Mathf.Max(met, _look.Starts), 0f);
            else if (u >= 1f) Over = 0f;
        }
        if (_look.Draw(this)) return;
        _source = null;
        _struck.Clear();
        Pool.Rest(this, _look);
    }
}
