using System.Collections.Generic;
using UnityEngine;

// A troop that goes off when it dies (a bomber): after its fuse it hurts every hostile on the ground within the
// blast, units and buildings alike (flyers too when it reaches the air), and shows a burst of fire and smoke there, over a flash
// on the ground exactly the blast's size, so it reads who was caught.
public static class DeathBlast
{
    public const float FuseTime = 1.2f;   // from the death to the bang
    static readonly List<IDamageable> Buffer = new List<IDamageable>();

    static readonly Color Fire = new Color(1f, 0.55f, 0.15f);
    static readonly Color FireHot = new Color(1f, 0.9f, 0.45f);
    static readonly Color Smoke = new Color(0.35f, 0.35f, 0.38f);

    // radius in world units; team is the bomber's; hitsAir: flyers above the blast are caught too.
    public static void Go(Vector3 at, float damage, DamageKind kind, bool hitsAir, float radius, int team)
    {
        at.y = 0f;
        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.Overlap(at, radius, team, Buffer);
        foreach (var d in Buffer)
            if (d != null && d.Team != Teams.Universal && (hitsAir || !Troop.IsFlying(d))) Harm.Deal(d, damage, kind, null);

        BlastMark.Show(at, radius, Fire);

        // Fire thrown out over the blast and up, smoke rising slower after it.
        var fire = Spray.Create(0.45f, 2f);
        for (int i = 0; i < 18; i++)
        {
            var dir = Random.insideUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.8f + 0.2f;
            fire.Add(at + Vector3.up * 0.2f, dir.normalized * radius / 0.45f * Random.Range(0.6f, 1f),
                Random.Range(0.08f, 0.16f), i % 3 == 0 ? FireHot : Fire);
        }
        var smoke = Spray.Create(0.9f, -1.2f);
        for (int i = 0; i < 8; i++)
        {
            var dir = Random.insideUnitSphere * 0.6f;
            dir.y = Mathf.Abs(dir.y) + 0.5f;
            smoke.Add(at + Vector3.up * 0.25f, dir * radius, Random.Range(0.14f, 0.24f), Smoke);
        }
    }
}
