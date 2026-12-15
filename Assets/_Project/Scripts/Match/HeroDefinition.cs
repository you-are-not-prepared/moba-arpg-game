using Moba.Abilities;
using Moba.Items;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.AI;

namespace Moba
{
    // A playable hero: its prefab (stats, model), a passive, a signature spell that starts in Q, and an ascension
    // tree whose first choice (level 6) is the hero's ultimate, locked into R from then on (see HeroAscension).
    // Passives are plain numbers applied on spawn, so new simple passives are just new fields here.
    [CreateAssetMenu(menuName = "MOBA/Hero", fileName = "Hero")]
    public class HeroDefinition : ScriptableObject
    {
        public string id;
        public string displayName = "Hero";
        public string title;
        [TextArea] public string description;
        public Color color = Color.white;
        [Tooltip("1-2 characters shown on the portrait.")]
        public string glyph = "H";
        public HeroController prefab;

        [Header("Damage types")]
        [Tooltip("Resistance per type, in DamageTypes.All order (Fire, Frost, Nature, Lightning, Physical, Air): 0.25 = the " +
                 "hero takes 25% less damage of that type, -0.1 = 10% more. The highest one is the hero's base damage type.")]
        [FormerlySerializedAs("affinities")] public float[] resistances = new float[DamageTypes.Count];
        [Tooltip("The hero's spell colours (main, secondary, highlight).")]
        public Color[] spellColors = { Color.white, Color.white, Color.white };

        [Header("Passive")]
        public string passiveName;
        [TextArea] public string passiveDescription;
        [Tooltip("Extra projectiles on every projectile spell.")]
        public int extraProjectiles;
        [Tooltip("Multiplies every cooldown (0.8 = 20% cooldown reduction).")]
        [Range(0.1f, 1f)] public float cooldownMultiplier = 1f;
        [Tooltip("Multiplies stats from items (1.1 = 10% more).")]
        public float itemStatMultiplier = 1f;
        [Tooltip("Extra max health gained on every level-up.")]
        public float healthPerLevelBonus;
        [Tooltip("Multiplies movement speed (0.85 = 15% slower).")]
        public float moveSpeedMultiplier = 1f;
        [Tooltip("Bonus damage (0.15 = 15%) against targets with no allied hero within isolationRadius.")]
        public float isolationDamageBonus;
        public float isolationRadius = 7f;
        [Tooltip("Movement speed (0.25 = 25%) for tailwindDuration seconds after every spell cast. 0 = none.")]
        public float tailwindSpeed;
        public float tailwindDuration = 2f;
        [Tooltip("Heat stacks from basic attacks (attack speed each); at full Heat the next attack bursts. 0 = none.")]
        public int heatMaxStacks;
        public float heatAttackSpeed = 0.04f;
        public float heatBurstDamage = 50f;
        [Tooltip("Spell hits slow by this much (0.2 = 20%) for spellSlowSeconds. 0 = none.")]
        public float spellSlow;
        public float spellSlowSeconds = 1.5f;
        [Tooltip("Slowed enemies take this much more damage from the hero (0.1 = 10%).")]
        public float slowedDamageBonus;
        [Tooltip("Spell damage dealt heals the nearest allied hero by this fraction (0.15 = 15%). 0 = none.")]
        public float allyHealFraction;
        [Tooltip("Every chargeEvery-th spell is charged: its first hit jumps to chargeJumps more enemies for half damage. 0 = none.")]
        public int chargeEvery;
        public int chargeJumps = 1;
        [Tooltip("Effects the passive spawns (e.g. the Heat burst's explosion).")]
        public Material passiveEffectMaterial;
        [Tooltip("Permafrost: attacks and spell hits add Chill (chillSlowPerStack each); this many stacks freeze. 0 = none.")]
        public int chillFreezeAt;
        public float chillSlowPerStack = 0.06f;
        [Tooltip("Cauterize: the hero's burns heal them for this share of their damage (0.5 = 50%). 0 = none.")]
        public float cauterizeFraction;
        [Tooltip("Bulwark: allied heroes within bulwarkRange take this share (0.15 = 15%) less; the hero takes it. 0 = none.")]
        public float bulwarkShare;
        public float bulwarkRange = 5f;
        [Tooltip("Ambush: after this many seconds unseen, the next hit deals ambushBonus more and silences. 0 = none.")]
        public float ambushUnseenSeconds;
        public float ambushBonus = 0.35f;
        public float ambushSilenceSeconds = 1f;
        [Tooltip("Hunter's Mark: every this-many attacks and every spell hit on a hero marks it. 0 = none.")]
        public int markAttacks;
        public float markSeconds = 4f;
        public float markDamageBonus = 0.12f;
        [Tooltip("Echo: spell hits repeat this share of their damage after echoDelay. 0 = none.")]
        public float echoFraction;
        public float echoDelay = 1.5f;
        [Tooltip("A passive of the heroes added in content round 2: a component with its own numbers (HeroPassiveKind).")]
        public HeroPassiveKind passiveKind;

