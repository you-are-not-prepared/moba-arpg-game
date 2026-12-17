using System;
using System.Collections.Generic;
using System.Linq;
using Moba.Abilities;
using Moba.Items;
using UnityEngine;
using UnityEngine.UIElements;

namespace Moba.UI
{
    // The Codex (start screen): every hero, spell, ultimate, item, mod, map, objective and mechanic, with an
    // explanation of each. Three columns: categories, the entries (or the search results across every category),
    // and the selected entry. Heroes, spells, ultimates, items, mods and maps come from the game's data (the roster,
    // the shop catalog, the heroes' kits and the map layouts), so new ones show up on their own; objectives and
    // mechanics are the short hand-written topics in CodexText. Entries link to each other.
    public partial class FrontendController
    {
        const string CodexHeroes = "Heroes", CodexSpells = "Spells", CodexUltimates = "Ultimates", CodexItems = "Items",
            CodexMods = "Mods", CodexMaps = "Maps", CodexObjectives = "Objectives", CodexMechanics = "Mechanics";

        static readonly string[] CodexCategories =
            { CodexHeroes, CodexSpells, CodexUltimates, CodexItems, CodexMods, CodexMaps, CodexObjectives, CodexMechanics };

        sealed class CodexEntry
        {
            public string Key, Category, Name, Summary, Glyph;
            public Color Color = new(0.35f, 0.38f, 0.45f);
            // Shown top right with its label ("BASE DAMAGE TYPE"); None = no badge.
            public DamageType Badge;
            public string BadgeLabel;
            // A dim line under the title (stats, cooldowns).
            public string Facts;
            // (section heading or null, text), in order.
            public readonly List<(string Section, string Text)> Sections = new();
            // Something drawn after the text (the resistance hexagon, the damage cycle) or before it (a map).
            public Func<VisualElement> Extra;
            public string ExtraSection;
            public bool ExtraFirst;
            // Keys of related entries, shown as buttons.
            public readonly List<string> Links = new();
            // Searchable words that aren't in the text (an adaptive spell's names per type).
            public string MoreSearch;
            public string SearchText;
        }

        VisualElement _codexScreen, _codexCategories;
        ScrollView _codexList, _codexDetail;
        TextField _codexSearch;
        Label _codexCount;
        List<CodexEntry> _codexEntries;
        Dictionary<string, CodexEntry> _codexByKey;
        readonly Dictionary<string, Button> _codexCategoryButtons = new();
        readonly Dictionary<CodexEntry, VisualElement> _codexRows = new();
        string _codexCategory = CodexHeroes;
        CodexEntry _codexSelected;

        void SetUpCodex(VisualElement root)
        {
            _codexScreen = root.Q("codexScreen");
            _codexCategories = root.Q("codexCategories");
            _codexList = root.Q<ScrollView>("codexList");
            _codexDetail = root.Q<ScrollView>("codexDetail");
            _codexCount = root.Q<Label>("codexCount");
            _codexSearch = root.Q<TextField>("codexSearch");
            _codexSearch.textEdition.placeholder = "Search everything (e.g. stun, Fire, shrine)";
            _codexSearch.RegisterValueChangedCallback(_ => RefreshCodexList());
            root.Q<Button>("codexButton").clicked += ShowCodex;
            root.Q<Button>("codexBack").clicked += ShowStart;

            foreach (string category in CodexCategories)
            {
                var button = new Button(() =>
                {
                    _codexSearch.SetValueWithoutNotify("");
                    ShowCodexCategory(category);
                }) { focusable = false };
                button.AddToClassList("codex-category");
                _codexCategories.Add(button);
                _codexCategoryButtons[category] = button;
            }
        }

        void ShowCodex()
        {
            ShowOnly(_codexScreen);
            if (_codexEntries == null) BuildCodex();
            _codexSearch.SetValueWithoutNotify("");
            ShowCodexCategory(_codexCategory, _codexSelected);
        }

        void ShowCodexCategory(string category, CodexEntry select = null)
        {
            _codexCategory = category;
            RefreshCodexList();
            if (select == null || select.Category != category) select = _codexEntries.FirstOrDefault(e => e.Category == category);
            SelectCodexEntry(select);
        }

