using System;
using UnityEngine;

namespace Moba.Abilities
{
    public enum CastBlock { None, Dead, Stunned, Empty, NotLearned, Passive, OnCooldown, NotEnoughMana, Busy, Taunted, Rooted, Silenced, Hexed, Feared }

    // Four spell slots (Q/W/E/R), mana and cooldowns for one unit. Each slot holds an equipped spell and
    // three mod sockets. Ranks belong to the slot (learned with skill points from HeroProgression), so
    // swapping the spell in a slot keeps its rank, cooldown and socketed mods.
    [RequireComponent(typeof(Unit))]
    public class AbilityCaster : MonoBehaviour
    {
        public const int SlotCount = 4;
        // Every slot has 3 mod sockets; a hero ultimate can add one more to the basic slots (up to MaxModSockets).
        public const int ModSocketCount = 3;
        public const int MaxModSockets = 4;
        public const int UltimateSlot = 3;
        public static readonly string[] SlotKeys = { "Q", "W", "E", "R" };

        [Serializable]
        public class Slot
        {
            public AbilityDefinition ability;
            public ModDefinition[] mods = new ModDefinition[MaxModSockets];
            [NonSerialized] public int rank;
            [NonSerialized] public float cooldownRemaining;
            [NonSerialized] public float cooldownTotal;
            // Spells with charges (Gale Step): casts ready now, and each spent charge's time left to recharge.
            [NonSerialized] public int charges;
            [NonSerialized] public float[] recharge = new float[MaxCharges];
            [NonSerialized] public float rechargeTotal;
            // A recast window (Storm Hammer, Frostcut): while it's open, casting the slot again runs `recast` instead
            // (no mana, no cooldown check); the slot's cooldown waits until the window closes.
            [NonSerialized] public float recastRemaining;
            [NonSerialized] public Action<AbilityCastContext> recast;
            [NonSerialized] public AbilityCastContext recastContext;
            [NonSerialized] public float recastCooldown;
            // The open recast is the Return mod's: while the slot has a charge left (Twin), the key casts the spell again
            // instead. `returnImage` is its afterimage (WorldLook id).
            [NonSerialized] public bool returning;
            [NonSerialized] public int returnImage;
            [NonSerialized] public Vector3 returnTo;
        }

        // The most charges a spell can hold (a talent can add one to the spell's own).
        public const int MaxCharges = 3;
        // After a charge is spent, the next one can be cast this many seconds later.
        const float ChargeLockout = 0.4f;

        [SerializeField] Slot[] slots = new Slot[SlotCount];
        public float maxMana = 300f;
        public float manaRegenPerSecond = 2f;

        [Header("Hero passive (set by MatchBootstrap from the HeroDefinition)")]
        [Tooltip("Multiplies every cooldown (0.8 = 20% cooldown reduction).")]
        public float cooldownMultiplier = 1f;
        [Tooltip("Extra projectiles added to every projectile spell.")]
        public int passiveExtraProjectiles;
        [Tooltip("Hero talents for Storm Orbs, Deploy Turret and Second Bloom (ascension; copied into SpellModifiers).")]
        public int extraOrbs;
        public float orbSecondsBonus;
        public int extraTurrets;
        public float turretSecondsBonus;
        public float turretDamageBonus;
        public float blessBonusSeconds;
        [Tooltip("Multiplies the ultimate's cooldown on top of cooldownMultiplier (ascension talents).")]
        public float ultimateCooldownMultiplier = 1f;
        [Tooltip("Multiplies all spell damage (ascension talents).")]
        public float spellDamageMultiplier = 1f;
        [Tooltip("Multiplies the ultimate's damage and healing (ascension talents).")]
        public float ultimateDamageMultiplier = 1f;
        [Tooltip("Multiplies the ultimate's area (ascension talents).")]
        public float ultimateRadiusMultiplier = 1f;
        [Tooltip("Charges added to every spell with charges (ascension talents).")]
        public int extraCharges;
        [Tooltip("The ultimate slot holds the hero's own ultimate: it can't be swapped or unequipped.")]
        public bool ultimateLocked;

