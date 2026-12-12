using System;
using Moba.Abilities;
using UnityEngine;

namespace Moba
{
    // Gold, XP, level and score for a hero. Bounties are paid when this hero lands the killing blow.
    [RequireComponent(typeof(Unit))]
    public class HeroProgression : MonoBehaviour
    {
        public int maxLevel = 18;
        public int startingGold = 500;
        [Tooltip("Gold earned every second regardless of last hits (also while dead).")]
        public float passiveGoldPerSecond = 1f;
        [Tooltip("XP to go from level N to N+1 = base + perLevel * (N - 1).")]
        public float xpToLevelBase = 280f;
        public float xpToLevelPerLevel = 100f;

        [Header("Growth per level")]
        public float healthPerLevel = 80f;
        public float manaPerLevel = 30f;
        public float damagePerLevel = 3f;

        Unit _unit;
        Attacker _attacker;
        AbilityCaster _abilities;
        float _passiveGoldRemainder;

        public int Level { get; private set; } = 1;
        // XP earned toward the next level (resets on level-up).
        public float Xp { get; private set; }
        public int Gold { get; private set; }
        public int CreepScore { get; private set; }
        public int Kills { get; private set; }
        public int Deaths { get; private set; }
        // Enemy heroes this hero damaged in the AssistWindow before someone else killed them.
        public int Assists { get; private set; }
        public const float AssistWindow = 10f;
        // Health actually removed: from enemy heroes, from anything, and from this hero.
        public float HeroDamage { get; private set; }
        public float TotalDamage { get; private set; }
        public float DamageTaken { get; private set; }
        public bool IsMaxLevel => Level >= maxLevel;
        public float XpToNextLevel => xpToLevelBase + xpToLevelPerLevel * (Level - 1);

        // (gold, xp, world position of the kill)
        public event Action<int, float, Vector3> BountyEarned;
        public event Action<int> LeveledUp;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
            _abilities = GetComponent<AbilityCaster>();
            Gold = startingGold;
            if (_abilities != null) _abilities.SkillPoints = 1;
        }

        void Update()
        {
            _passiveGoldRemainder += passiveGoldPerSecond * Time.deltaTime;
            if (_passiveGoldRemainder < 1f) return;
            int whole = Mathf.FloorToInt(_passiveGoldRemainder);
            _passiveGoldRemainder -= whole;
            Gold += whole;
        }

        void OnEnable()
        {
            Unit.AnyDied += OnAnyDied;
            Unit.AnyDamaged += OnAnyDamaged;
        }

        void OnDisable()
        {
            Unit.AnyDied -= OnAnyDied;
            Unit.AnyDamaged -= OnAnyDamaged;
        }

        void OnAnyDamaged(Unit victim, Unit source, float amount)
        {
            if (victim == _unit) DamageTaken += amount;
            // A turret's damage counts for its owner (Brann), like its kills.
            if (Turret.Credit(source) != _unit) return;
            TotalDamage += amount;
            if (victim.kind == UnitKind.Hero) HeroDamage += amount;
        }

        void OnAnyDied(Unit victim, Unit killer)
        {
            if (victim == _unit)
            {
                Deaths++;
                return;
            }
            if (killer != _unit && victim.kind == UnitKind.Hero && victim.IsEnemyOf(_unit)
                && victim.WasDamagedBy(_unit, AssistWindow))
            {
                Assists++;
                return;
            }
            if (killer == null || killer != _unit) return;

            if (victim.kind == UnitKind.Creep) CreepScore++;
            else if (victim.kind == UnitKind.Hero) Kills++;

            AddGold(victim.goldBounty);
            AddXp(victim.xpBounty);
            if (victim.goldBounty > 0 || victim.xpBounty > 0f)
                BountyEarned?.Invoke(victim.goldBounty, victim.xpBounty, victim.transform.position);
        }

        public void AddGold(int amount) => Gold += amount;

        // Game-server clients: the server's numbers (see NetworkHero). This component is disabled there.
        public void SetFromServer(int level, float xp, int gold, int kills, int deaths, int assists, int creepScore)
        {
            Level = level;
            Xp = xp;
            Gold = gold;
            Kills = kills;
            Deaths = deaths;
            Assists = assists;
            CreepScore = creepScore;
        }

        // Game-server clients: a bounty the server paid this hero (for the HUD's pop-ups).
        public void RaiseBountyFromServer(int gold, float xp, Vector3 worldPos) => BountyEarned?.Invoke(gold, xp, worldPos);

        public void SetDamageFromServer(float heroDamage, float totalDamage, float damageTaken)
        {
            HeroDamage = heroDamage;
            TotalDamage = totalDamage;
            DamageTaken = damageTaken;
        }

        public bool TrySpendGold(int amount)
        {
            if (Gold < amount) return false;
            Gold -= amount;
            return true;
        }

        public void AddXp(float amount)
        {
            if (IsMaxLevel || amount <= 0f) return;
            Xp += amount;
            while (!IsMaxLevel && Xp >= XpToNextLevel)
            {
                Xp -= XpToNextLevel;
                LevelUp();
            }
            if (IsMaxLevel) Xp = 0f;
        }

        // Cheat menu: jump straight to the next level (progress toward it is dropped).
        public void GainLevel()
        {
            if (IsMaxLevel) return;
            Xp = 0f;
            LevelUp();
        }

        void LevelUp()
        {
            Level++;
            _unit.AddMaxHealth(healthPerLevel);
            if (_attacker != null) _attacker.damage += damagePerLevel;
            if (_abilities != null)
            {
                _abilities.AddMaxMana(manaPerLevel);
                // Ascension levels give a choice (and the ultimate's next rank) instead of a skill point.
                if (!HeroAscension.IsAscensionLevel(Level)) _abilities.SkillPoints++;
            }
            LeveledUp?.Invoke(Level);
        }
    }
}
