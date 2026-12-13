using System;
using Moba.Abilities;

namespace Moba.EditorTools
{
    // Ascension trees (first versions, to tune). Each hero has three paths, one per ultimate: two unique ones and the
    // one shared by its damage type and range (see GameBuilder.Kits). Level 6 picks the path, which puts its ultimate
    // in R; levels 11 and 16 each offer two talents that make that ultimate stronger AND build on the hero's passive.
    public static partial class GameBuilder
    {
        // How a talent improves the ultimate.
        // Special: a hero-specific upgrade read through a talent hook (HeroAscension.Hook), e.g. "+2m leap".
        enum Up { Damage, Cooldown, Duration, Radius, Stun, Items, Special }

        // One ultimate upgrade: its kind, amount, and for Special the hook key.
        readonly struct UpSpec
        {
            public readonly Up Up;
            public readonly float Value;
            public readonly string Hook;
            public readonly string Label;

            public UpSpec(Up up, float value, string hook = null, string label = null)
            {
                Up = up;
                Value = value;
                Hook = hook;
                Label = label;
            }
        }

        static Talent T(string id, string name, string flavor, Action<Talent> stats)
        {
            var talent = new Talent { id = id, name = name, flavor = flavor };
            stats(talent);
            return talent;
        }

        static UpSpec U(Up up, float value) => new(up, value);

        // A hero-specific ultimate upgrade (read by the ultimate through HeroAscension.Hook).
        static UpSpec S(string hook, float value, string label) => new(Up.Special, value, hook, label);

        // A passive part that sets a hook (see Talent.hooks).
        static (string, Action<Talent>) H(string flavor, string hook, float value) => (flavor, t => t.AddHook(hook, value));

        // A passive part of a talent: its flavour line and its stats.
        static (string, Action<Talent>) P(string flavor, Action<Talent> stats) => (flavor, stats);

        // Three paths for `hero`. Each path: its ultimate and four ultimate upgrades (level 11 options, then level 16
        // options). `passives`: the four passive upgrades, paired with the ultimate upgrades in the same order.
        static AscensionTree Tree(string hero, (string, Action<Talent>)[] passives,
            params (AbilityDefinition ultimate, UpSpec[] ups)[] paths)
        {
            var tree = new AscensionTree();
            for (int p = 0; p < paths.Length; p++)
            {
                (AbilityDefinition ultimate, UpSpec[] ups) = paths[p];
                string letter = AscensionTree.Letter(p).ToLowerInvariant();
                var talents = new Talent[4];
                for (int i = 0; i < 4; i++)
                {
                    UpSpec u = ups[i];
                    (string flavor, Action<Talent> passive) = passives[i];
                    talents[i] = T($"{hero}_{letter}{i + 1}", $"{UpName(u.Up, i >= 2)} {ultimate.displayName}", flavor, t =>
                    {
                        if (u.Up == Up.Special) t.AddHook(u.Hook, u.Value, u.Label);
                        else Apply(t, u.Up, u.Value);
                        passive(t);
                    });
                }
                tree.paths.Add(new AscensionPath
                {
                    ultimate = ultimate,
                    root = T($"{hero}_{letter}", ultimate.displayName, ultimate.description, _ => { }),
                    second = new[] { talents[0], talents[1] },
                    third = new[] { talents[2], talents[3] },
                });
            }
            return tree;
        }

        static string UpName(Up up, bool strong) => up switch
        {
            Up.Damage => strong ? "Mighty" : "Empowered",
            Up.Cooldown => strong ? "Ever-Ready" : "Swift",
            Up.Duration => strong ? "Endless" : "Lasting",
            Up.Radius => strong ? "Sweeping" : "Wide",
            Up.Items => strong ? "Masterwork" : "Tuned",
            Up.Special => strong ? "Perfected" : "Honed",
            _ => strong ? "Paralyzing" : "Crushing",
        };

        static void Apply(Talent t, Up up, float value)
        {
            switch (up)
            {
                case Up.Damage: t.ultimateDamage += value; break;
                case Up.Cooldown: t.ultimateCooldownReduction += value; break;
                case Up.Duration: t.ultimateDuration += value; break;
                case Up.Radius: t.ultimateRadius += value; break;
                case Up.Stun: t.stunDuration += value; break;
                // Overcharged Sockets is a passive ultimate: its path makes the gear in those sockets better.
                case Up.Items: t.itemStats += value; break;
            }
        }

        // Ultimate upgrade sets: level 11 (two options), then level 16 (two options).
        static UpSpec[] Ups(params UpSpec[] ups) => ups;

        // ---------- Heroes ----------

