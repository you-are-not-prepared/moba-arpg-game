using Moba.Abilities;
using Unity.Netcode;
using UnityEngine;

namespace Moba.Net
{
    // Match-wide state on the game server (on the scene's Game object): the winner, the match clock, the next creep
    // wave, whether cheats are allowed, and visuals for melee swings, attack and spell projectiles, explosions and
    // damage numbers (the server applies the damage; clients only see them).
    [RequireComponent(typeof(GameManager))]
    public class NetworkMatch : NetworkBehaviour
    {
        public static NetworkMatch Instance { get; private set; }

        // Whether this game server lets players use the cheat menu (GameServer's "cheats" setting).
        public static bool CheatsAllowed => Instance != null && Instance.IsSpawned && Instance._cheats.Value;

        // -1 = still running, otherwise (int)Team.
        readonly NetworkVariable<int> _winner = new(-1);
        readonly NetworkVariable<bool> _cheats = new();
        // Server times: when the match clock read 0, and when the blue team's next creep wave comes.
        readonly NetworkVariable<float> _clockStart = new();
        readonly NetworkVariable<float> _nextWave = new();

        // Smaller drifts aren't worth a message.
        const float ClockTolerance = 0.25f;

        GameManager _game;
        int _nextProjectileId;

        void Awake()
        {
            Instance = this;
            _game = GetComponent<GameManager>();
        }

        public override void OnDestroy()
        {
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                _cheats.Value = GameServer.CheatsAllowed;
                _game.MatchEnded += winner => _winner.Value = (int)winner;
                Unit.AnyDamageNumber += OnDamageNumber;
                return;
            }
            _winner.OnValueChanged += (_, winner) => ApplyWinner(winner);
            ApplyWinner(_winner.Value);
        }

        public override void OnNetworkDespawn()
        {
            Unit.AnyDamageNumber -= OnDamageNumber;
            base.OnNetworkDespawn();
        }

        void Update()
        {
            if (!IsSpawned) return;
            float now = NetworkManager.ServerTime.TimeAsFloat;
            CreepSpawner spawner = _game.playerSpawner;
            if (IsServer)
            {
                float start = now - _game.MatchTime;
                if (Mathf.Abs(start - _clockStart.Value) > ClockTolerance) _clockStart.Value = start;
                if (spawner != null)
                {
                    float wave = now + spawner.NextWaveIn;
                    if (Mathf.Abs(wave - _nextWave.Value) > ClockTolerance) _nextWave.Value = wave;
                }
                return;
            }
            if (_game.IsOver) return; // the clock stops at the end
            _game.SetMatchTimeFromServer(Mathf.Max(0f, now - _clockStart.Value));
            if (spawner != null) spawner.SetNextWaveFromServer(Mathf.Max(0f, _nextWave.Value - now));
        }

        void ApplyWinner(int winner)
        {
            if (winner >= 0) _game.SetWinnerFromServer((Team)winner);
        }

        // Server: show a basic-attack projectile on every client.
        public void BroadcastProjectile(Unit source, Unit target)
        {
            if (!IsSpawned || !IsServer || source == null || target == null) return;
            if (!source.TryGetComponent(out NetworkObject from) || !target.TryGetComponent(out NetworkObject to)) return;
            if (!from.IsSpawned || !to.IsSpawned) return;
            ProjectileClientRpc(from, to);
        }

        [ClientRpc]
        void ProjectileClientRpc(NetworkObjectReference source, NetworkObjectReference target)
        {
            if (IsServer) return;
            if (!source.TryGet(out NetworkObject from) || !target.TryGet(out NetworkObject to)) return;
            if (!from.TryGetComponent(out Attacker attacker) || !to.TryGetComponent(out Unit targetUnit)) return;
            Projectile.Launch(from.transform.TransformPoint(attacker.projectileOrigin), from.GetComponent<Unit>(), targetUnit,
                0f, attacker.projectileSpeed, attacker.projectileSize, attacker.projectileMaterial, visualOnly: true);
        }

        // Server: show a melee swing on every client.
        public void BroadcastMelee(Unit source, Unit target)
        {
            if (!IsSpawned || !IsServer || source == null || target == null) return;
            if (!source.TryGetComponent(out NetworkObject from) || !target.TryGetComponent(out NetworkObject to)) return;
            if (!from.IsSpawned || !to.IsSpawned) return;
            MeleeClientRpc(from, to);
        }

        [ClientRpc]
        void MeleeClientRpc(NetworkObjectReference source, NetworkObjectReference target)
        {
            if (IsServer) return;
            if (!source.TryGet(out NetworkObject from) || !target.TryGet(out NetworkObject to)) return;
            if (!from.TryGetComponent(out Attacker attacker) || !to.TryGetComponent(out Unit targetUnit)) return;
            MeleeSwing.Play(from.GetComponent<Unit>(), targetUnit, attacker.meleeSwingMaterial);
        }

