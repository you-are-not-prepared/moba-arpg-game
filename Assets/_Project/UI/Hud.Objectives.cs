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

        void SetUpObjectives()
        {
            _objectives = _root.Q<Label>("objectivesLabel");
            _objectiveBanner = _root.Q<Label>("objectiveBanner");
            ObjectiveEvents.Raised += OnObjectiveEvent;
        }

        void TearDownObjectives() => ObjectiveEvents.Raised -= OnObjectiveEvent;

        void UpdateObjectives()
        {
            if (_objectiveBanner != null && _bannerUntil > 0f && Time.unscaledTime >= _bannerUntil)
            {
                _bannerUntil = 0f;
                _objectiveBanner.AddToClassList("hidden");
            }

            ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
            bool any = spawner != null && spawner.spots.Length > 0;
            _objectives.EnableInClassList("hidden", !any);
            if (!any) return;
            _objectiveParts.Clear();
            for (int i = 0; i < spawner.spots.Length; i++)
            {
                string name = spawner.spots[i].displayName;
                float seconds = spawner.SecondsUntil(i);
                Team holder = spawner.HolderOf(i);
                if (seconds >= 0f)
                {
                    int s = Mathf.CeilToInt(seconds);
                    _objectiveParts.Add($"{name} {s / 60}:{s % 60:00}");
                }
                else if (holder == Team.Neutral) _objectiveParts.Add($"{name} up");
                else _objectiveParts.Add(holder == _game.playerTeam ? $"{name}: yours" : $"{name}: theirs");
            }
            SetText(_objectives, string.Join("  ·  ", _objectiveParts));
        }

        void OnObjectiveEvent(ObjectiveEventKind kind, int spot, Team team)
        {
            ObjectiveSpawner spawner = ObjectiveSpawner.Instance;
            if (_objectiveBanner == null || _game == null || spawner == null || spot < 0 || spot >= spawner.spots.Length) return;
            string name = spawner.spots[spot].displayName;
            bool ally = team == _game.playerTeam;
            _objectiveBanner.text = kind == ObjectiveEventKind.Spawned
                ? $"The {name} has appeared"
                : ally ? $"Your team took the {name}" : $"The enemy took the {name}";
            _objectiveBanner.EnableInClassList("objective-banner--ally", kind == ObjectiveEventKind.Taken && ally);
            _objectiveBanner.EnableInClassList("objective-banner--enemy", kind == ObjectiveEventKind.Taken && !ally);
            _objectiveBanner.RemoveFromClassList("hidden");
            _bannerUntil = Time.unscaledTime + BannerSeconds;
        }
    }
}
