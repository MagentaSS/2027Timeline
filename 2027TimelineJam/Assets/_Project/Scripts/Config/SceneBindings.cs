using System;
using System.Collections.Generic;
using UnityEngine;

namespace TimelineJam
{
    /// <summary>Scene-side binding: element id -> Animator.</summary>
    [Serializable]
    public class ElementBinding
    {
        public string elementId;
        public Animator animator;
    }

    /// <summary>Scene-side binding: flag id -> GameObjects that exist/count for the current run.</summary>
    [Serializable]
    public class FlagBinding
    {
        public string flagId;

        [Tooltip("Objects revealed when this flag is raised (for example held items attached to the hero).")]
        public List<GameObject> targets = new List<GameObject>();

        [Tooltip("Optional delay in seconds after the flag is raised before targets become visible. " +
                 "The flag itself is active immediately; use this to wait for an item to reach the pickup point.")]
        [Min(0f)]
        public float revealDelay = 0f;
    }
}
