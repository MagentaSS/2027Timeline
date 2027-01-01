using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace TimelineJam
{
    /// <summary>
    /// The single entry point of a level:
    /// Choosing -> Playing -> Settled.
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelController : MonoBehaviour
    {
        public enum Phase
        {
            Choosing,
            Playing,
            Settled
        }

        [Header("References")]
        [SerializeField] private LevelConfig config;
        [SerializeField] private TimelinePlayer timelinePlayer;

        [Header("Scene flag bindings (flagId -> objects)")]
        [SerializeField] private List<FlagBinding> flagBindings = new List<FlagBinding>();

        [Header("Debug")]
        [SerializeField] private bool debugAutoSolve = false;
        [SerializeField] private bool logFlow = true;

        [Header("View hooks (optional)")]
        public UnityEvent onSuccess = new UnityEvent();
        public UnityEvent onFailure = new UnityEvent();

        // Optional lightweight events for future views. Plain C# events, no global bus.
        public event Action<Phase> PhaseChanged;
        public event Action<int> NodeEntered;
        public event Action<string> FlagRaised;
        public event Action SelectionChanged;
        public event Action<bool> Settled;

        private readonly List<string> selections = new List<string>();
        private readonly HashSet<string> activeFlags = new HashSet<string>();

        private Phase phase = Phase.Choosing;
        private int currentNodeIndex = -1;
        private Coroutine playbackRoutine;
        private bool lastSuccess;
        private bool hasResult;

        public LevelConfig Config { get { return config; } }
        public Phase CurrentPhase { get { return phase; } }
        public int CurrentNodeIndex { get { return currentNodeIndex; } }
        public IReadOnlyList<string> SelectedTimelines { get { return selections; } }
        public IReadOnlyCollection<string> ActiveFlags { get { return activeFlags; } }
        public bool LastSuccess { get { return lastSuccess; } }
        public bool HasResult { get { return hasResult; } }

        public bool DebugAutoSolve
        {
            get { return debugAutoSolve; }
            set { debugAutoSolve = value; }
        }

        private void Awake()
        {
            if (timelinePlayer == null) timelinePlayer = GetComponent<TimelinePlayer>();
            ResetRuntime(false);
        }

        private void Start()
        {
            ValidateConfig();
        }

        private void OnDestroy()
        {
            if (playbackRoutine != null) StopCoroutine(playbackRoutine);
        }

        /// <summary>Choose a source timeline for one time node. Only valid in the Choosing phase.</summary>
        public void SelectNode(int nodeIndex, string timelineId)
        {
            if (phase != Phase.Choosing || config == null) return;
            EnsureSelectionSlots();

            if (config.nodes == null || nodeIndex < 0 || nodeIndex >= config.nodes.Count)
            {
                Debug.LogWarning($"[Timeline] SelectNode index {nodeIndex} is out of range.", this);
                return;
            }
            if (string.IsNullOrEmpty(timelineId) || FindTimeline(timelineId) == null)
            {
                Debug.LogWarning($"[Timeline] Unknown timeline id '{timelineId}'.", this);
                return;
            }
            if (selections[nodeIndex] == timelineId) return;

            selections[nodeIndex] = timelineId;
            if (logFlow) Debug.Log($"[Timeline] Node {nodeIndex} selected -> timeline '{timelineId}'.");
            SelectionChanged?.Invoke();
        }

        public string GetSelection(int nodeIndex)
        {
            if (nodeIndex < 0 || nodeIndex >= selections.Count) return string.Empty;
            return selections[nodeIndex] ?? string.Empty;
        }

        /// <summary>Debug helper: mark every node with its configured correct timeline.</summary>
        public void DebugFillCorrectSelections()
        {
            if (phase != Phase.Choosing || config == null || config.nodes == null) return;
            EnsureSelectionSlots();
            for (int i = 0; i < config.nodes.Count; i++)
            {
                NodeConfig node = config.nodes[i];
                selections[i] = node != null && node.correctTimelineId != null ? node.correctTimelineId : string.Empty;
            }
            Debug.Log("[Timeline] Debug auto-fill: every node uses its correct timeline.");
            SelectionChanged?.Invoke();
        }

        /// <summary>All nodes chosen? Checked before starting playback.</summary>
        public bool IsSelectionComplete
        {
            get
            {
                if (config == null || config.nodes == null) return false;
                if (selections.Count != config.nodes.Count) return false;
                for (int i = 0; i < selections.Count; i++)
                {
                    if (string.IsNullOrEmpty(selections[i])) return false;
                }
                return config.nodes.Count > 0;
            }
        }

        /// <summary>Lock in all selections and start playback.</summary>
        public void ConfirmSelection()
        {
            if (phase != Phase.Choosing || config == null) return;
            if (config.nodes == null || config.nodes.Count == 0)
            {
                Debug.LogWarning("[Timeline] LevelConfig has no nodes.", this);
                return;
            }
            EnsureSelectionSlots();

            if (debugAutoSolve) DebugFillCorrectSelections();

            if (!IsSelectionComplete)
            {
                Debug.LogWarning("[Timeline] Choose a timeline for every node before confirming.", this);
                return;
            }
            for (int i = 0; i < selections.Count; i++)
            {
                if (FindTimeline(selections[i]) == null)
                {
                    Debug.LogWarning($"[Timeline] Node {i} has unknown timeline id '{selections[i]}'.", this);
                    return;
                }
            }
            if (timelinePlayer == null)
            {
                Debug.LogError("[Timeline] TimelinePlayer is missing; cannot start playback.", this);
                return;
            }

            hasResult = false;
            lastSuccess = false;
            phase = Phase.Playing;
            if (logFlow) Debug.Log("[Timeline] Playback started.");
            PhaseChanged?.Invoke(phase);
            SelectionChanged?.Invoke();
            playbackRoutine = StartCoroutine(PlayRoutine());
        }

        private IEnumerator PlayRoutine()
        {
            float totalDuration = config.TotalDuration;
            float elapsed = 0f;

            for (int i = 0; i < config.nodes.Count; i++)
            {
                NodeConfig node = config.nodes[i];
                if (node == null)
                {
                    Debug.LogWarning($"[Timeline] Node {i} is null; skipped.", this);
                    continue;
                }

                currentNodeIndex = i;
                string chosen = i < selections.Count ? selections[i] : string.Empty;

                if (logFlow)
                {
                    Debug.Log($"[Timeline] Enter node {i} ('{node.nodeId}'): chosen='{chosen}', correct='{node.correctTimelineId}'.");
                }
                NodeEntered?.Invoke(i);

                // Raise flags BEFORE playing this node, so this node's own visuals already reflect them.
                if (!string.IsNullOrEmpty(chosen) && chosen == node.correctTimelineId)
                {
                    RaiseFlags(node.flagsToRaise);
                }
                else if (logFlow)
                {
                    Debug.Log($"[Timeline] Node {i}: wrong choice, no flags raised.");
                }

                TimelineConfig timeline = FindTimeline(chosen);
                if (timeline == null)
                {
                    Debug.LogWarning($"[Timeline] Node {i}: timeline '{chosen}' not found; nothing to play.", this);
                }
                else
                {
                    float normalizedStart = totalDuration > 0f ? Mathf.Clamp01(elapsed / totalDuration) : 0f;
                    timelinePlayer.PlaySegment(timeline, normalizedStart);
                }

                float wait = Mathf.Max(0f, node.duration);
                if (wait > 0f) yield return new WaitForSeconds(wait);
                elapsed += wait;
            }

            bool success = IsSuccess();
            lastSuccess = success;
            hasResult = true;
            phase = Phase.Settled;

            if (logFlow)
            {
                List<string> sortedFlags = new List<string>(activeFlags);
                sortedFlags.Sort();
                Debug.Log($"[Timeline] Settled: {(success ? "SUCCESS" : "FAILURE")}. Active flags: [{string.Join(", ", sortedFlags)}]");
            }

            playbackRoutine = null;
            PhaseChanged?.Invoke(phase);
            Settled?.Invoke(success);
            if (success) onSuccess?.Invoke();
            else onFailure?.Invoke();
        }

        /// <summary>Check the settlement rule: every required flag must be active.</summary>
        public bool IsSuccess()
        {
            if (config == null || config.requiredFlags == null) return false;
            for (int i = 0; i < config.requiredFlags.Count; i++)
            {
                string flagId = config.requiredFlags[i];
                if (string.IsNullOrEmpty(flagId)) continue;
                if (!activeFlags.Contains(flagId)) return false;
            }
            return true;
        }

        private void RaiseFlags(List<string> flagIds)
        {
            if (flagIds == null) return;
            for (int i = 0; i < flagIds.Count; i++)
            {
                string flagId = flagIds[i];
                if (string.IsNullOrEmpty(flagId)) continue;
                if (!activeFlags.Add(flagId)) continue;

                FlagBinding binding = FindFlagBinding(flagId);
                if (binding == null)
                {
                    Debug.LogWarning($"[Timeline] Flag '{flagId}' was raised but has no scene binding.", this);
                }
                else if (binding.targets != null)
                {
                    for (int t = 0; t < binding.targets.Count; t++)
                    {
                        GameObject target = binding.targets[t];
                        if (target != null) target.SetActive(true);
                    }
                }

                if (logFlow)
                {
                    List<string> sortedFlags = new List<string>(activeFlags);
                    sortedFlags.Sort();
                    Debug.Log($"[Timeline] Flag raised: '{flagId}'. Active flags: [{string.Join(", ", sortedFlags)}]");
                }
                FlagRaised?.Invoke(flagId);
            }
        }

        /// <summary>Stop playback, clear flags and selections, and return to Choosing.</summary>
        public void Restart()
        {
            if (playbackRoutine != null)
            {
                StopCoroutine(playbackRoutine);
                playbackRoutine = null;
            }
            ResetRuntime(true);
        }

        private void ResetRuntime(bool notify)
        {
            phase = Phase.Choosing;
            currentNodeIndex = -1;
            lastSuccess = false;
            hasResult = false;
            activeFlags.Clear();
            EnsureSelectionSlots();
            for (int i = 0; i < selections.Count; i++) selections[i] = string.Empty;

            if (flagBindings != null)
            {
                for (int i = 0; i < flagBindings.Count; i++)
                {
                    FlagBinding binding = flagBindings[i];
                    if (binding == null || binding.targets == null) continue;
                    for (int t = 0; t < binding.targets.Count; t++)
                    {
                        GameObject target = binding.targets[t];
                        if (target != null) target.SetActive(false);
                    }
                }
            }

            if (timelinePlayer != null) timelinePlayer.StopAll(config);
            if (logFlow) Debug.Log("[Timeline] Runtime reset. Phase=Choosing.");

            if (notify)
            {
                SelectionChanged?.Invoke();
                PhaseChanged?.Invoke(phase);
            }
        }

        private void EnsureSelectionSlots()
        {
            if (config == null || config.nodes == null)
            {
                selections.Clear();
                return;
            }

            int targetCount = config.nodes.Count;
            while (selections.Count < targetCount) selections.Add(string.Empty);
            while (selections.Count > targetCount) selections.RemoveAt(selections.Count - 1);
            for (int i = 0; i < selections.Count; i++)
            {
                if (selections[i] == null) selections[i] = string.Empty;
            }
        }

        private TimelineConfig FindTimeline(string timelineId)
        {
            if (config == null || config.timelines == null || string.IsNullOrEmpty(timelineId)) return null;
            for (int i = 0; i < config.timelines.Count; i++)
            {
                TimelineConfig timeline = config.timelines[i];
                if (timeline != null && timeline.id == timelineId) return timeline;
            }
            return null;
        }

        private FlagBinding FindFlagBinding(string flagId)
        {
            if (flagBindings == null || string.IsNullOrEmpty(flagId)) return null;
            for (int i = 0; i < flagBindings.Count; i++)
            {
                FlagBinding binding = flagBindings[i];
                if (binding != null && binding.flagId == flagId) return binding;
            }
            return null;
        }

        private void ValidateConfig()
        {
            if (config == null)
            {
                Debug.LogError("[Timeline] LevelController has no LevelConfig assigned.", this);
                return;
            }
            if (config.nodes == null || config.nodes.Count == 0)
                Debug.LogWarning($"[Timeline] Level '{config.levelId}' has no nodes.", this);
            if (config.timelines == null || config.timelines.Count == 0)
                Debug.LogWarning($"[Timeline] Level '{config.levelId}' has no timelines.", this);
            if (config.TotalDuration <= 0f)
                Debug.LogWarning($"[Timeline] Level '{config.levelId}' has zero total duration.", this);

            HashSet<string> flagIds = new HashSet<string>();
            if (flagBindings != null)
            {
                for (int i = 0; i < flagBindings.Count; i++)
                {
                    FlagBinding binding = flagBindings[i];
                    if (binding == null) continue;
                    if (string.IsNullOrEmpty(binding.flagId))
                        Debug.LogWarning($"[Timeline] Flag binding at index {i} has an empty flagId.", this);
                    else if (!flagIds.Add(binding.flagId))
                        Debug.LogWarning($"[Timeline] Duplicate flag binding '{binding.flagId}'; only the first one is used.", this);
                }
            }

            HashSet<string> timelineIds = new HashSet<string>();
            if (config.timelines != null)
            {
                for (int i = 0; i < config.timelines.Count; i++)
                {
                    TimelineConfig timeline = config.timelines[i];
                    if (timeline == null) continue;
                    if (string.IsNullOrEmpty(timeline.id))
                        Debug.LogWarning($"[Timeline] Timeline at index {i} has an empty id.", this);
                    else if (!timelineIds.Add(timeline.id))
                        Debug.LogWarning($"[Timeline] Duplicate timeline id '{timeline.id}'.", this);
                }
            }

            if (config.nodes != null)
            {
                for (int i = 0; i < config.nodes.Count; i++)
                {
                    NodeConfig node = config.nodes[i];
                    if (node == null) continue;
                    if (!string.IsNullOrEmpty(node.correctTimelineId) && !timelineIds.Contains(node.correctTimelineId))
                        Debug.LogWarning($"[Timeline] Node {i} correct timeline '{node.correctTimelineId}' does not exist.", this);
                    if (node.flagsToRaise != null)
                    {
                        for (int f = 0; f < node.flagsToRaise.Count; f++)
                        {
                            string flagId = node.flagsToRaise[f];
                            if (!string.IsNullOrEmpty(flagId) && FindFlagBinding(flagId) == null)
                                Debug.LogWarning($"[Timeline] Node {i} raises flag '{flagId}' but there is no scene FlagBinding for it.", this);
                        }
                    }
                }
            }

            if (config.requiredFlags != null)
            {
                for (int i = 0; i < config.requiredFlags.Count; i++)
                {
                    string flagId = config.requiredFlags[i];
                    if (!string.IsNullOrEmpty(flagId) && FindFlagBinding(flagId) == null)
                        Debug.LogWarning($"[Timeline] Required flag '{flagId}' has no scene FlagBinding.", this);
                }
            }
            if (config.requiredFlags == null || config.requiredFlags.Count == 0)
                Debug.LogWarning($"[Timeline] Level '{config.levelId}' has no required flags; every selection would succeed.", this);
        }
    }
}
