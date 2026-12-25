using UnityEngine;

// Anything with HP that can be hit and dies. HP and team come off the Unit it sits on — a Prop resolves its
// PropConfig by id, an enemy carries its EnemyConfig. The hit radius does NOT: it is authored right here on the
// prefab, because it is a property of this BODY, not of the kind. Two things sharing a config can be drawn at
// different sizes, and the radius has to match what you see or an attack that visually connects will miss —
// which you can only judge against the art, in the prefab, next to the gizmo. What it PROVIDES on death is a
// separate concern: Damageable just fires Died, and a DropOnDeath (or anything else — sound, XP, break FX)
// listens. Lives in the combat world so attacks find it.
public class Damageable : MonoBehaviour, IDamageable
{
    [Tooltip("Seconds the body stays visible after it is killed — room for it to topple, burst or shake apart " +
             "before it goes. It is already dead from the first frame: out of the world, untargetable, drops " +
             "already spilled. 0 = it vanishes on the blow that killed it.")]
    [SerializeField, Min(0f)] float lingerAfterDeath;

    [SerializeField] float hitRadius = 0.5f;   // body size for being hit — the red gizmo circle. Attack REACH is a different thing; it lives on the attack component (ShapeAttack.radius).

    Unit _unit;                    // the unit this belongs to — supplies config + team
    CollisionBody _body;           // the physics body a knockback shoves (null = can't be shoved)

    IDamageableConfig Cfg => _unit != null ? _unit.DamageableConfig : null;

    float _hp;
    float _lastMax;                // to tell a raised ceiling from a lowered one when the stat moves
    bool _inWorld;                 // guards against a double Add/Remove

    public Vector3 Position => transform.position;
    public float HitRadius => hitRadius;

    // For a body assembled in code rather than authored on a prefab.
    public void SetHitRadius(float r) => hitRadius = Mathf.Max(0f, r);
    public bool IsAlive => _hp > 0f;
    // No Unit means nobody declared a side, so take the one that is loudly wrong rather than quietly wrong:
    // Universal is hittable by everyone. The old fallback was the enemy team, which under the new scheme would
    // have made a stray Damageable join the peaceful animals and get hunted by predators.
    public int Team => _unit != null ? _unit.Team : Teams.Universal;

    public float Hp => _hp;

    // A live maximum when the unit has one (the main character), the config's flat number otherwise (props,
    // enemies). One property so nothing downstream has to know which kind of body it is looking at.
    IStat MaxStat => _unit != null ? _unit.MaxHpStat : null;
    public float MaxHp => MaxStat != null ? MaxStat.Value : (Cfg != null ? Cfg.MaxHp : 0f);

    public event System.Action<object> Damaged;   // non-fatal hit; arg = damage source (HitFlash ignores it, AI targets it)
    public event System.Action<object> Died;   // killed — the arg is the damage source (force origin for drops)
    public event System.Action HealthChanged;   // any HP change (spawn init, damage, death) — the HUD health bar listens

    void Awake()
    {
        _unit = GetComponentInParent<Unit>();
        _body = GetComponentInParent<CollisionBody>();
        if (_body == null) _body = GetComponentInChildren<CollisionBody>(true);
    }

    // WHAT AN ATTACK AUTHORS IS A DISTANCE, and this is where that becomes the impulse the body wants. The
    // length of `shove` is how far a mass-1 body would be pushed, in world units.
    //
    // WHY THE CONVERSION HAS TO EXIST. A body slides until a constant drag eats its velocity, so the ground it
    // covers goes as the SQUARE of the speed it left at — and the speed is the impulse over the mass. Handing
    // an attack's number straight to AddImpulse therefore means
    //
    //     distance = knockback² / (2 · drag · mass²)
    //
    // and a designer typing "2" is choosing a number whose effect depends quadratically on itself and
    // quadratically on a mass sitting on the victim's prefab. Nudging it from 2 to 3 does not move the target
    // half again as far, it moves it 2.25 times as far — and the same 2 shifts a cat eight times further than
    // a boar. That is not a number anyone can balance, which is the whole complaint this answers.
    //
    // Inverting it here leaves the physics exactly as it was and makes the authored number mean something:
    // twice the value is twice the distance, and mass now resists in PROPORTION rather than by its square, so
    // a body twice as heavy travels half as far instead of a quarter.
    // WHICH WAY THE BLOW PUSHED, raised whether or not there is a body to push. A tree has no CollisionBody and
    // never moves an inch, but it was still shoved by something from somewhere — and that direction is the one
    // thing about a blow that says where it came from, decided by the attack itself rather than guessed from
    // where the attacker's feet happen to be. See HitBend.
    public event System.Action<Vector3> Knocked;

