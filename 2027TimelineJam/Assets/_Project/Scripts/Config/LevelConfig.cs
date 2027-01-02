using System.Collections.Generic;
using UnityEngine;

namespace TimelineJam
{
    /// <summary>
    /// Pure data for one level. It stores timeline ids, slot timing and flag rules,
    /// never scene object references (those live in scene-side bindings).
    /// </summary>
    [CreateAssetMenu(fileName = "LevelConfig", menuName = "TimelineJam/Level Config")]
    public class LevelConfig : ScriptableObject
    {
        [Header("Identity")]
        public string levelId = "moon_before_set";

        [Header("Arrangement")]
        [Tooltip("Initial arrangement of timeline ids, one per adjustable slot (five for the first version).")]
        public List<string> initialOrder = new List<string>();

        [Header("Nodes (playback order)")]
        public List<NodeConfig> nodes = new List<NodeConfig>();

        [Header("Timelines")]
        public List<TimelineConfig> timelines = new List<TimelineConfig>();

        [Header("Flags")]
        [Tooltip("All flag ids available in this level.")]
        public List<string> flagIds = new List<string>();

        [Header("Settlement")]
        [Tooltip("Every flag listed here must still exist in the CURRENT run for a successful ending.")]
        public List<string> requiredFlags = new List<string>();

        [Header("Timed flags")]
        [Tooltip("When a timed flag expires, these flags are raised permanently in the same run.")]
        public List<FlagExpiryRule> flagExpiryRules = new List<FlagExpiryRule>();

        [Header("Wind")]
        [Tooltip("2 = calm night, 1 = windy night.")]
        [Range(1, 2)]
        public int initialWind = 2;

        [Min(1)]
        public int calmFireLifetime = 2;

        [Min(1)]
        public int windyFireLifetime = 1;

        [Header("Fixed opening / ending")]
        [Tooltip("Fixed opening story length in seconds. Not part of the five timeline moments.")]
        [Min(0f)]
        public float openingDuration = 1.25f;

        [Tooltip("Fixed ending story length in seconds before the success/failure check.")]
        [Min(0f)]
        public float endingDuration = 2.5f;

        /// <summary>Duration of the adjustable middle nodes only (excludes opening and ending).</summary>
        public float TotalDuration
        {
            get
            {
                float total = 0f;
                if (nodes == null) return 0f;
                for (int i = 0; i < nodes.Count; i++)
                {
                    if (nodes[i] != null) total += Mathf.Max(0f, nodes[i].duration);
                }
                return total;
            }
        }

        /// <summary>Full formal run length: fixed opening + five adjustable slots + fixed ending.</summary>
        public float RunTotalDuration
        {
            get { return Mathf.Max(0f, openingDuration) + TotalDuration + Mathf.Max(0f, endingDuration); }
        }

        public int FireLifetime(int wind)
        {
            return wind == 1 ? Mathf.Max(1, windyFireLifetime) : Mathf.Max(1, calmFireLifetime);
        }

        /// <summary>Start time of an adjustable slot in seconds, relative to the formal run.</summary>
        public float NodeStartTime(int index)
        {
            float t = Mathf.Max(0f, openingDuration);
            if (nodes == null) return t;
            for (int i = 0; i < index && i < nodes.Count; i++)
            {
                if (nodes[i] != null) t += Mathf.Max(0f, nodes[i].duration);
            }
            return t;
        }

        /// <summary>End time of an adjustable slot in seconds, relative to the formal run.</summary>
        public float NodeEndTime(int index)
        {
            float t = NodeStartTime(index);
            if (nodes != null && index >= 0 && index < nodes.Count && nodes[index] != null)
                t += Mathf.Max(0f, nodes[index].duration);
            return t;
        }
    }

    [System.Serializable]
    public class NodeConfig
    {
        [Tooltip("Readable id for debugging and the slot label row.")]
        public string nodeId;

        [Min(0f)]
        [Tooltip("Length of this slot in seconds.")]
        public float duration = 2.4f;
    }

    [System.Serializable]
    public class TimelineConfig
    {
        public string id;
        public string displayName;
        public List<ElementTrackConfig> tracks = new List<ElementTrackConfig>();
    }

    [System.Serializable]
    public class ElementTrackConfig
    {
        [Tooltip("Must match an ElementBinding.elementId on the scene's TimelinePlayer.")]
        public string elementId;

        [Tooltip("Animator state name to play for this element.")]
        public string stateName;

        [Min(0)]
        public int layer = 0;
    }

    [System.Serializable]
    public class FlagExpiryRule
    {
        [Tooltip("Timed flag id that just reached zero.")]
        public string flagId;

        [Tooltip("Flags raised permanently when the timed flag expires.")]
        public List<string> flagsToRaiseOnExpire = new List<string>();
    }
}
