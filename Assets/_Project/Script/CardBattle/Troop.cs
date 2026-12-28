using System.Collections.Generic;
using UnityEngine;

public enum TroopRole
{
    Offensive,   // heads for the hostile base, fighting whatever it meets on the way
    Defensive,   // holds its post, fights what comes near, returns when the threat is gone
}

// One fighting body in a card battle: where it goes, on the squares of the board (BattleBoard), and what it hits.
public class Troop : Unit, IDealsDamage, IDefended
{
    const float RescanInterval = 0.25f;
    const float StuckAfter = 0.6f;
    const float LeashFactor = 1.5f;   // a defender gives up a target this many sight-radii from its post
    const float ProvokedReach = 3f;   // sight multiple out to which an attacker it was hit by stays in its view
    const float MuzzleHeight = 0.5f;
    const float GiantBone = 2f;       // a giant bone in flight, against an ordinary one

    static readonly List<IDamageable> Buffer = new List<IDamageable>();

    TroopStats _stats;
    BattleHealth _health;
    Stat _maxHp;
    TroopRole _role;
    Vector3 _post;
    BattleWorld _world;
    Damageable _self;
    IDamageable _target;
    AttackRunner _attack;
    Vector3? _waypoint;
    float _deploying;
    BattleVisual _visual;
    BlockFigure _figure;
    bool _locked;             // in reach and striking a troop: keeps it
    bool _onBuilding;         // in reach and striking a building: a troop coming into view takes it off
    float _rescan;
    // Whoever hit it or its group from beyond its sight: counted as seen from then on, past its leash too.
    readonly List<IDamageable> _attackers = new List<IDamageable>();

    internal static readonly List<Troop> All = new List<Troop>();
    const float GroupLink = 4f;        // defenders posted this close to one another fight as one group

    const float WaypointReach = 1.5f;

    // Just placed: shows at once, but stands where it landed for a moment before it moves or attacks.
    public void BeginDeploy(float seconds)
    {
        _deploying = seconds;
    }

    // An offensive troop walks here first, then on toward the hostile base.
    public void SetWaypoint(Vector3 at) => _waypoint = at;
    public Vector3? Waypoint => _waypoint;
    public TroopRole Role => _role;

    // The one it came out of as that one died (BattleWorld.Brood), or itself.
    public Troop Origin => _origin ?? this;   // by reference: the one it came out of is gone
    Troop _origin;
    public void CameOutOf(Troop parent) => _origin = parent;

    // Out of one that burst: it is where it lands already, but is seen springing there from another spot, growing to its
    // size, and only then sets off.
    const float LeapTime = 0.32f, LeapHeight = 0.4f, LeapFrom = 0.6f;
    const float LeapJolt = 6f, LandJolt = -9f;
    float _leap = -1f;
    Vector3 _leapOff;

    public void SpringFrom(Vector3 spot)
    {
        BeginDeploy(LeapTime);
        if (_figure == null) return;
        _leapOff = spot - transform.position;
        _leap = 0f;
        _figure.Jolt?.Invoke(LeapJolt);
        Leap();
    }

    void Leap()
    {
        _leap += Time.deltaTime;
        float k = Mathf.Clamp01(_leap / LeapTime);
        _figure.transform.localPosition = _leapOff * (1f - k) + Vector3.up * (4f * k * (1f - k) * LeapHeight);
        _figure.transform.localScale = Vector3.one * (Height * Mathf.Lerp(LeapFrom, 1f, k * 2f));
        if (k < 1f) return;
        _leap = -1f;
        _figure.Jolt?.Invoke(LandJolt);
    }

    // Up on a hut of the base as a defender (BattleWorld.PostDefender): it never walks, shoots only what is within its
    // reach, and is out of reach of melee blows and ground slams, which do not climb up there; shots still find it.
    // It holds no square of the board.
    bool _perched;
    public bool Perched => _perched;

    public void Perch()
    {
        _perched = true;
        LeaveBoard();
    }

    public static bool IsPerched(IDamageable d) => d is Component c && c != null && c.GetComponent<Troop>() is Troop t && t._perched;

    // Still on its own base's steps (BattleWorld.InYard): it fights nothing and nothing picks it as a target until it has
    // run down them.
    public bool InYard => !_perched && _world != null && _world.InYard(transform.position);
    public static bool IsInYard(IDamageable d) => d is Component c && c != null && c.GetComponent<Troop>() is Troop t && t.InYard;

    public override int Team => _health != null ? _health.Team : Teams.Universal;
    public override IDamageableConfig DamageableConfig => _health;
    public override IStat MaxHpStat => _maxHp;
    public float MoveSpeed => _stats != null ? _stats.speed : 0f;
    public float AttackPower => _stats != null ? _stats.damage * Power : 0f;
    float Power => _attack != null ? _attack.Power : 1f;
    public float CritChance
    {
        get => _attack != null ? _attack.CritChance : 0f;
        set { if (_attack != null) _attack.CritChance = value; }
    }
    // Times its own pace it strikes: its swing, the moment the blow lands and the rest after it all follow. Skills with a
    // move of their own keep theirs.
    public float AttackSpeed
    {
        get => _attack != null ? _attack.Speed : 1f;
        set
        {
            if (_attack != null) _attack.Speed = Mathf.Max(0.05f, value);
            if (_figure != null) _figure.SwingRate = AttackSpeed;
        }
    }
    public DamageKind DamageKind => _stats != null ? _stats.damageKind : DamageKind.Physical;
    public float Armor => _stats != null ? _stats.armor + _stats.passiveArmor + (_grown ? _stats.skill.grownArmor : 0f) + (_cracked ? 0f : _stats.shell + _stats.shellGuard) : 0f;
    public float MagicResist => _stats != null ? _stats.magicResist + (_grown ? _stats.skill.grownMagicResist : 0f) + (_cracked ? 0f : _stats.shellGuard) : 0f;

    public BlockFigure Figure => _figure;
    public HealthBar Bar { get; private set; }
    public TroopStats Stats => _stats;
    public bool Flying => _stats != null && _stats.flying;
    // In a fight: striking its target, or mid-swing.
    public bool Fighting => _locked || (_attack != null && _attack.Swinging);
    public const float FlyHeight = 0.8f;
    // How tall it stands, about: its figure's standard scale, a head-high figure being 1.
    public float Height { get; private set; }
    public int EnemyLevel { get; internal set; }   // an enemy's level; 0 for one of the player's

    public static bool IsFlying(IDamageable d) => d is Component c && c.GetComponent<Troop>() is Troop t && t.Flying;
    // How far above its Position a target's body is drawn: what shots aim at it add this.
    public static float Lift(IDamageable d) => IsFlying(d) ? FlyHeight : 0f;

