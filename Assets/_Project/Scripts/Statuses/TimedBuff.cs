using Moba.Abilities;
using UnityEngine;
using UnityEngine.AI;

namespace Moba
{
    // A timed change to attack speed, movement speed and damage taken, from a shop spell (Rally, Empower, Challenge,
    // Riposte, Vanish). Unlike Buff (ultimates, one at a time) these stack: one component per key, and casting the
    // same spell again refreshes its own. Movement speed can fade out over its own, shorter time (Rally's burst).
    // A ring under the unit shows the ones that ask for it; game-server clients only show that ring (SyncFromServer).
    public class TimedBuff : MonoBehaviour, IOutgoingDamageModifier
    {
        [System.Serializable]
        public struct Stats
        {
            // 0.2 = 20% more attack speed.
            public float AttackSpeed;
            // 0.3 = 30% faster, -0.5 = half speed.
            public float MoveSpeed;
            // Seconds the movement speed lasts, fading to nothing (0 = the whole time, no fade).
            public float MoveSpeedSeconds;
            // 0.3 = takes 30% less damage.
            public float DamageReduction;
            // 0.15 = deals 15% more damage (the Guardian's Blessing).
            public float Damage;
            // Health healed every second (on the server, or offline).
            public float HealthPerSecond;
            // Mana restored every second (an Essence Shard's Renewal).
            public float ManaPerSecond;
        }

        const string ServerKey = "server";

        Unit _unit;
        NavMeshAgent _agent;
        Attacker _attacker;
        string _key;
        Stats _stats;
        float _remaining, _elapsed;
        float _speedApplied = 1f;
        bool _statsApplied;
        StatusRing _ring;

        public string Key => _key;

        public static void Apply(Unit unit, string key, float duration, in Stats stats, bool showRing = true)
        {
            if (unit == null || !unit.IsAlive || duration <= 0f) return;
            TimedBuff buff = Find(unit, key) ?? unit.gameObject.AddComponent<TimedBuff>();
            buff._key = key;
            buff.RemoveStats();
            buff._stats = stats;
            buff._remaining = duration;
            buff._elapsed = 0f;
            buff.AddStats();
            if (showRing) buff.EnsureRing();
            buff._ring?.Show(showRing);
            buff.enabled = true;
        }

        // Ends the buff with this key early (Vanish's speed when stealth breaks).
        public static void Remove(Unit unit, string key)
        {
            TimedBuff buff = Find(unit, key);
            if (buff != null) buff.enabled = false;
        }

        // Whether a buff with this key is running (a marker a passive looks for, e.g. High Voltage).
        public static bool Has(Unit unit, string key)
        {
            TimedBuff buff = Find(unit, key);
            return buff != null && buff.enabled;
        }

        // Whether any buff with a ring is running (synced to clients as one flag).
        public static bool AnyShown(Unit unit)
        {
            if (unit == null) return false;
            foreach (TimedBuff b in unit.GetComponents<TimedBuff>())
                if (b.enabled && b._ring != null && b._key != ServerKey) return true;
            return false;
        }

        // Game-server clients: a ring while the server reports any buff.
        public static void SyncFromServer(Unit unit, bool shown)
        {
            TimedBuff buff = Find(unit, ServerKey);
            if (!shown)
            {
                if (buff != null) buff.enabled = false;
                return;
            }
            if (buff != null && buff.enabled) return;
            buff ??= unit.gameObject.AddComponent<TimedBuff>();
            buff._key = ServerKey;
            buff._stats = default;
            buff._remaining = float.PositiveInfinity;
            buff.EnsureRing();
            buff._ring.Show(true);
            buff.enabled = true;
        }

        static TimedBuff Find(Unit unit, string key)
        {
            if (unit == null) return null;
            foreach (TimedBuff b in unit.GetComponents<TimedBuff>())
                if (b._key == key) return b;
            return null;
        }

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _agent = GetComponent<NavMeshAgent>();
            _attacker = GetComponent<Attacker>();
        }

        void EnsureRing()
        {
            _ring ??= new StatusRing(_unit, "Buff", SpellLook.ColorsOf(_unit)[0], 0.9f, 0.05f, 0.2f);
        }

        void Update()
        {
            _ring?.Tick();
            _remaining -= Time.deltaTime;
            _elapsed += Time.deltaTime;
            if (_remaining <= 0f || !_unit.IsAlive)
            {
                enabled = false;
                return;
            }
            if (_stats.HealthPerSecond > 0f && !Net.NetSession.IsRemoteClient) _unit.Heal(_stats.HealthPerSecond * Time.deltaTime);
            if (_stats.ManaPerSecond > 0f && !Net.NetSession.IsRemoteClient && TryGetComponent(out AbilityCaster caster))
                caster.RestoreMana(_stats.ManaPerSecond * Time.deltaTime);
            if (_stats.MoveSpeedSeconds > 0f && _statsApplied)
            {
                float left = Mathf.Clamp01(1f - _elapsed / _stats.MoveSpeedSeconds);
                SetSpeed(1f + _stats.MoveSpeed * left);
            }
        }

        void OnDisable()
        {
            RemoveStats();
            _ring?.Show(false);
        }

        void AddStats()
        {
            if (_attacker != null) _attacker.attackSpeedMultiplier *= 1f + _stats.AttackSpeed;
            _unit.incomingDamageMultiplier *= 1f - _stats.DamageReduction;
            if (_stats.Damage != 0f) _unit.AddDamageModifier(this);
            _speedApplied = 1f;
            SetSpeed(1f + _stats.MoveSpeed);
            _statsApplied = true;
        }

        void RemoveStats()
        {
            if (!_statsApplied) return;
            _statsApplied = false;
            if (_attacker != null) _attacker.attackSpeedMultiplier /= 1f + _stats.AttackSpeed;
            if (_stats.DamageReduction < 1f) _unit.incomingDamageMultiplier /= 1f - _stats.DamageReduction;
            _unit.RemoveDamageModifier(this);
            SetSpeed(1f);
        }

        public float ModifyOutgoingDamage(Unit target, float amount) => amount * (1f + _stats.Damage);

        // Swaps this buff's speed multiplier on the agent, keeping every other change (like Slow and Haste).
        void SetSpeed(float multiplier)
        {
            multiplier = Mathf.Max(0.05f, multiplier);
            if (_agent != null && !Net.NetSession.IsRemoteClient) _agent.speed = _agent.speed / _speedApplied * multiplier;
            _speedApplied = multiplier;
        }
    }
}
