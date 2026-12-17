namespace Moba.UI
{
    // The Codex's hand-written text: objectives and mechanics, which have no data of their own to describe them.
    // Heroes, spells, ultimates, items, mods and maps are read from the game's data (FrontendController.Codex).
    // Keep these short and in step with the README ("The game") when the rules change.
    public static class CodexText
    {
        public sealed class Topic
        {
            // Objective topics: GameBuilder's objective kind ("shard", "shrine"...), matched against
            // MapLayoutInfo.objectives so the Codex can list the maps that have it. Zone shrines count as "shrine".
            public string Id;
            public string Name;
            public string Glyph;
            public string Summary;
            public string Text;
            // Ids of other topics to link to.
            public string[] SeeAlso = System.Array.Empty<string>();
        }

        public static readonly Topic[] Objectives =
        {
            new()
            {
                Id = "shard", Name = "Essence Shards", Glyph = "ES", Summary = "Buff pickups, in waves",
                Text = "Two shards appear at 1:00, then every 1:30; walk over one to take its buff for yourself: Haste " +
                       "(faster), Might (more damage), Renewal (health and mana back) or Aegis (a shield).",
                SeeAlso = new[] { "tide" },
            },
            new()
            {
                Id = "shrine", Name = "Shrines", Glyph = "SH", Summary = "Capture points from 2:00",
                Text = "Stand in a shrine with no enemy hero inside to capture it. While your team holds it, it reveals the " +
                       "area and gives every hero on the team gold and XP each second; on Zones each shrine gives its " +
                       "zone's buff instead.",
            },
            new()
            {
                Id = "outpost", Name = "Outposts", Glyph = "OP", Summary = "Forts to capture on Frontier, from 2:00",
                Text = "Capture an outpost like a Shrine: stand in its ring with no enemy hero inside. While your team holds it, " +
                       "it shoots enemies within 6 metres and reveals the area. Standing in your base, click one your team holds " +
                       "on the minimap to travel there: 3 seconds without moving, then 20 seconds before the next time.",
                SeeAlso = new[] { "shrine" },
            },
            new()
            {
                Id = "cart_war", Name = "War Cart", Glyph = "WC", Summary = "A mortar to push along Ironpass's railway, from 3:00",
                Text = "Stand by the cart with no enemy hero near it to push it toward the enemy's end of the railway; more " +
                       "heroes push faster, up to three. With both teams there it stands still, and 8 seconds after everyone " +
                       "leaves it rolls back to the middle. At the enemy's end it takes 35% off the first standing tower of each " +
                       "of their lanes (15% off the core once no tower is left), gives every hero on your team 75 gold and XP, " +
                       "and is back after 3:00.",
                SeeAlso = new[] { "towers" },
            },
            new()
            {
                Id = "juggernaut", Name = "Juggernaut", Glyph = "JG", Summary = "Siege monster from 4:00",
                Text = "A tough neutral whose Slam stuns. The team that kills it gets gold and XP, and the Juggernaut " +
                       "rises on their side to push the nearest lane, dealing triple damage to towers and cores.",
                SeeAlso = new[] { "neutrals", "towers" },
            },
            new()
            {
                Id = "reliquary", Name = "Reliquary", Glyph = "RQ", Summary = "A vault of mods from 5:00",
                Text = "Three Vault Keepers guard it. Defeat them, then stand at the vault for 3 seconds to open it: every " +
                       "hero on your team gets gold and a free pick of one of three mods that fit their spells.",
                SeeAlso = new[] { "neutrals" },
            },
            new()
            {
                Id = "guardian", Name = "Guardian", Glyph = "GD", Summary = "The boss, from 8:00",
                Text = "The strongest neutral: its Cleave and Shockwave punish crowds, so bring the team. Killing it gives " +
                       "gold and XP, and the heroes alive get the Guardian's Blessing for 2:00: more damage, less damage " +
                       "taken and health regeneration.",
                SeeAlso = new[] { "neutrals" },
            },
            new()
            {
                Id = "cracked", Name = "Cracked walls", Glyph = "CW", Summary = "Breakable walls on Breach",
                Text = "Walls marked by glowing cracks block walking and sight until heroes break them. Once broken, the " +
                       "gap stays open for the rest of the match, opening shortcuts into the city.",
            },
            new()
            {
                Id = "gates", Name = "Gates and levers", Glyph = "GL", Summary = "Two sets of gates on Clockwork, levers from 1:30",
                Text = "One set is always open and the other shut. With the gallery gates open (as at the start), the galleries " +
                       "behind each base lead through the two chambers and round the lane. With the hall gates open, the chambers " +
                       "open to the middle of the lane instead and the galleries are dead ends. Stand still at a lever by mid " +
                       "for 2.5 seconds with no enemy hero there to swap them: they turn 3 seconds later, and the levers are " +
                       "locked for 40 seconds. To pull it again, step off it first. Shut gates block walking and sight.",
                SeeAlso = new[] { "guardian", "reliquary" },
            },
            new()
            {
                Id = "tide", Name = "The tide", Glyph = "TD", Summary = "Low tide on Tidewater",
                Text = "The tide goes out every 2:00 for 40 seconds, first at 1:00: sandbars rise across the lagoon and " +
                       "Essence Shards wash up on them. Anyone still on a sandbar when the water returns is washed ashore.",
                SeeAlso = new[] { "shard" },
            },
            new()
            {
                Id = "night", Name = "Day and night", Glyph = "DN", Summary = "Shorter sight at night on Gloamwood",
                Text = "Each day lasts 2:30 and each night 1:30, starting with day. At night everyone sees 60% as far; towers, " +
                       "cores and Sentry wards keep their full sight, and whoever stands in lantern light is seen from as far as " +
                       "by day. Three attacks by heroes put a lantern out for 60 seconds. Jungle camps give 50% more gold and XP " +
                       "at night and hit 25% harder, and Essence Shards appear at nightfall.",
                SeeAlso = new[] { "shard", "sight", "camps" },
            },
            new()
            {
                Id = "wind", Name = "Wind currents", Glyph = "WC", Summary = "Rides between islands on Skyreach",
                Text = "Stand in a current's ring for a moment and the wind carries you to the ring on the other island. You " +
                       "can't act on the way, but you can be hit, and the landing ring glows half a second before you arrive. " +
                       "Step out of the ring before riding again. Nobody walks or is pushed into the open sky.",
                SeeAlso = new[] { "guardian", "reliquary" },
            },
        };

        public static readonly Topic[] Mechanics =
        {
            new()
            {
                Id = "damage-types", Name = "Damage types", Glyph = "DT", Summary = "Six elements for spells",
                Text = "Every spell and ultimate deals one of six damage types. Auto attacks, creeps and towers are untyped.",
                SeeAlso = new[] { "cycle", "resistances", "type-effects" },
            },
            new()
            {
                Id = "cycle", Name = "The damage cycle", Glyph = "DC", Summary = "Which type beats which",
                Text = "Each type beats the next one in the cycle. A hit deals {advantage} more to a hero whose base type " +
                       "it beats, and {advantage} less to a hero whose base type beats it.",
                SeeAlso = new[] { "damage-types", "resistances" },
            },
            new()
            {
                Id = "resistances", Name = "Resistances", Glyph = "RS", Summary = "Damage taken per type",
                Text = "Every hero takes more or less damage from each type: +25% means 25% less, -20% means 20% more. A " +
                       "hero's highest resistance is its base damage type, which its spells deal.",
                SeeAlso = new[] { "cycle" },
            },
            new()
            {
                Id = "type-effects", Name = "Type effects", Glyph = "TE", Summary = "Extra effects of shop spells",
                Text = "Direct hits of the damaging shop spells add an effect from their type: Fire burns, Frost slows, " +
                       "Nature heals you, Lightning arcs to another enemy, Physical hurts low-health targets more, Air " +
                       "pushes back.",
                SeeAlso = new[] { "damage-types" },
            },
            new()
            {
                Id = "ascension", Name = "Ascension", Glyph = "AS", Summary = "Choices at levels 6, 11 and 16",
                Text = "At level 6 you choose your ultimate, which goes into R and sets your path. At 11 and 16 you choose " +
                       "a talent from that path that strengthens the ultimate and your passive.",
            },
            new()
            {
                Id = "sight", Name = "Brush and sight", Glyph = "BS", Summary = "Fog of war, walls, brush",
                Text = "You see what your team sees, and walls block sight. In brush you are hidden from enemies outside " +
                       "it unless they come very close; attacking or casting from brush shows you for a moment.",
            },
            new()
            {
                Id = "camps", Name = "Jungle camps", Glyph = "JC", Summary = "Gold and XP off the lanes",
                Text = "Two monsters that fight together, first at 1:00 and back 1:30 after they're cleared. The hero who " +
                       "lands the last hit gets the gold and XP.",
                SeeAlso = new[] { "neutrals" },
            },
            new()
            {
                Id = "towers", Name = "Towers and cores", Glyph = "TC", Summary = "Destroy the enemy core to win",
                Text = "Each lane has two towers per team; the inner tower can't be hurt while the outer one stands, and " +
                       "the core can't be hurt while any inner tower stands.",
            },
            new()
            {
                Id = "neutrals", Name = "Neutral monsters", Glyph = "NM", Summary = "Camps and objectives",
                Text = "Neutrals never start a fight: attack them on purpose. Pulled too far from home, they walk back and " +
                       "heal. Objective rewards go to every hero on the team that lands the last hit.",
            },
            new()
            {
                Id = "shop", Name = "The shop", Glyph = "SP", Summary = "Items, spells and mods",
                Text = "Shop in your base, or anywhere while you're dead. Selling refunds 70% (signature spells 100%). Your " +
                       "8 inventory slots hold everything until it's equipped.",
                SeeAlso = new[] { "sockets" },
            },
            new()
            {
                Id = "sockets", Name = "Spells and mod sockets", Glyph = "MS", Summary = "Q, W, E and R",
                Text = "Q starts with your signature spell; drag bought spells onto W and E, and mods onto a spell (3 " +
                       "sockets each). A mod only works if it suits the spell. R is your ultimate.",
                SeeAlso = new[] { "ascension", "shop" },
            },
            new()
            {
                Id = "economy", Name = "Gold, XP and levels", Glyph = "GX", Summary = "How you grow",
                Text = "Gold comes from last hits, kills and towers, plus a little every second; XP from the kills you land, " +
                       "up to level 18. Each level gives a skill point for Q, W or E, except the ascension levels.",
            },
            new()
            {
                Id = "statuses", Name = "Statuses", Glyph = "ST", Summary = "Stuns, slows and more",
                Text = "Stun, freeze, root, slow, taunt, silence, hex, fear, blind, wither, weaken, burns and bleeds, shields and stealth: " +
                       "each shows on the health bar while it lasts. A hexed hero is a small critter that can't attack or " +
                       "cast; a feared one runs away; a blinded one's attacks miss; a withered one gets half as much from heals and shields.",
            },
            new()
            {
                Id = "unstoppable", Name = "Unstoppable", Glyph = "UN", Summary = "Nothing holds you",
                Text = "An Unstoppable hero can't be stunned, rooted, slowed, taunted, silenced, hexed, feared, blinded, chilled, tethered, pushed or " +
                       "pulled, and any of those already on it end. Damage, burns and weaken still land. A bronze ring shows it.",
            },
            new()
            {
                Id = "tethers", Name = "Tethers", Glyph = "TE", Summary = "Get away in time",
                Text = "A tether is a crackling line between a hero and an enemy. If the enemy stays close until it runs out, " +
                       "something happens (a stun); if the enemy gets far enough away, it snaps. Cleanse and Unstoppable break it.",
            },
            new()
            {
                Id = "cleanse", Name = "Cleanse", Glyph = "CL", Summary = "Washed clean",
                Text = "A cleanse removes stuns, roots, slows, taunts, silence, Chill, tethers, burns, bleeds and weaken from " +
                       "an ally at once. Damage already dealt stays dealt.",
            },
            new()
            {
                Id = "walls", Name = "Ice walls", Glyph = "IW", Summary = "Nobody walks through",
                Text = "Mirela's ice blocks walking for both teams while it stands; attacks, spells, sight, dashes and leaps " +
                       "go over it. Anyone standing where it rises is moved to the nearer side.",
            },
            new()
            {
                Id = "traps", Name = "Traps", Glyph = "TR", Summary = "Watch your step",
                Text = "Ottar's traps hide once they arm. His team sees them; you only see one with a hero of yours within " +
                       "1.5m. The first enemy hero (or monster) to step on one sets it off.",
            },
            new()
            {
                Id = "swap", Name = "Swapping places", Glyph = "SP", Summary = "Trade spots",
                Text = "Wren trades places with a hero, ally or enemy, both at once. An Unstoppable enemy can't be swapped.",
            },
            new()
            {
                Id = "charge", Name = "Hold to charge", Glyph = "HC", Summary = "Hold, aim, let go",
                Text = "Sable's Long Draw starts when you press its key and fires at the cursor when you let go. The longer " +
                       "you hold (up to 1.5s), the further and harder the arrow; she moves slower while drawing, and a stun loses the draw.",
            },
            new()
            {
                Id = "fervor", Name = "Fervor", Glyph = "FV", Summary = "Run hot, not dry",
                Text = "Varga has Fervor instead of mana: every spell adds half its cost, and it cools after 1.5s without casting. " +
                       "Each point is more spell damage. At 100 she burns out: no spells for 2.5s, some fire damage, back to 50.",
            },
            new()
            {
                Id = "forms", Name = "Forms", Glyph = "FM", Summary = "Bear or Wolf",
                Text = "Fen is a Bear (takes less damage, heals, a bit slower) or a Wolf (attacks and moves faster, takes more). " +
                       "Shift does something different in each form and changes it afterwards, at most every 4s.",
            },
            new()
            {
                Id = "recast", Name = "Recast", Glyph = "RC", Summary = "The second part",
                Text = "Some spells can be cast a second time for a few seconds after the first, to do their second part " +
                       "(dash to what the hammer hit, snap back to your afterimage). The cooldown starts when that time is over.",
            },
            new()
            {
                Id = "respawn", Name = "Fountain and respawn", Glyph = "FR", Summary = "Back in the fight",
                Text = "Standing in your base restores health and mana quickly. Dead heroes respawn there after 5 seconds.",
            },
        };
    }
}