        // Server: show a ground zone (its warning ring, then the zone) on every client.
        public void BroadcastZone(Vector3 center, float radius, float delay, float duration, Team team, Material warning, Material zone)
        {
            if (IsSpawned && IsServer)
                ZoneClientRpc(center, radius, delay, duration, (byte)team, NetItems.MaterialId(warning), NetItems.MaterialId(zone));
        }

        [ClientRpc]
        void ZoneClientRpc(Vector3 center, float radius, float delay, float duration, byte team, short warning, short zone)
        {
            if (!IsServer)
                GroundZone.CreateVisual(center, radius, delay, duration, (Team)team, NetItems.Material(warning), NetItems.Material(zone));
        }

        // Server: show a lightning bolt on every client.
        public void BroadcastBolt(Vector3 from, Vector3 to, Material material, Team team)
        {
            if (IsSpawned && IsServer) BoltClientRpc(from, to, NetItems.MaterialId(material), (byte)team);
        }

        [ClientRpc]
        void BoltClientRpc(Vector3 from, Vector3 to, short material, byte team)
        {
            if (!IsServer) LightningBolt.Spawn(from, to, NetItems.Material(material), (Team)team);
        }

        // Server: show a spell projectile on every client. Returns its id for BroadcastSpellProjectileEnd (0 = not sent).
        public int BroadcastSpellProjectile(Vector3 position, Vector3 direction, in SpellProjectile.Payload p)
        {
            if (!IsSpawned || !IsServer) return 0;
            int id = ++_nextProjectileId;
            SpellProjectileClientRpc(id, position, direction, p.Speed, p.MaxDistance, p.Size, (byte)p.Team,
                NetItems.MaterialId(p.ProjectileMaterial), (byte)p.Look, Reference(p.Caster), Reference(p.Homing), p.Returns,
                p.HomingLoseRange, p.GuideDegrees);
            return id;
        }

        // ---------- Map objectives (game#51) ----------

        // Server: an objective appeared or was taken (the HUD's banner).
        public void BroadcastObjective(Objectives.ObjectiveEventKind kind, int spot, Team team)
        {
            if (IsSpawned && IsServer) ObjectiveClientRpc((byte)kind, (byte)spot, (byte)team);
        }

        [ClientRpc]
        void ObjectiveClientRpc(byte kind, byte spot, byte team)
        {
            if (IsServer) return;
            Objectives.ObjectiveEvents.Raise((Objectives.ObjectiveEventKind)kind, spot, (Team)team, broadcast: false);
        }

        // Server, four times a second: each objective's countdown (-1 = up), who holds it, its progress and variant.
        public void BroadcastObjectiveTimers(float[] seconds, byte[] holders, float[] progress, byte[] progressTeams,
            byte[] variants)
        {
            if (IsSpawned && IsServer) ObjectiveTimersClientRpc(seconds, holders, progress, progressTeams, variants);
        }

        [ClientRpc(Delivery = RpcDelivery.Unreliable)]
        void ObjectiveTimersClientRpc(float[] seconds, byte[] holders, float[] progress, byte[] progressTeams, byte[] variants)
        {
            if (IsServer) return;
            Objectives.ObjectiveSpawner.Instance?.SetFromServer(seconds, holders, progress, progressTeams, variants);
        }

        // Server: show an adaptive spell's effect (SpellLook) on every client.
        public void BroadcastLook(SpellLookKind kind, DamageType type, Unit caster, Vector3 position, Vector3 direction,
            float radius, float delay)
        {
            if (IsSpawned && IsServer)
                LookClientRpc((byte)kind, (byte)type, Reference(caster), position, direction, radius, delay);
        }

        [ClientRpc]
        void LookClientRpc(byte kind, byte type, NetworkObjectReference caster, Vector3 position, Vector3 direction,
            float radius, float delay)
        {
            if (IsServer) return;
            SpellLook.Play((SpellLookKind)kind, (DamageType)type, Resolve(caster), position, direction, radius, delay,
                broadcast: false);
        }

        // Server: something in the world that lasts (a tether, an afterimage, a wall, a trap), until it's ended.
        public void BroadcastWorldLook(int id, WorldLookKind kind, DamageType type, Unit owner, Unit target, Vector3 a,
            Vector3 b, float size, float seconds)
        {
            if (IsSpawned && IsServer)
                WorldLookClientRpc(id, (byte)kind, (byte)type, Reference(owner), Reference(target), a, b, size, seconds);
        }

        [ClientRpc]
        void WorldLookClientRpc(int id, byte kind, byte type, NetworkObjectReference owner, NetworkObjectReference target,
            Vector3 a, Vector3 b, float size, float seconds)
        {
            if (IsServer) return;
            WorldLook.ShowLocal(id, (WorldLookKind)kind, (DamageType)type, Resolve(owner), Resolve(target), a, b, size, seconds);
        }

