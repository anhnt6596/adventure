using System.Collections.Generic;
using UnityEngine;

// Everything that can be hit, separate from collision: a ghost that collides with nothing is still hittable, and the rocks
// that fill the collision world are never a combat query's problem.
//
// A plain list, looked through whole for each question. A battle has a few dozen of them on ground a few steps across, so
// an index by place would hand back nearly all of them anyway and cost its upkeep every frame.
public class CombatWorld
{
    // The one for the game, reached through Instance: a hittable registers itself and attacks ask it without being
    // injected. Made fresh each play, so no stale static survives "enter play without domain reload".
    public static CombatWorld Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init() => Instance = new CombatWorld();

    readonly List<IDamageable> _all = new List<IDamageable>();

    public void Add(IDamageable target)
    {
        if (target != null && !_all.Contains(target)) _all.Add(target);
    }

    public void Remove(IDamageable target) => _all.Remove(target);

    // Targets whose hit circle overlaps the given one. Team 0 is neutral and hits everyone (including
    // other team-0 targets); any other attacker team spares its own team (no friendly fire).
    public void Overlap(Vector3 centre, float radius, int attackerTeam, List<IDamageable> results)
    {
        results.Clear();
        foreach (var target in _all)
        {
            if (!target.IsAlive) continue;
            if (attackerTeam != 0 && target.Team == attackerTeam) continue;

            Vector3 d = target.Position - centre;
            float reach = radius + target.HitRadius;
            if (d.x * d.x + d.z * d.z <= reach * reach) results.Add(target);
        }
    }

    // Targets whose hit circle overlaps an ORIENTED rectangle on the ground plane — the lane a thrust or a
    // cleave sweeps. `forward` is the rect's local +Z (the attacker's facing; it need not be normalised),
    // halfLength runs along it and halfWidth across it, both measured from `centre`. Same team rule as Overlap.
    public void OverlapBox(Vector3 centre, Vector3 forward, float halfWidth, float halfLength, int attackerTeam, List<IDamageable> results)
    {
        results.Clear();

        float hw = Mathf.Max(0f, halfWidth), hl = Mathf.Max(0f, halfLength);
        Vector3 fwd = forward;
        fwd.y = 0f;
        fwd = fwd.sqrMagnitude > 1e-6f ? fwd.normalized : Vector3.forward;
        Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);   // +90° about Y, so (0,0,1) reads as (1,0,0)

        foreach (var target in _all)
        {
            if (!target.IsAlive) continue;
            if (attackerTeam != 0 && target.Team == attackerTeam) continue;

            // Into the rect's own frame, then clamp onto it: what's left is the gap from the target to the
            // nearest point ON the rect, which its hit circle has to cover to count. Inside the rect the
            // clamp is a no-op and the gap is zero, so containment falls out of the same test.
            Vector3 d = target.Position - centre;
            float lx = Vector3.Dot(d, right), lz = Vector3.Dot(d, fwd);
            float gx = lx - Mathf.Clamp(lx, -hw, hw);
            float gz = lz - Mathf.Clamp(lz, -hl, hl);

            if (gx * gx + gz * gz <= target.HitRadius * target.HitRadius) results.Add(target);
        }
    }
}