    public static Troop Spawn(string name, Vector3 at, TroopStats stats, int team, TroopRole role,
                              BattleWorld world, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = at;

        var troop = go.AddComponent<Troop>();
        troop._stats = stats;
        troop._health = new BattleHealth(stats.hp, team);
        troop._maxHp = new Stat(stats.hp);
        troop._role = role;
        troop._post = at;
        troop._world = world;
        // It comes in facing the other side's base, not the unit's default (+x), so it does not turn on the spot.
        if (world != null) troop.Face((team == Teams.Player ? world.EnemyBasePosition : world.PlayerBasePosition) - at);

        troop.BodyRadius = stats.bodyRadius;
        troop._self = go.AddComponent<Damageable>();
        troop._self.SetHitRadius(stats.bodyRadius);

        float r = stats.bodyRadius;
        Color color = BattleColors.ForTeam(stats.color, team);
        ISwingView swing;
        System.Action<IDamageable> fire = null;
        bool shoots = stats.timing.projectileSpeed > 0f;
        var figure = team == Teams.Player ? stats.playerFigure : stats.enemyFigure;
        troop.Height = r * 3.2f;   // the capsule's
        if (figure == TroopFigure.Capsule)
        {
            var visual = BattleVisual.Attach(go, PrimitiveType.Capsule, new Vector3(r * 2f, r * 1.6f, r * 2f), color);
            troop._self.Damaged += _ => visual.Flash();
            if (stats.deathBlast > 0f)
                troop._self.Died += _ => DeathBlast.Go(troop.transform.position, stats.deathBlast, stats.damageKind, stats.hitsAir,
                    stats.deathBlastRadius * BattleWorld.Tile, team);
            troop._visual = visual;
            swing = shoots ? null : visual;   // a capsule that shoots stands still; only melee leans and lunges
        }
        else
        {
            troop.Height = ModelScales.Of(figure);
            var block = BlockFigure.Create(figure, troop, troop.Height);
            block.SlamArea = BattleField.Slam;
            troop._self.Damaged += _ => block.Flash();
            if (stats.deathBlast > 0f)
                troop._self.Died += _ =>
                {
                    if (!troop._swallowed)
                        block.Detonate(DeathBlast.FuseTime,
                            at => DeathBlast.Go(at, stats.deathBlast, stats.damageKind, stats.hitsAir, stats.deathBlastRadius * BattleWorld.Tile, team));
                };
            else if (!string.IsNullOrEmpty(stats.leaves) && world != null)
                troop._self.Died += _ => { if (!troop._swallowed) block.Detonate(0f, world.Brood(troop)); };
            else troop._self.Died += _ =>
            {
                if (troop._swallowed) return;
                if (block.Remains) world?.Board?.Lay(block, troop._left != BattleBoard.None ? troop._left : troop._cell);   // the square he is nearer
                block.Fall();
            };
            swing = block;
            troop._figure = block;
            if (shoots && stats.throwLength > 0f && block.Hurled != null) fire = troop.Hurl;
            else if (shoots && stats.gale > 0f && block.Gale != null) fire = troop.Blow;
            else if (shoots && block.Throws)
            {
                // A passive card gives the player's bones a chance to fly giant and hit harder.
                float giant = team == Teams.Player && block.ThrowsBones && world != null ? world.GiantBone : 0f;
                fire = t =>
                {
                    bool big = giant > 0f && Random.value < giant;
                    block.ThrowSize = big ? GiantBone : 1f;
                    block.Throw(t, stats.timing.projectileSpeed, troop._attack.Blow.Times(big ? world.GiantBoneDamage : 1f), troop);
                };
            }
            else if (shoots && block.Fires)
                fire = t => block.Fire(t, stats.timing.projectileSpeed, troop._attack.Blow, troop);
        }
        if (!shoots && stats.splash > 0f)
            fire = t => troop.StartCoroutine(troop.Smash(troop._attack.Blow, stats.splash * BattleWorld.Tile));
        else if (shoots && stats.splash > 0f) fire = troop.Lob;
        else if (!shoots && stats.sweep > 0f) fire = _ => troop.Sweep(troop._attack.Blow, stats.sweep * BattleWorld.Tile);
        // A flyer is the same troop drawn up in the air: everything it is drawn with goes up, so do its shots.
        float lift = stats.flying ? FlyHeight : 0f;
        if (stats.flying)
            foreach (Transform part in go.transform) part.localPosition += Vector3.up * lift;
        troop._self.Damaged += troop.HitBy;
        HitSpark.Watch(troop._self, r * 1.6f + lift);
        All.Add(troop);
        troop._attack = new AttackRunner(stats.timing, stats.damage, stats.attackSpeed, color, troop,
            go.transform, () => troop.transform.position + Vector3.up * (MuzzleHeight + r + lift), swing, fire)
        {
            CritChance = stats.critChance,
            CritDamage = stats.critDamage
        };
        if (troop.HasSkill && world != null)
        {
            troop._manaRate = world.ManaRateOf(stats.troopClass);
            if (stats.skill.manaPerLife > 0f) troop._manaRate.perLife = stats.skill.manaPerLife;
            troop._manaRate.perHit *= 1f + stats.manaUp;
            troop._manaRate.perLife *= 1f + stats.manaUp;
            troop._attack.Landed += () => troop.GainMana(troop._manaRate.perHit);
            // The change of health is told just before the blow.
            float had = 0f, lost = 0f;
            troop._self.HealthChanged += () => (lost, had) = (had - troop._self.Hp, troop._self.Hp);
            troop._self.Damaged += _ => troop.GainMana(Mathf.Min(world.HurtManaCap, troop._manaRate.perLife * lost / troop._self.MaxHp));
            troop.GainMana(stats.skill.startMana + stats.startManaUp);
        }
        if (world != null && (stats.hour == BattleHour.Always || world.Hour == stats.hour))
        {
            if (stats.hourSpeed > 0f) troop.AttackSpeed = troop._usualSpeed = 1f + stats.hourSpeed;
            troop._attack.Power = troop._usualPower = 1f + stats.hourDamage;
        }
        if (stats.frenzy > 0f) troop._self.HealthChanged += troop.Rage;
        if (stats.shell > 0f) troop._self.HealthChanged += troop.Crack;
        if (troop._figure != null) troop._figure.Venomous = stats.poison > 0f;
        troop._self.Spared = source => troop.DiesLanding(source) || stats.revive > 0f && troop.Drop();
        troop._self.Died += _ => Destroy(go);
        troop.Bar = HealthBar.Attach(troop._self, mana: troop.HasSkill ? () => troop._grown ? -1f : troop.ManaShare : null,
            time: stats.life > 0f ? () => 1f - troop._stayed / stats.life : null, big: stats.chief, steady: true);
        return troop;
    }

    // Mana: every blow it lands adds some, and so does the health it loses, as its class has it. Full, it is using its skill: one that
    // waits for a blow is ready then (_readied). The mana goes as the skill takes effect (Spend); a shot's as it leaves the hand, the others' at once: the weapon has grown, or it stands ready to slip away. What it gains until that is over, and what was more than it took, is kept, and only then added; a skill that lasts must run out before it fills once more. A troop with no skill has none.
    float _mana, _kept;
    bool _readied;    // the skill goes with its next blow, or the next it takes
    ManaRate _manaRate;
    public bool HasSkill => _stats != null && _stats.skill.mana > 0f;
    public float ManaShare => HasSkill ? Mathf.Clamp01(_mana / _stats.skill.mana) : 0f;

    void GainMana(float amount)
    {
        if (!HasSkill || amount <= 0f || _grown || Planted) return;
        float room = _readied || InSkill ? 0f : _stats.skill.mana - _mana;
        _kept = Mathf.Min(_stats.skill.mana, _kept + Mathf.Max(0f, amount - room));   // what is over goes to the next one
        if (_readied || InSkill) return;
        _mana += Mathf.Min(amount, room);
        if (_mana < _stats.skill.mana) return;
        if (OwnMove || Plants || Palms) return;
        _readied = true;
        if (_stats.skill.kind != SkillKind.SlipAway) _attack.Empower(_stats.skill.windup, _stats.skill.kind switch { SkillKind.Bounce => BouncingThrow, SkillKind.PierceShot => PierceShot, SkillKind.Rift => Rift, SkillKind.FireBomb => FireBomb, _ => HeavyBlow });
        if (_stats.skill.kind is SkillKind.Bounce or SkillKind.PierceShot or SkillKind.FireBomb) return;
        _mana = 0f;
        if (_figure != null) _figure.Primed = true;
    }

    // Its skill takes effect, and only now costs it the mana: held by a foe before that, it has it still.
    bool _spent;   // the one under way has
    void Spend()
    {
        _spent = true;
        _readied = false;
        _mana = 0f;
    }

    // Its skill is over: what it gained meanwhile is added.
    void SkillOver()
    {
        _skilling = false;
        if (_kept <= 0f || _readied || _grown || Planted) return;
        float kept = _kept;
        _kept = 0f;
        GainMana(kept);
    }

    // Its skill is still playing out.
    bool _skilling;
    bool InSkill => _skilling && _figure != null && _figure.InBlow;

    // The more health it has lost, the faster it strikes.
    const float DesperateBelow = 0.5f;   // share of its health left from which it shows
    float _usualSpeed = 1f, _usualPower = 1f;   // unhurt: more at the hour its passive is for
    void Rage()
    {
        float left = Mathf.Clamp01(_self.Hp / _self.MaxHp);
        AttackSpeed = _usualSpeed + _stats.frenzy * (1f - left);
        if (_figure != null) _figure.Desperate = left < DesperateBelow;
    }

    // Down to its shell's share of health the shell breaks for good, healed or not, and the armor it gave with it: no blow takes it
    // past there while the shell holds, and whoever was after it loses it in the burst.
    bool _cracked;
    float ShellFloor => _self.MaxHp * _stats.shellLeft;

    // What a blow of amount comes to, its shell still whole.
    public float Shelled(float amount) =>
        _stats == null || _stats.shell <= 0f || _cracked ? amount : Mathf.Min(amount, Mathf.Max(0f, _self.Hp - ShellFloor));

    void Crack()
    {
        if (_cracked || _self.Hp > ShellFloor + 1e-3f) return;
        _cracked = true;
        _figure?.Breaks?.Invoke();
        ShakeOff();
    }

    // Every foe that was after it loses it and looks again.
    void ShakeOff()
    {
        foreach (var t in All)
        {
            if (t == null || t.Team == Team || !ReferenceEquals(t._target, _self)) continue;
            t._target = null;
            t._locked = t._onBuilding = false;
            t._rescan = t._ask = 0f;
            t._attack.Break();
        }
    }

    // Brought down for the first time: it lies there a moment, out of everyone's reach, and gets up again.
    const float DownTime = 2f;
    float _down;      // seconds left
    bool _rose;
    public bool Down => _down > 0f;

    bool Drop()
    {
        if (_rose || _swallowed) return false;
        _rose = true;
        _down = DownTime;
        _self.Invulnerable = true;
        _attack.Break();
        TakeUp();
        _frozen = 0f;
        _shoved = Vector3.zero;
        _target = null;
        _locked = _onBuilding = false;
        if (_figure != null) (_figure.Frozen, _figure.Downed) = (false, true);
        return true;
    }

    void GetUp()
    {
        _self.Invulnerable = false;
        if (_figure != null) _figure.Downed = false;
        _self.Heal(_self.MaxHp * _stats.revive - _self.Hp);
        HitSpark.Healed(transform.position, Height);
    }

    public void FillMana() => GainMana(HasSkill ? _stats.skill.mana - _mana : 0f);

    // Its shield driven into the ground toward its foe: until it is taken up again it neither leaves the spot nor strikes, and
    // the wall stands ahead of it (Bulwark).
    Bulwark _wall;
    float _planted;   // seconds left
    bool Plants => HasSkill && _stats.skill.kind == SkillKind.Bulwark;
    bool Planted => _wall != null;

    void Plant()
    {
        var skill = _stats.skill;
        _mana = 0f;
        _planted = skill.seconds;
        _shoved = Vector3.zero;
        _wall = new Bulwark(transform.position + FacingDir * BodyRadius, FacingDir, skill.reach * BattleWorld.Tile, skill.block, Team);
        if (_figure != null) _figure.Planted = true;
    }

    void TakeUp()
    {
        _wall?.Lower();
        _wall = null;
        if (_figure != null) _figure.Planted = false;
    }

    // Its ordinary blow as a wind, sent off toward its foe and straight on.
    void Blow(IDamageable target)
    {
        Vector3 way = target.Position - transform.position;
        way.y = 0f;
        Gale.Launch(transform.position, way.sqrMagnitude > 1e-6f ? way.normalized : FacingDir, _stats.gale * BattleWorld.Tile, _stats.galeThrough,
            _attack.Blow, Team, this, _figure.Gale, air: IsFlying(target));
    }