        // The chosen category's entries, or the search results from every category.
        void RefreshCodexList()
        {
            string query = _codexSearch.value.Trim().ToLowerInvariant();
            bool searching = query.Length > 0;
            foreach ((string category, Button button) in _codexCategoryButtons)
            {
                button.text = $"{category}  <color=#969BA2>{_codexEntries.Count(e => e.Category == category)}</color>";
                button.EnableInClassList("codex-category--selected", !searching && category == _codexCategory);
            }

            _codexList.Clear();
            _codexRows.Clear();
            var shown = searching
                ? _codexEntries.Where(e => e.SearchText.Contains(query)).ToList()
                : _codexEntries.Where(e => e.Category == _codexCategory).ToList();
            foreach (CodexEntry entry in shown)
            {
                VisualElement row = CodexRow(entry, showCategory: searching);
                _codexList.Add(row);
                _codexRows[entry] = row;
            }
            _codexCount.text = searching
                ? shown.Count == 0 ? "Nothing found." : $"{shown.Count} found"
                : $"{shown.Count} {_codexCategory.ToLowerInvariant()}";
            if (_codexSelected != null && _codexRows.TryGetValue(_codexSelected, out VisualElement selected))
                selected.AddToClassList("codex-row--selected");
        }

        VisualElement CodexRow(CodexEntry entry, bool showCategory)
        {
            var row = new VisualElement();
            row.AddToClassList("codex-row");
            row.Add(CodexGlyph(entry, "codex-row__glyph"));
            var texts = new VisualElement { pickingMode = PickingMode.Ignore };
            texts.AddToClassList("codex-row__texts");
            texts.Add(Text(entry.Name, "codex-row__name"));
            string summary = showCategory ? $"{SingularCategory(entry.Category)} · {entry.Summary}" : entry.Summary;
            if (!string.IsNullOrEmpty(summary)) texts.Add(Text(summary, "codex-row__summary"));
            row.Add(texts);
            row.RegisterCallback<ClickEvent>(_ => SelectCodexEntry(entry));
            return row;
        }

        static string SingularCategory(string category) => category switch
        {
            CodexHeroes => "Hero", CodexSpells => "Spell", CodexUltimates => "Ultimate", CodexItems => "Item",
            CodexMods => "Mod", CodexMaps => "Map", CodexObjectives => "Objective", _ => "Mechanic",
        };

        static Label CodexGlyph(CodexEntry entry, string className)
        {
            Label glyph = Text(entry.Glyph, className);
            glyph.style.backgroundColor = entry.Color;
            return glyph;
        }

        // A link: show the entry in its own category (leaving any search).
        void OpenCodexEntry(string key)
        {
            if (!_codexByKey.TryGetValue(key, out CodexEntry entry)) return;
            _codexSearch.SetValueWithoutNotify("");
            ShowCodexCategory(entry.Category, entry);
            if (_codexRows.TryGetValue(entry, out VisualElement row))
                row.schedule.Execute(() => _codexList.ScrollTo(row));
        }

