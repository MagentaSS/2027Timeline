using System.Collections.Generic;
using UnityEngine;

namespace TimelineJam
{
    /// <summary>
    /// Pure data for one level. It only stores ids and timing rules,
    /// never scene object references (those live in scene-side bindings).
    /// </summary>
    [CreateAssetMenu(fileName = "LevelConfig", menuName = "TimelineJam/Level Config")]
    public class LevelConfig : ScriptableObject
    {
        [Header("Identity")]
        public string levelId = "level_01";

        [Header("Arrangement")]
        [Tooltip("Initial arrangement of timeline ids, one per adjustable slot (five for the first version).")]
        public List<string> initialOrder = new List<string>();

        [Header("Nodes (playback order)")]
        public List<NodeConfig> nodes = new List<NodeConfig>();

        [Header("Timelines")]
        public List<TimelineConfig> timelines = new List<TimelineConfig>();

        [Header("Flags")]
        [Tooltip("All flag ids available in this level. flagsToRaise / requiredFlags should reference these.")]
        public List<string> flagIds = new List<string>();

        [Header("Settlement")]
        [Tooltip("Every flag listed here must be raised in the CURRENT run for a successful ending.")]
        public List<string> requiredFlags = new List<string>();

        [Header("Fixed opening / ending")]
        [Tooltip("Fixed opening story length in seconds. Not part of the five timeline moments.")]
        [Min(0f)]
        public float openingDuration = 2f;

        [Tooltip("Fixed ending story length in seconds before the success/failure check.")]
        [Min(0f)]
        public float endingDuration = 3f;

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
    }

    [System.Serializable]
    public class NodeConfig
    {
        [Tooltip("Readable id for debugging.")]
        public string nodeId;

        [Min(0f)]
        [Tooltip("Length of this slot in seconds. All timeline animations must match the total duration.")]
        public float duration = 3f;

        [Tooltip("The only correct timeline id for this slot.")]
        public string correctTimelineId;

        [Tooltip("Flags raised in this run when the player enters this slot with the correct timeline.")]
        public List<string> flagsToRaise = new List<string>();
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
}