    // In the middle of a move that is not a blow of its own (an admiral's skill, at a spot): whatever it was doing is dropped,
    // and nothing stops or moves it until it is down again. Blows hurt it as ever.
    float _aloft;   // seconds left
    float _landsIn;   // and until its feet are down
    bool _felled;
    object _felledBy;

    // Killed in the middle of its leap, it does what it leapt for, and drops as it lands.
    bool DiesLanding(object by)
    {
        if (_landsIn <= 0f) return false;
        (_felled, _felledBy) = (true, by);
        return true;
    }

    public void Perform(Vector3 at)
    {
        if (!(_figure != null && _figure.Moves is AdmiralOnFoot foot)) return;
        _aloft = foot.LeapTime;
        _landsIn = foot.Lands;
        _attack.Break();
        _frozen = 0f;
        _figure.Frozen = false;
        _shoved = Vector3.zero;
        Face(at - transform.position);
        _figure.transform.rotation = Quaternion.LookRotation(FacingDir);
    }

    // The skill's blow comes down on the ground before it, on every foe in an oblong straight ahead: a square wide, and
    // as long as what it brings down, so one behind another is hurt too. On nobody, if they have moved off.
    const float SlamWide = BattleField.Side * 0.5f;   // to each side
    bool HeavyBlow(IDamageable target)
    {
        Spend();
        _skilling = true;
        if (_figure != null) _figure.Primed = false;
        Vector3 way = _figure != null ? _figure.transform.forward : FacingDir;
        float reach = BattleField.Slam.y;
        Crush(way, reach, AttackPower * _stats.skill.damage);
        Vector3 feet = transform.position;
        _world.LandHeavyBlow(feet + way * (reach * 0.6f) + Vector3.up * (BodyRadius * 1.6f), feet + way * (BodyRadius * 1.4f), feet + way * reach);
        return true;
    }

    // Brought down into the ground toward whoever it was at: the ground splits straight on as far as its skill reaches, and all on it are struck.
    bool Rift(IDamageable target)
    {
        Spend();
        _skilling = true;
        if (_figure != null) _figure.Primed = false;
        Vector3 from = transform.position, way = target != null && !IsFlying(target) ? target.Position - from : FacingDir;
        way.y = 0f;
        way = way.sqrMagnitude > 1e-6f ? way.normalized : FacingDir;
        float length = _stats.skill.reach * BattleWorld.Tile;
        Gale.Launch(from, way, length, true, AttackPower * _stats.skill.damage, Team, this, _figure != null ? _figure.Gale : null, air: false);
        return true;
    }

    // The harder throw: a bigger missile, which leaps on from whoever it hits to the nearest other of theirs it has not hit, one
    // after another; with nobody near enough to the first, to the bare ground at his side.
    const float BounceSize = 1.4f, BounceAside = 0.6f;
    bool BouncingThrow(IDamageable target)
    {
        if (target == null && (target = Nearby()) == null) return false;
        Spend();
        _skilling = true;
        var skill = _stats.skill;
        float beside = skill.reach > 0f ? skill.reach * BattleWorld.Tile : float.MaxValue, does = AttackPower * skill.damage;
        int left = skill.bounces + skill.moreBounces, team = Team;
        Vector3 from = transform.position;
        var struck = new List<IDamageable>();
        _figure.ThrowSize = BounceSize;
        _figure.Throw(target, _stats.timing.projectileSpeed, does, this, hit =>
        {
            Vector3 at = hit.Position;
            HitSpark.Heavy(at + Vector3.up * (ThrownProp.AimHeight + Lift(hit)));
            struck.Add(hit);
            var next = left-- > 0 ? Beside(at, beside, team, struck) : null;
            if (next != null) return new ThrownProp.Hop(next._self, next.Height, does *= skill.bounceDamage);
            if (struck.Count > 1) return null;
            // To one side and a little back, so off a building it comes down in front of it.
            Vector3 back = Vector3.Normalize(new Vector3(from.x - at.x, 0f, from.z - at.z));
            float turn = Random.Range(40f, 80f) * (Random.value < 0.5f ? -1f : 1f);
            return new ThrownProp.Hop(new Vector3(at.x, 0.05f, at.z) + Quaternion.Euler(0f, turn, 0f) * back * (hit.HitRadius + BounceAside));
        });
        _figure.ThrowSize = 1f;
        return true;
    }

    // The harder shot, through its target and on.
    bool PierceShot(IDamageable target)
    {
        if (target == null && (target = Nearby()) == null) return false;
        Spend();
        _skilling = true;
        var skill = _stats.skill;
        _figure.PierceShot(target, PierceLong, _stats.timing.projectileSpeed, _attack.Special(skill.damage), Team, this, skill.pierceLoss, skill.pierceLossMost);
        return true;
    }

    static Troop Beside(Vector3 at, float reach, int team, List<IDamageable> struck)
    {
        Troop nearest = null;
        foreach (var t in All)
        {
            if (t == null || t.Team == team || !t._self.IsAlive || struck.Contains(t._self)) continue;
            Vector3 off = t.transform.position - at;
            off.y = 0f;
            if (off.magnitude > reach) continue;
            (nearest, reach) = (t, off.magnitude);
        }
        return nearest;
    }

    // The nearest foe within its reach, turned to.
    IDamageable Nearby()
    {
        var target = FindTarget();
        if (target == null || !InReach(target)) return null;
        Face(target.Position - transform.position);
        return target;
    }

    // A skill with a move of its own in place of a blow. The figure plays it and tells its beats.
    bool OwnMove => HasSkill && _stats.skill.kind is SkillKind.Feast or SkillKind.Growth or SkillKind.Pierce or SkillKind.Swallow or SkillKind.Whirl or SkillKind.Stomp or SkillKind.Meal or SkillKind.HalfMoon && _figure != null && _figure.Cast != null;
    bool Palms => HasSkill && _stats.skill.kind == SkillKind.DragonPalm;
    bool SkillReady => OwnMove && _mana >= _stats.skill.mana;

    // A skill that needs nobody to fall on waits for no foe in reach, only for the fight to be on. True when it went.
    bool SkillAtOnce()
    {
        if (Palms)
        {
            if (_mana < _stats.skill.mana || NearestFoe(toGoFor: true) == null || !_world.ChampionPalms()) return false;
            _mana = 0f;
            _skilling = true;
            return true;
        }
        // A flurry does not walk up to anyone: across to the nearest foe, and at it.
        if (_stats.skill.kind == SkillKind.Feast && SkillReady && !_perched && NearestFoe() != null)
        {
            if (!Valid(_target) || !InReach(_target)) Lunge();
            UseSkill();
            return true;
        }
        if (!HasSkill || _mana < _stats.skill.mana || Planted || _stats.skill.kind is not (SkillKind.Meal or SkillKind.Growth or SkillKind.Bulwark)) return false;
        if (!Plants && !OwnMove || Plants && (_perched || _left != BattleBoard.None)) return false;   // a shield goes down in the middle of its square
        var foe = NearestFoe(toGoFor: true);
        if (foe == null && _world.TroopsOnly) return false;
        if (!Plants) UseSkill();
        else if (foe == null) return false;
        else
        {
            Face(foe.transform.position - transform.position);
            Plant();
        }
        return true;
    }

    void UseSkill()
    {
        _skilling = true;
        _swept.Clear();
        _aiming = _stats.skill.kind is SkillKind.Pierce or SkillKind.Swallow;
        var kind = _stats.skill.kind;
        _spent = false;
        System.Action<int, int> does = kind switch
        {
            SkillKind.Feast => Serve,
            SkillKind.Pierce => Pierce,
            SkillKind.Swallow => Lash,
            SkillKind.Whirl => Whirl,
            SkillKind.Stomp => Stomp,
            SkillKind.Meal => Eat,
            SkillKind.HalfMoon => SweepRound,
            _ => (_, __) => { Grow(); _unstoppable = true; },
        };
        _figure.Cast((beat, beats) =>
        {
            if (!_spent && (kind != SkillKind.Pierce || beat == beats - 1))   // its beats before the last only show
                Spend();
            does(beat, beats);
        });
    }

    // Each beat is one cut, at every foe round about.
    void Whirl(int beat, int beats) =>
        Harm.Area(transform.position, BodyRadius + _stats.skill.reach * BattleWorld.Tile, Team, AttackPower * _stats.skill.damage,
            DamageKind, this, _stats.hitsAir);

    // One great cut round before it, from its left to its right: at each beat it has come so much further, and everyone it has
    // come over by then has had it, once.
    const float SweepSlack = 5f;   // degrees beyond each side
    readonly HashSet<IDamageable> _swept = new HashSet<IDamageable>();
    void SweepRound(int beat, int beats)
    {
        float to = Mathf.Lerp(-90f, 90f, (beat + 1f) / beats) + (beat == beats - 1 ? SweepSlack : 0f);
        Vector3 ahead = _figure.transform.forward;
        using var pooled = UnityEngine.Pool.ListPool<IDamageable>.Get(out var met);
        CombatWorld.Instance.Overlap(transform.position, _stats.skill.reach * BattleWorld.Tile, Team, met);
        foreach (var d in met)
        {
            Vector3 way = d.Position - transform.position;
            way.y = 0f;
            float turn = Vector3.SignedAngle(ahead, way, Vector3.up);
            if (!Catches(d) || turn < -90f - SweepSlack || turn > to || !_swept.Add(d)) continue;
            HitSpark.Heavy(d.Position + Vector3.up * ThrownProp.AimHeight);
            Harm.Deal(d, AttackPower * _stats.skill.damage, this);
        }
    }