    public void ApplyKnockback(Vector3 shove)
    {
        Knocked?.Invoke(shove);
        if (_body == null) return;

        float distance = shove.magnitude;
        if (distance <= 0f) return;

        // No ceiling here on purpose. How far a body may end up is a limit on the SUM of what is hitting it,
        // which only the body can see — CollisionBody clamps it. Capping each blow on the way in would leave
        // three simultaneous ones free to add up to three times the limit.
        float travel = distance * _body.InvMass;

        // Mass 0 is immovable and falls out on its own: InvMass is 0, so travel is 0 and so is the impulse.
        float impulse = _body.Mass * Mathf.Sqrt(2f * _body.KnockbackDrag * travel);
        _body.AddImpulse(shove / distance * impulse);
    }

    // HP is read in Start, not Awake: a unit resolves its config during injection (Construct runs after Awake),
    // so MaxHp isn't available until now.
    void Start()
    {
        if (Cfg == null && MaxStat == null)
        {
            Debug.LogError($"[{nameof(Damageable)}] no config on its Unit ({(_unit != null ? _unit.GetType().Name : "no Unit found")}) — it has no HP.", this);
            return;
        }

        _hp = MaxHp;
        _lastMax = _hp;

        // Only a live maximum can move, so only that one is worth listening to.
        if (MaxStat != null) MaxStat.Changed += OnMaxChanged;

        HealthChanged?.Invoke();
    }

    // Raising the ceiling hands over the difference, so buying +20 max HP is worth 20 HP right now rather
    // than being a promise that only pays off after the next heal. Lowering it leaves the current HP alone
    // and just clamps — a debuff that takes the ceiling away should not also deal the damage.
    void OnMaxChanged()
    {
        float max = MaxHp;
        float delta = max - _lastMax;
        _lastMax = max;

        if (!IsAlive) return;   // nothing to top up on something already dead

        if (delta > 0f) _hp += delta;
        else if (_hp > max) _hp = max;
        else return;            // ceiling moved but this body was not touching it

        HealthChanged?.Invoke();
    }

    // In the combat world only while enabled: a disabled object can't be hit, a re-enabled one rejoins. The
    // world is a static (CombatWorld.Instance), ready before any OnEnable, so it self-registers — no wiring.
    void OnEnable()
    {
        // A pooled body brought back out must not still owe last life's disappearance — the pending vanish
        // would put the fresh one away seconds after it spawned.
        CancelInvoke(nameof(Vanish));
        JoinWorld();
    }
    void OnDisable() => LeaveWorld();

    void OnDestroy()
    {
        LeaveWorld();
        // Stats outlive a body — a character switch throws the body away and builds new stats, but a timed
        // buff on the old set could still fire — so the listener has to come off with the body.
        if (MaxStat != null) MaxStat.Changed -= OnMaxChanged;
    }

    void JoinWorld()  { if (_inWorld) return; CombatWorld.Instance.Add(this); _inWorld = true; }
    void LeaveWorld() { if (!_inWorld) return; CombatWorld.Instance.Remove(this); _inWorld = false; }

