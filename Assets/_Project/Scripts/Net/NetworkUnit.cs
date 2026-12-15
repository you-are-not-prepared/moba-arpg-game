using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Net
{
    // Replicates a Unit (hero, creep, tower, core) from the server: team, health, max health, shield, its statuses
    // (stunned, burning, slowed, rooted, taunted, weakened, afflicted, stealthed, parrying, buffed, exposed in brush),
    // and for moving units the facing. Position comes from NetworkTransform (smoothed); facing is applied as is, since
    // units have no turn rate (smoothing it would look like one).
    // On a connected client it also switches off everything that would simulate the unit locally (AI, the
    // NavMeshAgent, regeneration...), so the client only shows what the server says.
    [RequireComponent(typeof(Unit))]
    public class NetworkUnit : NetworkBehaviour
    {
        readonly NetworkVariable<byte> _team = new();
        readonly NetworkVariable<float> _health = new();
        readonly NetworkVariable<float> _maxHealth = new();
        readonly NetworkVariable<uint> _status = new();
        readonly NetworkVariable<float> _shield = new();
        // Facing in hundredths of a degree (moving units only).
        readonly NetworkVariable<ushort> _yaw = new();

        const uint StatusStunned = 1;
        const uint StatusBurning = 2;
        const uint StatusSlowed = 4;
        const uint StatusRooted = 8;
        const uint StatusTaunted = 16;
        const uint StatusWeakened = 32;
        const uint StatusAfflicted = 64;
        const uint StatusStealthed = 128;
        const uint StatusParrying = 256;
        const uint StatusBuffed = 512;
        const uint StatusExposed = 1024;
        // Bits 11-13: Chill stacks (0-7).
        const int ChillShift = 11;
        const uint StatusSilenced = 16384;
        // Marked (Hunter's Mark) by the unit's enemies.
        const uint StatusMarked = 32768;
        const uint StatusBlessed = 65536;
        // Nyx's Ambush is ready (her body dims).
        const uint StatusAmbush = 131072;
        const uint StatusUnstoppable = 262144;
        const uint StatusWithered = 524288;
        const uint StatusHexed = 1048576;
        const uint StatusFeared = 2097152;
        const uint StatusBlinded = 4194304;
        const uint StatusHealing = 8388608;
        const uint StatusShredded = 16777216;

        Unit _unit;
        // Units that turn: whatever moves, and summons (Brann's turret turns to face what it shoots).
        bool _turns;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _turns = TryGetComponent(out NetworkTransform _) || _unit.kind == UnitKind.Summon;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                PushState();
                return;
            }

            DisableSimulation();
            _team.OnValueChanged += (_, team) => ApplyTeam((Team)team);
            _health.OnValueChanged += (_, _) => ApplyHealth();
            _maxHealth.OnValueChanged += (_, _) => ApplyHealth();
            _status.OnValueChanged += (_, _) => ApplyStatus();
            _shield.OnValueChanged += (_, _) => Shield.SetFromServer(_unit, _shield.Value);
            ApplyTeam((Team)_team.Value);
            ApplyHealth();
            ApplyStatus();
            Shield.SetFromServer(_unit, _shield.Value);
        }

        // A destroyed tower or core is part of the map scene, so clients keep their copy unless told: remove it.
        // (Its last health update may not have arrived, so it would otherwise linger with some health left.)
        public override void OnNetworkDespawn()
        {
            if (IsServer || !_unit.destroyOnDeath || NetworkManager.ShutdownInProgress) return;
            _unit.SetHealthFromServer(0f, _unit.maxHealth);
            Destroy(gameObject);
        }

        // Server: copy the unit's state into the network variables (only changes are sent).
        void Update()
        {
            if (IsSpawned && IsServer) PushState();
        }

        void LateUpdate()
        {
            if (IsSpawned && !IsServer && _turns) transform.rotation = Quaternion.Euler(0f, _yaw.Value / 100f, 0f);
        }

        void PushState()
        {
            _team.Value = (byte)_unit.team;
            _health.Value = _unit.Health;
            _maxHealth.Value = _unit.maxHealth;
            _status.Value = (uint)((Stun.IsStunned(_unit) ? StatusStunned : 0) | (Burning.IsBurning(_unit) ? StatusBurning : 0)
                                     | (Slow.IsSlowed(_unit) ? StatusSlowed : 0) | (Root.IsRooted(_unit) ? StatusRooted : 0)
                                     | (Taunt.IsTaunted(_unit) ? StatusTaunted : 0) | (Weaken.IsWeakened(_unit) ? StatusWeakened : 0)
                                     | (Affliction.IsAfflicted(_unit) ? StatusAfflicted : 0)
                                     | (Stealth.IsStealthed(_unit) ? StatusStealthed : 0)
                                     | (Parry.IsParrying(_unit) ? StatusParrying : 0)
                                     | (TimedBuff.AnyShown(_unit) ? StatusBuffed : 0)
                                     | (Vision.IsExposed(_unit) ? StatusExposed : 0)
                                     | ((uint)Mathf.Min(Chill.StacksOf(_unit), Chill.MaxShown) << ChillShift)
                                     | (Silence.IsSilenced(_unit) ? StatusSilenced : 0)
                                     | (Mark.IsMarked(_unit) ? StatusMarked : 0)
                                     | (Blessing.IsBlessed(_unit) ? StatusBlessed : 0)
                                     | (AmbushPassive.IsReady(_unit) ? StatusAmbush : 0)
                                     | (Unstoppable.IsUnstoppable(_unit) ? StatusUnstoppable : 0)
                                     | (Wither.Has(_unit) ? StatusWithered : 0) | (Hex.Has(_unit) ? StatusHexed : 0) | (Fear.Has(_unit) ? StatusFeared : 0) | (Blind.Has(_unit) ? StatusBlinded : 0) | (HealOverTime.Has(_unit) ? StatusHealing : 0)
                                     | (Shred.Has(_unit) ? StatusShredded : 0));
            // Whole points: small changes don't need sending.
            _shield.Value = Mathf.Ceil(Shield.AmountOf(_unit));
            if (_turns) _yaw.Value = (ushort)(Mathf.RoundToInt(Mathf.Repeat(transform.eulerAngles.y, 360f) * 100f) % 36000);
        }

        void ApplyTeam(Team team)
        {
            _unit.team = team;
            if (TryGetComponent(out TeamColors colors)) colors.Apply(team);
        }

        void ApplyHealth() => _unit.SetHealthFromServer(_health.Value, _maxHealth.Value);

        void ApplyStatus()
        {
            Stun.SetFromServer(_unit, (_status.Value & StatusStunned) != 0);
            Burning.SetFromServer(_unit, (_status.Value & StatusBurning) != 0);
            Slow.SetFromServer(_unit, (_status.Value & StatusSlowed) != 0);
            Root.SetFromServer(_unit, (_status.Value & StatusRooted) != 0);
            Taunt.SetFromServer(_unit, (_status.Value & StatusTaunted) != 0);
            Weaken.SetFromServer(_unit, (_status.Value & StatusWeakened) != 0);
            Affliction.SetFromServer(_unit, (_status.Value & StatusAfflicted) != 0);
            Stealth.SetFromServer(_unit, (_status.Value & StatusStealthed) != 0);
            Parry.SetFromServer(_unit, (_status.Value & StatusParrying) != 0);
            TimedBuff.SyncFromServer(_unit, (_status.Value & StatusBuffed) != 0);
            _unit.ExposedFromServer = (_status.Value & StatusExposed) != 0;
            Chill.SetFromServer(_unit, (int)((_status.Value >> ChillShift) & (uint)Chill.MaxShown));
            Silence.SetFromServer(_unit, (_status.Value & StatusSilenced) != 0);
            Mark.SetFromServer(_unit, (_status.Value & StatusMarked) != 0);
            Blessing.SetFromServer(_unit, (_status.Value & StatusBlessed) != 0);
            AmbushDim.SetFromServer(_unit, (_status.Value & StatusAmbush) != 0);
            Unstoppable.SetFromServer(_unit, (_status.Value & StatusUnstoppable) != 0);
            Wither.SetFromServer(_unit, (_status.Value & StatusWithered) != 0);
            Hex.SetFromServer(_unit, (_status.Value & StatusHexed) != 0);
            Fear.SetFromServer(_unit, (_status.Value & StatusFeared) != 0);
            Blind.SetFromServer(_unit, (_status.Value & StatusBlinded) != 0);
            HealOverTime.SetFromServer(_unit, (_status.Value & StatusHealing) != 0);
            Shred.SetFromServer(_unit, (_status.Value & StatusShredded) != 0);
        }

        void DisableSimulation()
        {
            foreach (MonoBehaviour behaviour in GetComponents<MonoBehaviour>())
            {
                if (behaviour is NetworkBehaviour || behaviour is Unit || behaviour is HeroController
                    || behaviour is TeamColors || behaviour is IVisualOnly) continue;
                behaviour.enabled = false;
            }
            if (TryGetComponent(out NavMeshAgent agent)) agent.enabled = false;
            if (TryGetComponent(out NavMeshObstacle obstacle)) obstacle.enabled = false;
        }
    }
}