        static AscensionTree KaelAscension(Mats m) => Tree("kael", new[]
            {
                P("Hunter's Mark: marks last 2s longer.", t => t.markSeconds = 2f),
                P("Quick hands: 15% more attack speed.", t => t.attackSpeed = 0.15f),
                P("Split Shot: one more projectile on every projectile spell.", t => t.extraProjectiles = 1),
                P("Hunter's Mark: marked heroes take another 8% more from you.", t => t.markDamage = 0.08f),
            },
            (SkybreakerArrow(m), Ups(U(Up.Stun, 0.5f), U(Up.Damage, 0.2f), U(Up.Damage, 0.3f), U(Up.Cooldown, 0.25f))),
            (HawkEye(m), Ups(U(Up.Duration, 1f), U(Up.Cooldown, 0.15f), U(Up.Duration, 2f), U(Up.Cooldown, 0.25f))),
            (ArrowStorm(m), Ups(U(Up.Radius, 0.2f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        static AscensionTree VeshAscension(Mats m) => Tree("vesh", new[]
            {
                P("Echo: echoes deal 10% more of the damage.", t => t.echoDamage = 0.1f),
                P("Quickened Mind: cooldowns 10% shorter.", t => t.cooldownReduction = 0.1f),
                P("Echo: echoes come 0.5s sooner.", t => t.echoSooner = 0.5f),
                P("Quickened Mind: cooldowns 15% shorter.", t => t.cooldownReduction = 0.15f),
            },
            (Rewind(), Ups(U(Up.Cooldown, 0.15f), U(Up.Cooldown, 0.1f), U(Up.Cooldown, 0.2f), U(Up.Cooldown, 0.15f))),
            (TimeStop(m), Ups(U(Up.Stun, 0.25f), U(Up.Radius, 0.2f), U(Up.Stun, 0.5f), U(Up.Cooldown, 0.2f))),
            (Thunderstrike(m), Ups(U(Up.Stun, 0.25f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        static AscensionTree BrannAscension(Mats m) => Tree("brann", new[]
            {
                P("Deploy Turret: turrets last 3s longer.", t => t.turretSeconds = 3f),
                P("Masterwork Gear: items give another 5% more.", t => t.itemStats = 0.05f),
                P("Deploy Turret: a second turret can stand at once.", t => t.extraTurrets = 1),
                P("Deploy Turret: turrets deal 30% more damage.", t => t.turretDamage = 0.3f),
            },
            (OverchargedSockets(), Ups(U(Up.Items, 0.05f), U(Up.Items, 0.05f), U(Up.Items, 0.1f), U(Up.Items, 0.1f))),
            (Bombardment(m), Ups(U(Up.Damage, 0.2f), U(Up.Radius, 0.2f), U(Up.Damage, 0.3f), U(Up.Cooldown, 0.25f))),
            (Meteor(m), Ups(U(Up.Radius, 0.2f), U(Up.Damage, 0.2f), U(Up.Damage, 0.3f), U(Up.Cooldown, 0.25f))));

        static AscensionTree TorvaldAscension(Mats m) => Tree("torvald", new[]
            {
                P("Bulwark: takes 5% more of allies' damage.", t => t.bulwarkShare = 0.05f),
                P("Thick skin: +200 max health.", t => t.maxHealth = 200f),
                P("Bulwark: covers allies 2m further away.", t => t.bulwarkRange = 2f),
                P("Stalwart: +20 max health per level.", t => t.healthPerLevel = 20f),
            },
            (AegisWall(m), Ups(U(Up.Duration, 1f), U(Up.Cooldown, 0.15f), U(Up.Duration, 2f), U(Up.Cooldown, 0.25f))),
            (Unbreakable(m), Ups(U(Up.Duration, 1f), U(Up.Cooldown, 0.15f), U(Up.Duration, 2f), U(Up.Cooldown, 0.25f))),
            (Whirlwind(m), Ups(U(Up.Duration, 1f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        static AscensionTree NyxAscension(Mats m) => Tree("nyx", new[]
            {
                P("Ambush: ready 0.5s sooner.", t => t.ambushSooner = 0.5f),
                P("Frenzy: 10% more attack speed.", t => t.attackSpeed = 0.1f),
                P("Ambush: silences 0.5s longer.", t => t.silenceSeconds = 0.5f),
                P("Ambush: deals another 15% more.", t => t.ambushBonus = 0.15f),
            },
            (Bloodrush(m), Ups(U(Up.Duration, 1.5f), U(Up.Cooldown, 0.15f), U(Up.Duration, 2f), U(Up.Cooldown, 0.25f))),
            (ShadowExecute(m), Ups(U(Up.Damage, 0.2f), U(Up.Cooldown, 0.15f), U(Up.Damage, 0.3f), U(Up.Cooldown, 0.25f))),
            (Whirlwind(m), Ups(U(Up.Duration, 1f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        static AscensionTree ThessaAscension(Mats m) => Tree("thessa", new[]
            {
                P("Gale Step: a third charge.", t => t.extraCharges = 1),
                P("Tailwind: lasts 1s longer.", t => t.tailwindDuration = 1f),
                P("Tailwind: +20% attack speed while it lasts.", t => t.tailwindAttackSpeed = 0.2f),
                P("Second Wind: spells recharge 15% faster.", t => t.cooldownReduction = 0.15f),
            },
            (EyeOfTheStorm(m), Ups(U(Up.Duration, 1f), U(Up.Cooldown, 0.15f), U(Up.Duration, 2f), U(Up.Cooldown, 0.25f))),
            (GaleForce(m), Ups(U(Up.Damage, 0.2f), U(Up.Cooldown, 0.15f), U(Up.Damage, 0.3f), U(Up.Cooldown, 0.25f))),
            (Tempest(m), Ups(U(Up.Duration, 1f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        static AscensionTree OrenAscension(Mats m) => Tree("oren", new[]
            {
                P("Cauterize: your burns heal you for 15% more of their damage.", t => t.cauterize = 0.15f),
                P("Stoked: 10% more attack speed.", t => t.attackSpeed = 0.1f),
                P("Kindled Blade: Heat bursts deal +50 damage.", t => t.heatBurstDamage = 50f),
                P("Cauterize: your burns heal you for 25% more of their damage.", t => t.cauterize = 0.25f),
            },
            (BlazingLeap(m), Ups(U(Up.Damage, 0.2f), U(Up.Duration, 2f), U(Up.Damage, 0.3f), U(Up.Cooldown, 0.25f))),
            (PhoenixForm(m), Ups(U(Up.Duration, 1f), U(Up.Cooldown, 0.15f), U(Up.Duration, 2f), U(Up.Cooldown, 0.25f))),
            (Inferno(m), Ups(U(Up.Duration, 1f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        static AscensionTree IlsaAscension(Mats m) => Tree("ilsa", new[]
            {
                P("Permafrost: enemies freeze at 1 less Chill.", t => t.freezeSooner = 1),
                P("Deep Freeze: her freezes and stuns last 0.5s longer.", t => t.stunDuration = 0.5f),
                P("Glacier: +250 max health.", t => t.maxHealth = 250f),
                P("Permafrost: enemies freeze at 1 less Chill.", t => t.freezeSooner = 1),
            },
            (GlacialPrison(m), Ups(U(Up.Stun, 0.25f), U(Up.Radius, 0.2f), U(Up.Stun, 0.5f), U(Up.Cooldown, 0.2f))),
            (Avalanche(m), Ups(U(Up.Stun, 0.25f), U(Up.Damage, 0.2f), U(Up.Stun, 0.5f), U(Up.Damage, 0.3f))),
            (FrostNova(m), Ups(U(Up.Radius, 0.2f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));

        static AscensionTree MaelaAscension(Mats m) => Tree("maela", new[]
            {
                P("Verdant Bond: heals 5% more of the damage dealt.", t => t.allyHeal = 0.05f),
                P("Sap: +150 max mana.", t => t.maxMana = 150f),
                P("Second Bloom: blessings last 2s longer.", t => t.blessSeconds = 2f),
                P("Wildgrowth: spells deal (and heal) 15% more.", t => t.spellDamage = 0.15f),
            },
            (Sanctuary(m), Ups(U(Up.Duration, 1f), U(Up.Radius, 0.2f), U(Up.Duration, 2f), U(Up.Cooldown, 0.25f))),
            (SecondBloom(m), Ups(U(Up.Duration, 1f), U(Up.Cooldown, 0.15f), U(Up.Duration, 1f), U(Up.Cooldown, 0.25f))),
            (Overgrowth(m), Ups(U(Up.Stun, 0.25f), U(Up.Radius, 0.2f), U(Up.Stun, 0.5f), U(Up.Damage, 0.3f))));

        static AscensionTree CorvinAscension(Mats m) => Tree("corvin", new[]
            {
                P("Storm Orbs: a 4th orb.", t => t.extraOrbs = 1),
                P("Static Charge: charged one cast sooner.", t => t.chargeSooner = 1),
                P("Storm Orbs: orbs last 2s longer.", t => t.orbSeconds = 2f),
                P("Voltage: spells deal 15% more damage.", t => t.spellDamage = 0.15f),
            },
            (Thunderhead(m), Ups(U(Up.Duration, 1f), U(Up.Damage, 0.2f), U(Up.Duration, 2f), U(Up.Radius, 0.25f))),
            (ChainStorm(m), Ups(U(Up.Damage, 0.2f), U(Up.Cooldown, 0.15f), U(Up.Damage, 0.3f), U(Up.Cooldown, 0.25f))),
            (Thunderstrike(m), Ups(U(Up.Stun, 0.25f), U(Up.Damage, 0.2f), U(Up.Radius, 0.25f), U(Up.Damage, 0.3f))));
    }
}
