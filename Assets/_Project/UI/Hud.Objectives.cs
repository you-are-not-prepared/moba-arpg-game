using System.Collections.Generic;
using Moba.Objectives;
using UnityEngine;
using UnityEngine.UIElements;

namespace Moba.UI
{
    // Map objectives (game#51): a countdown per objective in the top bar ("Juggernaut 2:31", "Juggernaut up",
    // "Juggernaut: yours") and a banner when one appears or is taken.
    public partial class Hud
    {
        const float BannerSeconds = 4f;

        Label _objectives, _objectiveBanner;
        float _bannerUntil;
        readonly List<string> _objectiveParts = new();

        VisualElement _relicPick, _relicCards;
        Label _relicMore;
        ModDefinitionArrayKey _shownOffer;
        RelicPicks _relicPicks;
        HeroController _relicPicksHero;
        int _relicPicksSeen = -1;

        void SetUpObjectives()
        {
            _relicPick = _root.Q("relicPick");
            _relicCards = _root.Q("relicPickCards");
            _relicMore = _root.Q<Label>("relicPickMore");
            _objectives = _root.Q<Label>("objectivesLabel");
            _objectiveBanner = _root.Q<Label>("objectiveBanner");
            ObjectiveEvents.Raised += OnObjectiveEvent;
            CrackedWall.AnyBroken += OnWallBroken;
            Waygate.Noticed += OnWaygate;
        }

        void TearDownObjectives()
        {
            ObjectiveEvents.Raised -= OnObjectiveEvent;
            CrackedWall.AnyBroken -= OnWallBroken;
            Waygate.Noticed -= OnWaygate;
        }

        // Breach: a cracked wall broke (the gap stays open for the rest of the match).
        void OnWallBroken(CrackedWall wall)
        {
            if (wall == null) return;
            ShowBanner(wall.transform.position.z >= 0f ? "The north wall is breached" : "The south wall is breached", null);
        }

        // Frontier: this player's travel to an outpost.
        void OnWaygate(Unit unit, WaygateNotice notice, float value)
        {
            if (_game == null || _game.hero == null || unit != _game.hero.Unit) return;
            switch (notice)
            {
                case WaygateNotice.Started:
                    ShowBanner($"Travelling to the Outpost in {value:0}s: stand still", null);
                    break;
                case WaygateNotice.Interrupted:
                    ShowBanner("Travel interrupted", false);
                    break;
                case WaygateNotice.NotReady:
                    ShowBanner($"You can travel again in {Mathf.CeilToInt(value)}s", null);
                    break;
                case WaygateNotice.Arrived:
                    ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
                    int spot = Mathf.RoundToInt(value);
                    if (_game.cameraRig != null && spawner != null && spot >= 0 && spot < spawner.spots.Length)
                        _game.cameraRig.FocusOn(spawner.spots[spot].position);
                    break;
            }
        }