        Unit _unit;
        HeroProgression _progression;
        bool _noCooldowns;
        // Game-server clients: charges come from the server (SetChargesFromServer), not the local timers.
        bool _chargesFromServer;
        // Timed buffs (SpellStorm): multiply new cooldowns and mana costs while they last.
        float _temporaryCooldownMultiplier = 1f;
        float _temporaryManaCostMultiplier = 1f;

        public float Mana { get; private set; }

        // Where the hero aims during an aimed channel (Barrage reads it every shot): the player's cursor
        // (HeroController, through NetworkHero on a game server) or a bot's target.
        public Vector3 Aim { get; private set; }
        public void SetAim(Vector3 point) => Aim = point;

        // Varga: her "mana" is Fervor (BurnoutPassive). Casting adds half the cost instead of paying it, nothing
        // restores it, and burning out blocks casting. Null for everyone else.
        BurnoutPassive _fervor;
        public bool UsesFervor => _fervor != null;
        public void UseFervor(BurnoutPassive fervor)
        {
            _fervor = fervor;
            Mana = 0f;
        }
        // Fervor only (BurnoutPassive): sets the pool directly.
        public void SetFervor(float value) => Mana = Mathf.Clamp(value, 0f, maxMana);

        // Cheat menu: casts cost no mana.
        public bool NoManaCost { get; set; }

        // Cheat menu: casts start no cooldown. Turning it on also ends the cooldowns already running.
        public bool NoCooldowns
        {
            get => _noCooldowns;
            set
            {
                _noCooldowns = value;
                if (value)
                    foreach (Slot s in slots)
                    {
                        s.cooldownRemaining = 0f;
                        Array.Clear(s.recharge, 0, s.recharge.Length);
                    }
            }
        }
        public int SkillPoints { get; set; }

        public void SetTemporaryMultipliers(float cooldown, float manaCost)
        {
            _temporaryCooldownMultiplier = cooldown;
            _temporaryManaCostMultiplier = manaCost;
        }

        // What casting this slot costs right now (timed buffs included).
        public float ManaCostOf(int index)
        {
            Slot s = slots[index];
            if (s.ability == null) return 0f;
            return s.ability.ManaCost(s.rank) * _temporaryManaCostMultiplier * Mathf.Max(0f, 1f + ModSum(index, m => m.manaBonus));
        }

        // How much faster the slot's channels, aims and charges are (Quickdraw), for the charge bar.
        public float ChannelSpeedOf(int index) => ModSum(index, m => m.channelSpeed);

        // A number added up over the slot's active mods (cheaper than BuildModifiers for costs shown every frame).
        float ModSum(int index, Func<ModDefinition, float> value)
        {
            float sum = 0f;
            for (int i = 0; i < MaxModSockets; i++)
                if (IsModActive(index, i)) sum += value(slots[index].mods[i]);
            return sum;
        }
        public Unit Unit => _unit;
        int HeroLevel => _progression != null ? _progression.Level : 1;

        // (slot) after an ability was cast successfully.
        public event Action<int> Casted;
        // (slot) after a rank was learned.
        public event Action<int> RankLearned;
        // A spell or mod was equipped, removed or moved.
        public event Action LoadoutChanged;

        void Awake()
        {
            _unit = GetComponent<Unit>();
            _progression = GetComponent<HeroProgression>();
            EnsureSlots();
            Mana = maxMana;
        }

        void OnValidate() => EnsureSlots();

        void Update()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                Slot s = slots[i];
                if (s.recastRemaining > 0f && !float.IsPositiveInfinity(s.recastRemaining))
                {
                    s.recastRemaining -= Time.deltaTime;
                    if (s.recastRemaining <= 0f) CloseRecast(i);
                }
                if (s.cooldownRemaining > 0f) s.cooldownRemaining = Mathf.Max(0f, s.cooldownRemaining - Time.deltaTime);
                if (!_chargesFromServer) TickCharges(s, MaxChargesOf(i));
            }