        void SelectCodexEntry(CodexEntry entry)
        {
            if (_codexSelected != null && _codexRows.TryGetValue(_codexSelected, out VisualElement old))
                old.RemoveFromClassList("codex-row--selected");
            _codexSelected = entry;
            if (entry != null && _codexRows.TryGetValue(entry, out VisualElement row)) row.AddToClassList("codex-row--selected");

            _codexDetail.Clear();
            _codexDetail.scrollOffset = Vector2.zero;
            if (entry == null)
            {
                _codexDetail.Add(Text("Pick an entry to read about it.", "hero-detail__empty"));
                return;
            }

            var top = new VisualElement { pickingMode = PickingMode.Ignore };
            top.AddToClassList("hero-detail__top");
            top.Add(CodexGlyph(entry, "hero-detail__glyph"));
            var names = new VisualElement { pickingMode = PickingMode.Ignore };
            names.AddToClassList("codex-detail__names");
            names.Add(Text(entry.Name, "hero-detail__name"));
            names.Add(Text($"{SingularCategory(entry.Category)}{(string.IsNullOrEmpty(entry.Summary) ? "" : " · " + entry.Summary)}",
                "hero-detail__title"));
            top.Add(names);
            if (entry.Badge != DamageType.None)
            {
                var typeBlock = new VisualElement { pickingMode = PickingMode.Ignore };
                typeBlock.AddToClassList("hero-detail__type-block");
                typeBlock.Add(Text(entry.BadgeLabel ?? "DAMAGE TYPE", "hero-detail__section"));
                typeBlock.Add(DamageTypeBadge.Create(entry.Badge, "hero-detail__type"));
                top.Add(typeBlock);
            }
            _codexDetail.Add(top);
            if (!string.IsNullOrEmpty(entry.Facts)) _codexDetail.Add(Text(entry.Facts, "hero-detail__stats"));

            if (entry.Extra != null && entry.ExtraFirst) AddCodexExtra(entry);
            foreach ((string section, string text) in entry.Sections)
            {
                var block = new VisualElement { pickingMode = PickingMode.Ignore };
                block.AddToClassList("codex-detail__block");
                if (section != null) block.Add(Text(section, "hero-detail__section"));
                block.Add(Text(text, "hero-detail__text"));
                _codexDetail.Add(block);
            }
            if (entry.Extra != null && !entry.ExtraFirst) AddCodexExtra(entry);

            var links = entry.Links.Distinct().Where(k => k != entry.Key && _codexByKey.ContainsKey(k)).ToList();
            if (links.Count == 0) return;
            var linkBlock = new VisualElement { pickingMode = PickingMode.Ignore };
            linkBlock.AddToClassList("codex-detail__block");
            linkBlock.Add(Text("SEE ALSO", "hero-detail__section"));
            var linkRow = new VisualElement();
            linkRow.AddToClassList("codex-links");
            foreach (string key in links)
            {
                CodexEntry target = _codexByKey[key];
                var link = new Button(() => OpenCodexEntry(key)) { text = target.Name, focusable = false };
                link.AddToClassList("codex-link");
                linkRow.Add(link);
            }
            linkBlock.Add(linkRow);
            _codexDetail.Add(linkBlock);
        }

        void AddCodexExtra(CodexEntry entry)
        {
            var block = new VisualElement { pickingMode = PickingMode.Ignore };
            block.AddToClassList("codex-detail__block");
            if (entry.ExtraSection != null) block.Add(Text(entry.ExtraSection, "hero-detail__section"));
            block.Add(entry.Extra());
            _codexDetail.Add(block);
        }

        // ---------- Entries from the game's data ----------

        void BuildCodex()
        {
            _codexEntries = new List<CodexEntry>();
            var heroes = roster.heroes.Where(h => h != null).ToList();
            var catalog = items != null ? items.items.Where(i => i != null).ToList() : new List<InventoryItem>();
            var shopSpells = catalog.OfType<AbilityDefinition>().ToList();
            var signatures = heroes.Where(h => h.signature != null).Select(h => h.signature).Distinct().ToList();
            var mods = catalog.OfType<ModDefinition>().ToList();
            var moddable = signatures.Concat(shopSpells).ToList();

            foreach (HeroDefinition hero in heroes) _codexEntries.Add(HeroEntry(hero));
            foreach (HeroDefinition hero in heroes)
                if (hero.signature != null && signatures.Remove(hero.signature))
                    _codexEntries.Add(SpellEntry(hero.signature, hero, mods));
            foreach (AbilityDefinition spell in shopSpells) _codexEntries.Add(SpellEntry(spell, null, mods));
            foreach (AbilityDefinition ultimate in heroes.SelectMany(h => h.UltimateOptions).Distinct())
                _codexEntries.Add(UltimateEntry(ultimate, heroes.Where(h => h.UltimateOptions.Contains(ultimate)).ToList()));
            foreach (ItemDefinition item in catalog.OfType<ItemDefinition>()) _codexEntries.Add(ItemEntry(item));
            foreach (ModDefinition mod in mods) _codexEntries.Add(ModEntry(mod, moddable));
            var maps = layouts != null ? layouts.layouts : new List<MapLayoutInfo>();
            foreach (MapLayoutInfo map in maps) _codexEntries.Add(MapEntry(map));
            foreach (CodexText.Topic topic in CodexText.Objectives) _codexEntries.Add(TopicEntry(topic, CodexObjectives, maps));
            foreach (CodexText.Topic topic in CodexText.Mechanics) _codexEntries.Add(TopicEntry(topic, CodexMechanics, maps));

            _codexByKey = new Dictionary<string, CodexEntry>();
            foreach (CodexEntry entry in _codexEntries)
            {
                _codexByKey[entry.Key] = entry;
                entry.SearchText = string.Join("\n", new[] { entry.Name, entry.Summary, entry.Facts, entry.Category, entry.MoreSearch }
                    .Concat(entry.Sections.Select(s => s.Text))).ToLowerInvariant();
            }
        }

