using UnityEngine;

namespace Moba.Objectives
{
    // The Guardian (game#51): the map's boss. Killing it gives every hero on the team `teamGold` and `teamXp`, and
    // the heroes alive get the Guardian's Blessing: more damage, less damage taken and health regeneration, lost on
    // death. Its fighting is NeutralAI's (Crush on its target, Shockwave against groups, enrage at low health).
    [RequireComponent(typeof(Unit))]
    public class Guardian : MonoBehaviour, IObjective
    {
        public const string BlessingKey = "guardian_blessing";

        public int teamGold = 150;
        public float teamXp = 200f;
        public float blessingSeconds = 120f;
        public float blessingDamage = 0.15f;
        public float blessingDamageReduction = 0.15f;
        public float blessingHealthPerSecond = 5f;

        public int Spot { get; set; } = -1;

        void Awake() => GetComponent<Unit>().Died += OnDied;

        void OnDied(Unit victim, Unit killer)
        {
            if (Net.NetSession.IsRemoteClient) return;
            Team team = killer != null ? killer.team : Team.Neutral;
            if (team == Team.Neutral) return;
            ObjectiveRewards.PayTeam(team, teamGold, teamXp);
            var blessing = new TimedBuff.Stats
            {
                Damage = blessingDamage,
                DamageReduction = blessingDamageReduction,
                HealthPerSecond = blessingHealthPerSecond,
            };
            GameManager game = GameManager.Instance;
            if (game != null)
                foreach (HeroController hero in game.heroes)
                    if (hero != null && hero.Unit.team == team && hero.Unit.IsAlive)
                        TimedBuff.Apply(hero.Unit, BlessingKey, blessingSeconds, blessing);
            ObjectiveEvents.Raise(ObjectiveEventKind.Taken, Spot, team, by: killer);
        }
    }
}
