using Moba.Abilities;
using Moba.Items;
using Moba.Objectives;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Bots
{
    // Simple hero AI. Several times a second it:
    //   - spends skill points (its ultimate comes from ascension) and, while at its shop, buys a spell for the first
    //     free slot (with fullShopping: spells for every slot, mods and items, finishing its shopping before it
    //     leaves base, and walking home to shop once it has saved up recallGold);
    //   - retreats to base below retreatHealth and stays until healed;
    //   - fights an enemy hero in reach when it isn't losing the trade, otherwise last-hits creeps, then hits
    //     structures that its own creeps are tanking;
    //   - never walks into enemy tower range unless allied creeps are there to take the shots, and stays out of the
    //     enemy fountain until the enemy core can be hit;
    //   - with no enemy hero around, goes for map objectives near it (game#51): picks up Essence Shards, captures
    //     Shrines its team doesn't hold, opens a Reliquary whose keepers are dead, and fights the Juggernaut,
    //     Guardian or Reliquary keepers only with at least one allied hero there and no enemy hero close;
    //   - with nothing to do, walks its lane toward the enemy base.
    // It gives orders through HeroController, exactly like the player's input would.
    [RequireComponent(typeof(HeroController))]
    public class BotBrain : MonoBehaviour
    {
        public float thinkInterval = 0.2f;
        [Range(0f, 1f)] public float retreatHealth = 0.3f;
        [Range(0f, 1f)] public float returnHealth = 0.9f;
        [Tooltip("Enemy creeps and structures within this edge distance are considered.")]
        public float acquireRange = 8f;
        [Tooltip("Enemy heroes within this edge distance are fought or fled from.")]
        public float heroRange = 9f;
        [Tooltip("Map objectives within this distance are worth leaving the lane for.")]
        public float objectiveRange = 22f;
        [Tooltip("Neutral monsters are only fought with this many allied heroes (the bot included) near them...")]
        public int objectiveGroup = 2;
        [Tooltip("...and no enemy hero this close to them.")]
        public float objectiveSafeRange = 14f;
        [Tooltip("With this much gold (and something to buy), the bot walks home to shop.")]
        public int recallGold = 1500;
        [Tooltip("Buy spells for every slot, mods and items. Off for now: bots buy one spell (the shop's first, Bolt) " +
                 "for Q and nothing else, until items and prices are balanced.")]
        public bool fullShopping;

        HeroController _hero;
        Unit _unit;
        Attacker _attacker;
        AbilityCaster _abilities;
        HeroProgression _progression;
        Inventory _inventory;
        HeroAscension _ascension;
        Shop _shop;
        Shop _enemyShop;
        Vector3[] _lane;
        int _waypoint;
        // The furthest waypoint headed for while on the lane (see Advance).
        int _furthest;
        // Further than this from the lane (its half-width is 5m) counts as off it.
        const float OffLane = 9f;
        // Beside the lane, with an enemy tower in the way back to it: since when the bot has been waiting there (-1: it isn't),
        // and how long is enough. Anything else the bot does in between starts the wait over.
        float _heldBesideSince = -1f;
        bool _heldBesideNow;
        const float BesideLane = 6f, HeldBesideLimit = 15f;
        [Tooltip("How far off a bot goes to capture one of Frontier's outposts.")]
        public float outpostRange = 32f;
        [Tooltip("How far off a bot goes to push Ironpass's War Cart (the railway runs between the lanes).")]
        public float cartRange = 42f;
        [Tooltip("This many heroes of a team at the War Cart are enough; the others keep their lanes.")]
        public int cartCrew = 2;

        bool _retreating;
        float _nextThink;
        Vector3 _lastMove;

        float HealthFraction => _unit.Health / _unit.maxHealth;
        // Varga's Fervor fills as she casts: the room left to cast is what counts.
        float ManaFraction => _abilities.maxMana <= 0f ? 1f
            : _abilities.UsesFervor ? 1f - _abilities.Mana / _abilities.maxMana : _abilities.Mana / _abilities.maxMana;

        // Lane from this bot's base to the enemy base.
        public void Init(Vector3[] lane)
        {
            _lane = lane;
            _waypoint = 0;
            _furthest = 0;
        }

        void Awake()
        {
            _hero = GetComponent<HeroController>();
            _unit = GetComponent<Unit>();
            _attacker = GetComponent<Attacker>();
            _abilities = GetComponent<AbilityCaster>();
            _progression = GetComponent<HeroProgression>();
            _inventory = GetComponent<Inventory>();
        }

        void Start()
        {
            _shop = Shop.ForTeam(_unit.team);
            _ascension = GetComponent<HeroAscension>();
            _enemyShop = Shop.ForTeam(_unit.team == Team.Blue ? Team.Red : Team.Blue);
            _nextThink = Time.time + Random.Range(0f, thinkInterval);
        }

        void Update()
        {
            if (Time.time < _nextThink) return;
            _nextThink = Time.time + thinkInterval;
            if (GameManager.Instance != null && GameManager.Instance.IsOver) return;

            SpendSkillPoints();
            // Ascension: bots pick at random.
            if (_ascension != null && _ascension.HasPendingChoice)
                _ascension.Choose(Random.Range(0, _ascension.Options(_ascension.PendingTier).Count));
            if (_shop != null && _shop.CanUse(_unit)) BuyThings();
            if (!_unit.IsAlive)
            {
                _retreating = false;
                _waypoint = 0;
                _furthest = 0;
                return;
            }
            // Purify: break free of a hold in a fight.
            if (CrowdControl.HasCrowdControl(_unit) && TryBreakFree()) return;
            if (Stun.IsStunned(_unit) || Fear.Has(_unit)) return;
            Think();
        }

        // ---------- Decisions ----------

        void Think()
        {
            // Still waiting beside the lane only if the last think did nothing else (Advance sets it again).
            if (!_heldBesideNow) _heldBesideSince = -1f;
            _heldBesideNow = false;
            // Only heroes the team can see: walls and brush hide them from bots too (Vision).
            Unit enemyHero = _unit.FindClosestEnemy(heroRange, u => u.kind == UnitKind.Hero && Vision.CanSee(_unit.team, u));

            if (HealthFraction < retreatHealth) _retreating = true;
            // Go home to spend a pile of gold when no enemy hero is around.
            if (!_retreating && enemyHero == null && _progression != null && _progression.Gold >= recallGold && WantsToShop())
                _retreating = true;
            if (_retreating)
            {
                bool healed = HealthFraction >= returnHealth && ManaFraction >= 0.5f;
                if (_shop == null || (_shop.CanUse(_unit) && healed))
                {
                    _retreating = false;
                    _waypoint = 0;
                    _furthest = 0;
                }
                else
                {
                    UseEscapeAbilities(enemyHero);
                    MoveTo(_shop.transform.position);
                    return;
                }
            }

            // Finish shopping before leaving base (one purchase per think).
            if (enemyHero == null && _shop != null && _shop.CanUse(_unit) && WantsToShop())
            {
                Hold();
                return;
            }

            // Frontier: on the way to an outpost, or setting off for one from base.
            if (Waygate.IsTravelling(_unit) && enemyHero == null) return;
            if (enemyHero == null && TravelToOutpost()) return;

            if (UseAbilities(enemyHero) || _hero.HasPendingCast) return;
            if (enemyHero == null && GoForObjective()) return;

            Unit target = ChooseTarget(enemyHero);
            if (target != null)
            {
                _hero.OrderAttack(target);
                return;
            }
            Advance();
        }

        Unit ChooseTarget(Unit enemyHero)
        {
            if (enemyHero != null && WantsToFight(enemyHero)) return enemyHero;

            // Keep hitting the current target while it's still a sensible one (avoids flip-flopping).
            Unit current = _hero.AttackTarget;
            if (current != null && current.IsTargetable && current.kind != UnitKind.Hero
                && _unit.EdgeDistanceTo(current) <= acquireRange + 2f && !IsUnsafe(current.transform.position)
                && (current.kind == UnitKind.Creep || StructureIsSafe(current)))
                return current;

            // Creeps: a last hit first, otherwise the weakest one.
            Unit lastHit = null, weakest = null;
            foreach (Unit u in Unit.All)
            {
                if (u.kind != UnitKind.Creep || !u.IsTargetable || !u.IsEnemyOf(_unit)) continue;
                if (_unit.EdgeDistanceTo(u) > acquireRange || IsUnsafe(u.transform.position)) continue;
                if (u.Health <= _attacker.TotalDamage && (lastHit == null || u.Health < lastHit.Health)) lastHit = u;
                if (weakest == null || u.Health < weakest.Health) weakest = u;
            }
            if (lastHit != null) return lastHit;
            if (weakest != null) return weakest;

            // Structures, once they can be hurt and our creeps are soaking the tower's shots.
            return _unit.FindClosestEnemy(acquireRange,
                u => (u.kind == UnitKind.Tower || u.kind == UnitKind.Core) && StructureIsSafe(u));
        }

        bool WantsToFight(Unit enemy)
        {
            if (IsUnsafe(enemy.transform.position)) return false;
            float theirs = enemy.Health / enemy.maxHealth;
            return HealthFraction >= theirs - 0.15f || theirs < 0.35f;
        }

        // Walks the lane, waiting at the edge of enemy tower range until allied creeps go in first.
        void Advance()
        {
            if (_lane == null || _lane.Length == 0) return;
            Vector3 pos = transform.position;
            // Off the lane (an objective took the bot away): rejoin it at the nearest point, but no further along than
            // it had got. Seen from the middle of a map whose lanes ring it (Tidewater), every segment looks passed, and
            // the bot would walk off to wait at the enemy base.
            int nearest = NearestLaneSegment(pos, out float off);
            if (off > OffLane)
            {
                _waypoint = Mathf.Min(nearest + 1, Mathf.Max(_furthest, 1));
                // The lane there is under an enemy tower: rejoin it further back, where our creeps come from. Waiting off
                // the lane for them can take forever.
                while (_waypoint > 1 && IsUnsafe(_lane[_waypoint])) _waypoint--;
            }
            else
            {
                while (_waypoint < _lane.Length - 1)
                {
                    Vector3 segment = _lane[_waypoint + 1] - _lane[_waypoint];
                    bool passed = Vector3.Dot(segment, pos - _lane[_waypoint]) > 0f;
                    if (!passed && !Reached(pos, _lane[_waypoint])) break;
                    _waypoint++;
                }
                _furthest = Mathf.Max(_furthest, _waypoint);
            }

            Vector3 goal = _lane[_waypoint];
            Vector3 dir = Flat(goal - pos);
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;

            bool held = false;
            if (IsUnsafe(pos))
                MoveTo(pos - dir * 4f); // back off
            else if (IsUnsafe(pos + dir * 3f))
            {
                Hold();
                held = off > BesideLane;
            }
            else
                MoveTo(goal);
            // On the lane our creeps come by sooner or later; beside it they don't. Walk home and start over.
            if (!held) return;
            _heldBesideNow = true;
            if (_heldBesideSince < 0f) _heldBesideSince = Time.time;
            if (Time.time - _heldBesideSince < HeldBesideLimit) return;
            _heldBesideSince = -1f;
            _retreating = true;
        }

        // Within 2m of a waypoint, or of the nearest point anyone can stand on: lanes start at the core, and where the
        // core blocks the ground round its centre (Map_Zones) the bot would otherwise wait in base for good.
        static bool Reached(Vector3 pos, Vector3 waypoint)
        {
            if ((Flat(pos) - Flat(waypoint)).sqrMagnitude < 4f) return true;
            return NavMesh.SamplePosition(waypoint, out NavMeshHit hit, 4f, NavMesh.AllAreas)
                   && (Flat(pos) - Flat(hit.position)).sqrMagnitude < 4f;
        }

        // ---------- Map objectives ----------

        // Returns true if it gave an order for an objective this think.
        bool GoForObjective()
        {
            // New objectives only with at least half health; a monster fight goes on until the bot retreats.
            bool fresh = HealthFraction >= 0.5f;
            Vector3 pos = transform.position;
            float range = objectiveRange * objectiveRange;
            // Gloamwood at night: bots keep to the lit lanes, but finish what they started and go for the shards.
            bool dark = DayNight.IsNight;

            // A neutral monster: only as a group (a jungle camp alone), with no enemy hero near it. Keep at it once the
            // fight started.
            Unit monster = null;
            float best = range;
            foreach (Unit u in Unit.All)
            {
                if (u.kind != UnitKind.Monster || u.team != Team.Neutral || !u.IsTargetable) continue;
                float d = TravelSqr(pos, u.transform.position);
                if (d >= best || !SafeToTake(u.transform.position)) continue;
                bool engaged = _hero.AttackTarget == u;
                bool camp = u.TryGetComponent(out CampMonster _);
                int group = camp ? 1 : objectiveGroup;
                // Clockwork: the only way out of a camp on the enemy's side is past their towers.
                if (camp && !engaged && Gates.Instance != null && BehindTower(u.transform.position)) continue;
                if (!engaged && (dark || !fresh || AlliesNear(u.transform.position) < group)) continue;
                if (!Winnable(u)) continue;
                best = d;
                monster = u;
            }
            if (monster != null)
            {
                _hero.OrderAttack(monster);
                return true;
            }
            if (!fresh) return false;

            // A Reliquary whose keepers are dead: stand next to it until it opens.
            foreach (Reliquary vault in Reliquary.All)
            {
                if (!vault.CanOpen || TravelSqr(pos, vault.transform.position) > range) continue;
                if (!SafeToTake(vault.transform.position)) continue;
                StandAt(vault.transform.position, vault.OpenDistance - 0.6f);
                return true;
            }

            // A shard: the nearest one in reach.
            EssenceShard shard = null;
            best = range;
            foreach (EssenceShard s in EssenceShard.All)
            {
                float d = (Flat(s.transform.position) - Flat(pos)).sqrMagnitude;
                if (d >= best || IsUnsafe(s.transform.position)) continue;
                // Tidewater: a shard on a sandbar only with time to get there and off before the water is back.
                if (Tide.Instance != null && Tide.Instance.OnSandbar(s.transform.position) && !Tide.Instance.SafeForBots) continue;
                best = d;
                shard = s;
            }
            if (shard != null)
            {
                MoveTo(shard.transform.position);
                return true;
            }

            // Clockwork: the Guardian or the Reliquary is up behind shut hall gates, and the team is here to take it.
            if (WantsHallOpen())
                foreach (Lever lever in Lever.All)
                {
                    if ((Flat(lever.transform.position) - Flat(pos)).sqrMagnitude > range || !SafeToTake(lever.transform.position)) continue;
                    if (AlliesNear(lever.transform.position) < objectiveGroup || AlliesCloserTo(lever.transform.position) > 0) continue;
                    StandAt(lever.transform.position, lever.radius * 0.8f);
                    return true;
                }

            // Ironpass's War Cart: walk along with it. One the enemy pushes is worth going for even with them next to it.
            WarCart cart = WarCart.Instance;
            if (cart != null && (Flat(cart.transform.position) - Flat(pos)).sqrMagnitude < cartRange * cartRange
                && AlliesCloserTo(cart.transform.position) < cartCrew && !IsUnsafe(cart.transform.position)
                && (SafeToTake(cart.transform.position) || cart.Holder != Team.Neutral && cart.Holder != _unit.team && HealthFraction >= 0.7f))
            {
                StandAt(cart.transform.position, cart.radius * 0.7f);
                return true;
            }

            // A shrine we don't hold, or one the enemy is running down: stand in it until it's ours.
            Shrine shrine = null;
            best = range;
            if (dark) return false;
            foreach (Shrine s in Shrine.All)
            {
                bool ours = s.Holder == _unit.team && s.Progress >= 1f;
                float d = (Flat(s.transform.position) - Flat(pos)).sqrMagnitude;
                // Frontier's outposts are far off the lanes: worth a longer walk while the lane is quiet (no enemy hero in
                // sight). One the enemy holds shoots, so only as a group, and in good health.
                if (s.TryGetComponent(out Outpost _))
                {
                    if (shrine == null && best <= range) best = outpostRange * outpostRange;
                    if (s.Holder != Team.Neutral && !ours && (HealthFraction < 0.7f || AlliesNear(s.transform.position) < objectiveGroup)) continue;
                    if (!SafeToTake(s.transform.position)) continue;
                }
                if (ours || d >= best || IsUnsafe(s.transform.position)) continue;
                if (ObjectiveSpawner.Instance != null && s.Spot >= 0 && ObjectiveSpawner.Instance.SecondsUntil(s.Spot) > 0f) continue;
                best = d;
                shrine = s;
            }
            if (shrine != null)
            {
                StandAt(shrine.transform.position, shrine.radius * 0.6f);
                return true;
            }
            return false;
        }

        // In base with nothing to do there: travel to an outpost the team holds next to this bot's lane, if it's quiet there.
        bool TravelToOutpost()
        {
            if (Outpost.All.Count == 0 || !Waygate.InBase(_unit) || Waygate.CooldownLeft(_unit) > 0f) return false;
            if (_lane == null || HealthFraction < returnHealth || ObjectiveSpawner.Instance == null) return false;
            foreach (Outpost o in Outpost.All)
            {
                if (o.Holder != _unit.team || !SafeToTake(o.transform.position)) continue;
                int segment = NearestLaneSegment(o.transform.position, out float off);
                if (off > outpostRange) continue;
                if (!Waygate.TryTravel(_hero, ObjectiveSpawner.Instance.SpotNear(o.transform.position))) continue;
                // From there it joins its lane, not the way out of the base (see Advance).
                _furthest = Mathf.Max(_furthest, segment + 1);
                return true;
            }
            return false;
        }

        // The lane next to a point is in a standing enemy tower's reach (creeps there or not).
        bool BehindTower(Vector3 point)
        {
            if (_lane == null || _lane.Length < 2) return false;
            int i = NearestLaneSegment(point, out _);
            Vector3 a = Flat(_lane[i]), ab = Flat(_lane[i + 1]) - a;
            Vector3 onLane = a + ab * Mathf.Clamp01(Vector3.Dot(Flat(point) - a, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
            foreach (Unit tower in Unit.All)
                if (tower.kind == UnitKind.Tower && tower.IsAlive && tower.IsEnemyOf(_unit) && tower.TryGetComponent(out Attacker attack)
                    && FlatDistance(onLane, tower.transform.position) <= attack.range + tower.radius + _unit.radius + 1.5f) return true;
            return false;
        }

        // Within `distance` of `center` (on the side the bot is on, so it doesn't walk into what's in the middle).
        void StandAt(Vector3 center, float distance)
        {
            Vector3 away = Flat(transform.position - center);
            if (away.sqrMagnitude <= distance * distance)
            {
                Hold();
                return;
            }
            MoveTo(center + away.normalized * Mathf.Max(0.5f, distance - 0.5f));
        }

        bool SafeToTake(Vector3 point)
        {
            if (IsUnsafe(point)) return false;
            foreach (Unit u in Unit.All)
                if (u.kind == UnitKind.Hero && u.IsAlive && u.IsEnemyOf(_unit) && u.team != Team.Neutral
                    && (Flat(u.transform.position) - Flat(point)).sqrMagnitude < objectiveSafeRange * objectiveSafeRange)
                    return false;
            return true;
        }

        // How far it is to an objective, squared: in a straight line, on Skyreach by wind current, on Clockwork by which
        // gates are open.
        static float TravelSqr(Vector3 from, Vector3 to)
        {
            if (Gates.Instance != null) return Gates.Instance.TravelSqr(from, to);
            if (WindCurrents.Instance == null) return (Flat(to) - Flat(from)).sqrMagnitude;
            float d = WindCurrents.Instance.Travel(from, to);
            return d * d;
        }

        // A rough damage race: the allied heroes near a monster (and the monsters fighting next to it) by attack
        // damage per second and health. Spells, armour and resistances are left out, hence the wide margin.
        bool Winnable(Unit monster)
        {
            float ourDps = 0f, ourHealth = 0f, theirDps = 0f, theirHealth = 0f;
            Vector3 at = Flat(monster.transform.position);
            foreach (Unit u in Unit.All)
            {
                if (!u.IsAlive) continue;
                float d = (Flat(u.transform.position) - at).sqrMagnitude;
                if (u.kind == UnitKind.Hero && u.team == _unit.team && TravelSqr(u.transform.position, at) < objectiveRange * objectiveRange)
                {
                    ourDps += Dps(u);
                    ourHealth += u.Health;
                }
                else if (u.kind == UnitKind.Monster && u.team == Team.Neutral && d < 100f)
                {
                    theirDps += Dps(u);
                    theirHealth += u.Health;
                }
            }
            if (ourDps <= 0f) return false;
            if (theirDps <= 0f) return true;
            return theirHealth / ourDps < 0.6f * (ourHealth / theirDps);
        }

        static float Dps(Unit u) =>
            u.TryGetComponent(out Attacker a) ? a.TotalDamage * a.attacksPerSecond * a.attackSpeedMultiplier : 0f;

        int AlliesNear(Vector3 point)
        {
            int count = 0;
            foreach (Unit u in Unit.All)
                if (u.kind == UnitKind.Hero && u.IsAlive && u.team == _unit.team
                    && TravelSqr(u.transform.position, point) < objectiveRange * objectiveRange)
                    count++;
            return count;
        }

        static bool WantsHallOpen()
        {
            Gates gates = Gates.Instance;
            if (gates == null || gates.HallOpen || gates.Locked) return false;
            if (Reliquary.All.Count > 0) return true;
            foreach (Unit u in Unit.All)
                if (u.kind == UnitKind.Monster && u.IsAlive && u.TryGetComponent(out Guardian _)) return true;
            return false;
        }

        // Living allied heroes nearer to a point than this bot is.
        int AlliesCloserTo(Vector3 point)
        {
            float mine = (Flat(transform.position) - Flat(point)).sqrMagnitude;
            int count = 0;
            foreach (Unit u in Unit.All)
                if (u != _unit && u.kind == UnitKind.Hero && u.IsAlive && u.team == _unit.team
                    && (Flat(u.transform.position) - Flat(point)).sqrMagnitude < mine) count++;
            return count;
        }

        // ---------- Abilities ----------

        // Returns true if a cast was ordered this think.
        bool UseAbilities(Unit enemyHero)
        {
            // An aimed channel (Barrage) follows the hero it's fighting.
            if (enemyHero != null && Channel.IsChanneling(_unit)) _abilities.SetAim(enemyHero.transform.position);
            for (int slot = 0; slot < AbilityCaster.SlotCount; slot++)
            {
                if (_abilities.GetCastBlock(slot) != CastBlock.None) continue;
                AbilityDefinition ability = _abilities.GetSlot(slot).ability;
                if (_abilities.HasRecast(slot))
                {
                    Vector3 aim = enemyHero != null ? enemyHero.transform.position : transform.position + transform.forward;
                    if ((_abilities.GetSlot(slot).returning ? WantsReturn(slot, enemyHero) : WantsRecast(ability, enemyHero)) && _hero.OrderCast(slot, aim, null)) return true;
                    continue;
                }
                // Varga: casts freely below 70 Fervor; above 85, only to finish a hero (or Supernova, which spends it).
                if (_abilities.UsesFervor && _abilities.Mana > 70f && ability is not SupernovaSpell
                    && (_abilities.Mana > 85f ? enemyHero == null || enemyHero.Health / enemyHero.maxHealth > 0.2f : enemyHero == null))
                    continue;
                switch (ability)
                {
                    case ChargedSpell charged:
                        // Long Draw, Surge: start charging at a hero in full-charge reach; the release is WantsRecast.
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= charged.ReachAt(1f) * 0.9f
                            && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        break;
                    case BlinkSpell blink:
                        // Blink: away from the hero it's fighting when low.
                        if (enemyHero != null && _unit.Health < _unit.maxHealth * 0.35f && _unit.EdgeDistanceTo(enemyHero) <= 6f)
                        {
                            Vector3 away = transform.position - enemyHero.transform.position;
                            away.y = 0f;
                            if (away.sqrMagnitude > 0.01f
                                && _hero.OrderCast(slot, transform.position + away.normalized * blink.distance, null)) return true;
                        }
                        break;
                    case PurifySpell:
                        break; // TryBreakFree
                    case LifelineSpell lifeline:
                    {
                        Unit ally = HurtAlly(lifeline.range, 0.6f);
                        if (ally != null && _hero.OrderCast(slot, ally.transform.position, ally)) return true;
                        break;
                    }
                    case SoulLinkSpell link:
                    {
                        // Soul Link: an allied hero in a fight, below 70% health.
                        if (enemyHero == null) break;
                        Unit ally = HurtAlly(link.range, 0.7f);
                        if (ally != null && ally != _unit && _hero.OrderCast(slot, ally.transform.position, ally)) return true;
                        break;
                    }
                    case SentrySpell sentry:
                        // Sentry: a ward ahead of it when no enemy hero is around and it has none out.
                        if (enemyHero == null && SentryWard.CountOf(_unit) == 0)
                        {
                            Vector3 ahead = transform.position + transform.forward * sentry.range * 0.8f;
                            if (_hero.OrderCast(slot, ahead, null)) return true;
                        }
                        break;
                    case LatchSpell latch:
                        // Latch: only to jump on a hero it wants to fight.
                        if (enemyHero != null && WantsToFight(enemyHero) && _unit.EdgeDistanceTo(enemyHero) <= latch.maxDistance * 0.85f
                            && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        break;
                    case DreadSpell dread:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= dread.radius - 0.5f
                            && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case ProjectileSpell seeker when seeker.homingLoseRange > 0f:
                        // Seeker: on a hero in range.
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= seeker.range
                            && _hero.OrderCast(slot, enemyHero.transform.position, enemyHero)) return true;
                        break;
                    case ProjectileSpell heroShot when heroShot.heroesOnly:
                        // Hex, Leash: heroes only.
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= heroShot.maxDistance * 0.85f
                            && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        break;
                    case BurstSpell silence when silence.silenceByRank is { Length: > 0 } && silence.silenceByRank[0] > 0f:
                        // Null Field: heroes only.
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= silence.range
                            && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        break;
                    case HorizonShotSpell shot:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= shot.length * 0.8f
                            && enemyHero.Health / enemyHero.maxHealth < 0.6f
                            && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        break;
                    case UpdraftSpell:
                        // Away from a hero that got close.
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= 3f
                            && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        break;
                    case SupernovaSpell nova:
                        if (EnemyHeroesNear(transform.position, nova.radius) >= 2 && _abilities.Mana >= 60f
                            && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case ShiftSpell shift:
                    {
                        // Bear: Maul whatever is in front; Wolf: Lunge Bite a hero.
                        MeleeSpell part = shift.Current(_unit);
                        if (part == null) break;
                        float reach = part.lunge ? part.range : part.reach;
                        Unit target = enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= reach ? enemyHero : null;
                        if (target == null && !part.lunge && ManaFraction > 0.5f)
                            target = _unit.FindClosestEnemy(reach, u => u.kind == UnitKind.Creep && !IsUnsafe(u.transform.position));
                        if (target != null && _hero.OrderCast(slot, target.transform.position, null)) return true;
                        break;
                    }
                    case BrambleRingSpell ring:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= ring.radius
                            && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case DashSpell dash when dash.stopAtHero:
                        // Rampage: onto a hero it wants to fight.
                        if (enemyHero != null && WantsToFight(enemyHero) && _unit.EdgeDistanceTo(enemyHero) <= dash.distance - 1f
                            && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        break;
                    case DashSpell dash:
                    {
                        // Frostcut: through a hero in reach, or through creeps while mana is plentiful.
                        Unit target = enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= dash.distance ? enemyHero : null;
                        if (target == null && slot != AbilityCaster.UltimateSlot && ManaFraction > 0.6f)
                            target = _unit.FindClosestEnemy(dash.distance * 0.7f, u => u.kind == UnitKind.Creep && !IsUnsafe(u.transform.position));
                        if (target != null && _hero.OrderCast(slot, target.transform.position, null)) return true;
                        break;
                    }
                    case StormAnchorSpell anchor:
                        if (EnemyHeroesNear(transform.position, anchor.radius) >= 1 && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case PulseZoneSpell zone when zone.targeting == AbilityTargeting.Instant:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= zone.radius - 0.5f && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case PulseZoneSpell zone:
                    {
                        // Garden of Dawn: on a hurt or held ally in a fight.
                        if (enemyHero == null) break;
                        Unit ally = HeldAlly(zone.range) ?? HurtAlly(zone.range, 0.6f);
                        if (ally != null && _hero.OrderCast(slot, ally.transform.position, null)) return true;
                        break;
                    }
                    case ShieldAllySpell shield when shield.targeting == AbilityTargeting.Unit:
                    {
                        // Purifying Bloom: cleanse an ally under crowd control, else shield a hurt one in a fight.
                        float reach = shield.RangeFor(_unit);
                        Unit ally = HeldAlly(reach) ?? (enemyHero != null ? HurtAlly(reach, 0.5f) : null);
                        if (ally != null && _hero.OrderCast(slot, ally.transform.position, ally)) return true;
                        break;
                    }
                    case ShieldAllySpell gust when gust.missingHealByRank is { Length: > 0 }:
                        // Second Wind: when an ally near it is badly hurt in a fight.
                        if (enemyHero != null && HurtAlly(gust.radius, 0.45f) != null && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case ShieldAllySpell:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= 8f && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case IceWallSpell ice:
                    {
                        if (enemyHero == null) break;
                        float d = _unit.EdgeDistanceTo(enemyHero);
                        Vector3 me = Flat(transform.position), them = Flat(enemyHero.transform.position);
                        Vector3 dir = (them - me).sqrMagnitude > 0.01f ? (them - me).normalized : transform.forward;
                        if (ice.shape == IceWallShape.Ring)
                        {
                            if (d <= ice.range && (WantsToFight(enemyHero) || EnemyHeroesNear(enemyHero.transform.position, ice.length) >= 2)
                                && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        }
                        else if (ice.shape == IceWallShape.Glacier)
                        {
                            if (d <= 6f && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        }
                        else if (d <= ice.range + 2f)
                        {
                            // Behind a hurt enemy hero (cut its retreat), or between the bot and one coming for it.
                            bool fleeing = enemyHero.Health / enemyHero.maxHealth < 0.4f && WantsToFight(enemyHero);
                            Vector3 point = fleeing ? them + dir * 2f : me + dir * Mathf.Min(d * 0.5f, ice.range);
                            if ((fleeing || d <= 5f) && (point - me).magnitude <= ice.range && _hero.OrderCast(slot, point, null)) return true;
                        }
                        break;
                    }
                    case TrapSpell trap:
                    {
                        // On an enemy hero in reach; otherwise (basic traps, mana to spare) guard the ground near the bot.
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= trap.range
                            && (trap.layout == TrapLayout.Field || Trap.CountOf(_unit, trap.kind, cappedOnly: true) < Mathf.Max(1, trap.cap))
                            && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        if (enemyHero == null && trap.layout == TrapLayout.One && ManaFraction > 0.7f
                            && Trap.CountOf(_unit, trap.kind, cappedOnly: true) < Mathf.Max(1, trap.cap))
                        {
                            Vector2 r = Random.insideUnitCircle * trap.range * 0.8f;
                            if (_hero.OrderCast(slot, transform.position + new Vector3(r.x, 0f, r.y), null)) return true;
                        }
                        break;
                    }
                    case SwapSpell swap:
                    {
                        float reach = swap.RangeFor(_unit);
                        // Pull a badly hurt ally out of a fight, or drag a lone, hurt enemy hero in.
                        Unit ally = enemyHero != null ? HurtAlly(reach, 0.3f) : null;
                        if (ally == _unit) ally = null;
                        if (ally != null && EnemyHeroesNear(ally.transform.position, 5f) >= 1
                            && _hero.OrderCast(slot, ally.transform.position, ally)) return true;
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= reach && swap.IsValidTarget(_unit, enemyHero)
                            && WantsToFight(enemyHero) && EnemyHeroesNear(enemyHero.transform.position, 6f) == 1
                            && enemyHero.Health / enemyHero.maxHealth < 0.5f
                            && _hero.OrderCast(slot, enemyHero.transform.position, enemyHero)) return true;
                        break;
                    }
                    case ProjectileSpell wave when wave.allyHealByRank is { Length: > 0 } && wave.allyHealByRank[0] > 0f:
                    {
                        // Mending Wave: toward a hurt ally, else at an enemy hero.
                        Unit ally = HurtAlly(wave.maxDistance * 0.85f, 0.75f);
                        if (ally == _unit) ally = null;
                        Unit target = ally ?? (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= wave.maxDistance * 0.85f ? enemyHero : null);
                        if (target != null && _hero.OrderCast(slot, target.transform.position, null)) return true;
                        break;
                    }
                    case ProjectileSpell spell:
                    {
                        Unit target = enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= spell.maxDistance * 0.85f
                            ? enemyHero
                            : null;
                        // Basic spells also clear creeps while mana is plentiful.
                        if (target == null && slot != AbilityCaster.UltimateSlot && ManaFraction > 0.5f)
                            target = _unit.FindClosestEnemy(spell.maxDistance * 0.6f,
                                u => u.kind == UnitKind.Creep && !IsUnsafe(u.transform.position));
                        if (target != null && _hero.OrderCast(slot, target.transform.position, null)) return true;
                        break;
                    }
                    case BurstSpell burst:
                    {
                        Unit target = enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= burst.range ? enemyHero : null;
                        if (target == null && ManaFraction > 0.5f)
                            target = _unit.FindClosestEnemy(burst.range * 0.8f,
                                u => u.kind == UnitKind.Creep && !IsUnsafe(u.transform.position));
                        if (target != null && _hero.OrderCast(slot, target.transform.position, null)) return true;
                        break;
                    }
                    case MeleeSpell melee:
                    {
                        // Lunge toward a hero in dash range; swing at whatever is in reach.
                        float reach = melee.lunge ? melee.range : melee.lineLength > 0f ? melee.lineLength : melee.reach;
                        Unit target = enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= reach ? enemyHero : null;
                        if (target == null && !melee.lunge && ManaFraction > 0.5f)
                            target = _unit.FindClosestEnemy(reach, u => u.kind == UnitKind.Creep && !IsUnsafe(u.transform.position));
                        if (target != null && _hero.OrderCast(slot, target.transform.position, null)) return true;
                        break;
                    }
                    case ChargeSpell charge:
                    {
                        if (enemyHero != null && WantsToFight(enemyHero) && _unit.EdgeDistanceTo(enemyHero) <= charge.distance - 1f
                            && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        // A dash through enemies (Gale Step) also clears creeps, keeping a charge back to escape with.
                        if (!charge.passThrough || slot == AbilityCaster.UltimateSlot || ManaFraction <= 0.5f
                            || _abilities.GetSlot(slot).charges < _abilities.MaxChargesOf(slot)) break;
                        Unit creep = _unit.FindClosestEnemy(charge.distance * 0.7f,
                            u => u.kind == UnitKind.Creep && !IsUnsafe(u.transform.position));
                        if (creep != null && _hero.OrderCast(slot, creep.transform.position, null)) return true;
                        break;
                    }
                    case TauntSpell taunt:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= taunt.radius - 0.5f
                            && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case ParrySpell:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= 3f && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case ShieldSpell shield:
                    {
                        Unit ally = HurtAlly(shield.range, 0.7f);
                        if (ally == null && enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= 5f) ally = _unit;
                        if (ally != null && _hero.OrderCast(slot, ally.transform.position, ally)) return true;
                        break;
                    }
                    case RallySpell:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= 8f && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case EmpowerSpell:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= _attacker.range + 2f && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case StealthSpell:
                        // To close in on a hero it wants to fight (escaping: UseEscapeAbilities).
                        if (enemyHero != null && WantsToFight(enemyHero) && _unit.EdgeDistanceTo(enemyHero) > _attacker.range + 2f
                            && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case HealSpell bless when bless.blessSecondsByRank is { Length: > 0 }:
                    {
                        // Second Bloom: on a badly hurt ally (or itself) in a fight.
                        Unit ally = enemyHero != null ? HurtAlly(bless.range, 0.35f) : null;
                        if (ally != null && !Blessing.IsBlessed(ally) && _hero.OrderCast(slot, ally.transform.position, ally)) return true;
                        break;
                    }
                    case StormOrbsSpell orbs:
                    {
                        // Storm Orbs: when a hero is close enough to walk into them, or to clear creeps.
                        if (OrbitingOrbs.OrbsLeft(_unit) > 0) break;
                        bool hero = enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= orbs.orbitRadius + 1.5f;
                        bool creeps = !hero && slot != AbilityCaster.UltimateSlot && ManaFraction > 0.5f
                                      && _unit.FindClosestEnemy(orbs.orbitRadius + 0.5f,
                                          u => u.kind == UnitKind.Creep && !IsUnsafe(u.transform.position)) != null;
                        if ((hero || creeps) && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    }
                    case DeployTurretSpell turret:
                    {
                        // Deploy Turret: between the bot and an enemy hero, or by a creep wave it is pushing.
                        Unit target = enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= turret.range + 4f ? enemyHero : null;
                        if (target == null && ManaFraction > 0.5f)
                            target = _unit.FindClosestEnemy(turret.range, u => u.kind == UnitKind.Creep && !IsUnsafe(u.transform.position));
                        if (target == null) break;
                        Vector3 to = Flat(target.transform.position) - Flat(transform.position);
                        Vector3 point = transform.position + Vector3.ClampMagnitude(to, turret.range - 0.5f);
                        if (_hero.OrderCast(slot, point, null)) return true;
                        break;
                    }
                    case HealSpell heal when heal.area:
                        if (HurtAlly(heal.radius, 0.6f) != null && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case HealSpell heal:
                    {
                        Unit ally = HurtAlly(heal.range, 0.7f);
                        if (ally != null && _hero.OrderCast(slot, ally.transform.position, ally)) return true;
                        break;
                    }
                    case BuffSpell:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= 8f && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case AuraSpell aura:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= aura.radius
                            && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case LeapSpell leap:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= leap.range
                            && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        break;
                    case ZoneSpell zone when zone.Offensive:
                        if (enemyHero != null && _unit.EdgeDistanceTo(enemyHero) <= zone.range + zone.radius * 0.5f
                            && _hero.OrderCast(slot, enemyHero.transform.position, null)) return true;
                        break;
                    case ZoneSpell zone:
                        // Supportive zones (healing, speed): on the bot itself, in a fight.
                        if (enemyHero != null && _hero.OrderCast(slot, transform.position, null)) return true;
                        break;
                    case CooldownResetSpell:
                        if (enemyHero != null && AnyBasicOnCooldown(2f) && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case ShieldWallSpell:
                    case SpellStormSpell:
                    case StormCloudSpell:
                        if (enemyHero != null && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    case HasteSpell:
                        if (enemyHero != null && enemyHero.Health / enemyHero.maxHealth < 0.5f
                            && _hero.OrderCast(slot, default, null)) return true;
                        break;
                    default:
                        if (ability != null && enemyHero != null && ability.targeting == AbilityTargeting.Unit
                            && ability.IsValidTarget(_unit, enemyHero)
                            && _hero.OrderCast(slot, enemyHero.transform.position, enemyHero)) return true;
                        break;
                }
            }
            return false;
        }

        void UseEscapeAbilities(Unit enemyHero)
        {
            if (enemyHero == null) return;
            for (int slot = 0; slot < AbilityCaster.SlotCount; slot++)
            {
                if (_abilities.GetCastBlock(slot) != CastBlock.None) continue;
                AbilityDefinition ability = _abilities.GetSlot(slot).ability;
                if (ability is HasteSpell || ability is ShieldWallSpell || ability is StealthSpell) _hero.OrderCast(slot, default, null);
                else if (ability is ShieldSpell) _hero.OrderCast(slot, transform.position, _unit);
                // A dash that goes through enemies (Gale Step): straight away from the enemy hero.
                else if (ability is ChargeSpell { passThrough: true } dash)
                {
                    Vector3 away = Flat(transform.position) - Flat(enemyHero.transform.position);
                    if (away.sqrMagnitude < 0.01f) away = -transform.forward;
                    _hero.OrderCast(slot, transform.position + away.normalized * dash.distance, null);
                }
            }
        }

        // The second part of a spell with a recast: Storm Hammer dashes in when the bot wants the fight; afterimages
        // (Frostcut, Shatterpoint) snap back when the bot is hurt.
        bool WantsRecast(AbilityDefinition ability, Unit enemyHero) => ability switch
        {
            StormHammerSpell => enemyHero != null && (WantsToFight(enemyHero) || enemyHero.Health / enemyHero.maxHealth < 0.3f),
            // Hold to charge (Long Draw, Surge): release after a near-full charge, at a hero still in reach (else let it go after the limit).
            ChargedSpell charged => enemyHero != null && charged.ChargeOf(_unit) >= 0.8f
                                    && _unit.EdgeDistanceTo(enemyHero) <= charged.ReachAt(charged.ChargeOf(_unit)),
            _ => _unit.Health / _unit.maxHealth < 0.5f || EnemyHeroesNear(transform.position, 4f) >= 2,
        };

        // Return (mod): back out when hurt or outnumbered, if the start is further from the enemy than here.
        bool WantsReturn(int slot, Unit enemyHero)
        {
            if (_unit.Health / _unit.maxHealth >= 0.5f && EnemyHeroesNear(transform.position, 4f) < 2) return false;
            if (enemyHero == null) return false;
            Vector3 enemy = Flat(enemyHero.transform.position);
            return (Flat(_abilities.GetSlot(slot).returnTo) - enemy).magnitude > (Flat(transform.position) - enemy).magnitude + 1f;
        }

        int EnemyHeroesNear(Vector3 point, float radius)
        {
            int count = 0;
            foreach (Unit u in Unit.All)
                if (u.kind == UnitKind.Hero && u.IsTargetable && u.IsEnemyOf(_unit)
                    && (Flat(u.transform.position) - Flat(point)).magnitude - u.radius <= radius) count++;
            return count;
        }

        // An allied hero (this bot included) within `range` under a stun, root, taunt or silence, or null.
        Unit HeldAlly(float range)
        {
            foreach (Unit u in Unit.All)
            {
                if (u.kind != UnitKind.Hero || u.IsEnemyOf(_unit) || !u.IsAlive) continue;
                if (u != _unit && _unit.EdgeDistanceTo(u) > range) continue;
                if (CrowdControl.HasCrowdControl(u)) return u;
            }
            return null;
        }

        // The most hurt allied hero (this bot included) within `range` below `healthFraction`, or null.
        bool TryBreakFree()
        {
            if (EnemyHeroesNear(transform.position, 10f) == 0) return false;
            for (int slot = 0; slot < AbilityCaster.SlotCount; slot++)
                if (_abilities.GetSlot(slot).ability is { CastWhileDisabled: true } && _abilities.GetCastBlock(slot) == CastBlock.None
                    && _hero.OrderCast(slot, transform.position, null)) return true;
            return false;
        }

        Unit HurtAlly(float range, float healthFraction)
        {
            Unit best = null;
            float lowest = healthFraction;
            foreach (Unit u in Unit.All)
            {
                if (u.kind != UnitKind.Hero || u.IsEnemyOf(_unit) || !u.IsAlive) continue;
                if (u != _unit && _unit.EdgeDistanceTo(u) > range) continue;
                float fraction = u.Health / u.maxHealth;
                if (fraction < lowest)
                {
                    lowest = fraction;
                    best = u;
                }
            }
            return best;
        }

                bool AnyBasicOnCooldown(float minRemaining)
        {
            for (int i = 0; i < AbilityCaster.SlotCount; i++)
                if (i != AbilityCaster.UltimateSlot && _abilities.GetSlot(i).cooldownRemaining > minRemaining) return true;
            return false;
        }

        void SpendSkillPoints()
        {
            while (_abilities.SkillPoints > 0)
            {
                int best = -1;
                for (int i = 0; i < AbilityCaster.SlotCount; i++)
                {
                    if (i == AbilityCaster.UltimateSlot || !_abilities.CanLevelUp(i)) continue;
                    if (best < 0 || _abilities.GetSlot(i).rank < _abilities.GetSlot(best).rank) best = i;
                }
                if (best < 0 || !_abilities.TryLevelUp(best)) return;
            }
        }

        // ---------- Shopping (one purchase per think) ----------

        void BuyThings()
        {
            InventoryItem item = NextPurchase(out int spellSlot);
            if (item != null && Buy(item, out int inventorySlot) && spellSlot >= 0)
                Loadout.EquipFromInventory(_inventory, _abilities, inventorySlot, spellSlot);
        }

        bool WantsToShop() => _shop != null && NextPurchase(out _) != null;

        // The next affordable thing worth buying, and the spell slot it goes into (-1 for equipment). In order:
        // a spell for every empty basic slot, mods for those spells (ones the spell lacks first), then the best
        // item, keeping one inventory slot free for spells and mods passing through.
        InventoryItem NextPurchase(out int spellSlot)
        {
            spellSlot = -1;
            if (_shop.catalog == null || _inventory == null || _progression == null || _inventory.IsFull) return null;
            if (!fullShopping) return FirstSpell(out spellSlot);

            for (int slot = 0; slot < AbilityCaster.SlotCount; slot++)
            {
                if (_abilities.IsSlotLocked(slot) || _abilities.GetSlot(slot).ability != null) continue;
                AbilityDefinition spell = PickRandom<AbilityDefinition>(a => !a.IsPassive);
                if (spell == null) break;
                spellSlot = slot;
                return spell;
            }

            for (int slot = 0; slot < AbilityCaster.SlotCount; slot++)
            {
                AbilityDefinition spell = _abilities.GetSlot(slot).ability;
                if (spell == null || _abilities.IsSlotLocked(slot) || _abilities.FirstFreeSocket(slot) < 0) continue;
                ModDefinition mod = PickRandom<ModDefinition>(m => m.Supports(spell) && !HasMod(slot, m))
                                    ?? PickRandom<ModDefinition>(m => m.Supports(spell));
                if (mod == null) continue;
                spellSlot = slot;
                return mod;
            }

            if (EmptyInventorySlots() < 2) return null;
            ItemDefinition best = null;
            foreach (InventoryItem item in _shop.catalog.items)
                if (item is ItemDefinition equipment && equipment.cost <= _progression.Gold
                    && (best == null || equipment.cost > best.cost || (equipment.cost == best.cost && equipment.attackDamage > best.attackDamage)))
                    best = equipment;
            return best;
        }

        // Without fullShopping: the shop's first spell for the first basic slot, once.
        InventoryItem FirstSpell(out int spellSlot)
        {
            spellSlot = -1;
            for (int slot = 0; slot < AbilityCaster.SlotCount; slot++)
            {
                if (_abilities.IsSlotLocked(slot)) continue;
                if (_abilities.GetSlot(slot).ability != null) return null;
                if (spellSlot < 0) spellSlot = slot;
            }
            foreach (InventoryItem item in _shop.catalog.items)
                if (item is AbilityDefinition spell && !spell.IsPassive && spell.cost <= _progression.Gold) return spell;
            spellSlot = -1;
            return null;
        }

        bool Buy(InventoryItem item, out int inventorySlot)
        {
            inventorySlot = -1;
            if (_shop.TryBuy(_unit, _progression, _inventory, item) != ShopResult.Ok) return false;
            for (int i = Inventory.SlotCount - 1; i >= 0; i--)
                if (_inventory.Get(i) == item)
                {
                    inventorySlot = i;
                    break;
                }
            return inventorySlot >= 0;
        }

        T PickRandom<T>(System.Func<T, bool> filter) where T : InventoryItem
        {
            T chosen = null;
            int seen = 0;
            foreach (InventoryItem item in _shop.catalog.items)
            {
                if (item is not T typed || typed.cost > _progression.Gold || !filter(typed)) continue;
                if (Random.Range(0, ++seen) == 0) chosen = typed; // reservoir sampling
            }
            return chosen;
        }

        bool HasMod(int slot, ModDefinition mod)
        {
            for (int s = 0; s < AbilityCaster.MaxModSockets; s++)
                if (_abilities.GetMod(slot, s) == mod) return true;
            return false;
        }

        int EmptyInventorySlots()
        {
            int n = 0;
            for (int i = 0; i < Inventory.SlotCount; i++)
                if (_inventory.Get(i) == null) n++;
            return n;
        }

        // ---------- Tower safety ----------

        // Somewhere a bot shouldn't walk or chase into.
        bool IsUnsafe(Vector3 point) => InTowerDanger(point) || InEnemyBase(point);

        // The enemy fountain, where their heroes heal. Off limits until their core can be hit.
        bool InEnemyBase(Vector3 point)
        {
            if (_enemyShop == null || FlatDistance(point, _enemyShop.transform.position) > _enemyShop.radius) return false;
            foreach (Unit u in Unit.All)
                if (u.kind == UnitKind.Core && u.IsEnemyOf(_unit) && u.IsTargetable) return false;
            return true;
        }

        // Inside an enemy tower's reach with no allied creep there to draw its fire.
        bool InTowerDanger(Vector3 point)
        {
            foreach (Unit tower in Unit.All)
            {
                if (tower.kind != UnitKind.Tower || !tower.IsAlive || !tower.IsEnemyOf(_unit)) continue;
                if (!tower.TryGetComponent(out Attacker towerAttack)) continue;
                float reach = towerAttack.range + tower.radius + _unit.radius + 1.5f;
                if (FlatDistance(point, tower.transform.position) > reach) continue;
                if (!AlliedCreepNear(tower.transform.position, towerAttack.range + tower.radius)) return true;
            }
            return false;
        }

        // A tower is only hit while allied creeps are inside its range; anything else (the core) while no tower covers it.
        bool StructureIsSafe(Unit structure)
        {
            if (structure.kind == UnitKind.Tower && structure.TryGetComponent(out Attacker towerAttack))
                return AlliedCreepNear(structure.transform.position, towerAttack.range + structure.radius);
            return !IsUnsafe(structure.transform.position);
        }

        bool AlliedCreepNear(Vector3 point, float radius)
        {
            foreach (Unit u in Unit.All)
                if (u.kind == UnitKind.Creep && u.team == _unit.team && u.IsAlive
                    && FlatDistance(u.transform.position, point) <= radius) return true;
            return false;
        }

        // ---------- Movement ----------

        void MoveTo(Vector3 point)
        {
            bool sameGoal = (Flat(point) - Flat(_lastMove)).sqrMagnitude < 1f;
            if (sameGoal && _hero.AttackTarget == null && !_hero.HasPendingCast && IsMoving()) return;
            _lastMove = point;
            _hero.OrderMove(point, showMarker: false);
        }

        void Hold()
        {
            if (_hero.AttackTarget != null || IsMoving()) _hero.Stop();
        }

        bool IsMoving() => TryGetComponent(out UnityEngine.AI.NavMeshAgent agent) && agent.enabled && agent.hasPath;

        static float FlatDistance(Vector3 a, Vector3 b) => (Flat(a) - Flat(b)).magnitude;

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        // The lane segment nearest `pos` (index of its first waypoint) and how far away it is.
        int NearestLaneSegment(Vector3 pos, out float distance)
        {
            int best = 0;
            distance = float.MaxValue;
            for (int i = 0; i < _lane.Length - 1; i++)
            {
                Vector3 a = Flat(_lane[i]), ab = Flat(_lane[i + 1]) - a;
                float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(Flat(pos) - a, ab) / ab.sqrMagnitude) : 0f;
                float d = Vector3.Distance(Flat(pos), a + ab * t);
                if (d >= distance) continue;
                distance = d;
                best = i;
            }
            return best;
        }
    }
}