    // Nothing lands while this is on — no HP lost, and no Damaged either, so it does not even provoke the
    // thing that swung. A real concept rather than a cheat-only escape hatch: i-frames after a hit, and a
    // scripted invulnerable phase, both want exactly this.
    public bool Invulnerable { get; set; }

    // How long the body stays on screen after it dies — the window a death throe has to play in. 0 = it is gone
    // on the frame it is killed.
    //
    // It lives here rather than on whatever animates the death because THIS is what removes the body, and a
    // second number somewhere else would be the same fact written twice: whoever plays the throe should ask how
    // long it has, not agree with it by hand. See HitBend.
    public float LingerAfterDeath => lingerAfterDeath;

    // KEEP THE BODY A MOMENT LONGER, asked for by whatever is playing the death out. The one playing it is the
    // only thing that knows how long it needs — a wobble's length falls out of its own shape — so it says so
    // rather than a number here being kept level with it by hand. The longest ask wins, and the authored linger
    // is simply the shortest ask there is.
    //
    // Only heard DURING Died: that is the one moment the body is dead and still deciding when to go. Anything
    // asking earlier or later is asking about a body that is not leaving.
    public void DelayVanish(float seconds)
    {
        if (_deciding && seconds > _linger) _linger = seconds;
    }

    bool _deciding;
    float _linger;

    // Asked at the blow that would kill it: true and it is left with one health instead, for whatever comes next to be
    // the answerer's business (one that goes down and gets up again).
    public System.Func<object, bool> Spared;

    public void TakeDamage(float amount, object source)
    {
        if (!IsAlive || Invulnerable) return;
        _hp -= amount;
        if (_hp <= 0f && Spared != null && Spared(source)) _hp = 1f;
        HealthChanged?.Invoke();
        if (_hp <= 0f) { Die(source); return; }
        Damaged?.Invoke(source);
    }

    // Put HP back, never above the maximum and never onto something already dead. Kept apart from
    // TakeDamage(-x) on purpose: that path fires Damaged and can trip Died, and healing is neither.
    public void Heal(float amount)
    {
        if (!IsAlive || amount <= 0f) return;

        float healed = Mathf.Min(amount, MaxHp - _hp);
        if (healed <= 0f) return;

        _hp += healed;
        HealthChanged?.Invoke();
    }

    // DEAD IS DECIDED IMMEDIATELY; DISAPPEARING IS NOT. Everything that makes it dead happens on this frame —
    // it leaves the world so nothing can target or hit it again, IsAlive is already false, and the drops go out
    // — and only the body's removal from view is held back. So a tree that is still standing while it topples is
    // scenery, not a thing you can chop twice.
    void Die(object source)
    {
        LeaveWorld();                  // out of the world before it can be re-targeted

        _linger = lingerAfterDeath;
        _deciding = true;
        Died?.Invoke(source);          // DropOnDeath (and anything else) reacts — and may ask for longer
        _deciding = false;

        if (_linger <= 0f) { Vanish(); return; }

        // Invoke rather than a timer in Update: this is the only thing Damageable would ever need an Update
        // for, and it would then run on every tree, rock and creature in the world to watch a clock that is
        // almost never ticking. nameof so a rename cannot quietly leave it pointing at nothing.
        Invoke(nameof(Vanish), _linger);
    }

    void Vanish() => gameObject.SetActive(false);   // OnDisable's LeaveWorld is then a no-op

    // The hit circle sits at transform.position — this must line up with where the thing is drawn, or an attack
    // that visually connects will miss. Drawn on the ground plane (XZ), not as a sphere: the hit test is a
    // 2D circle. Now that the radius is a field on this component it reads the AUTHORED value in edit mode —
    // it used to fall back to a flat 0.5 with no config around, which made it useless for the one job it has.
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.9f);
        const int seg = 24;
        Vector3 c = transform.position;
        Vector3 prev = c + new Vector3(hitRadius, 0, 0);
        for (int i = 1; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            Vector3 next = c + new Vector3(Mathf.Cos(a) * hitRadius, 0, Mathf.Sin(a) * hitRadius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}
