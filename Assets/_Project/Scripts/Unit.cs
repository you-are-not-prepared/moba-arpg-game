using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moba
{
    // Neutral: map objectives (game#51). Enemies of both teams, but they never start a fight, and nothing picks
    // them as a target by itself (FindClosestEnemy); heroes attack them on purpose.
    public enum Team { Blue, Red, Neutral }

    // Monster: a neutral objective's unit (the Juggernaut, the Guardian...).
    // Wall: a cracked wall that heroes can break (Breach, game#82); neutral, and only heroes and summons hurt it.
    public enum UnitKind { Hero, Creep, Tower, Core, Monster, Summon, Wall }

    // Changes the damage a unit deals (e.g. a hero passive). Registered with Unit.AddDamageModifier.
    public interface IOutgoingDamageModifier
    {
        float ModifyOutgoingDamage(Unit target, float amount);
    }

    // Takes damage before health does (a shield, a parry). Registered with Unit.AddAbsorber.
    public interface IDamageAbsorber
    {
        // Returns what's left of `amount` after absorbing.
        float Absorb(float amount, Unit source);
    }

    // Anything on the map that has a team and health and can be targeted.
    // Pivot is at the unit's feet; distances are measured edge-to-edge on the XZ plane.
    public class Unit : MonoBehaviour
    {
        static readonly List<Unit> s_All = new();
        public static IReadOnlyList<Unit> All => s_All;

        // (victim, killer). The killer is whoever landed the last hit and may be null.
        public static event Action<Unit, Unit> AnyDied;
        public event Action<Unit, Unit> Died;
        // (victim, source, health actually removed). The source may be null.
        public static event Action<Unit, Unit, float> AnyDamaged;
        // (victim, source, damage, its type, where to show it): every hit, for damage numbers. Raised where the damage
        // is dealt and, on game-server clients, from the server's message (NetworkMatch).
        public static event Action<Unit, Unit, float, DamageType, Vector3> AnyDamageNumber;

        public Team team;
        public UnitKind kind;
        public float maxHealth = 100f;
        [Tooltip("Footprint radius, used for edge-to-edge range checks.")]
        public float radius = 0.5f;
        [Tooltip("Height above the pivot where the health bar is drawn.")]
        public float barHeight = 2f;
        [Tooltip("While ALL of these are alive, this unit can't be damaged or targeted (the outer tower protects the inner " +
                 "tower; every lane's inner tower protects the core, so losing any one exposes it).")]
        public Unit[] protectedBy = System.Array.Empty<Unit>();
        public bool destroyOnDeath = true;
        [Tooltip("Never picked by FindClosestEnemy (creeps, towers, turrets, attack-move): a ward. Ordered attacks still work.")]
        public bool ignoredByAutoTarget;
        [Tooltip("Vision radius this unit gives its team (fog of war). 0 = none.")]
        public float sightRadius;
        // Sees as far at night as by day (Gloamwood), like a tower: a Sentry ward sets it.
        [System.NonSerialized] public bool fullSightAtNight;
        [Tooltip("Heroes: their base damage type (set from the HeroDefinition). Typed hits on them get the elemental " +
                 "matchup (see DamageTypes); None takes every type normally.")]
        public DamageType baseDamageType;
        // Heroes: resistances per type (DamageTypes.All order, set from the HeroDefinition). They only change the damage
        // this unit takes: +0.25 = 25% less from that type, -0.1 = 10% more.
        [NonSerialized] public float[] resistances;
        // The Pinning mod can't root this unit again before this time (Time.time).
        [NonSerialized] public float PinnedUntil;

        [Header("Bounty (paid to the hero that lands the last hit)")]
        public int goldBounty;
        public float xpBounty;

        readonly List<IOutgoingDamageModifier> _damageModifiers = new();
        readonly List<IDamageAbsorber> _absorbers = new();

        // Multiplies all damage this unit takes (0.6 = 40% less; timed buffs such as Unbreakable).
        [NonSerialized] public float incomingDamageMultiplier = 1f;
        // Heroes only: when each enemy hero last damaged this unit (for assists).
        readonly Dictionary<Unit, float> _lastHitByHero = new();

        public float Health { get; private set; }
        public bool IsAlive => Health > 0f;
        // False while the unit is hidden in the local player's fog of war (set by FogOfWar).
        public bool IsVisibleToPlayer { get; set; } = true;
        // Seen in brush until this time (Time.time) after attacking or casting (see Vision.Expose).
        [NonSerialized] public float ExposedUntil;
        // Game-server clients: the server says the unit is exposed.
        [NonSerialized] public bool ExposedFromServer;
        public bool IsTargetable => IsAlive && !IsProtected;
        // Towers, cores and cracked walls: they never move, are always seen, and statuses don't affect them.
        public bool IsStructure => kind == UnitKind.Tower || kind == UnitKind.Core || kind == UnitKind.Wall;

        bool IsProtected
        {
            get
            {
                if (protectedBy == null || protectedBy.Length == 0) return false;
                foreach (Unit p in protectedBy)
                    if (p == null || !p.IsAlive) return false;
                return true;
            }
        }

        public Vector3 AimPoint => transform.position + Vector3.up * (barHeight * 0.5f);

        void Awake() => Health = maxHealth;
        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        // Shieldbreaker (mod): while a spell hit is dealt, shields take this many times the damage (SpellHit sets it).
        public static float ShieldDamageMultiplier = 1f;

        // `type`: the hit's damage type (None for auto attacks and untyped damage).
        public void TakeDamage(float amount, Unit source, DamageType type = DamageType.None) =>
            ApplyDamage(amount, source, type, false);

        // Damage an ally passed on (Torvald's Bulwark): the source's bonuses are already in it, and it isn't passed on again.
        public void TakeSharedDamage(float amount, Unit source, DamageType type) => ApplyDamage(amount, source, type, true);

        void ApplyDamage(float amount, Unit source, DamageType type, bool shared)
        {
            // On a game-server client the server deals all damage; health arrives through NetworkUnit.
            if (!IsTargetable || Net.NetSession.IsRemoteClient) return;
            if (source != null && !shared) amount = source.ModifyOutgoingDamage(this, amount);
            // A hero hit by an enemy near a Bulwark ally takes only part of it.
            if (!shared && kind == UnitKind.Hero && source != null && source.team != team)
                amount = BulwarkPassive.TakeShare(this, amount, source, type);
            // Soul Link: the linker takes its share too.
            if (!shared && kind == UnitKind.Hero && source != null && source.team != team)
                amount = SoulLink.TakeShare(this, amount, source, type);
            amount *= DamageTypes.Matchup(type, baseDamageType) * Mathf.Max(0f, 1f - Resistance(type)) * incomingDamageMultiplier;
            Unit credited = Turret.Credit(source);
            if (kind == UnitKind.Hero && credited != null && credited.kind == UnitKind.Hero && credited.team != team)
                _lastHitByHero[credited] = Time.time;
            float shieldX = shared ? 1f : Mathf.Max(0.01f, ShieldDamageMultiplier);
            for (int i = _absorbers.Count - 1; i >= 0 && amount > 0f; i--)
            {
                if (i >= _absorbers.Count) continue;
                IDamageAbsorber a = _absorbers[i];
                amount = shieldX != 1f && a is Shield ? a.Absorb(amount * shieldX, source) / shieldX : a.Absorb(amount, source);
            }
            if (amount <= 0f) return;
            // Second Bloom: a blessed unit survives a killing hit.
            if (amount >= Health) amount = Blessing.Save(this, amount);
            if (amount <= 0f) return;
            float dealt = Mathf.Min(amount, Health); // overkill doesn't count
            Health = Mathf.Max(0f, Health - amount);
            if (dealt > 0f)
            {
                AnyDamaged?.Invoke(this, source, dealt);
                AnyDamageNumber?.Invoke(this, source, dealt, type, AimPoint);
            }
            if (Health <= 0f) Die(credited);
        }

        // 0.25 for a +25% resistance; 0 for untyped damage and units without resistances. Less while shredded (mod).
        public float Resistance(DamageType type)
        {
            int i = DamageTypes.Index(type);
            return (i >= 0 && resistances != null && i < resistances.Length ? resistances[i] : 0f) - Shred.Lost(this, type);
        }

        // Culling (mod): the unit dies outright, credited to `source` (Second Bloom can still save it).
        public void Cull(Unit source)
        {
            if (!IsTargetable || !IsAlive || Net.NetSession.IsRemoteClient) return;
            if (Blessing.Save(this, Health) <= 0f) return;
            Unit credited = Turret.Credit(source);
            float dealt = Health;
            Health = 0f;
            AnyDamaged?.Invoke(this, source, dealt);
            AnyDamageNumber?.Invoke(this, source, dealt, DamageType.None, AimPoint);
            Die(credited);
        }

        // A blinded attack that missed (Blind): shown as "miss" (an amount of 0), also on game-server clients.
        public static void ShowMiss(Unit victim, Unit source)
        {
            if (victim != null) AnyDamageNumber?.Invoke(victim, source, 0f, DamageType.None, victim.AimPoint);
        }

        // Game-server clients: a hit the server dealt, for damage numbers.
        public static void ShowDamageFromServer(Unit victim, Unit source, float amount, DamageType type, Vector3 at) =>
            AnyDamageNumber?.Invoke(victim, source, amount, type, at);

        // Game-server clients: the server's current numbers (see NetworkUnit).
        public void SetHealthFromServer(float health, float max)
        {
            maxHealth = max;
            Health = Mathf.Clamp(health, 0f, max);
        }

        public void AddDamageModifier(IOutgoingDamageModifier modifier)
        {
            if (!_damageModifiers.Contains(modifier)) _damageModifiers.Add(modifier);
        }

        public void RemoveDamageModifier(IOutgoingDamageModifier modifier) => _damageModifiers.Remove(modifier);

        public void AddAbsorber(IDamageAbsorber absorber)
        {
            if (!_absorbers.Contains(absorber)) _absorbers.Add(absorber);
        }

        public void RemoveAbsorber(IDamageAbsorber absorber) => _absorbers.Remove(absorber);

        float ModifyOutgoingDamage(Unit target, float amount)
        {
            foreach (IOutgoingDamageModifier m in _damageModifiers) amount = m.ModifyOutgoingDamage(target, amount);
            return amount;
        }

        public void ResetHealth()
        {
            Health = maxHealth;
            _lastHitByHero.Clear();
        }

        // Whether `hero` damaged this unit within the last `seconds` (assists).
        public bool WasDamagedBy(Unit hero, float seconds) =>
            hero != null && _lastHitByHero.TryGetValue(hero, out float time) && Time.time - time <= seconds;

        // Wither halves heals; `ignoreWither` is for resets, not healing (a neutral leashing home).
        public void Heal(float amount, bool ignoreWither = false)
        {
            if (IsAlive) Health = Mathf.Min(maxHealth, Health + amount * (ignoreWither ? 1f : Wither.HealingMultiplier(this)));
        }

        // Raises max health and grants the same amount of current health (e.g. on level-up).
        public void AddMaxHealth(float amount)
        {
            maxHealth += amount;
            if (IsAlive) Health += amount;
        }

        void Die(Unit killer)
        {
            Died?.Invoke(this, killer);
            AnyDied?.Invoke(this, killer);
            if (destroyOnDeath) Destroy(gameObject);
        }

        public bool IsEnemyOf(Unit other) => other.team != team;

        public float EdgeDistanceTo(Unit other)
        {
            Vector3 d = other.transform.position - transform.position;
            d.y = 0f;
            return d.magnitude - radius - other.radius;
        }

        // Closest targetable enemy within `range` (edge-to-edge), optionally filtered. Stealthed enemies don't count,
        // and neither do neutrals unless asked for (towers, creeps and attack-move leave objectives alone).
        public Unit FindClosestEnemy(float range, Func<Unit, bool> filter = null, bool includeNeutrals = false)
        {
            Unit best = null;
            float bestDist = range;
            foreach (Unit u in s_All)
            {
                if (u.team == team || !u.IsTargetable || u.ignoredByAutoTarget || Stealth.IsHiddenFrom(u, team)) continue;
                if (u.team == Team.Neutral && !includeNeutrals) continue;
                if (filter != null && !filter(u)) continue;
                float d = EdgeDistanceTo(u);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = u;
                }
            }
            return best;
        }
    }
}
