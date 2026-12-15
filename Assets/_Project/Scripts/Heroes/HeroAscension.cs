using System;
using System.Collections.Generic;
using Moba.Abilities;
using Moba.Items;
using UnityEngine;
using UnityEngine.AI;

namespace Moba
{
    // Ascension for one hero: tracks which choices are due (one per threshold level reached), offers the
    // talents of the next tier (one per path at level 6, then two), and applies the picked talent's stats.
    // The first pick puts the path's ultimate in R (locked); every pick raises the ultimate's rank (1, 2, 3).
    // Added by HeroDefinition.ApplyTo.
    [RequireComponent(typeof(HeroController))]
    public class HeroAscension : MonoBehaviour
    {
        public static readonly int[] Levels = { 6, 11, 16 };

        // Ascension levels give a choice instead of a skill point.
        public static bool IsAscensionLevel(int level) => System.Array.IndexOf(Levels, level) >= 0;

        AscensionTree _tree;
        HeroProgression _progression;
        readonly List<Talent> _picked = new();
        readonly List<int> _pickedOptions = new();
        int _path = -1;

        // Raised after a talent is picked (and when a new choice becomes due).
        public event Action Changed;

        public IReadOnlyList<Talent> Picked => _picked;
        // The option index chosen at each tier (what a game server sends its clients).
        public IReadOnlyList<int> PickedOptions => _pickedOptions;
        // 0 = path A, 1 = path B, 2 = path C..., -1 before the first pick.
        public int PathIndex => _path;
        public string PathName => _path >= 0 ? _tree.Path(_path).root.name : null;

        // Index of the choice waiting to be made (0, 1, 2), or -1.
        public int PendingTier
        {
            get
            {
                if (_tree == null || _progression == null || _picked.Count >= Levels.Length) return -1;
                return _progression.Level >= Levels[_picked.Count] ? _picked.Count : -1;
            }
        }

        public bool HasPendingChoice => PendingTier >= 0;

        // Bonuses that spells read when cast.
        public float UltimateDurationBonus { get; private set; }
        public float StunDurationBonus { get; private set; }

        public void Init(AscensionTree tree)
        {
            _tree = tree;
            _progression = GetComponent<HeroProgression>();
            if (_progression != null) _progression.LeveledUp += OnLeveledUp;
        }

        void OnDestroy()
        {
            if (_progression != null) _progression.LeveledUp -= OnLeveledUp;
        }

        void OnLeveledUp(int level)
        {
            if (HasPendingChoice) Changed?.Invoke();
        }

        // The talents offered at `tier`: every path's first talent at tier 0, then the chosen path's two options.
        public IReadOnlyList<Talent> Options(int tier)
        {
            if (tier == 0)
            {
                var roots = new List<Talent>(_tree.PathCount);
                foreach (AscensionPath path in _tree.paths) roots.Add(path.root);
                return roots;
            }
            AscensionPath chosen = _tree.Path(_path);
            return tier == 1 ? chosen.second : chosen.third;
        }

        // Option index into Options(PendingTier). At tier 0 the option is also the path index.
        public void Choose(int option)
        {
            int tier = PendingTier;
            if (tier >= 0) Pick(tier, option);
        }

        // Game-server clients: the next choice the server made (the level it needed was reached there).
        public void ChooseFromServer(int option)
        {
            if (_tree != null && _picked.Count < Levels.Length) Pick(_picked.Count, option);
        }

        void Pick(int tier, int option)
        {
            IReadOnlyList<Talent> options = Options(tier);
            if (option < 0 || option >= options.Count) return;
            Talent talent = options[option];
            if (tier == 0) _path = option;
            _picked.Add(talent);
            _pickedOptions.Add(option);
            Apply(talent);
            AbilityDefinition ultimate = _tree.Path(_path).ultimate;
            if (ultimate != null && TryGetComponent(out AbilityCaster abilities))
            {
                if (tier == 0)
                {
                    abilities.SetAbility(AbilityCaster.UltimateSlot, ultimate);
                    abilities.ultimateLocked = true;
                }
                abilities.SetUltimateRank(_picked.Count);
            }
            Changed?.Invoke();
        }

