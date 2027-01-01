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

        [Header("Nodes (playback order)")]
        public List<NodeConfig> nodes = new List<NodeConfig>();

        [Header("Timelines")]
        public List<TimelineConfig> timelines = new List<TimelineConfig>();

        [Header("Settlement")]
        [Tooltip("Every flag listed here must be raised for a successful ending.")]
        public List<string> requiredFlags = new List<string>();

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
        [Tooltip("Length of this node in seconds. All timeline animations must match the total duration.")]
        public float duration = 1f;

        [Tooltip("The only correct timeline id for this node.")]
        public string correctTimelineId;

        [Tooltip("Flags raised when the player enters this node with the correct timeline.")]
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