        [Header("Ascension")]
        [Tooltip("Choices at levels 6, 11 and 18: the first picks a path, whose ultimate goes into R; then two talents " +
                 "within that path.")]
        public AscensionTree ascension = new();

        [Header("Signature spell")]
        [Tooltip("The hero's own basic spell: in Q at the start, sells back at full price, and only this hero's shop " +
                 "sells it again.")]
        public AbilityDefinition signature;

        // The ultimates offered at the first ascension, one per path.
        public System.Collections.Generic.IEnumerable<AbilityDefinition> UltimateOptions
        {
            get
            {
                if (ascension?.paths == null) yield break;
                foreach (AscensionPath path in ascension.paths)
                    if (path?.ultimate != null) yield return path.ultimate;
            }
        }

        // The type with the highest resistance (None if the hero has none above 0).
        public DamageType BaseDamageType
        {
            get
            {
                DamageType best = DamageType.None;
                float bestValue = 0f;
                for (int i = 0; i < DamageTypes.Count && resistances != null && i < resistances.Length; i++)
                {
                    if (resistances[i] <= bestValue) continue;
                    bestValue = resistances[i];
                    best = DamageTypes.All[i];
                }
                return best;
            }
        }

        public float Resistance(DamageType type)
        {
            int i = DamageTypes.Index(type);
            return i >= 0 && resistances != null && i < resistances.Length ? resistances[i] : 0f;
        }