        void Apply(Talent t)
        {
            if (t.maxHealth != 0f && TryGetComponent(out Unit unit)) unit.AddMaxHealth(t.maxHealth);
            if (TryGetComponent(out Attacker attacker))
            {
                attacker.damage += t.attackDamage;
                attacker.attackSpeedMultiplier *= 1f + t.attackSpeed;
            }
            if (t.moveSpeed != 0f && TryGetComponent(out NavMeshAgent agent)) agent.speed *= 1f + t.moveSpeed;
            if (TryGetComponent(out AbilityCaster caster))
            {
                if (t.maxMana != 0f) caster.AddMaxMana(t.maxMana);
                caster.cooldownMultiplier *= 1f - t.cooldownReduction;
                caster.ultimateCooldownMultiplier *= 1f - t.ultimateCooldownReduction;
                caster.ultimateDamageMultiplier *= 1f + t.ultimateDamage;
                caster.ultimateRadiusMultiplier *= 1f + t.ultimateRadius;
                caster.spellDamageMultiplier *= 1f + t.spellDamage;
                caster.passiveExtraProjectiles += t.extraProjectiles;
                caster.extraCharges += t.extraCharges;
                caster.extraOrbs += t.extraOrbs;
                caster.orbSecondsBonus += t.orbSeconds;
                caster.extraTurrets += t.extraTurrets;
                caster.turretSecondsBonus += t.turretSeconds;
                caster.turretDamageBonus += t.turretDamage;
                caster.blessBonusSeconds += t.blessSeconds;
            }
            if (t.itemStats != 0f && TryGetComponent(out Inventory inventory))
                inventory.SetStatMultiplier(inventory.StatMultiplier + t.itemStats);
            if (_progression != null) _progression.healthPerLevel += t.healthPerLevel;
            if (t.isolationDamage != 0f && TryGetComponent(out IsolationPassive isolation)) isolation.damageBonus += t.isolationDamage;
            if (t.heatBurstDamage != 0f && TryGetComponent(out KindledBlade heat)) heat.burstDamage += t.heatBurstDamage;
            if (t.cauterize != 0f && TryGetComponent(out CauterizePassive cauterize)) cauterize.fraction += t.cauterize;
            if (TryGetComponent(out StaticCharge charge))
            {
                charge.jumps += t.chainJumps;
                charge.every = Mathf.Max(1, charge.every - t.chargeSooner);
            }
            if (TryGetComponent(out BulwarkPassive bulwark))
            {
                bulwark.share += t.bulwarkShare;
                bulwark.range += t.bulwarkRange;
            }
            if (TryGetComponent(out AmbushPassive ambush))
            {
                ambush.unseenSeconds = Mathf.Max(0.5f, ambush.unseenSeconds - t.ambushSooner);
                ambush.bonus += t.ambushBonus;
                ambush.silenceSeconds += t.silenceSeconds;
            }
            if (TryGetComponent(out HuntersMarkPassive mark))
            {
                mark.markSeconds += t.markSeconds;
                mark.damageBonus += t.markDamage;
            }
            if (TryGetComponent(out EchoPassive echo))
            {
                echo.fraction += t.echoDamage;
                echo.delay = Mathf.Max(0.3f, echo.delay - t.echoSooner);
            }
            if (t.freezeSooner != 0 && TryGetComponent(out PermafrostPassive permafrost))
                permafrost.freezeAt = Mathf.Max(2, permafrost.freezeAt - t.freezeSooner);
            if (TryGetComponent(out SpellHitPassive onHit))
            {
                onHit.slow += t.spellSlow;
                onHit.slowSeconds += t.spellSlowSeconds;
                onHit.healFraction += t.allyHeal;
            }
            if (TryGetComponent(out TailwindPassive tailwind))
            {
                tailwind.moveSpeedBonus += t.tailwindSpeed;
                tailwind.duration += t.tailwindDuration;
                tailwind.attackSpeedBonus += t.tailwindAttackSpeed;
            }
            if (t.hooks != null)
                foreach (TalentHook h in t.hooks)
                    _hooks[h.key] = (_hooks.TryGetValue(h.key, out float v) ? v : 0f) + h.value;
            UltimateDurationBonus += t.ultimateDuration;
            StunDurationBonus += t.stunDuration;
        }

        readonly Dictionary<string, float> _hooks = new();

        // The sum of a hero-specific talent value picked so far (0 if none): see Talent.hooks.
        public static float Hook(Unit unit, string key) =>
            unit != null && unit.TryGetComponent(out HeroAscension a) && a._hooks.TryGetValue(key, out float v) ? v : 0f;

        // Duration bonus for a timed ultimate cast by `unit` (0 without ascension).
        public static float DurationBonusOf(Unit unit) =>
            unit != null && unit.TryGetComponent(out HeroAscension a) ? a.UltimateDurationBonus : 0f;

        // The path's ultimate (null before the first pick).
        public AbilityDefinition ChosenUltimate => _path >= 0 ? _tree.Path(_path).ultimate : null;

        // The ultimate path `index` gives (null if it gives none).
        public AbilityDefinition UltimateOf(int path) => _tree != null && path >= 0 && path < _tree.PathCount ? _tree.Path(path).ultimate : null;

        public static float StunBonusOf(Unit unit) =>
            unit != null && unit.TryGetComponent(out HeroAscension a) ? a.StunDurationBonus : 0f;
    }
}