        static string HeroKey(HeroDefinition hero) => "hero:" + hero.id;
        static string SpellKey(AbilityDefinition spell) => "spell:" + spell.name;
        static string ItemKey(InventoryItem item) => "item:" + item.name;
        static string MapKey(MapLayoutInfo map) => "map:" + map.id;
        static string TopicKey(string id) => "topic:" + id;

        // Shared ultimates (one per base damage type and range, any hero of that kind gets it) are the
        // Ult_Shared_* assets GameBuilder.Kits.cs makes.
        static bool IsSharedUltimate(AbilityDefinition ultimate) => ultimate.name.StartsWith("Ult_Shared_");

        CodexEntry HeroEntry(HeroDefinition hero)
        {
            var entry = new CodexEntry
            {
                Key = HeroKey(hero), Category = CodexHeroes, Name = hero.displayName, Summary = hero.title,
                Glyph = hero.glyph, Color = hero.color, Badge = hero.BaseDamageType, BadgeLabel = "BASE DAMAGE TYPE",
                Facts = hero.StatsLine,
            };
            if (!string.IsNullOrEmpty(hero.description)) entry.Sections.Add((null, hero.description));
            entry.Sections.Add(("PASSIVE", $"{hero.passiveName}: {hero.passiveDescription}"));
            if (hero.signature != null)
            {
                entry.Sections.Add(("SIGNATURE SPELL (Q)", $"{hero.signature.displayName}: {hero.signature.description}"));
                entry.Links.Add(SpellKey(hero.signature));
            }

            var paths = hero.ascension?.paths ?? new List<AscensionPath>();
            var ultimates = new List<string>();
            var talents = new List<string>();
            for (int i = 0; i < paths.Count; i++)
            {
                AscensionPath path = paths[i];
                if (path?.ultimate == null) continue;
                ultimates.Add($"{path.ultimate.displayName}{(IsSharedUltimate(path.ultimate) ? " (shared)" : "")}: {path.ultimate.description}");
                entry.Links.Add(SpellKey(path.ultimate));
                if (path.second is { Length: 2 } && path.third is { Length: 2 })
                    talents.Add($"{path.ultimate.displayName}: level 11 {path.second[0].name} or {path.second[1].name}, " +
                                $"level 16 {path.third[0].name} or {path.third[1].name}");
            }
            if (ultimates.Count > 0) entry.Sections.Add(("ULTIMATES (CHOOSE ONE AT LEVEL 6)", string.Join("\n", ultimates)));
            if (talents.Count > 0) entry.Sections.Add(("ASCENSION TALENTS", string.Join("\n", talents)));
            entry.Links.Add(TopicKey("ascension"));
            entry.Links.Add(TopicKey("resistances"));

            entry.ExtraSection = "RESISTANCES";
            entry.Extra = () =>
            {
                var hexagon = new ResistanceHexagon();
                hexagon.SetHero(hero);
                hexagon.AddToClassList("codex-hexagon");
                return hexagon;
            };
            return entry;
        }

        // Cooldowns and mana over the ranks ("8 / 7 / 6s", or "8s" when they don't change), targeting and range.
        static string SpellFacts(AbilityDefinition spell, int ranks)
        {
            if (spell.IsPassive) return "Passive";
            var cooldowns = Enumerable.Range(1, ranks).Select(spell.Cooldown).ToList();
            var mana = Enumerable.Range(1, ranks).Select(spell.ManaCost).ToList();
            string Join(List<float> values, string format) => values.Distinct().Count() == 1
                ? values[0].ToString(format)
                : string.Join(" / ", values.Select(v => v.ToString(format)));
            string target = spell.targeting switch
            {
                AbilityTargeting.Point => spell.range > 0f ? $"cast at a point, {spell.range:0.#}m" : "cast toward a point",
                AbilityTargeting.Unit => spell.unitFilter switch
                {
                    UnitTargetFilter.Ally => $"cast on an ally, {spell.range:0.#}m",
                    UnitTargetFilter.Any => $"cast on a unit, {spell.range:0.#}m",
                    _ => $"cast on an enemy, {spell.range:0.#}m",
                },
                _ => "instant",
            };
            string charges = spell.charges > 1 ? $" · {spell.charges} charges" : "";
            return $"Cooldown {Join(cooldowns, "0.#")}s · {Join(mana, "0")} mana · {target}{charges}";
        }

