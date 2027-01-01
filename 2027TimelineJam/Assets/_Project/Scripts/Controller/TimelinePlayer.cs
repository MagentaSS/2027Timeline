using System.Collections.Generic;
using UnityEngine;

namespace TimelineJam
{
    /// <summary>
    /// Plays one time-node segment by starting each element's Animator state
    /// at a normalized time. Scene references are resolved through element bindings.
    /// </summary>
    public class TimelinePlayer : MonoBehaviour
    {
        [Header("Scene bindings (elementId -> Animator)")]
        [SerializeField] private List<ElementBinding> elementBindings = new List<ElementBinding>();

        [Header("Debug")]
        [SerializeField] private bool logPlayback = false;

        private readonly Dictionary<string, Animator> animatorsByElement = new Dictionary<string, Animator>();
        private bool bindingsBuilt;

        private void Awake()
        {
            RebuildLookup();
        }

        /// <summary>Rebuild the elementId -> Animator lookup from the Inspector bindings.</summary>
        public void RebuildLookup()
        {
            animatorsByElement.Clear();
            if (elementBindings == null)
            {
                bindingsBuilt = true;
                return;
            }

            for (int i = 0; i < elementBindings.Count; i++)
            {
                ElementBinding binding = elementBindings[i];
                if (binding == null || string.IsNullOrEmpty(binding.elementId)) continue;
                if (binding.animator == null)
                {
                    Debug.LogWarning($"[TimelinePlayer] Element '{binding.elementId}' has no Animator assigned.", this);
                    continue;
                }
                if (animatorsByElement.ContainsKey(binding.elementId))
                {
                    Debug.LogWarning($"[TimelinePlayer] Duplicate element binding '{binding.elementId}', keeping the first one.", this);
                    continue;
                }
                animatorsByElement.Add(binding.elementId, binding.animator);
            }
            bindingsBuilt = true;
        }

        /// <summary>
        /// Start the given timeline's states at normalizedStart (0..1 of the full timeline).
        /// Inactive elements are skipped: they do not exist in the current story state.
        /// </summary>
        public void PlaySegment(TimelineConfig timeline, float normalizedStart)
        {
            if (timeline == null)
            {
                Debug.LogWarning("[TimelinePlayer] PlaySegment called with a null timeline.", this);
                return;
            }
            if (!bindingsBuilt) RebuildLookup();
            normalizedStart = Mathf.Clamp01(normalizedStart);
            if (timeline.tracks == null) return;

            for (int i = 0; i < timeline.tracks.Count; i++)
            {
                Animator animator;
                int stateHash;
                if (!TryGetPlayableTrack(timeline.tracks[i], timeline, out animator, out stateHash)) continue;

                animator.speed = 1f;
                animator.Play(stateHash, timeline.tracks[i].layer, normalizedStart);

                if (logPlayback)
                {
                    Debug.Log($"[TimelinePlayer] Play '{timeline.tracks[i].elementId}' state '{timeline.tracks[i].stateName}' at {normalizedStart:F3} (timeline '{timeline.id}').", this);
                }
            }
        }

        /// <summary>
        /// Show a single still frame of the timeline at normalizedStart and freeze it.
        /// Used while the player inspects a slot in the Choosing phase.
        /// </summary>
        public void ShowFrame(TimelineConfig timeline, float normalizedStart)
        {
            if (timeline == null)
            {
                Debug.LogWarning("[TimelinePlayer] ShowFrame called with a null timeline.", this);
                return;
            }
            if (!bindingsBuilt) RebuildLookup();
            normalizedStart = Mathf.Clamp01(normalizedStart);
            if (timeline.tracks == null) return;

            for (int i = 0; i < timeline.tracks.Count; i++)
            {
                Animator animator;
                int stateHash;
                if (!TryGetPlayableTrack(timeline.tracks[i], timeline, out animator, out stateHash)) continue;

                animator.speed = 0f;
                animator.Play(stateHash, timeline.tracks[i].layer, normalizedStart);
                animator.Update(0f);

                if (logPlayback)
                {
                    Debug.Log($"[TimelinePlayer] Frame '{timeline.tracks[i].elementId}' state '{timeline.tracks[i].stateName}' at {normalizedStart:F3} (timeline '{timeline.id}').", this);
                }
            }
        }

        private bool TryGetPlayableTrack(ElementTrackConfig track, TimelineConfig timeline, out Animator animator, out int stateHash)
        {
            animator = null;
            stateHash = 0;

            if (track == null || string.IsNullOrEmpty(track.elementId)) return false;
            if (string.IsNullOrEmpty(track.stateName))
            {
                Debug.LogWarning($"[TimelinePlayer] Timeline '{timeline.id}' has an empty state name for element '{track.elementId}'.", this);
                return false;
            }
            if (!animatorsByElement.TryGetValue(track.elementId, out animator) || animator == null)
            {
                Debug.LogWarning($"[TimelinePlayer] No Animator binding for element '{track.elementId}' (timeline '{timeline.id}').", this);
                return false;
            }
            if (animator.runtimeAnimatorController == null)
            {
                Debug.LogWarning($"[TimelinePlayer] Element '{track.elementId}' has no AnimatorController.", this);
                return false;
            }
            if (track.layer < 0 || track.layer >= animator.layerCount)
            {
                Debug.LogWarning($"[TimelinePlayer] Layer {track.layer} does not exist on element '{track.elementId}' (timeline '{timeline.id}').", this);
                return false;
            }

            stateHash = Animator.StringToHash(track.stateName);
            if (!animator.HasState(track.layer, stateHash))
            {
                Debug.LogWarning($"[TimelinePlayer] State '{track.stateName}' does not exist on element '{track.elementId}' layer {track.layer} (timeline '{timeline.id}').", this);
                return false;
            }

            if (!animator.gameObject.activeInHierarchy)
            {
                if (logPlayback)
                    Debug.Log($"[TimelinePlayer] Skip inactive element '{track.elementId}' for timeline '{timeline.id}'.");
                return false;
            }
            return true;
        }

        /// <summary>
        /// Reset the Animators driven by this level's timelines to their default pose
        /// and freeze them while the level is in the selection phase.
        /// </summary>
        public void StopAll(LevelConfig config)
        {
            if (!bindingsBuilt) RebuildLookup();

            HashSet<string> drivenElements = new HashSet<string>();
            if (config != null && config.timelines != null)
            {
                for (int t = 0; t < config.timelines.Count; t++)
                {
                    TimelineConfig timeline = config.timelines[t];
                    if (timeline == null || timeline.tracks == null) continue;
                    for (int i = 0; i < timeline.tracks.Count; i++)
                    {
                        ElementTrackConfig track = timeline.tracks[i];
                        if (track != null && !string.IsNullOrEmpty(track.elementId)) drivenElements.Add(track.elementId);
                    }
                }
            }
            if (drivenElements.Count == 0) return;

            foreach (KeyValuePair<string, Animator> pair in animatorsByElement)
            {
                if (!drivenElements.Contains(pair.Key)) continue;
                Animator animator = pair.Value;
                if (animator == null) continue;

                if (animator.gameObject.activeInHierarchy && animator.runtimeAnimatorController != null)
                {
                    animator.Rebind();
                    animator.Update(0f);
                }
                animator.speed = 0f;
            }
        }
    }
}
