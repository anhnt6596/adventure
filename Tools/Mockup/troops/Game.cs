// What the figures' code meets in a battle, cut down to a body to strike and a world that says "playing".
using System;
using System.Collections.Generic;
using UnityEngine;

public static class Teams { public const int Universal = 0, Player = 1, Enemy = 3; }

public interface IDamageable
{
    Vector3 Position { get; }
    float HitRadius { get; }
    bool IsAlive { get; }
    int Team { get; }
    void TakeDamage(float amount, object source);
}

public class Damageable : MonoBehaviour, IDamageable
{
    public Vector3 Position => transform.position;
    public float HitRadius { get; private set; } = 0.2f;
    public void SetHitRadius(float r) => HitRadius = r;
    public bool IsAlive => true;
    public int Team { get; set; } = Teams.Enemy;
    public float Hp => 100f;
    public float MaxHp => 100f;
    public event Action<object> Damaged, Died;
    public void TakeDamage(float amount, object source) => Damaged?.Invoke(source);
    public void ApplyKnockback(Vector3 shove) { }
}

public abstract class Unit : MonoBehaviour { public int Team { get; set; } = Teams.Player; }

public abstract class DynamicUnit : Unit
{
    public Vector3 FacingDir => Vector3.forward;
    public Vector3 Velocity { get; set; }
}

public class Troop : DynamicUnit, IDealsDamage
{
    public const float FlyHeight = 0.8f;
    public TroopStats Stats;
    public DamageKind DamageKind => Stats.damageKind;
    public static bool IsFlying(IDamageable d) => false;
    public static float Lift(IDamageable d) => 0f;
    public float HurtShare => 1f;
    public float Shelled(float amount) => amount;
    public void Spread() { }
    public bool Slips => false;
    public void SlipAway() { }
    public bool InPlay => false;
    public void Shove(Vector3 by) { }
}

// Nobody is poisoned in the demo.
public static class Poison
{
    public static void Apply(IDamageable target, float seconds, float share) { }
}

// Nothing is frozen in the demo.
public sealed class IceCrust
{
    public static readonly Color Ice = Color.white;
    public static IceCrust On(Transform body, Bounds bounds) => null;
    public bool Tick(float dt, bool frozen) => false;
    public void Release() { }
}

public class Watchtower : MonoBehaviour { public void Landed(IDamageable d) { } }

public class BattleStructure : MonoBehaviour
{
    public Damageable Health;
    public bool Loot;
    public Vector2 RectHalf;
}

public class CombatWorld
{
    public static readonly CombatWorld Instance = new CombatWorld();
    public readonly List<Damageable> Bodies = new List<Damageable>();
    public void Rebuild() { }
    public void Overlap(Vector3 at, float radius, int team, List<IDamageable> into)
    {
        into.Clear();
        foreach (var b in Bodies)
        {
            Vector3 d = b.Position - at;
            d.y = 0f;
            if (b.Team != team && d.magnitude <= radius + b.HitRadius) into.Add(b);
        }
    }
    public void OverlapBox(Vector3 at, Vector3 way, float wide, float half, int team, List<IDamageable> into)
    {
        into.Clear();
        Vector3 aside = Vector3.Cross(Vector3.up, way);
        foreach (var b in Bodies)
        {
            Vector3 d = b.Position - at;
            if (b.Team != team && Mathf.Abs(Vector3.Dot(d, way)) <= half + b.HitRadius && Mathf.Abs(Vector3.Dot(d, aside)) <= wide + b.HitRadius) into.Add(b);
        }
    }
}

// He is not on this page: his fight has a mockup of its own (bang-fight.html).
static class AdmiralOnFoot { public static void Build(BlockFigure f, string who) { } }

public class CollisionSystem { public static CollisionSystem Instance => null; public bool IsWalkable(Vector3 at) => true; }

public enum TroopRole { Offensive, Defensive }
public enum BattleView { Opening, Forming, Overview, Fight, BaseFalls }

public class BattleWorld
{
    public const float Tile = 2f;
    public const int SlotsPerSide = 3;
    public class Clock { public bool Over; public void CallNext() { } }
    public bool Playing = true;
    public Clock Waves = new Clock();
    public BattleStructure PlayerBase => null;
    public Vector3 PlayerBasePosition => Vector3.forward * 100f;
    public Vector2 AdvanceDirection(int team, Vector3 at, float radius) => Vector2.zero;
    public void SpawnTroop(string name, Vector3 at, TroopStats stats, int team, TroopRole role) { }
}

public static class BattleShot { public static void Launch(Vector3 from, IDamageable to, float speed, Blow damage, Color color, object source) { } }

public static class BattleColors { public static Color ForTeam(Color c, int team) => c; }

public static class CardCollection { public const int MaxDeck = 8; public static readonly string[] ColorNames = { "" }; }

// The game's standard scales, read out of the asset (Record.Main).
public static class ModelScales
{
    static readonly System.Collections.Generic.Dictionary<string, float> Scales = new System.Collections.Generic.Dictionary<string, float>();
    public static void Read(string asset)
    {
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(asset, @"- model: (\w+)\s+scale: ([\d.]+)"))
            Scales[m.Groups[1].Value] = float.Parse(m.Groups[2].Value);
    }
    public static float Of(TroopFigure figure) => Of(figure.ToString());
    public static float Of(string model) => Of(model, 1f);
    public static float Of(string model, float otherwise) => Scales.TryGetValue(model, out float scale) ? scale : otherwise;
}
public static class AssetService { public static T Get<T>(string key) where T : UnityEngine.Object => Resources.Load<T>(key); }

// The chief's hounds are recorded from Blender, not built of boxes here: none is shown in the demo.
public sealed class HoundFigure
{
    public const float Tall = 1.42f;
    internal readonly List<FigureModel> Models = new List<FigureModel>();
    internal readonly List<Renderer> Boxes = new List<Renderer>();
    public bool Still { get; set; }
    public float BiteRate;
    public bool Biting => false;
    public static HoundFigure CreateNext(Transform parent, float scale) => new HoundFigure();
    public void Run(float speed) { }
    public void Bite(float reach = 0f) { }
}