    // Each beat is a mouthful going down, its health with it; the last one makes the next blow sure.
    void Eat(int beat, int beats)
    {
        _self.Heal(_self.MaxHp * _stats.skill.mealHeal / beats);
        if (beat % 5 == 0) HitSpark.Healed(transform.position, Height);
        if (beat == beats - 1) _attack.SureCritical = true;
    }

    // The beat is its landing.
    void Stomp(int beat, int beats)
    {
        SmashAt(transform.position, AttackPower * _stats.skill.damage, BodyRadius + _stats.skill.reach * BattleWorld.Tile);
        _world.LandHeavyBlow(transform.position);
    }

    // The great throw goes at the move's last beat, at the one it was drawn on, or, with that one gone, the nearest in reach.
    // With none there nothing is thrown.
    bool _aiming;   // drawn, and turning with its target

    void Pierce(int beat, int beats)
    {
        if (beat < beats - 1) return;
        _aiming = false;
        var foe = Valid(_target) ? _target : Nearby();
        if (foe != null) _figure.Pierce(foe, PierceLong, AttackPower * _stats.skill.damage, Team, this, Fullest(foe, _figure.Grip.position, PiercingSpear.Width, PierceLong));
    }

    // The great tongue on whoever it was aimed at. A troop it would leave with next to no life is swallowed instead, all of
    // it: nothing is left to burst or to come out of it. Finishing its foe, either way, gives the eater life.
    const float LashShove = 0.18f;
    void Lash(int beat, int beats)
    {
        _aiming = false;
        var skill = _stats.skill;
        var foe = Valid(_target) ? _target : Nearby();
        if (foe == null) return;
        float amount = AttackPower * skill.damage;
        var prey = (foe as Component)?.GetComponent<Troop>();
        if (prey != null && !prey.Slips && _figure.Swallow != null
            && prey._self.Hp - Harm.Of(foe, amount, DamageKind, this) < prey._self.MaxHp * skill.swallow && prey.GoDown(this))
        {
            _figure.Swallow(prey._figure, Fed);
            return;
        }
        Vector3 way = foe.Position - transform.position;
        way.y = 0f;
        Harm.Deal(foe, amount, this);
        if (!foe.IsAlive) Fed();
        else if (prey != null) prey.Shove(way.normalized * LashShove);
    }

    void Fed()
    {
        if (_self == null || !_self.IsAlive) return;
        _self.Heal(_self.MaxHp * _stats.skill.swallowHeal);
        HitSpark.Healed(transform.position, Height);
    }

    bool _swallowed;   // gone without falling
    float _stayed;     // seconds it has fought, for one that stays only so long

    // Its time is up: gone where it stands, in smoke.
    void Vanish()
    {
        SpawnSmoke.Cloud(transform.position, Height);
        _swallowed = true;
        _self.Invulnerable = false;
        _self.TakeDamage(_self.Hp, null);
    }

    // Down the throat of another. Its figure is let go of, for the eater to do with as it likes.
    bool GoDown(Troop eater)
    {
        if (_figure == null || _self.Invulnerable) return false;
        _swallowed = true;
        _figure.LetGo();
        _self.TakeDamage(_self.Hp, eater);
        return true;
    }

    // Its mana full, the next blow finds only a doll (Harm.Deal): it shoots on the way it faces, past whoever it was at, and
    // looks for a new foe there; whoever was after it is after the doll now.
    const float SlipRoom = 0.6f;     // nearer its old place than this it would stand in its own doll
    const float SlipTime = 0.2f;     // its body is there at once; its figure is seen to shoot across
    float _slip = -1f;
    Vector3 _slipOff;
    public bool Slips => HasSkill && _stats.skill.kind == SkillKind.SlipAway && _readied && !Frozen && !_perched;

    public void SlipAway()
    {
        if (!_self.IsAlive) return;
        Spend();
        if (_figure != null) _figure.Primed = false;
        Vector3 from = transform.position, to = SlipSpot(), at = to + FacingDir;
        if (_cell != BattleBoard.None)
        {
            to = Settled(to);
        }
        _world.SetDoll(this, _stats.skill.doll, _self.MaxHp * _stats.skill.dollHealth);
        SpawnSmoke.Cloud(from, Height);
        transform.position = to;
        _attack.Break();
        _target = null;
        _locked = _onBuilding = false;
        _rescan = _ask = 0f;
        _shoved = Vector3.zero;
        Face(at - to);
        if (_figure == null) return;
        _figure.transform.rotation = Quaternion.LookRotation(FacingDir);
        _figure.Cast?.Invoke(null);
        ShootAcross(from, SlipTime, smoke: true);
    }

    // Another square its own, the free one nearest there. Where it stands then: where it was, with none free.
    Vector3 Settled(Vector3 near)
    {
        Vector3 from = transform.position;
        LeaveBoard();
        Claim(near);
        return _cell != BattleBoard.None ? new Vector3(Board.At(_cell).x, from.y, Board.At(_cell).z) : from;
    }

    // Its body is where it goes already; its figure is seen to shoot there from where it was.
    float _slipTime;
    bool _slipSmoke;
    void ShootAcross(Vector3 from, float seconds, bool smoke)
    {
        (_slip, _slipTime, _slipSmoke, _slipOff) = (0f, seconds, smoke, transform.InverseTransformVector(from - transform.position));
        _figure.transform.localPosition = _slipOff;
    }

    void Dash()
    {
        Vector3 was = _figure.transform.position;
        _slip += Time.deltaTime;
        float left = 1f - Mathf.Clamp01(_slip / _slipTime);
        _figure.transform.localPosition = _slipOff * left;
        if (_slipSmoke) SpawnSmoke.Trail(was, _figure.transform.position, Height);
        if (left > 0f) return;
        _slip = -1f;
        if (_slipSmoke) SpawnSmoke.Cloud(transform.position, Height);
    }

    // For a flurry, with nobody in reach as it begins or the one it was at gone: across to the nearest foe, wherever he is.
    const float LungeTime = 0.12f;
    IDamageable Lunge()
    {
        var foe = _perched ? null : NearestFoe();
        if (foe == null) return Nearby();
        _target = foe._self;
        _locked = true;
        _onBuilding = false;
        if (_cell != BattleBoard.None && !InReach(_target))
        {
            Vector3 from = _figure.transform.position, way = _target.Position - transform.position;
            way.y = 0f;
            transform.position = Settled(_target.Position - way.normalized * Board.Side);
            _shoved = Vector3.zero;
            ShootAcross(from, LungeTime, smoke: false);
        }
        Face(_target.Position - transform.position);
        _figure.transform.rotation = Quaternion.LookRotation(FacingDir);
        return _target;
    }

    // Up to whoever struck, or, with that one gone, the nearest foe; past him, to his back, when he is so near that there is
    // no room before him. at: where he stands.
    // Skill Reach tiles on the way it faces (to the foe it fights, wherever it stands), or the furthest ground short of that it
    // may stand on; where it was, with none clear of its doll.
    Vector3 SlipSpot()
    {
        Vector3 from = transform.position, way = FacingDir;
        for (float go = _stats.skill.reach * BattleWorld.Tile; go >= SlipRoom; go -= 0.1f)
            if (BattleWorld.Stands(from + way * go, Team)) return from + way * go;
        return from;
    }

    // One that only stands there for another. Once it is up it draws whoever is after that one onto itself.
    bool _doll;
    Troop _standsFor;

    public void StandFor(Troop of)
    {
        _doll = true;
        _standsFor = of;
        Face(of.FacingDir);
        of._self.Died += _ => { if (this != null && _self.IsAlive) _self.TakeDamage(_self.MaxHp, null); };
    }

    void DrawFire()
    {
        var was = _standsFor._self;
        _standsFor = null;
        foreach (var t in All)
        {
            if (t == null || t.Team == Team || !ReferenceEquals(t._target, was)) continue;
            t._target = _self;
            t._locked = true;
            t._onBuilding = false;
            t._ask = 0f;
            t._attack.Redirect(was, _self);
        }
        foreach (var s in _world.Structures)
            if (s != null && s.Health.Team != Team && s.GetComponentInChildren<Watchtower>() is Watchtower tower) tower.Redirect(was, _self);
    }

    // What it throws lies where it came down until it has walked over to it; it has nothing else to fight with.
    const float FetchReach = 0.75f;   // in squares: from the middle of any square to anywhere in it
    ThrownAxe _axe;

    void Hurl(IDamageable target)
    {
        Vector3 from = transform.position, way = target.Position - from;
        way.y = 0f;
        way = way.sqrMagnitude > 1e-6f ? way.normalized : FacingDir;
        float far = BattleWorld.ClearWay(from, way, _stats.throwLength * BattleWorld.Tile, Team);
        _axe = ThrownAxe.Launch(from, way, far, target, IsStructure(target), _stats.timing.projectileSpeed, _attack.Blow, Team, this, _figure.Hurled, Height);
        _figure.Unarmed = true;
    }

    void Fetch(float dt)
    {
        _attack.Tick(null, false, dt);
        if (!_axe.Lies) return;
        // Held off it by the crowd, its arm grows as long as it takes.
        if (!_perched && !WalkTo(_axe.Spot, Board.Side * FetchReach + _waited, dt)) return;
        _waited = 0f;
        _axe.Take();
        _axe = null;
        _figure.Unarmed = false;
        _target = null;
        _locked = _onBuilding = false;
    }

    // Food: thrown all round about. The first hurt friend it hits on its way, or who comes to where it lies, has it.
    const float FoodSize = 0.2f, BiteReach = 0.2f;