        void UpdateObjectives()
        {
            UpdateRelicPick();
            if (_objectiveBanner != null && _bannerUntil > 0f && Time.unscaledTime >= _bannerUntil)
            {
                _bannerUntil = 0f;
                _objectiveBanner.AddToClassList("hidden");
            }

            ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
            Tide tide = Tide.Instance;
            bool any = spawner != null && spawner.spots.Length > 0;
            _objectives.EnableInClassList("hidden", !any && tide == null);
            _objectiveParts.Clear();
            if (tide != null) UpdateTide(tide);
            if (DayNight.Instance != null) UpdateNight(DayNight.Instance);
            if (Gates.Instance != null) WatchGates(Gates.Instance);
            if (!any)
            {
                if (tide != null) SetText(_objectives, string.Join("  ·  ", _objectiveParts));
                return;
            }
            if (_lastSeconds == null || _lastSeconds.Length != spawner.spots.Length)
            {
                _lastSeconds = new float[spawner.spots.Length];
                _isShard = new bool[spawner.spots.Length];
                for (int i = 0; i < _lastSeconds.Length; i++)
                {
                    _lastSeconds[i] = -1f;
                    _isShard[i] = spawner.spots[i].prefab != null && spawner.spots[i].prefab.GetComponent<EssenceShard>() != null;
                }
            }
            _objectiveGroups.Clear();
            for (int i = 0; i < spawner.spots.Length; i++)
            {
                ObjectiveSpawner.Spot spot = spawner.spots[i];
                float seconds = spawner.SecondsUntil(i);
                // "Essence Shards in 10s".
                if (spot.warnSeconds > 0f && seconds >= 0f && seconds <= spot.warnSeconds && _lastSeconds[i] > spot.warnSeconds)
                    ShowBanner($"{spot.Label} in {spot.warnSeconds:0}s", null);
                _lastSeconds[i] = seconds;

                string label = spot.Label;
                if (!_objectiveGroups.Add(label)) continue;
                // Every spot of the group: the soonest countdown, how many are up, and who holds them.
                float soonest = float.MaxValue;
                int up = 0, ours = 0, theirs = 0, count = 0;
                byte variant = 0;
                for (int j = i; j < spawner.spots.Length; j++)
                {
                    if (spawner.spots[j].Label != label) continue;
                    count++;
                    float s = spawner.SecondsUntil(j);
                    if (s >= 0f)
                    {
                        soonest = Mathf.Min(soonest, s);
                        continue;
                    }
                    up++;
                    variant = spawner.VariantOf(j);
                    Team h = spawner.HolderOf(j);
                    if (h == _game.playerTeam) ours++;
                    else if (h != Team.Neutral) theirs++;
                }
                bool shard = _isShard[i];
                if (up == 0)
                {
                    int s = Mathf.CeilToInt(soonest);
                    _objectiveParts.Add($"{label} {s / 60}:{s % 60:00}");
                }
                else if (spot.id == Lever.ObjectiveId && Gates.Instance != null)
                    _objectiveParts.Add(Gates.Instance.HallOpen ? "Hall gates open" : "Gallery gates open");
                else if (shard) _objectiveParts.Add($"{label} up ({EssenceShard.KindName(variant)})");
                else if (count > 1) _objectiveParts.Add($"{label} {ours}–{theirs}");
                else if (ours + theirs == 0) _objectiveParts.Add($"{label} up");
                else _objectiveParts.Add(ours > 0 ? $"{label}: yours" : $"{label}: theirs");
            }
            SetText(_objectives, string.Join("  ·  ", _objectiveParts));
        }

        // Tidewater: "Low tide 0:42", "Low tide: 0:31 left", "Tide coming in", and a banner 10s before it goes out
        // and before it comes back.
        void UpdateTide(Tide tide)
        {
            Tide.Phase phase = tide.Current(out float left);
            if (phase == _lastTidePhase && _lastTideLeft > tide.warnSeconds && left <= tide.warnSeconds)
                ShowBanner(phase == Tide.Phase.High ? $"Low tide in {tide.warnSeconds:0}s" : $"The tide comes back in {tide.warnSeconds:0}s", null);
            _lastTidePhase = phase;
            _lastTideLeft = left;
            int s = Mathf.CeilToInt(left);
            _objectiveParts.Add(phase switch
            {
                Tide.Phase.High => $"Low tide {s / 60}:{s % 60:00}",
                Tide.Phase.Low => $"Low tide: {s / 60}:{s % 60:00} left",
                _ => "Tide coming in",
            });
        }

        // Gloamwood: "Night 1:20" by day, "Night: 0:42 left", and a banner 10s before each change.
        void UpdateNight(DayNight dayNight)
        {
            bool night = dayNight.Current(out float left);
            if (night == _lastNight && _lastNightLeft > dayNight.fadeSeconds && left <= dayNight.fadeSeconds)
                ShowBanner(night ? $"Day breaks in {dayNight.fadeSeconds:0}s" : $"Night falls in {dayNight.fadeSeconds:0}s", null);
            _lastNight = night;
            _lastNightLeft = left;
            int s = Mathf.CeilToInt(left);
            _objectiveParts.Add(night ? $"Night: {s / 60}:{s % 60:00} left" : $"Night {s / 60}:{s % 60:00}");
        }

        // Clockwork: a banner when a lever was pulled.
        void WatchGates(Gates gates)
        {
            bool turning = gates.Turning;
            if (turning && !_gatesTurning)
                ShowBanner($"The {(gates.HallOpen ? "gallery" : "hall")} gates open in {gates.warnSeconds:0}s", null);
            _gatesTurning = turning;
        }