            if (_unit.IsAlive && _fervor == null) Mana = Mathf.Min(maxMana, Mana + manaRegenPerSecond * Time.deltaTime);
        }

        public Slot GetSlot(int index) => slots[index];

        // ---------- Charges ----------

        // How many charges the slot's spell holds (0 = a spell without charges).
        public int MaxChargesOf(int index)
        {
            AbilityDefinition a = slots[index].ability;
            if (a == null) return 0;
            // Twin (mod): a spell without charges gets them.
            int own = Mathf.Max(a.charges, Mathf.RoundToInt(ModSum(index, m => m.twinCharges)));
            // The talent's extra charge (Gale Step) is for spells with charges of their own.
            return own > 1 ? Mathf.Min(MaxCharges, own + (a.charges > 1 ? extraCharges : 0)) : 0;
        }

        // Spent charges recharge side by side. Timed cooldown buffs (Eye of the Storm) make them recharge faster.
        // With no charge left, the slot's cooldown is the time until the next one is back.
        void TickCharges(Slot s, int max)
        {
            if (max <= 0) return;
            float step = Time.deltaTime / Mathf.Max(0.1f, _temporaryCooldownMultiplier);
            int ready = 0;
            float next = float.MaxValue;
            for (int c = 0; c < max; c++)
            {
                if (s.recharge[c] > 0f) s.recharge[c] = Mathf.Max(0f, s.recharge[c] - step);
                if (s.recharge[c] <= 0f) ready++;
                else next = Mathf.Min(next, s.recharge[c]);
            }
            s.charges = ready;
            // An open recast can be cast, so the slot shows no wait until it closes.
            if (ready == 0 && s.recastRemaining <= 0f)
            {
                s.cooldownRemaining = next;
                s.cooldownTotal = s.rechargeTotal;
            }
        }

        // Spends one charge: it starts recharging over `seconds`. Then a short lockout, or the wait for the next charge.
        void SpendCharge(Slot s, int max, float seconds)
        {
            s.rechargeTotal = seconds;
            if (seconds > 0f)
                for (int c = 0; c < max; c++)
                    if (s.recharge[c] <= 0f)
                    {
                        s.recharge[c] = seconds;
                        break;
                    }
            TickCharges(s, max);
            if (s.charges > 0)
            {
                s.cooldownTotal = seconds > 0f ? ChargeLockout : 0f;
                s.cooldownRemaining = s.cooldownTotal;
            }
        }

        // Moves every running recharge of a slot (cooldown reductions and resets work on charges too).
        static void ScaleRecharge(Slot s, Func<float, float> change)
        {
            for (int c = 0; c < s.recharge.Length; c++)
                if (s.recharge[c] > 0f) s.recharge[c] = Mathf.Max(0f, change(s.recharge[c]));
        }

        public void SetChargesFromServer(int index, int charges)
        {
            _chargesFromServer = true;
            slots[index].charges = charges;
        }

        // ---------- Recast ----------

        // Called by a spell while it executes: casting the slot again within `seconds` runs `second`.
        public void OpenRecast(int index, float seconds, Action<AbilityCastContext> second, in AbilityCastContext context)
        {
            Slot s = slots[index];
            s.recast = second;
            s.recastContext = context;
            // The cooldown already started by the cast waits until the window closes.
            if (s.recastRemaining <= 0f) s.recastCooldown = s.cooldownRemaining;
            s.cooldownRemaining = 0f;
            s.recastRemaining = seconds;
            s.returning = false;
        }

        // Return (mod): for `seconds`, casting again snaps the caster back to `from`. With a charge left (Twin) the key
        // casts the spell again instead, and the window moves to where that cast started.
        void OpenReturn(int index, float seconds, Vector3 from, in AbilityCastContext context)
        {
            Slot s = slots[index];
            SpellModifiers m = context.Modifiers;
            float lockout = s.cooldownRemaining;
            int image = WorldLook.Show(WorldLookKind.Afterimage, m.damageType, _unit, null, from, from, 0f, seconds);
            OpenRecast(index, seconds, _ =>
            {
                WorldLook.End(image);
                if (_unit == null || !_unit.IsAlive) return;
                DashSpell.SnapTo(_unit, from);
                SpellLook.Play(SpellLookKind.Pulse, m.damageType, _unit, from, Vector3.zero, 1f, 0f);
                if (m.unstoppableAfter > 0f) Unstoppable.Apply(_unit, m.unstoppableAfter);
            }, context);
            s.returning = true;
            s.returnImage = image;
            s.returnTo = from;
            // The short lockout between charges still runs.
            if (MaxChargesOf(index) > 0 && s.charges > 0) s.cooldownRemaining = lockout;
        }

        // Whether casting the slot now runs its recast. Not Return's while a charge is left (Twin): that casts again.
        public bool HasRecast(int index)
        {
            Slot s = slots[index];
            return s.recastRemaining > 0f && !(s.returning && s.charges > 0 && MaxChargesOf(index) > 0);
        }

        // The slot's running cooldown is at most `seconds` (Primal Fury's Shift).
        public void LimitCooldown(int index, float seconds)
        {
            Slot s = slots[index];
            if (s.cooldownRemaining > seconds) s.cooldownRemaining = seconds;
            if (s.recastCooldown > seconds) s.recastCooldown = seconds;
        }

        // Gives back `fraction` of the slot's full cooldown (Reap killing a creep).
        public void RefundCooldown(int index, float fraction)
        {
            Slot s = slots[index];
            if (MaxChargesOf(index) > 0)
            {
                // Charges: off the one just spent (the longest to go).
                int last = 0;
                for (int c = 1; c < s.recharge.Length; c++) if (s.recharge[c] > s.recharge[last]) last = c;
                s.recharge[last] = Mathf.Max(0f, s.recharge[last] - s.rechargeTotal * fraction);
                s.cooldownRemaining = Mathf.Max(0f, s.cooldownRemaining - s.rechargeTotal * fraction);
                return;
            }
            float back = s.cooldownTotal * fraction;
            s.cooldownRemaining = Mathf.Max(0f, s.cooldownRemaining - back);
            // While a recast is open (Return) the cooldown waits there.
            if (s.recastRemaining > 0f) s.recastCooldown = Mathf.Max(0f, s.recastCooldown - back);
        }

        // Closes the window without the second part (it timed out, or the spell gave up on it) and starts the cooldown.
        public void CloseRecast(int index)
        {
            Slot s = slots[index];
            if (s.recastRemaining <= 0f && s.recast == null) return;
            s.recastRemaining = 0f;
            s.recast = null;
            s.returning = false;
            if (Net.NetSession.IsRemoteClient) return;
            // Charges kept recharging meanwhile: TickCharges says how long the next one takes.
            int max = MaxChargesOf(index);
            if (max > 0)
            {
                s.cooldownRemaining = 0f;
                TickCharges(s, max);
                return;
            }
            s.cooldownTotal = s.recastCooldown;
            s.cooldownRemaining = s.recastCooldown;
        }

        // How the slot is cast right now: a recast is instant.
        public AbilityTargeting TargetingOf(int index)
        {
            AbilityDefinition a = slots[index].ability;
            if (a == null) return AbilityTargeting.Instant;
            return HasRecast(index) ? AbilityTargeting.Instant : a.targeting;
        }

        // Game-server clients: whether the server has the slot's recast open.
        public void SetRecastFromServer(int index, bool open)
        {
            slots[index].recastRemaining = open ? float.PositiveInfinity : 0f;
            if (!open) slots[index].recast = null;
        }

        // ---------- Ranks (per slot) ----------

        public static int MaxRank(int slot) => slot == UltimateSlot ? 3 : 5;

        // Basic slots: levels 1/3/5/7/9. The ultimate isn't learned with skill points: each ascension (6/11/16)
        // raises it (SetUltimateRank).
        public static int RequiredLevel(int slot, int rank) => slot == UltimateSlot ? 6 + (rank - 1) * 5 : rank * 2 - 1;

        public bool CanLevelUp(int index)
        {
            Slot s = slots[index];
            return index != UltimateSlot && SkillPoints > 0 && s.rank < MaxRank(index)
                   && HeroLevel >= RequiredLevel(index, s.rank + 1);
        }

        // Ascension: the ultimate's rank follows the number of ascensions.
        public void SetUltimateRank(int rank)
        {
            rank = Mathf.Clamp(rank, 0, MaxRank(UltimateSlot));
            if (slots[UltimateSlot].rank == rank) return;
            slots[UltimateSlot].rank = rank;
            RankLearned?.Invoke(UltimateSlot);
        }

        public bool TryLevelUp(int index)
        {
            if (!CanLevelUp(index)) return false;
            slots[index].rank++;
            SkillPoints--;
            RankLearned?.Invoke(index);
            return true;
        }

        // ---------- Loadout ----------

        // Equips a spell (null clears) and returns the previous one. Rank, cooldown and mods stay with the slot.
        public AbilityDefinition SetAbility(int index, AbilityDefinition ability)
        {
            AbilityDefinition previous = slots[index].ability;
            slots[index].ability = ability;
            LoadoutChanged?.Invoke();
            return previous;
        }

        public ModDefinition GetMod(int index, int socket) => slots[index].mods[socket];

        // Sockets a mod (null clears) and returns the previous one.
        public ModDefinition SetMod(int index, int socket, ModDefinition mod)
        {
            ModDefinition previous = slots[index].mods[socket];
            slots[index].mods[socket] = mod;
            LoadoutChanged?.Invoke();
            return previous;
        }

        // Sockets usable in this slot: 3, plus any bonus the learned ultimate grants to basic slots.
        public int SocketCount(int index)
        {
            if (index == UltimateSlot) return ModSocketCount;
            Slot ult = slots[UltimateSlot];
            int bonus = ult.ability != null && ult.rank > 0 ? ult.ability.BonusBasicSockets(ult.rank) : 0;
            return Mathf.Clamp(ModSocketCount + bonus, 0, MaxModSockets);
        }

        public bool IsSlotLocked(int index) => ultimateLocked && index == UltimateSlot;

        // Shortens the running cooldowns of the basic (non-ultimate) slots by `seconds` (Chrono Bolt).
        public void ReduceBasicCooldowns(float seconds)
        {
            for (int i = 0; i < SlotCount; i++)
                if (i != UltimateSlot)
                {
                    slots[i].cooldownRemaining = Mathf.Max(0f, slots[i].cooldownRemaining - seconds);
                    ScaleRecharge(slots[i], r => r - seconds);
                }
        }

        // Multiplies one slot's running cooldown (0.5 = half of what's left; Riposte's refund).
        public void ScaleCooldown(int index, float factor)
        {
            slots[index].cooldownRemaining = Mathf.Max(0f, slots[index].cooldownRemaining * factor);
            ScaleRecharge(slots[index], r => r * factor);
        }

        // Ends the cooldowns of the basic (non-ultimate) slots.
        public void ResetBasicCooldowns()
        {
            for (int i = 0; i < SlotCount; i++)
                if (i != UltimateSlot)
                {
                    slots[i].cooldownRemaining = 0f;
                    Array.Clear(slots[i].recharge, 0, slots[i].recharge.Length);
                }
        }

        public int FirstFreeSocket(int index)
        {
            ModDefinition[] mods = slots[index].mods;
            int count = SocketCount(index);
            for (int i = 0; i < count; i++)
                if (mods[i] == null) return i;
            return -1;
        }

        // A socketed mod only applies if it supports the slot's current spell.
        public bool IsModActive(int index, int socket)
        {
            ModDefinition mod = slots[index].mods[socket];
            return mod != null && socket < SocketCount(index) && mod.Supports(slots[index].ability);
        }

        // ---------- Damage types ----------

        // The type `spell` deals when this unit casts it: its own, or the hero's base type for an adaptive spell.
        public DamageType DamageTypeOf(AbilityDefinition spell)
        {
            if (spell == null) return DamageType.None;
            return spell.adaptive ? _unit != null ? _unit.baseDamageType : GetComponent<Unit>().baseDamageType : spell.damageType;
        }

        public SpellModifiers BuildModifiers(int index)
        {
            SpellModifiers m = SpellModifiers.None;
            m.extraProjectiles += passiveExtraProjectiles;
            m.extraOrbs = extraOrbs;
            m.orbSecondsBonus = orbSecondsBonus;
            m.extraTurrets = extraTurrets;
            m.turretSecondsBonus = turretSecondsBonus;
            m.turretDamageBonus = turretDamageBonus;
            m.blessBonusSeconds = blessBonusSeconds;
            m.damageMultiplier *= spellDamageMultiplier;
            m.damageType = DamageTypeOf(slots[index].ability);
            m.typeEffects = slots[index].ability != null && slots[index].ability.typeEffects;
            m.slot = index;
            if (index == UltimateSlot)
            {
                m.damageMultiplier *= ultimateDamageMultiplier;
                m.radiusMultiplier *= ultimateRadiusMultiplier;
            }
            for (int i = 0; i < MaxModSockets; i++)
                if (IsModActive(index, i)) slots[index].mods[i].Apply(ref m);
            return m;
        }

        // ---------- Casting ----------

        public CastBlock GetCastBlock(int index)
        {
            Slot s = slots[index];
            if (!_unit.IsAlive) return CastBlock.Dead;
            // Purify breaks free: crowd control doesn't block it (its own wind-ups and channels still do).
            bool breaksFree = s.ability != null && s.ability.CastWhileDisabled;
            if (!breaksFree && Stun.IsStunned(_unit)) return CastBlock.Stunned;
            if (!breaksFree && Hex.Has(_unit)) return CastBlock.Hexed;
            if (!breaksFree && Fear.Has(_unit)) return CastBlock.Feared;
            if (Channel.IsChanneling(_unit) || Leap.IsCarried(_unit)) return CastBlock.Busy;
            if (!breaksFree && Taunt.IsTaunted(_unit)) return CastBlock.Taunted;
            if (!breaksFree && Silence.IsSilenced(_unit)) return CastBlock.Silenced;
            if (s.ability == null) return CastBlock.Empty;
            if (!breaksFree && Root.IsRooted(_unit) && (s.ability.tags & SpellTags.Movement) != 0) return CastBlock.Rooted;
            if (HasRecast(index)) return CastBlock.None;
            if (s.rank <= 0) return CastBlock.NotLearned;
            if (s.ability.IsPassive) return CastBlock.Passive;
            if (s.cooldownRemaining > 0f) return CastBlock.OnCooldown;
            if (_fervor != null) { if (_fervor.BurnedOut) return CastBlock.Silenced; }
            else if (!NoManaCost && Mana < ManaCostOf(index)) return CastBlock.NotEnoughMana;
            return CastBlock.None;
        }

        // Cast-range check for the order a slot would be cast with. Unit targets use edge-to-edge distance.
        public bool InCastRange(int index, Vector3 point, Unit target)
        {
            AbilityDefinition a = slots[index].ability;
            if (a == null || a.range <= 0f || TargetingOf(index) == AbilityTargeting.Instant) return true;
            float range = a.RangeFor(_unit);
            if (a.targeting == AbilityTargeting.Unit) return target != null && _unit.EdgeDistanceTo(target) <= range;
            Vector3 d = point - transform.position;
            d.y = 0f;
            return d.magnitude <= range;
        }

        // Validates, pays mana, starts the cooldown and executes. Range must already be satisfied.
        public bool TryCast(int index, Vector3 point, Unit target)
        {
            if (GetCastBlock(index) != CastBlock.None) return false;
            Slot s = slots[index];
            AbilityDefinition a = s.ability;
            if (HasRecast(index))
            {
                if (s.recast == null) return false; // game-server client: the server runs it
                Action<AbilityCastContext> second = s.recast;
                AbilityCastContext first = s.recastContext;
                s.recast = null;
                Vision.Expose(_unit);
                second(new AbilityCastContext(_unit, this, index, first.Rank, point, target, first.Modifiers));
                CloseRecast(index);
                return true;
            }

            switch (a.targeting)
            {
                case AbilityTargeting.Instant:
                    point = transform.position;
                    target = null;
                    break;
                case AbilityTargeting.Unit:
                    if (!a.IsValidTarget(_unit, target)) return false;
                    point = target.transform.position;
                    break;
                case AbilityTargeting.Point:
                    target = null;
                    break;
            }
            if (!InCastRange(index, point, target)) return false;

            // Return with a charge left: this cast opens a new window, so the old one closes.
            if (s.returning)
            {
                WorldLook.End(s.returnImage);
                CloseRecast(index);
            }

            SpellModifiers m = BuildModifiers(index);
            if (m.NeedsLedger) m.ledger = new CastLedger();
            // Fervor is added after the spell runs, so it sees the Fervor it was cast at and Wildfire's marker is
            // already on when its own Fervor lands.
            float fervorGain = _fervor != null && !NoManaCost ? ManaCostOf(index) * BurnoutPassive.FervorPerMana : 0f;
            if (_fervor == null && !NoManaCost) Mana -= ManaCostOf(index);
            float ultimate = index == UltimateSlot ? ultimateCooldownMultiplier : 1f;
            float baseCooldown = a.Cooldown(s.rank) - (string.IsNullOrEmpty(a.cooldownHook) ? 0f : HeroAscension.Hook(_unit, a.cooldownHook));
            float cooldown = NoCooldowns ? 0f : Mathf.Max(0.5f, baseCooldown) * cooldownMultiplier * ultimate * Mathf.Max(0.1f, 1f + m.cooldownBonus);
            int maxCharges = MaxChargesOf(index);
            if (maxCharges > 0)
                SpendCharge(s, maxCharges, cooldown);   // timed buffs speed up the recharge instead (TickCharges)
            else
            {
                s.cooldownTotal = cooldown * _temporaryCooldownMultiplier;
                s.cooldownRemaining = s.cooldownTotal;
            }

            Vector3 facing = point - transform.position;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(facing);

            // Before the spell, so its hit is the ambush (Vanish itself starts a new stealth in Execute).
            Stealth.Break(_unit);
            Vision.Expose(_unit);
            Vector3 from = transform.position;
            var context = new AbilityCastContext(_unit, this, index, s.rank, point, target, m);
            a.Execute(context);
            if (_fervor != null) _fervor.Add(fervorGain);
            Casted?.Invoke(index);
            AfterCast(a, context, from);
            return true;
        }

        // Mods that act after the cast: Unstoppable, Return, Momentum, Evasive, Echo. `from`: where the caster cast it.
        void AfterCast(AbilityDefinition a, AbilityCastContext context, Vector3 from)
        {
            SpellModifiers m = context.Modifiers;
            if (m.unstoppableAfter > 0f) UnstoppableWhileMoving(from, m.unstoppableAfter);
            if (m.returnSeconds > 0f && slots[context.Slot].recastRemaining <= 0f) OpenReturn(context.Slot, m.returnSeconds, from, context);
            if (m.afterCastMoveSpeed > 0f)
                TimedBuff.Apply(_unit, "mod_momentum", m.afterCastMoveSeconds,
                    new TimedBuff.Stats { MoveSpeed = m.afterCastMoveSpeed, MoveSpeedSeconds = m.afterCastMoveSeconds }, showRing: false);
            if (m.afterCastDamageReduction > 0f)
                TimedBuff.Apply(_unit, "mod_evasive", m.afterCastSeconds, new TimedBuff.Stats { DamageReduction = m.afterCastDamageReduction });
            // A rigged area echoes when it goes off (BurstSpell), not when it's placed.
            if (m.echoDelay <= 0f || m.rigSeconds > 0f) return;

            // Echo: the same spell at the same spot, weaker, unless the caster is stunned or dead by then. It doesn't
            // echo again or repeat the after-cast effects.
            SpellModifiers echo = m;
            echo.damageMultiplier *= m.echoFraction;
            echo.echoDelay = 0f;
            echo.afterCastMoveSpeed = 0f;
            echo.afterCastDamageReduction = 0f;
            var again = new AbilityCastContext(context.Caster, this, context.Slot, context.Rank, context.Point, context.Target, echo);
            Delayed.Run(m.echoDelay, () =>
            {
                if (_unit != null && _unit.IsAlive && !Stun.IsStunned(_unit)) a.Execute(again);
            });
        }

        // Unstoppable (mod): while the spell's dash or leap runs, and `after` seconds more. A teleport gets just the
        // `after`; Latch's pull starts when its line hits, so the dash is waited for.
        void UnstoppableWhileMoving(Vector3 from, float after)
        {
            const float waitForDash = 1.5f;
            if ((transform.position - from).sqrMagnitude > 0.04f) Unstoppable.Apply(_unit, after);
            bool moved = false, done = false;
            GroundPulse.Run(waitForDash, 0.05f, () =>
            {
                if (Leap.IsDashing(_unit))
                {
                    moved = true;
                    Unstoppable.Apply(_unit, after);
                }
                else if (moved) done = true;
            }, keep: () => !done && _unit != null && _unit.IsAlive, pulseAtOnce: true);
        }

        // ---------- Game-server clients: the server's numbers (see NetworkHero) ----------

        public void SetRankFromServer(int index, int rank)
        {
            if (slots[index].rank == rank) return;
            slots[index].rank = rank;
            RankLearned?.Invoke(index);
        }

        public void SetCooldownFromServer(int index, float remaining, float total)
        {
            slots[index].cooldownRemaining = remaining;
            slots[index].cooldownTotal = total;
        }

        public void SetManaFromServer(float mana, float max)
        {
            maxMana = max;
            Mana = Mathf.Clamp(mana, 0f, max);
        }

        public void RestoreMana() { if (_fervor == null) Mana = maxMana; }

        // Mana Leech: mana back (heroes with Fervor have none).
        public void GainMana(float amount)
        {
            if (_fervor == null && amount > 0f) Mana = Mathf.Min(maxMana, Mana + amount);
        }

        // Gives back what casting the slot just cost (a spell that turned out free: Primal Fury's Shift).
        public void RestoreManaSpent(int index) { if (_fervor == null && !NoManaCost) Mana = Mathf.Min(maxMana, Mana + ManaCostOf(index)); }

        public void RestoreMana(float amount) { if (_fervor == null) Mana = Mathf.Min(maxMana, Mana + amount); }

        public void SpendMana(float amount) => Mana = Mathf.Max(0f, Mana - amount);

        public void AddMaxMana(float amount)
        {
            if (_fervor != null) return;
            maxMana += amount;
            Mana += amount;
        }

        void EnsureSlots()
        {
            if (slots == null || slots.Length != SlotCount) Array.Resize(ref slots, SlotCount);
            for (int i = 0; i < SlotCount; i++)
            {
                slots[i] ??= new Slot();
                if (slots[i].mods == null || slots[i].mods.Length != MaxModSockets)
                    Array.Resize(ref slots[i].mods, MaxModSockets);
            }
        }
    }
}
