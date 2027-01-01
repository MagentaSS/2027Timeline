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

    /// <summary>Scene-side binding: flag id -> GameObjects that exist while the flag is raised.</summary>
    [Serializable]
    public class FlagBinding
    {
        public string flagId;
        public List<GameObject> targets = new List<GameObject>();
    }
}