    void Serve(int beat, int beats)
    {
        var skill = _stats.skill;
        var foe = Valid(_target) && InReach(_target) ? _target : Lunge();
        if (foe != null) Harm.Deal(foe, AttackPower * skill.damage, this);
        _self.Heal(AttackPower * skill.selfHeal / beats);
        if (beat % 3 == 0) HitSpark.Healed(transform.position, Height);
        int food = skill.food + skill.moreFood;
        if (beat == 0) _foodTurn = Random.Range(0f, 360f);
        for (int i = beat * food / beats; i < (beat + 1) * food / beats; i++)
        {
            float heal = AttackPower * skill.heal, lost = skill.healLost;
            int team = Team;
            ThrownFood.Toss(transform.position + Vector3.up * (Height * 0.8f), FoodSpot(_foodTurn + 360f * i / food, 360f / food, skill.reach * BattleWorld.Tile), FoodSize,
                at => Feed(at, heal, lost, team, this));
        }
    }
    float _foodTurn;   // where the first bite goes: the rest evenly round from there

    // Somewhere about that way, on the field if it can be.
    Vector3 FoodSpot(float turn, float apart, float reach)
    {
        Vector3 at = transform.position;
        for (int i = 0; i < 8; i++)
        {
            at = transform.position + Quaternion.Euler(0f, turn + Random.Range(-0.4f, 0.4f) * apart, 0f) * Vector3.forward * (reach * Random.Range(0.3f, 0.8f));
            if (_world.Field == null || _world.Field.Contains(at)) return at;
            if (i == 3) apart = 900f;   // that way is off the field: any other
        }
        return transform.position;
    }

    static bool Feed(Vector3 at, float heal, float lost, int team, Troop cook)
    {
        foreach (var t in All)
        {
            if (t == null || t == cook || t.Team != team || !t._self.IsAlive || t._self.Hp >= t._self.MaxHp) continue;
            Vector3 off = t.transform.position - at;
            if (-off.y > t.Height) continue;   // still over its head
            off.y = 0f;
            if (off.magnitude > BiteReach + t.BodyRadius) continue;
            t._self.Heal(heal + lost * (t._self.MaxHp - t._self.Hp));
            HitSpark.Healed(t.transform.position, t.Height);
            return true;
        }
        return false;
    }

    // Grown for the rest of the battle: more health, the extra given to it at once, harder blows and a bigger body. It takes no
    // more mana.
    bool _grown;
    public bool Grown => _grown;

    void Grow()
    {
        var skill = _stats.skill;
        _grown = true;
        _maxHp.BaseValue = _stats.hp * skill.health;
        _attack.Power = _usualPower * skill.damage;
        BodyRadius = _stats.bodyRadius * _figure.BigSize;
        _self.SetHitRadius(BodyRadius);
    }

    // Drawn up again after a round it grew in.
    public void StayGrown()
    {
        Grow();
        _figure.Swollen?.Invoke();
    }

    // Held by a foe in the middle of its skill it loses what is left of it. Still winding up it only stops as it is, its
    // mana still there, and goes on from there once free. Not one that only stands for a while once done (Bulwark), nor one
    // that nothing can hold once it has grown (Growth).
    bool _unstoppable;   // to the end of the round: neither held nor pushed
    void LoseSkill()
    {
        if (!OwnMove || !InSkill || !_spent) return;
        _aiming = false;
        _figure?.CallOff?.Invoke();
    }

    float _frozen, _frozenHurt;   // seconds left in ice, and the share of damage it takes on top meanwhile
    public bool Frozen => _frozen > 0f;

    // It stops as it is for so many seconds, mid-blow too, its skill lost, and every blow it takes hurts extraDamage more. Frozen again
    // meanwhile, the longer time and the greater share hold.
    public void Freeze(float seconds, float extraDamage)
    {
        if (seconds <= 0f || Down || _aloft > 0f || _unstoppable) return;
        LoseSkill();
        _frozenHurt = Frozen ? Mathf.Max(_frozenHurt, extraDamage) : extraDamage;
        _frozen = Mathf.Max(_frozen, seconds);
        if (_figure != null) _figure.Frozen = true;
    }

    // How much of a blow it takes, before its defences.
    public float HurtShare => (Frozen ? 1f + _frozenHurt : 1f) * (Eating ? 1f - _stats.skill.mealGuard : 1f);
    bool Eating => HasSkill && _stats.skill.kind == SkillKind.Meal && InSkill;

    void Thaw(float dt)
    {
        _frozen -= dt;
        if (!Frozen && _figure != null) _figure.Frozen = false;
    }

    void Update()
    {
        Velocity = Vector3.zero;
        Marching = false;
        Heading = BattleBoard.None;
        if (_stats != null && _self != null && _self.IsAlive && _world != null && _world.Playing)
        {
            if (_stats.life > 0f && (_stayed += Time.deltaTime) >= _stats.life) { Vanish(); return; }
            if (Planted && (_planted -= Time.deltaTime) <= 0f) TakeUp();
            if (_cell == BattleBoard.None && !_perched) Settle();
            if (_aloft > 0f) _aloft -= Time.deltaTime;
            if (_landsIn > 0f && (_landsIn -= Time.deltaTime) <= 0f && _felled) { _self.TakeDamage(_self.MaxHp, _felledBy); return; }
            if (Down) { if ((_down -= Time.deltaTime) <= 0f) GetUp(); }
            else if (Frozen) Thaw(Time.deltaTime);
            else if (_shoved != Vector3.zero) Slide(Time.deltaTime);
            else if (_perched || _cell != BattleBoard.None) Think();
        }
        Climb();
    }

    void Slide(float dt)
    {
        Vector3 step = Vector3.ClampMagnitude(_shoved, ShoveSpeed * dt);
        transform.position += step;
        _shoved = _shoved.sqrMagnitude <= step.sqrMagnitude + 1e-8f ? Vector3.zero : _shoved - step;
    }

    // Over a wall of its own side's it climbs: its figure goes up and over in an arc, to the wall's top, as its body
    // walks through; and it comes down the steps of its own base. Only then is the figure moved, and never once it has
    // fallen: then it moves itself.
    bool _climbing;

    void Climb()
    {
        if (_figure == null || _stats == null || _stats.flying || _perched || _world == null || !_self.IsAlive) return;
        if (_leap >= 0f) { Leap(); return; }
        if (_slip >= 0f) { Dash(); return; }
        float t = NavBlockers.Crossing(transform.position, BodyRadius, Team);
        float step = t < 0f ? _world.StepHeight(transform.position) : 0f;
        if (t < 0f && step <= 0f)
        {
            if (_climbing) _figure.transform.localPosition = Vector3.zero;
            _climbing = false;
            return;
        }
        _climbing = true;
        _figure.transform.localPosition = Vector3.up * (t < 0f ? step : Mathf.Sin(t * Mathf.PI) * _world.BarrierHeight);
    }

    // The battle it is in is being fought: not drawn up for it, nor resting between rounds.
    public bool InPlay => _world != null && _world.Playing;

    // Stands where it was drawn up, the fight not yet its own, until told otherwise.
    public bool Waiting { get; set; }

    void Think()
    {
        if (_standsFor != null) DrawFire();
        if (_doll) return;
        float dt = Time.deltaTime;
        if (_deploying > 0f) { _deploying -= dt; return; }

        // Mid-swing it stands its ground and finishes the blow, to the end of the animation, not just the hit.
        if (_attack.Swinging || _attack.MidVolley)
        {
            if (_attack.SpecialSwing && Valid(_target)) AimAt(_target);
            _attack.Tick(Valid(_target) ? _target : null, true, dt);
            return;
        }
        if (_figure != null && _figure.InBlow)
        {
            if (_aiming && Valid(_target)) AimAt(_target);
            _attack.Tick(null, false, dt);
            return;
        }
        SkillOver();
        if (_world.AtEase || Waiting)
        {
            if (_figure != null) _figure.Cowering = false;
            _attack.Tick(null, false, dt);
            return;
        }
        if (_axe != null) { Fetch(dt); return; }
        if (Cowers())
        {
            _attack.Tick(null, false, dt);
            if (_cell != BattleBoard.None) Step(Board.At(_cell), dt);
            return;
        }

        if (SkillAtOnce()) return;
        if (Planted)
        {
            _attack.Tick(null, false, dt);
            return;
        }

        // Until its first blow the troop keeps choosing again, flyers it can reach first, then the nearest, out of
        // what it sees and whatever hit it from beyond its sight. Once it strikes a troop, it keeps that troop to the
        // end: until it is gone or out of view. Striking a building holds it only while no hostile troop is in view:
        // one that is draws it off the building.
        _rescan -= dt;
        if (_shutFor > 0f && (_shutFor -= dt) <= 0f) _shut = null;
        if (InYard) { _target = null; _locked = false; _onBuilding = false; }
        else if (!Valid(_target) || (!_locked && _rescan <= 0f))
        {
            var next = _onBuilding && Valid(_target) ? FindTarget(troopsOnly: true) ?? _target : FindTarget();
            // With no room round the only one in sight, it goes for one further off.
            if (_world.TroopsOnly && next != null && ReferenceEquals(next, _shut) && !_perched) next = NearestFoe(toGoFor: true)?._self ?? next;
            if (next != _target) { _locked = false; _onBuilding = false; _ask = 0f; }
            _target = next;
            _rescan = RescanInterval;
        }

        if (_target != null)
        {
            bool inReach = _perched ? InReach(_target) : Close(_target, dt);

            if (inReach) AimAt(_target);
            if (inReach && SkillReady)
            {
                UseSkill();
                return;
            }
            _attack.Tick(_target, inReach, dt);
            if (inReach)
            {
                _onBuilding = IsStructure(_target);
                _locked = !_onBuilding;
            }
            return;
        }
        _attack.Tick(null, false, dt);
        if (_perched) return;   // a defender stays on its hut

        if (_role == TroopRole.Offensive)
        {
            var foe = _world.TroopsOnly ? NearestFoe(toGoFor: true) : null;
            if (_world.TroopsOnly && foe == null) return;   // the fight is won: it stands where it is
            if (_waypoint.HasValue)
            {
                if (Off(_waypoint.Value, transform.position) > WaypointReach) { WalkTo(_waypoint.Value, WaypointReach, dt); return; }
                _waypoint = null;
            }
            var goal = foe != null ? foe._self : HostileBase;
            if (goal != null) WalkTo(goal, dt);
        }
        else
        {
            WalkTo(_post, Board.Side * FetchReach, dt);
        }
    }