        static void AddSpellDetails(CodexEntry entry, AbilityDefinition spell)
        {
            if (!string.IsNullOrEmpty(spell.description)) entry.Sections.Add((null, spell.description));
            string numbers = spell.Describe(1, SpellModifiers.None);
            if (!string.IsNullOrEmpty(numbers)) entry.Sections.Add(("AT RANK 1", numbers));
            if (spell.adaptive)
            {
                entry.Sections.Add(("DAMAGE TYPE", "Your hero's base damage type. The spell takes its name, look and colours from it."));
                entry.Links.Add(TopicKey("damage-types"));
            }
            else if (spell.damageType != DamageType.None && spell.DealsDamage)
            {
                entry.Badge = spell.damageType;
            }
            if (spell.typeEffects) entry.Links.Add(TopicKey("type-effects"));
        }

        CodexEntry SpellEntry(AbilityDefinition spell, HeroDefinition signatureOf, List<ModDefinition> mods)
        {
            var entry = new CodexEntry
            {
                Key = SpellKey(spell), Category = CodexSpells, Name = spell.displayName, Glyph = spell.glyph,
                Color = signatureOf != null ? signatureOf.color : spell.color,
                Summary = signatureOf != null ? $"{signatureOf.displayName}'s signature" : $"Shop · {spell.cost} gold",
                Facts = SpellFacts(spell, AbilityCaster.MaxRank(0)),
            };
            AddSpellDetails(entry, spell);
            if (signatureOf != null)
            {
                entry.Sections.Add(("SIGNATURE", $"In {signatureOf.displayName}'s Q from the start. Sells back for its full " +
                                                  $"price ({spell.cost} gold), and only {signatureOf.displayName}'s shop sells it again."));
                entry.Links.Add(HeroKey(signatureOf));
            }

            // Adaptive spells: what each damage type calls it.
            if (spell.adaptive && spell.typeNames != null && spell.typeNames.Any(n => !string.IsNullOrEmpty(n)))
            {
                entry.ExtraSection = "BY DAMAGE TYPE";
                entry.Extra = () => TypeNames(spell.typeNames);
                entry.MoreSearch = string.Join(" ", spell.typeNames.Where(n => !string.IsNullOrEmpty(n)));
            }

            var fits = mods.Where(m => m.Supports(spell)).Select(m => m.displayName).ToList();
            entry.Sections.Add(("MODS THAT FIT", fits.Count > 0 ? string.Join(", ", fits) : "None"));
            entry.Links.Add(TopicKey("sockets"));
            return entry;
        }

        // "● Firebolt  ● Frostbolt ..." in the types' colours.
        static VisualElement TypeNames(string[] names)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("codex-types");
            for (int i = 0; i < DamageTypes.Count && i < names.Length; i++)
            {
                if (string.IsNullOrEmpty(names[i])) continue;
                VisualElement badge = DamageTypeBadge.Create(DamageTypes.All[i], "codex-types__item");
                badge.Q<Label>().text = names[i];
                row.Add(badge);
            }
            return row;
        }

        CodexEntry UltimateEntry(AbilityDefinition ultimate, List<HeroDefinition> offeredTo)
        {
            bool shared = IsSharedUltimate(ultimate);
            string heroes = string.Join(", ", offeredTo.Select(h => h.displayName));
            var entry = new CodexEntry
            {
                Key = SpellKey(ultimate), Category = CodexUltimates, Name = ultimate.displayName, Glyph = ultimate.glyph,
                Color = !shared && offeredTo.Count > 0 ? offeredTo[0].color : ultimate.color,
                Summary = shared ? $"Shared · {heroes}" : heroes,
                Facts = SpellFacts(ultimate, AbilityCaster.MaxRank(AbilityCaster.UltimateSlot)),
            };
            AddSpellDetails(entry, ultimate);
            entry.Sections.Add(("OFFERED TO", shared
                ? $"{heroes}. Shared ultimates go to every hero with the same base damage type and range (melee or ranged)."
                : heroes));
            entry.Sections.Add(("RANKS", "Chosen at level 6 (it goes into R); each ascension at 11 and 16 raises its rank."));
            foreach (HeroDefinition hero in offeredTo) entry.Links.Add(HeroKey(hero));
            entry.Links.Add(TopicKey("ascension"));
            return entry;
        }