        // Applies the damage types, the passive and the signature spell to a freshly spawned hero.
        public void ApplyTo(HeroController hero)
        {
            hero.definition = this;
            AbilityCaster caster = hero.Abilities;
            hero.Unit.baseDamageType = BaseDamageType;
            hero.Unit.resistances = new float[DamageTypes.Count];
            if (resistances != null) System.Array.Copy(resistances, hero.Unit.resistances, Mathf.Min(resistances.Length, DamageTypes.Count));
            caster.passiveExtraProjectiles = extraProjectiles;
            caster.cooldownMultiplier = cooldownMultiplier;
            if (hero.TryGetComponent(out Inventory inventory)) inventory.SetStatMultiplier(itemStatMultiplier);
            if (hero.TryGetComponent(out HeroProgression progression)) progression.healthPerLevel += healthPerLevelBonus;
            if (hero.TryGetComponent(out NavMeshAgent agent)) agent.speed *= moveSpeedMultiplier;
            if (isolationDamageBonus > 0f)
            {
                var isolation = hero.gameObject.AddComponent<IsolationPassive>();
                isolation.damageBonus = isolationDamageBonus;
                isolation.radius = isolationRadius;
            }
            if (tailwindSpeed > 0f)
            {
                var tailwind = hero.gameObject.AddComponent<TailwindPassive>();
                tailwind.moveSpeedBonus = tailwindSpeed;
                tailwind.duration = tailwindDuration;
            }
            if (heatMaxStacks > 0)
            {
                var heat = hero.gameObject.AddComponent<KindledBlade>();
                heat.maxStacks = heatMaxStacks;
                heat.attackSpeedPerStack = heatAttackSpeed;
                heat.burstDamage = heatBurstDamage;
                heat.burstMaterial = passiveEffectMaterial;
            }
            if (chargeEvery > 0)
            {
                var charge = hero.gameObject.AddComponent<StaticCharge>();
                charge.every = chargeEvery;
                charge.jumps = chargeJumps;
                charge.boltMaterial = passiveEffectMaterial;
            }
            if (spellSlow > 0f || allyHealFraction > 0f)
            {
                var onHit = hero.gameObject.AddComponent<SpellHitPassive>();
                onHit.slow = spellSlow;
                onHit.slowSeconds = spellSlowSeconds;
                onHit.slowedDamageBonus = slowedDamageBonus;
                onHit.healFraction = allyHealFraction;
            }
            if (chillFreezeAt > 0)
            {
                var permafrost = hero.gameObject.AddComponent<PermafrostPassive>();
                permafrost.freezeAt = chillFreezeAt;
                permafrost.slowPerStack = chillSlowPerStack;
            }
            if (cauterizeFraction > 0f) hero.gameObject.AddComponent<CauterizePassive>().fraction = cauterizeFraction;
            if (bulwarkShare > 0f)
            {
                var bulwark = hero.gameObject.AddComponent<BulwarkPassive>();
                bulwark.share = bulwarkShare;
                bulwark.range = bulwarkRange;
                hero.gameObject.AddComponent<BulwarkRing>();
            }
            if (ambushUnseenSeconds > 0f)
            {
                var ambush = hero.gameObject.AddComponent<AmbushPassive>();
                ambush.unseenSeconds = ambushUnseenSeconds;
                ambush.bonus = ambushBonus;
                ambush.silenceSeconds = ambushSilenceSeconds;
                hero.gameObject.AddComponent<AmbushDim>();
            }
            if (markAttacks > 0)
            {
                var mark = hero.gameObject.AddComponent<HuntersMarkPassive>();
                mark.attacksPerMark = markAttacks;
                mark.markSeconds = markSeconds;
                mark.damageBonus = markDamageBonus;
            }
            if (echoFraction > 0f)
            {
                var echo = hero.gameObject.AddComponent<EchoPassive>();
                echo.fraction = echoFraction;
                echo.delay = echoDelay;
            }
            AddPassive(hero.gameObject, passiveKind);
            if (ascension != null && ascension.IsComplete) hero.gameObject.AddComponent<HeroAscension>().Init(ascension);
            if (signature != null) caster.SetAbility(0, signature);
        }

        static void AddPassive(GameObject hero, HeroPassiveKind kind)
        {
            switch (kind)
            {
                case HeroPassiveKind.IronWill: hero.AddComponent<IronWillPassive>(); break;
                case HeroPassiveKind.LiveWire: hero.AddComponent<LiveWirePassive>(); break;
                case HeroPassiveKind.ColdSteel: hero.AddComponent<ColdSteelPassive>(); break;
                case HeroPassiveKind.Renewal: hero.AddComponent<RenewalPassive>(); break;
                case HeroPassiveKind.StillMind: hero.AddComponent<StillMindPassive>(); break;
                case HeroPassiveKind.ColdFront: hero.AddComponent<ColdFrontPassive>(); break;
                case HeroPassiveKind.SnareMastery: hero.AddComponent<SnareMasteryPassive>(); break;
                case HeroPassiveKind.Burnout: hero.AddComponent<BurnoutPassive>(); break;
                case HeroPassiveKind.SteadyAim: hero.AddComponent<SteadyAimPassive>(); break;
                case HeroPassiveKind.WildShape: hero.AddComponent<WildShapePassive>(); break;
            }
        }

        // "600 HP · 30 damage · 5.5 range · 6.5 speed" from the prefab (passives included), for champion select.
        public string StatsLine
        {
            get
            {
                if (prefab == null) return "";
                var unit = prefab.GetComponent<Unit>();
                var attacker = prefab.GetComponent<Attacker>();
                float speed = prefab.GetComponent<NavMeshAgent>().speed * moveSpeedMultiplier;
                string range = attacker.projectileSpeed > 0f ? $"{attacker.range:0.#} range" : "melee";
                return $"{unit.maxHealth:0} HP · {attacker.damage:0} damage · {range} · {speed:0.#} speed";
            }
        }
    }
}