    float PierceLong => _stats.skill.reach * BattleWorld.Tile;

    void AimAt(IDamageable target)
    {
        Vector3 to = target.Position - transform.position;
        to.y = 0f;
        Face(_attack.SpecialSwing && _stats.skill.kind == SkillKind.HeavyBlow ? Fullest(target, transform.position, SlamWide, BattleField.Slam.y)
            : _aiming && _stats.skill.kind == SkillKind.Pierce ? Fullest(target, transform.position, PiercingSpear.Width, PierceLong) : to);
        if (_figure != null) _figure.TargetOff = to.magnitude;
    }

    void OnDestroy()
    {
        All.Remove(this);
        TakeUp();
        LeaveBoard();
    }

    Damageable HostileBase
    {
        get
        {
            var s = Team == Teams.Player ? _world.EnemyBase : _world.PlayerBase;
            return s != null && s.Health.IsAlive ? s.Health : null;
        }
    }

    // How far off a foe counts when one is chosen, squared. On the board one in another column counts a square further, unless
    // it is right beside: of two about as near, the one straight ahead is gone for, whichever walks a little faster.
    float Choice(IDamageable d, Troop foe)
    {
        float off = (d.Position - transform.position).magnitude;
        if (_cell != BattleBoard.None && foe != null && foe._cell != BattleBoard.None
            && !Board.SameColumn(_cell, foe._cell) && !Board.Beside(_cell, foe._cell)) off += Board.Side;
        return off * off;
    }

    // The hostile troop nearest it anywhere on the field; to go for: as it chooses its targets.
    Troop NearestFoe(bool toGoFor = false)
    {
        Troop best = null;
        float nearest = float.MaxValue;
        foreach (var t in All)
        {
            if (t == null || t.Team == Team || !t._self.IsAlive || !Reachable(t._self)) continue;
            float d = toGoFor ? Choice(t._self, t) : (t.transform.position - transform.position).sqrMagnitude;
            if (ReferenceEquals(t._self, _shut)) d += LeftAside;
            if (d < nearest) (best, nearest) = (t, d);
        }
        return best;
    }

    // A blow that lands with a thump: everything hostile on the ground round where it lands takes it, in full over
    // the inner half of the reach and less further out, down to half at the rim; the dust it raises is the size of
    // the hit.
    static readonly List<IDamageable> Struck = new List<IDamageable>();
    static readonly Color Dust = new Color(0.75f, 0.65f, 0.5f);

    // The blow lands where the body's hands come down, a fixed spot in front of it, not on the target: it waits for
    // the slam to reach the ground, then hurts whatever stands there.
    const float BlowAhead = 0.15f;   // the shock goes on a little past the hands
    System.Collections.IEnumerator Smash(Blow damage, float radius)
    {
        while (_figure != null && _figure.InBlow && !_figure.Landed) yield return null;
        Vector3 at = _figure != null ? _figure.BlowPoint
            : transform.position + FacingDir * (BodyRadius + _stats.range * BattleWorld.Tile);
        SmashAt(at + FacingDir * BlowAhead, damage, radius);
    }

    // A shell in a high arc, to burst where its target will be by the time it is down.
    const float ShortestLob = 0.5f;
    static readonly Color Shell = new Color(0.1f, 0.1f, 0.12f);
    void Lob(IDamageable target) => Lob(target, DeathBlast.Show);

    // burst: shown where it comes down.
    void Lob(IDamageable target, System.Action<Vector3, float> burst)
    {
        Vector3 from = _figure != null && _figure.Muzzle != null ? _figure.Muzzle.position : transform.position + Vector3.up * Height;
        float flight = Mathf.Max(ShortestLob, Off(from, target.Position) / _stats.timing.projectileSpeed);
        Vector3 at = target is Component c && c.TryGetComponent(out Troop troop) ? troop.PositionIn(flight) : target.Position;
        BattleShell.Launch(from, at, flight, _attack.Blow.Damage, _stats.splash * (1f + _stats.wideBlast) * BattleWorld.Tile, Team, Shell, this,
            hitsAir: _stats.hitsAir, shown: burst);
    }

    // Its next shell, the ground burning after it where it bursts.
    bool FireBomb(IDamageable target)
    {
        if (target == null) return false;
        Spend();
        _skilling = true;
        var skill = _stats.skill;
        float perSecond = AttackPower * skill.damage, radius = skill.reach * (1f + _stats.wideBlast) * BattleWorld.Tile;
        int team = Team;
        Lob(target, (at, r) =>
        {
            DeathBlast.Show(at, r);
            Blaze.Start(at, radius, skill.seconds, perSecond, team, this);
        });
        return true;
    }

    // Whether a foe is so near that it can only hide its head.
    bool Cowers()
    {
        if (_stats.cowers <= 0f) return false;
        var near = NearestFoe();
        bool afraid = near != null && Gap(near._self, transform.position) - BodyRadius <= _stats.cowers * BattleWorld.Tile;
        if (_figure != null) _figure.Cowering = afraid;
        return afraid;
    }

    // Whom a blow at more than one can hurt.
    bool Catches(IDamageable d) =>
        d != null && d.IsAlive && d.Team != Teams.Universal && (_stats.hitsAir || !IsFlying(d)) && !IsPerched(d);

    // All before it, out to that far from its body.
    void Sweep(Blow damage, float reach)
    {
        CombatWorld.Instance.Overlap(transform.position, BodyRadius + reach, Team, Struck);
        foreach (var d in Struck)
            if (Catches(d) && Vector3.Dot(FacingDir, d.Position - transform.position) > 0f) Harm.Deal(d, damage, this);
    }

    // The way to strike along a strip at a foe: a little to the side of straight at him when that catches more of them with
    // him, no further than it takes.
    const int AsideMost = 20, AsideStep = 2;   // degrees
    Vector3 Fullest(IDamageable target, Vector3 from, float wide, float length)
    {
        Vector3 straight = target.Position - from, best = FacingDir;
        straight.y = 0f;
        if (straight.sqrMagnitude < 1e-6f) return best;
        straight.Normalize();
        int most = 0;
        for (int aside = 0; aside <= AsideMost; aside += AsideStep)
            for (int side = -1; side <= (aside > 0 ? 1 : -1); side += 2)
            {
                Vector3 way = Quaternion.Euler(0f, aside * side, 0f) * straight;
                CombatWorld.Instance.OverlapBox(from + way * (length * 0.5f), way, wide, length * 0.5f, Team, Struck);
                int caught = 0;
                bool him = false;
                foreach (var d in Struck)
                {
                    if (!d.IsAlive || d.Team == Teams.Universal || IsFlying(d) != IsFlying(target)) continue;
                    caught++;
                    him |= ReferenceEquals(d, target);
                }
                if (!him && aside > 0 || caught <= most) continue;
                (most, best) = (caught, way);
            }
        return most > 0 ? best : straight;
    }

    // All in a strip straight ahead of it, that long from its middle.
    void Crush(Vector3 way, float reach, float damage)
    {
        CombatWorld.Instance.OverlapBox(transform.position + way * (reach * 0.5f), way, SlamWide, reach * 0.5f, Team, Struck);
        foreach (var d in Struck)
            if (Catches(d)) Harm.Deal(d, damage, this);
    }

    void SmashAt(Vector3 at, Blow damage, float radius)
    {
        at.y = 0f;
        CombatWorld.Instance.Overlap(at, radius, Team, Struck);
        foreach (var d in Struck)
        {
            if (!Catches(d)) continue;
            Harm.Deal(d, damage.Times(Harm.Fade(d, at, radius, 0.5f)), this);
        }
        BlastMark.Show(at, radius, Dust);
    }

    // Hit: an idle troop turns on the attacker. A defender rouses its whole group, every defender posted near it.
    void HitBy(object source)
    {
        // A base's guards are part of the base, not something to go after: hit by one, the troop carries on.
        if (source is Watchtower w && w != null && _world.IsBase(w.gameObject)) return;
        // Unity's own null test: a shot outlives the troop that fired it, and a destroyed one must read as gone
        // (?. would call into it and throw).
        var from = source as Component;
        if (from == null) return;
        var attacker = from.GetComponent<Damageable>();
        if (attacker == null || !attacker.IsAlive || attacker.Team == Team) return;
        if (_role == TroopRole.Defensive && !_attackers.Contains(attacker)) RouseGroup(attacker);
        else See(attacker);
    }

    // Hit from beyond its sight: the attacker joins what the troop sees, to be chosen like anything else in view.
    void See(IDamageable attacker)
    {
        _attackers.RemoveAll(a => a == null || !a.IsAlive);
        if (!_attackers.Contains(attacker)) _attackers.Add(attacker);
    }

    void RouseGroup(IDamageable attacker)
    {
        var group = new List<Troop> { this };
        for (int i = 0; i < group.Count; i++)
            foreach (var t in All)
            {
                if (t == null || group.Contains(t) || t.Team != Team || t._role != TroopRole.Defensive) continue;
                if ((t._post - group[i]._post).sqrMagnitude <= GroupLink * GroupLink) group.Add(t);
            }
        foreach (var t in group) t.See(attacker);
    }