        static CodexEntry ItemEntry(ItemDefinition item)
        {
            var entry = new CodexEntry
            {
                Key = ItemKey(item), Category = CodexItems, Name = item.displayName, Glyph = item.glyph, Color = item.color,
                Summary = string.IsNullOrEmpty(item.StatsText) ? $"{item.cost} gold" : $"{item.cost} gold · {item.StatsText}",
                Facts = item.StatsText,
            };
            if (!string.IsNullOrEmpty(item.description)) entry.Sections.Add((null, item.description));
            entry.Links.Add(TopicKey("shop"));
            return entry;
        }

        static CodexEntry ModEntry(ModDefinition mod, List<AbilityDefinition> spells)
        {
            var entry = new CodexEntry
            {
                Key = ItemKey(mod), Category = CodexMods, Name = mod.displayName, Glyph = mod.glyph, Color = mod.color,
                Summary = $"{mod.cost} gold", Facts = mod.StatsText,
            };
            if (!string.IsNullOrEmpty(mod.description)) entry.Sections.Add((null, mod.description));
            var fits = spells.Where(mod.Supports).ToList();
            entry.Sections.Add(("FITS", fits.Count > 0 ? string.Join(", ", fits.Select(s => s.displayName)) : "No spell yet"));
            entry.Links.Add(TopicKey("sockets"));
            return entry;
        }

        // GameBuilder's objective kinds, grouped as the Codex topics are (the zone shrines are shrines).
        static string ObjectiveTopic(string kind) => kind != null && kind.StartsWith("shrine") ? "shrine" : kind;

        static readonly Dictionary<string, (string One, string Many)> ObjectiveNames = new()
        {
            ["shard"] = ("Essence Shard spot", "Essence Shard spots"),
            ["shrine"] = ("Shrine", "Shrines"),
            ["outpost"] = ("Outpost", "Outposts"),
            ["cart_war"] = ("War Cart", "War Carts"),
            ["juggernaut"] = ("Juggernaut", "Juggernauts"),
            ["reliquary"] = ("Reliquary", "Reliquaries"),
            ["guardian"] = ("Guardian", "Guardians"),
        };

        static List<(string Topic, int Count)> MapObjectives(MapLayoutInfo map) =>
            (map.objectives ?? Array.Empty<MapObjectiveSpot>())
            .GroupBy(o => ObjectiveTopic(o.kind))
            .Select(g => (g.Key, g.Count()))
            .ToList();