        public void BroadcastWorldLookEnd(int id)
        {
            if (IsSpawned && IsServer) WorldLookEndClientRpc(id);
        }

        [ClientRpc]
        void WorldLookEndClientRpc(int id)
        {
            if (!IsServer) WorldLook.EndLocal(id);
        }

        // Server: damage numbers. Only hits from or on a hero are sent, since clients only show their own hero's.
        void OnDamageNumber(Unit victim, Unit source, float amount, DamageType type, Vector3 at)
        {
            if (!IsSpawned || !IsServer) return;
            if (victim.kind != UnitKind.Hero && (source == null || source.kind != UnitKind.Hero)) return;
            DamageNumberClientRpc(Reference(victim), Reference(source), amount, (byte)type, at);
        }

        [ClientRpc]
        void DamageNumberClientRpc(NetworkObjectReference victim, NetworkObjectReference source, float amount, byte type,
            Vector3 at)
        {
            if (IsServer) return;
            Unit.ShowDamageFromServer(Resolve(victim), Resolve(source), amount, (DamageType)type, at);
        }

        // Server: Storm Orbs circling a caster (the clients' copy is look-only).
        public void BroadcastOrbs(Unit caster, int count, float seconds, float radius, float turnsPerSecond, float size,
            DamageType type)
        {
            if (IsSpawned && IsServer)
                OrbsClientRpc(Reference(caster), (byte)count, seconds, radius, turnsPerSecond, size, (byte)type);
        }

        [ClientRpc]
        void OrbsClientRpc(NetworkObjectReference caster, byte count, float seconds, float radius, float turnsPerSecond,
            float size, byte type)
        {
            if (IsServer) return;
            OrbitingOrbs.StartFromServer(Resolve(caster), count, seconds, radius, turnsPerSecond, size, (DamageType)type);
        }

        // Server: one of a caster's orbs hit something and is gone.
        public void BroadcastOrbSpent(Unit caster, int index)
        {
            if (IsSpawned && IsServer) OrbSpentClientRpc(Reference(caster), (byte)index);
        }

        [ClientRpc]
        void OrbSpentClientRpc(NetworkObjectReference caster, byte index)
        {
            if (IsServer) return;
            OrbitingOrbs.SpendFromServer(Resolve(caster), index);
        }

        // A unit as an RPC argument (an empty reference if it isn't a spawned network object).
        static NetworkObjectReference Reference(Unit unit) =>
            unit != null && unit.TryGetComponent(out NetworkObject n) && n.IsSpawned ? new NetworkObjectReference(n) : default;

        static Unit Resolve(NetworkObjectReference reference) =>
            reference.TryGet(out NetworkObject n) ? n.GetComponent<Unit>() : null;

        public void BroadcastSpellProjectileEnd(int id, Vector3 position)
        {
            if (IsSpawned && IsServer) SpellProjectileEndClientRpc(id, position);
        }

        // Server: show an explosion (or a shield's block flash) on every client.
        public void BroadcastExplosion(Vector3 center, float radius, Material material)
        {
            if (IsSpawned && IsServer) ExplosionClientRpc(center, radius, NetItems.MaterialId(material));
        }

        [ClientRpc]
        void SpellProjectileClientRpc(int id, Vector3 position, Vector3 direction, float speed, float maxDistance, float size,
            byte team, short material, byte look, NetworkObjectReference caster, NetworkObjectReference homing, bool returns,
            float homingLoseRange, float guideDegrees)
        {
            if (IsServer) return;
            var payload = new SpellProjectile.Payload
            {
                // Only for the look's colours: visual projectiles never deal damage.
                Caster = Resolve(caster),
                Look = (DamageType)look,
                Team = (Team)team,
                Speed = speed,
                MaxDistance = maxDistance,
                Size = size,
                ProjectileMaterial = NetItems.Material(material),
                // Seeker and Glaive: the visual follows the same unit the server's projectile follows.
                Homing = Resolve(homing),
                HomingLoseRange = homingLoseRange,
                Returns = returns,
                // Guided (mod): the visual turns toward the same enemies the server's does.
                GuideDegrees = guideDegrees,
            };
            SpellProjectile.LaunchVisual(id, position, direction, payload);
        }

        [ClientRpc]
        void SpellProjectileEndClientRpc(int id, Vector3 position)
        {
            if (!IsServer) SpellProjectile.EndVisual(id, position);
        }

        [ClientRpc]
        void ExplosionClientRpc(Vector3 center, float radius, short material)
        {
            if (!IsServer) SpellExplosion.Spawn(center, radius, NetItems.Material(material));
        }
    }
}