        bool _gatesTurning;

        bool _lastNight;
        float _lastNightLeft = -1f;

        Tide.Phase _lastTidePhase;
        float _lastTideLeft = -1f;
        float[] _lastSeconds;
        bool[] _isShard;
        readonly HashSet<string> _objectiveGroups = new();

        // `ally`: null for a neutral (gold) banner.
        void ShowBanner(string text, bool? ally)
        {
            if (_objectiveBanner == null) return;
            _objectiveBanner.text = text;
            _objectiveBanner.EnableInClassList("objective-banner--ally", ally == true);
            _objectiveBanner.EnableInClassList("objective-banner--enemy", ally == false);
            _objectiveBanner.RemoveFromClassList("hidden");
            _bannerUntil = Time.unscaledTime + BannerSeconds;
        }

        void OnObjectiveEvent(ObjectiveEventKind kind, int spot, Team team)
        {
            ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
            if (_objectiveBanner == null || _game == null || spawner == null || spot < 0 || spot >= spawner.spots.Length) return;
            ObjectiveSpawner.Spot s = spawner.spots[spot];
            string name = s.displayName;
            bool ally = team == _game.playerTeam;
            if (kind == ObjectiveEventKind.Spawned)
                ShowBanner(string.IsNullOrEmpty(s.spawnBanner) ? $"The {name} has appeared" : s.spawnBanner, null);
            else if (s.id == WarCart.ObjectiveId) ShowBanner(ally ? "Your War Cart shells their towers" : "Their War Cart shells your towers", ally);
            else ShowBanner(ally ? $"Your team took the {name}" : $"The enemy took the {name}", ally);
        }
    
        // The Reliquary's mod pick: shown while this hero has an offer waiting.
        void UpdateRelicPick()
        {
            if (_relicPick == null) return;
            if (_hero != _relicPicksHero)
            {
                _relicPicksHero = _hero;
                _relicPicks = null;
                _relicPicksSeen = -1;
            }
            RelicPicks picks = RelicPicks.Find(_hero, ref _relicPicks, ref _relicPicksSeen);
            Abilities.ModDefinition[] offer = picks != null && !_game.IsOver ? picks.Current : null;
            _relicPick.EnableInClassList("hidden", offer == null);
            var key = new ModDefinitionArrayKey(offer);
            if (key.Equals(_shownOffer)) return;
            _shownOffer = key;
            _relicCards.Clear();
            if (offer == null) return;
            for (int i = 0; i < offer.Length; i++)
            {
                int option = i;
                Abilities.ModDefinition mod = offer[i];
                var card = new VisualElement();
                card.AddToClassList("relic-pick__card");
                var glyph = new Label(mod.glyph) { pickingMode = PickingMode.Ignore };
                glyph.AddToClassList("relic-pick__glyph");
                glyph.style.backgroundColor = mod.color;
                card.Add(glyph);
                var text = new VisualElement { pickingMode = PickingMode.Ignore };
                text.AddToClassList("relic-pick__text");
                text.Add(CardText(mod.displayName, "relic-pick__name"));
                text.Add(CardText(mod.description, "relic-pick__body"));
                card.Add(text);
                card.RegisterCallback<ClickEvent>(_ =>
                {
                    string error = picks.Choose(option);
                    if (error != null) ShowHudMessage(error);
                });
                _relicCards.Add(card);
            }
            int more = picks.Pending - 1;
            _relicMore.text = more > 0 ? $"{more} more waiting" : "";
            _relicMore.EnableInClassList("hidden", more <= 0);
        }

        // Compares offers by content, so the cards are rebuilt only when the offer changes.
        readonly struct ModDefinitionArrayKey : System.IEquatable<ModDefinitionArrayKey>
        {
            readonly Abilities.ModDefinition _a, _b, _c;
            readonly int _count;

            public ModDefinitionArrayKey(Abilities.ModDefinition[] offer)
            {
                _count = offer?.Length ?? -1;
                _a = _count > 0 ? offer[0] : null;
                _b = _count > 1 ? offer[1] : null;
                _c = _count > 2 ? offer[2] : null;
            }

            public bool Equals(ModDefinitionArrayKey o) => _count == o._count && _a == o._a && _b == o._b && _c == o._c;
        }
    }
}
