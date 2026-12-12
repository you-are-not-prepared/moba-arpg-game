using UnityEngine;

namespace Moba.Objectives
{
    // An Essence Shard (game#51): a pickup. The first hero to walk over it gets its buff for themselves. Shards come
    // in waves (ObjectiveSpawner.Spot.fixedWaves) and the kind follows the wave (Haste, Might, Renewal, Aegis), so
    // every shard on the map is the same kind. Decided on the server; clients colour the shard by the kind ObjectiveSpawner sends them.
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

        // Every shard on the map (bots look for them).
        public static readonly System.Collections.Generic.List<EssenceShard> All = new();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        public byte Variant => (byte)_kind;

        Kind _kind;
        bool _kindSet, _taken;
        int _clientSpot = -1;
        int _shownKind = -1;
        Renderer[] _crystalRenderers;

        public static string KindName(byte kind) => kind < Names.Length ? Names[kind] : "?";

        void Start()
        {
            if (Net.NetSession.IsRemoteClient) return;
            ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
            int wave = spawner != null ? spawner.WaveOf(Spot) : 0;
            _kind = (Kind)(wave % Names.Length);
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
                ObjectiveEvents.Record(Spot, u.team, u, "shard_" + Names[(int)_kind].ToLowerInvariant());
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
            if ((int)kind == _shownKind || crystal == null || (int)kind >= kindMaterials.Length) return;
            _shownKind = (int)kind;
            _crystalRenderers ??= crystal.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in _crystalRenderers) r.sharedMaterial = kindMaterials[(int)kind];
        }
    }
}