        static CodexEntry MapEntry(MapLayoutInfo map)
        {
            int lanes = map.lanes?.Length ?? 0;
            var entry = new CodexEntry
            {
                Key = MapKey(map), Category = CodexMaps, Name = map.displayName,
                Glyph = string.IsNullOrEmpty(map.displayName) ? "?" : map.displayName.Substring(0, 1),
                Color = new Color(0.3f, 0.42f, 0.32f),
                Summary = lanes == 1 ? "1 lane" : $"{lanes} lanes",
                ExtraFirst = true,
            };
            entry.Extra = () =>
            {
                var picture = new CodexMapPicture();
                picture.Show(map);
                return picture;
            };
            entry.ExtraSection = "MAP (BLUE AND RED CORES, LANES, OBJECTIVES ◆, JUNGLE CAMPS ●)";
            if (!string.IsNullOrEmpty(map.description)) entry.Sections.Add((null, map.description));
            if (lanes > 0) entry.Sections.Add(("LANES", string.Join(", ", map.lanes.Select(l => l.name))));

            var objectives = MapObjectives(map);
            var parts = new List<string>();
            foreach ((string topic, int count) in objectives)
            {
                if (!ObjectiveNames.TryGetValue(topic, out var name)) continue;
                parts.Add(count == 1 ? name.One : $"{count} {name.Many}");
                entry.Links.Add(TopicKey(topic));
            }
            if (map.crackedWalls > 0)
            {
                parts.Add($"{map.crackedWalls} cracked walls");
                entry.Links.Add(TopicKey("cracked"));
            }
            if (map.hasTide)
            {
                parts.Add("the tide");
                entry.Links.Add(TopicKey("tide"));
            }
            if (map.lanterns > 0)
            {
                parts.Add($"day and night ({map.lanterns} lanterns)");
                entry.Links.Add(TopicKey("night"));
            }
            if (map.windCurrents > 0)
            {
                parts.Add($"{map.windCurrents} wind currents");
                entry.Links.Add(TopicKey("wind"));
            }
            if (map.gates > 0)
            {
                parts.Add($"{map.gates} gates and their levers");
                entry.Links.Add(TopicKey("gates"));
            }
            if (parts.Count > 0) entry.Sections.Add(("OBJECTIVES", string.Join(", ", parts)));

            int camps = map.jungleCamps?.Length ?? 0;
            entry.Sections.Add(("JUNGLE AND BRUSH",
                $"{(camps == 0 ? "No jungle camps" : camps == 1 ? "1 jungle camp" : $"{camps} jungle camps")}, " +
                $"{(map.hasBrush ? "brush to hide in" : "no brush")}."));
            if (camps > 0) entry.Links.Add(TopicKey("camps"));
            if (map.hasBrush) entry.Links.Add(TopicKey("sight"));
            entry.Links.Add(TopicKey("towers"));
            return entry;
        }

        CodexEntry TopicEntry(CodexText.Topic topic, string category, List<MapLayoutInfo> maps)
        {
            string percent = $"{DamageTypes.Advantage * 100f:0}%";
            var entry = new CodexEntry
            {
                Key = TopicKey(topic.Id), Category = category, Name = topic.Name, Summary = topic.Summary, Glyph = topic.Glyph,
                Color = category == CodexObjectives ? new Color(0.55f, 0.45f, 0.2f) : new Color(0.3f, 0.36f, 0.5f),
            };
            entry.Sections.Add((null, topic.Text.Replace("{advantage}", percent)));

            // Which maps have it, from the layouts' data.
            var on = new List<(MapLayoutInfo Map, int Count)>();
            foreach (MapLayoutInfo map in maps)
            {
                int count = topic.Id switch
                {
                    "cracked" => map.crackedWalls,
                    "tide" => map.hasTide ? 1 : 0,
                    "wind" => map.windCurrents,
                    "night" => map.lanterns > 0 ? 1 : 0,
                    "gates" => map.gates,
                    "camps" => map.jungleCamps?.Length ?? 0,
                    "sight" => map.hasBrush ? 1 : 0,
                    _ => MapObjectives(map).Where(o => o.Topic == topic.Id).Sum(o => o.Count),
                };
                if (count > 0) on.Add((map, count));
            }
            if (on.Count > 0)
            {
                bool counted = topic.Id is not ("tide" or "night" or "sight" or "guardian" or "juggernaut" or "reliquary" or "cart_war");
                string heading = topic.Id == "sight" ? "MAPS WITH BRUSH" : "ON THESE MAPS";
                entry.Sections.Add((heading, string.Join(", ", on.Select(o => counted ? $"{o.Map.displayName} ({o.Count})" : o.Map.displayName))));
                foreach (var (map, _) in on) entry.Links.Add(MapKey(map));
            }

            if (topic.Id is "cycle" or "damage-types")
            {
                entry.ExtraSection = topic.Id == "cycle" ? "EACH TYPE BEATS THE NEXT" : "THE SIX TYPES";
                entry.Extra = DamageCycle;
            }
            foreach (string id in topic.SeeAlso) entry.Links.Add(TopicKey(id));
            return entry;
        }

        // Fire > Frost > Nature > Lightning > Physical > Air > Fire, from DamageTypes.
        static VisualElement DamageCycle()
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("codex-types");
            for (int i = 0; i <= DamageTypes.Count; i++)
            {
                row.Add(DamageTypeBadge.Create(DamageTypes.All[i % DamageTypes.Count], "codex-types__item"));
                if (i < DamageTypes.Count) row.Add(Text(">", "codex-types__arrow"));
            }
            return row;
        }
    }
}