    // ---- standing and walking: on the squares of the board (BattleBoard).

    const float Lean = 0.3f;         // how far out of the middle of its square it steps to close with its foe
    const float AskAgain = 0.1f;     // held up, it looks for a way this often
    const float Patience = 0.2f;     // held up this long, it goes round those it was waiting for
    const float ShutFor = 1f;        // a foe with no way to it is left aside this long for any other
    const float LeftAside = 50000f;  // how far off it is then counted, squared
    const float QueueNear = 3f;      // squares
    const float ShoveSpeed = 4f;

    BattleBoard Board => _world.Board;
    int _cell = BattleBoard.None;    // its square
    int _left = BattleBoard.None;    // the one it is coming out of: still its own until it is nearer the next
    float _ask, _waited;             // seconds until it looks for a way again, and since it last had one
    IDamageable _shut;
    float _shutFor;
    Vector3 _shoved;                 // how far it has still to slide

    public Vector3 Velocity { get; private set; }
    public Vector3 FacingDir { get; private set; } = Vector3.right;
    public float BodyRadius { get; private set; }

    // Walking on, or held up only for a moment, so its square will soon be free.
    public bool Marching { get; private set; }

    // Whether a friend may already come into the square it is walking out of: right behind it, at no greater pace, and not across its
    // way. Where it goes is its own already, so it will not stop.
    const float RoomBehind = 0.9f;   // squares between the two
    public bool MakesWay(int cell, Troop friend)
    {
        if (_left != cell || Team != friend.Team || Velocity == Vector3.zero || MoveSpeed < friend.MoveSpeed - 0.01f) return false;
        Vector3 mine = transform.position, his = friend.transform.position;
        return Off(mine, his) >= Board.Side * RoomBehind && Vector3.Dot(Board.At(_cell) - Board.At(cell), Board.At(cell) - his) >= 0f;
    }

    // The square it is walking to, to stand and strike from, and when it will be there: its friends leave it that one.
    public int Heading { get; private set; } = BattleBoard.None;
    public float HeadingAt { get; private set; }
    int _spot = BattleBoard.None;    // the same, kept from one look for a way to the next

    // Held up for long enough that a barrier in the way becomes worth biting.
    bool Stuck => _waited >= StuckAfter;

    public void Face(Vector3 way)
    {
        way.y = 0f;
        if (way.sqrMagnitude > 1e-6f) FacingDir = way.normalized;
    }

    // Put down at a spot. Its square there is taken when it next has to move: before a fight there are none.
    public void PutAt(Vector3 at)
    {
        LeaveBoard();
        transform.position = at;
    }

    void LeaveBoard()
    {
        if (_world == null || Board == null) return;
        Board.Leave(this, _cell);
        Board.Leave(this, _left);
        _cell = _left = _spot = BattleBoard.None;
    }

    // Everyone's at once, or the first to walk would take the square another is standing in.
    static void Settle()
    {
        foreach (var t in All)
            if (t != null && t._cell == BattleBoard.None && !t._perched && t._self.IsAlive && t._world != null)
                t.Marching = t.Claim(t.transform.position);   // all set off together: nobody ahead is in the way yet
    }

    bool Claim(Vector3 near)
    {
        int cell = Board.Free(near, this);
        if (cell == BattleBoard.None || !Board.Take(this, cell)) return false;
        if (cell != _cell) Board.Leave(this, _cell);
        if (cell != _left) Board.Leave(this, _left);
        (_cell, _left) = (cell, BattleBoard.None);
        return true;
    }

    // Pushed by a blow, this far over the ground. Far enough, and it comes down in a free square there; a light one only
    // knocks it off its stand for a moment.
    public void Shove(Vector3 by)
    {
        by.y = 0f;
        if (_perched || Planted || _unstoppable || Down || _aloft > 0f || _cell == BattleBoard.None) return;
        if (by.magnitude < Board.Side * 0.5f) { _shoved = by; return; }
        float far = BattleWorld.ClearWay(transform.position, by.normalized, by.magnitude, Team);
        if (Claim(transform.position + by.normalized * far)) _shoved = Vector3.Scale(Board.At(_cell) - transform.position, new Vector3(1f, 0f, 1f));
    }

    // Carried along by the wind.
    public void Drift(Vector3 by)
    {
        if (_unstoppable || !BattleWorld.Stands(transform.position + by, Team)) return;
        transform.position += by;
        if (_cell != BattleBoard.None && Board.CellOf(transform.position) != _cell) Claim(transform.position);
    }

    // Where it is walking to: within reach of a target, or this near a spot.
    IDamageable _goal;
    Troop _goalTroop;
    Vector2 _goalHalf;
    Vector3 _goalSpot;
    float _goalNear;

    bool WalkTo(IDamageable target, float dt)
    {
        if (!ReferenceEquals(target, _goal))
        {
            _goal = target;
            _goalTroop = (target as Component)?.GetComponent<Troop>();
            _goalHalf = RectHalf(target);
            _spot = BattleBoard.None;
        }
        _goalSpot = target.Position;
        return Walk(dt);
    }

    bool WalkTo(Vector3 spot, float near, float dt)
    {
        if (_goal != null) _spot = BattleBoard.None;
        _goal = null;
        (_goalSpot, _goalNear) = (spot, near);
        return Walk(dt);
    }

    // Whether a square is one it is walking to. Asked by its foes too, when the one it last walked to may be gone: then it is the spot
    // where that one stood.
    public bool There(int cell) => _goal as Component != null ? Reaches(_goal, _goalTroop, _goalHalf, cell) || Bound(_goalTroop) && Shoots && Covers(cell, Board.At(_goalTroop._cell)) : Off(Board.At(cell), _goalSpot) <= _goalNear;

    bool Shoots => _stats.timing.projectileSpeed > 0f;
    static bool Bound(Troop foe) => foe != null && foe._cell != BattleBoard.None && foe.Velocity != Vector3.zero;   // on its way to the middle of its square
    bool Covers(int cell, Vector3 foe) => Off(Board.At(cell), foe) - _goal.HitRadius - BodyRadius <= Range;

    // Its foe is walking up and one more square brings it into range: one that shoots lets it come, or the two together
    // would end up a square or two nearer than it shoots.
    bool Comes()
    {
        if (!Shoots || _goal == null || !Bound(_goalTroop) || _goalTroop.There(_goalTroop._cell)) return false;
        Vector3 mine = Board.At(_cell), at = Board.At(_goalTroop._cell), way = mine - at;
        way.y = 0f;
        return Vector3.Dot(_goalTroop.Velocity, way) > 0f && Covers(_cell, at + way.normalized * Board.Side);
    }

    // One step on. True once it stands where it was going.
    bool Walk(float dt)
    {
        // Past half way into its square it may turn to the next: so it cuts the corners and never stops on the way.
        if (_left == BattleBoard.None)
        {
            if (There(_cell) || Comes())
            {
                _waited = 0f;
                Marching = true;
                (_spot, Heading, HeadingAt) = (_cell, _cell, Time.time);
                return Step(Board.At(_cell), dt);
            }
            _ask -= dt;
            if (_ask <= 0f)
            {
                int next = Board.Next(this, _cell, _goalSpot, _waited < Patience, _spot, out _spot, out float seconds);
                bool arrives = _spot != BattleBoard.None;
                HeadingAt = Time.time + seconds;
                if (!arrives && _goalTroop != null && _goal != null) (_shut, _shutFor) = (_goal, ShutFor);
                // No room at its foe and right behind those who have it: it waits there for its turn.
                if (!arrives && Off(Board.At(_cell), _goalSpot) <= Board.Side * QueueNear) next = _cell;
                if (next != _cell && Board.Take(this, next))
                {
                    (_left, _cell) = (_cell, next);
                    _ask = _waited = 0f;
                }
                else _ask = AskAgain;
            }
        }
        // Held up it goes on to the middle of its square, but takes no step back for it.
        Vector3 middle = Board.At(_cell);
        bool stands = _left == BattleBoard.None && Vector3.Dot(middle - transform.position, FacingDir) <= 0f || Step(middle, dt);
        if (stands) _waited += dt;
        Marching = !stands || _waited < Patience;
        Heading = _spot;
        return false;
    }

    // Straight on toward a spot. True when it is there.
    bool Step(Vector3 to, float dt)
    {
        Vector3 at = transform.position, way = new Vector3(to.x - at.x, 0f, to.z - at.z);
        float left = way.magnitude, go = MoveSpeed * dt;
        bool there = left <= Mathf.Max(go, 1e-3f);
        if (there) transform.position = at + way;
        else
        {
            way /= left;
            transform.position = at + way * go;
            Velocity = way * MoveSpeed;
            Face(way);
        }
        if (_left != BattleBoard.None && Off(transform.position, Board.At(_cell)) <= Off(transform.position, Board.At(_left)))
        {
            Board.Leave(this, _left);
            _left = BattleBoard.None;
        }
        return there;
    }

