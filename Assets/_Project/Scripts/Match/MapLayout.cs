using System;
using UnityEngine;

namespace Moba
{
    [Serializable]
    public class LanePath
    {
        public string name;
        [Tooltip("World points from the blue core to the red core.")]
        public Vector3[] points;
    }

    [Serializable]
    public class MapObjectiveSpot
    {
        [Tooltip("GameBuilder's objective kind: shard, shrine, shrine_ember (and the other zone shrines), outpost, cart_war, lever, juggernaut, " +
                 "reliquary, guardian.")]
        public string kind;
        public Vector3 position;
    }

    // One map layout: its scene plus the lane geometry (for the champion-select preview and the minimap), and what
    // the map has for the Codex (picture, objectives, camps, cracked walls, tide, currents, night, gates). GameBuilder fills it all.
    [Serializable]
    public class MapLayoutInfo
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public string sceneName;
        public Vector3 blueCore;
        public Vector3 redCore;
        public LanePath[] lanes;

        [Header("Codex")]
        [Tooltip("The minimap picture (walls, river, zones, brush), covering -70..70 on x and z.")]
        public Texture2D minimap;
        public MapObjectiveSpot[] objectives;
        public Vector3[] jungleCamps;
        public bool hasBrush;
        public int crackedWalls;
        public bool hasTide;
        public int windCurrents;
        [Tooltip("More than 0: the map has day and night, with this many lanterns.")]
        public int lanterns;
        [Tooltip("Gates that levers open and shut (Clockwork).")]
        public int gates;
    }

    // The layout of the loaded map scene.
    public class MapLayout : MonoBehaviour
    {
        public static MapLayout Current { get; private set; }

        public MapLayoutInfo info;

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this) Current = null;
        }
    }
}
