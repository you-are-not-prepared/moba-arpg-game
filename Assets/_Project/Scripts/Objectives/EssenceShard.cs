using UnityEngine;

namespace Moba.Objectives
{
    // An Essence Shard (game#51): a pickup. The first hero to walk over it gets its buff for themselves. The kind
    // follows a fixed rotation by match time (Haste, Might, Renewal, Aegis), so shards that appear together are the
    // same kind. Decided on the server; clients colour the shard by the kind ObjectiveSpawner sends them.
    public class EssenceShard : MonoBehaviour, IObjective, IObjectiveVariant
    {
        public enum Kind : byte { Haste, Might, Renewal, Aegis }

        static readonly string[] Names = { "Haste", "Might", "Renewal", "Aegis" };

        public float pickupRange = 0.6f;
        public float buffSeconds = 30f;
        public float haste = 0.3f;
        public float might = 0.2f;
        [Tooltip("Fraction of health and mana Renewal gives back over renewalSeconds.")]
        public float renewal = 0.35f;
        public float renewalSeconds = 5f;
        public float aegisShield = 150f;
        public float aegisPerLevel = 15f;

        [Header("Looks")]
        public Transform crystal;
        public Material[] kindMaterials = System.Array.Empty<Material>();

        public int Spot { get; set; } = -1;
        public byte Variant => (byte)_kind;

        Kind _kind;
        bool _kindSet, _taken;
        int _clientSpot = -1;

        public static string KindName(byte kind) => kind < Names.Length ? Names[kind] : "?";

        void Start()
        {
            if (Net.NetSession.IsRemoteClient) return;
            ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
            float now = GameManager.Instance != null ? GameManager.Instance.MatchTime : Time.timeSinceLevelLoad;
            int window = 0;
            if (spawner != null && Spot >= 0)
            {
                ObjectiveSpawner.Spot spot = spawner.spots[Spot];
                window = Mathf.Max(0, Mathf.FloorToInt((now - spot.firstSpawn + 1f) / Mathf.Max(1f, spot.respawn)));
            }
            _kind = (Kind)(window % Names.Length);
            _kindSet = true;
        }

        void Update()
        {
            if (crystal != null) crystal.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            if (Net.NetSession.IsRemoteClient)
            {
                ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
                if (spawner == null) return;
                if (_clientSpot < 0) _clientSpot = spawner.SpotNear(transform.position);
                ShowKind((Kind)spawner.VariantOf(_clientSpot));
                return;
            }
            if (!_kindSet || _taken) return;
            ShowKind(_kind);
            foreach (Unit u in Unit.All)
            {
                if (u.kind != UnitKind.Hero || !u.IsAlive || u.team == Team.Neutral) continue;
                Vector3 d = u.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > pickupRange + u.radius) continue;
                Give(u);
                _taken = true;
                Destroy(gameObject);
                return;
            }
        }

        void Give(Unit hero)
        {
            switch (_kind)
            {
                case Kind.Haste:
                    TimedBuff.Apply(hero, "shard_haste", buffSeconds, new TimedBuff.Stats { MoveSpeed = haste });
                    break;
                case Kind.Might:
                    TimedBuff.Apply(hero, "shard_might", buffSeconds, new TimedBuff.Stats { Damage = might });
                    break;
                case Kind.Renewal:
                    float mana = hero.TryGetComponent(out Abilities.AbilityCaster caster) ? caster.maxMana : 0f;
                    TimedBuff.Apply(hero, "shard_renewal", renewalSeconds, new TimedBuff.Stats
                    {
                        HealthPerSecond = hero.maxHealth * renewal / renewalSeconds,
                        ManaPerSecond = mana * renewal / renewalSeconds,
                    });
                    break;
                case Kind.Aegis:
                    int level = hero.TryGetComponent(out HeroProgression p) ? p.Level : 1;
                    Shield.Apply(hero, hero, aegisShield + aegisPerLevel * level, buffSeconds, DamageType.None);
                    break;
            }
        }

        void ShowKind(Kind kind)
        {
            if (crystal == null || (int)kind >= kindMaterials.Length) return;
            Material m = kindMaterials[(int)kind];
            foreach (Renderer r in crystal.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterial != m) r.sharedMaterial = m;
        }
    }
}