    static float Off(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // Whether it hits a target from where it stands: one in a square beside its own always, whatever the size of the two;
    // further off, by its range, from edge to edge.
    bool InReach(IDamageable target) => _perched || _cell == BattleBoard.None
        ? Gap(target, transform.position) - BodyRadius <= Range
        : _left == BattleBoard.None && Reaches(target, (target as Component)?.GetComponent<Troop>(), RectHalf(target), _cell);

    // One that poisons, its blow landed, turns to another in its reach not poisoned yet, the nearest such; with none, it keeps
    // the one it struck, or, that one gone or out of reach, chooses as it always does.
    public void Spread()
    {
        Troop best = null;
        float nearest = float.MaxValue;
        foreach (var t in All)
        {
            if (t == null || t.Team == Team || !t._self.IsAlive || !Reachable(t._self) || Poison.On(t._self) || !InReach(t._self)) continue;
            float d = Off(t.transform.position, transform.position);
            if (d < nearest) (best, nearest) = (t, d);
        }
        if (best != null)
        {
            if (!ReferenceEquals(best._self, _target)) { _ask = 0f; _onBuilding = false; }
            _target = best._self;
            _locked = true;
        }
        else if (!Valid(_target) || !InReach(_target))
        {
            _locked = false;
            _rescan = 0f;
        }
    }

    // Readied, a split in the ground reaches as far as it runs.
    float Range => (_readied && HasSkill && _stats.skill.kind == SkillKind.Rift ? _stats.skill.reach : _stats.range) * BattleWorld.Tile;

    bool Reaches(IDamageable target, Troop troop, Vector2 half, int cell)
    {
        if (troop != null && Board.Beside(cell, troop._cell)) return true;
        float gap = Gap(target, Board.At(cell), half);
        return gap - BodyRadius <= Range || troop == null && gap <= Board.Side * 0.9f;
    }

    // Up to its target: to a square it reaches it from, then, one that strikes hand to hand, a little out of the middle of it
    // to close with the other. Once it is striking it stands. True when it can strike.
    bool Close(IDamageable target, float dt)
    {
        if (!InReach(target)) { WalkTo(target, dt); return false; }
        _waited = 0f;
        Vector3 stand = Stand(target);
        if (_locked)
        {
            if (Off(transform.position, stand) > Lean * 0.25f) Step(stand, dt);
            return true;
        }
        return Step(stand, dt);
    }

    // How far from the middle of another it stands to strike it: its whole reach between the two bodies.
    float Apart(float otherRadius) => BodyRadius + otherRadius + Range;

    Vector3 Stand(IDamageable target)
    {
        Vector3 mine = Board.At(_cell);
        if (_stats.timing.projectileSpeed > 0f) return mine;
        var foe = (target as Component)?.GetComponent<Troop>();
        // One already striking is where he stands, out of the middle of his square by then; one still coming will be in the middle of his.
        bool coming = foe != null && foe._cell != BattleBoard.None && !foe._locked;
        Vector3 at = coming ? Board.At(foe._cell) : target.Position;
        Vector2 half = RectHalf(target);
        if (half.x > 0f) at = new Vector3(Mathf.Clamp(mine.x, at.x - half.x, at.x + half.x), 0f, Mathf.Clamp(mine.z, at.z - half.y, at.z + half.y));
        Vector3 way = at - mine;
        way.y = 0f;
        float off = way.magnitude, over = off - Apart(half.x > 0f ? 0f : target.HitRadius);
        if (over <= 0f || off < 1e-3f) return mine;
        // Two that come at each other go half the way each.
        if (coming && ReferenceEquals(foe._target, _self) && foe._stats.timing.projectileSpeed <= 0f) over *= 0.5f;
        return mine + way / off * Mathf.Min(over, Lean);
    }

    // Where it will be standing so many seconds from now, as far as can be told: it walks its way on, turns to what comes
    // into its view, and stays where it gets to grips with it. Hostile troops are taken to keep walking as they do now.
    const float ForecastStep = 0.2f;
    public Vector3 PositionIn(float seconds)
    {
        Vector3 at = transform.position;
        if (_doll || _perched || Waiting || Fighting || _onBuilding && Valid(_target)) return at;
        if (_axe != null) return Vector3.MoveTowards(at, new Vector3(_axe.Spot.x, at.y, _axe.Spot.z), MoveSpeed * seconds);
        float range = Mathf.Max(Range, _world.Board.Side - 2f * BodyRadius);
        Vector3? waypoint = _waypoint;
        for (float t = Mathf.Max(0f, _deploying, _frozen); t < seconds; t += ForecastStep)
        {
            Vector3 toward = Vector3.zero;
            float nearest = Sight;
            void Look(IDamageable d, Vector3 moved)
            {
                if (d == null || !d.IsAlive || !Reachable(d)) return;
                float gap = Gap(d, at - moved) - BodyRadius;
                if (gap >= nearest) return;
                nearest = gap;
                toward = d.Position + moved - at;
            }
            foreach (var other in All)
                if (other != null && other.Team != Team) Look(other._self, other.Velocity * t);
            foreach (var s in _world.Structures)
                if (!_world.TroopsOnly && s != null && !s.Barrier && s.Health.Team != Team && s.Health.Team != Teams.Universal) Look(s.Health, Vector3.zero);
            if (nearest <= range) break;

            if (waypoint.HasValue && new Vector2(waypoint.Value.x - at.x, waypoint.Value.z - at.z).magnitude <= WaypointReach) waypoint = null;
            Vector2 way = nearest < Sight ? Flat(toward)
                : _role != TroopRole.Offensive ? Vector2.zero
                : waypoint.HasValue ? Flat(waypoint.Value - at)
                : (_world.TroopsOnly ? NearestFoe(toGoFor: true)?._self : HostileBase) is Damageable ahead ? Flat(ahead.Position - at)
                : Vector2.zero;
            at += new Vector3(way.x, 0f, way.y) * (MoveSpeed * Mathf.Min(ForecastStep, seconds - t));
        }
        return at;
    }

    static Vector2 RectHalf(IDamageable t) =>
        t is Component c && c.TryGetComponent<BattleStructure>(out var s) ? s.RectHalf : Vector2.zero;

    // How far a point is from a target's outline: its square's (or the ship's oblong's) walls, or its round body's rim.
    static float Gap(IDamageable t, Vector3 from) => Gap(t, from, RectHalf(t));

    static float Gap(IDamageable t, Vector3 from, Vector2 half)
    {
        Vector3 d = from - t.Position;
        if (half.x <= 0f) return new Vector2(d.x, d.z).magnitude - t.HitRadius;
        float dx = Mathf.Max(Mathf.Abs(d.x) - half.x, 0f), dz = Mathf.Max(Mathf.Abs(d.z) - half.y, 0f);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    float Sight => _stats.sight * BattleWorld.Tile;

    // A melee blow reaches neither a tower up on a bastion, a troop in the air nor a defender up on a hut; only troops
    // that shoot do. A troop still on its base's steps is no one's target.
    bool Reachable(IDamageable t) =>
        !IsInYard(t) && !(t is Component body && body != null && body.TryGetComponent(out Troop troop) && troop.Down)
        && (_stats.timing.projectileSpeed > 0f
            || !(IsFlying(t) || IsPerched(t) || t is Component c && c.GetComponentInParent<BattleStructure>() is BattleStructure s && s.Raised));

    bool Valid(IDamageable t)
    {
        if (t == null || !t.IsAlive || !Reachable(t)) return false;
        if (_world.TroopsOnly && IsStructure(t)) return false;
        // A defender cannot walk up to anything: only what is already within its reach is worth choosing.
        if (_perched && Gap(t, transform.position) - BodyRadius > _stats.range * BattleWorld.Tile) return false;
        // A barrier is gone round, through the gap it leaves; only one held up by it bites it.
        if (!Stuck && t is Component w && w.GetComponentInParent<BattleStructure>() is BattleStructure wall && wall.Barrier)
            return false;
        bool attacker = _attackers.Contains(t);
        // Measured to its edge, as it is seen: a square base's walls, a round body's rim.
        float keep = Sight * (attacker ? ProvokedReach : 1.2f);
        if (Gap(t, transform.position) > keep) return false;
        if (_role == TroopRole.Defensive && !attacker)
        {
            float leash = Sight * LeashFactor;
            if ((t.Position - _post).sqrMagnitude > leash * leash) return false;
        }
        return true;
    }

    // Out of what it sees and whatever hit it from beyond its sight: a flyer it can reach first, then the nearest (Choice).
    // troopsOnly: buildings left out, for a troop striking one to look for a troop to turn to.
    IDamageable FindTarget(bool troopsOnly = false)
    {
        CombatWorld.Instance.Overlap(transform.position, Sight, Team, Buffer);
        _attackers.RemoveAll(a => a == null || !a.IsAlive);
        foreach (var a in _attackers) if (!Buffer.Contains(a)) Buffer.Add(a);
        // A square base reaches out past the round body the search sees by its corners: looked at by its walls.
        var hostileBase = Team == Teams.Player ? _world.EnemyBase : _world.PlayerBase;
        if (hostileBase != null && hostileBase.Health.IsAlive && !Buffer.Contains(hostileBase.Health)
            && Gap(hostileBase.Health, transform.position) <= Sight)
            Buffer.Add(hostileBase.Health);

        IDamageable best = null;
        float bestScore = float.MaxValue;
        foreach (var d in Buffer)
        {
            if (d == null || !d.IsAlive || d.Team == Teams.Universal) continue;
            if (!Valid(d)) continue;

            float score = Choice(d, (d as Component)?.GetComponent<Troop>());
            bool structure = IsStructure(d);
            if (troopsOnly && structure) continue;
            if (_stats.priority == TargetPriority.StructuresFirst && !structure) score += 10000f;
            if (d is Component c && c.GetComponentInParent<BattleStructure>() is BattleStructure s && s.Loot) score += 100000f;   // loot comes last
            if (ReferenceEquals(d, _shut)) score += LeftAside;
            if (IsFlying(d)) score -= 100000f;   // few things can reach a flyer, so whatever can, does

            if (score < bestScore) { bestScore = score; best = d; }
        }
        return best;
    }

    static bool IsStructure(IDamageable d) => (d as Component) != null && ((Component)d).GetComponentInParent<BattleStructure>() != null;

    static Vector2 Flat(Vector3 v) => v.sqrMagnitude > 1e-6f ? new Vector2(v.x, v.z).normalized : Vector2.zero;
}
