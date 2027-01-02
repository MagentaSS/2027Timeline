using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace TimelineJam
{
    /// <summary>
    /// The single entry point of a level:
    /// Choosing (inspect / swap / preview) -> Playing (fixed opening, five slots, fixed ending) -> Settled.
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

        [Header("Optional scene presentation")]
        [Tooltip("Shown only during a formal run (and while settled); hidden while inspecting/previewing/editing.")]
        [SerializeField] private GameObject heroObject;

        [Header("Scene flag bindings (flagId -> objects)")]
        [SerializeField] private List<FlagBinding> flagBindings = new List<FlagBinding>();

        [Header("Debug")]
        [SerializeField] private bool debugAutoSolve = false;
        [SerializeField] private bool logFlow = true;

        private const float FailureReturnDelaySeconds = 2f;

        [Header("View hooks (optional)")]
        public UnityEvent onSuccess = new UnityEvent();
        public UnityEvent onFailure = new UnityEvent();

        // Optional lightweight events for views. Plain C# events, no global bus.
        public event Action<Phase> PhaseChanged;
        public event Action<int> NodeEntered;
        public event Action<string> FlagRaised;
        public event Action SelectionChanged;
        public event Action<bool> Settled;

        private readonly List<string> selections = new List<string>();
        private readonly HashSet<string> activeFlags = new HashSet<string>();

        private Phase phase = Phase.Choosing;
        private int selectedSlot = -1;
        private int currentNodeIndex = -1;
        private bool isPreviewing;
        private Coroutine playbackRoutine;
        private Coroutine previewRoutine;
        private bool lastSuccess;
        private bool hasResult;

        public LevelConfig Config { get { return config; } }
        public Phase CurrentPhase { get { return phase; } }
        public string CurrentStage { get; private set; }
        public int SelectedSlot { get { return selectedSlot; } }
        public int CurrentNodeIndex { get { return currentNodeIndex; } }
        public bool IsPreviewing { get { return isPreviewing; } }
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
            InitializeLevelState();
        }

        private void Start()
        {
            ValidateConfig();
        }

        private void OnDestroy()
        {
            StopAllCoroutines();
        }

        private void InitializeLevelState()
        {
            StopAllCoroutines();
            playbackRoutine = null;
            previewRoutine = null;
            isPreviewing = false;
            phase = Phase.Choosing;
            CurrentStage = "Choosing";
            selectedSlot = -1;
            currentNodeIndex = -1;

            selections.Clear();
            if (config != null && config.nodes != null)
            {
                for (int i = 0; i < config.nodes.Count; i++)
                {
                    string id = string.Empty;
                    if (config.initialOrder != null && i < config.initialOrder.Count)
                        id = config.initialOrder[i] ?? string.Empty;
                    selections.Add(id);
                }
            }

            ClearRunState();
            if (timelinePlayer != null) timelinePlayer.StopAll(config);
            if (logFlow) Debug.Log("[Timeline] Level initialized. Phase=Choosing.");
        }

        private void StopAllActivity()
        {
            StopAllCoroutines();
            playbackRoutine = null;
            previewRoutine = null;
            isPreviewing = false;
        }

        // ---------------------------------------------------------------------
        // Choosing: inspect, swap, preview
        // ---------------------------------------------------------------------

        /// <summary>Single click: inspect this slot's timeline at this position's moment.</summary>
        public void SelectSlot(int slotIndex)
        {
            if (phase != Phase.Choosing || config == null) return;
            if (config.nodes == null || slotIndex < 0 || slotIndex >= config.nodes.Count)
            {
                Debug.LogWarning($"[Timeline] SelectSlot index {slotIndex} is out of range.", this);
                return;
            }
            if (slotIndex >= selections.Count)
            {
                Debug.LogWarning("[Timeline] Selections are not initialized yet.", this);
                return;
            }

            StopAllActivity();
            selectedSlot = slotIndex;
            currentNodeIndex = slotIndex;
            CurrentStage = "Choosing";
            ShowSelectedSlotFrame();
            if (logFlow) Debug.Log($"[Timeline] Selected slot {slotIndex + 1} -> timeline '{selections[slotIndex]}'.");
            SelectionChanged?.Invoke();
        }

        /// <summary>Swap two adjustable slots. Locked start/end are not represented here and cannot be swapped.</summary>
        public void SwapSlots(int slotA, int slotB)
        {
            if (phase != Phase.Choosing || config == null || config.nodes == null) return;
            if (slotA < 0 || slotB < 0 || slotA >= selections.Count || slotB >= selections.Count)
            {
                if (logFlow) Debug.Log($"[Timeline] Swap ignored: slot {slotA} / {slotB} is locked or out of range.");
                return;
            }
            if (slotA == slotB)
            {
                if (logFlow) Debug.Log("[Timeline] Swap ignored: same slot.");
                return;
            }

            StopAllActivity();
            CurrentStage = "Choosing";
            string temp = selections[slotA];
            selections[slotA] = selections[slotB];
            selections[slotB] = temp;

            if (selectedSlot >= 0 && selectedSlot < selections.Count)
            {
                currentNodeIndex = selectedSlot;
                ShowSelectedSlotFrame();
            }
            if (logFlow) Debug.Log($"[Timeline] Swapped slots {slotA + 1} <-> {slotB + 1}. Arrangement: [{string.Join(", ", selections)}]");
            SelectionChanged?.Invoke();
        }

        /// <summary>
        /// Preview the selected slot's own timeline: from slot 1 when fromStart is true,
        /// otherwise from the selected slot. No hero, no flags, no settlement.
        /// </summary>
        public void Preview(bool fromStart)
        {
            if (phase != Phase.Choosing || config == null) return;
            if (config.nodes == null || config.nodes.Count == 0) return;
            if (selectedSlot < 0 || selectedSlot >= selections.Count)
            {
                Debug.LogWarning("[Timeline] Select a slot before previewing.", this);
                return;
            }
            if (timelinePlayer == null)
            {
                Debug.LogError("[Timeline] TimelinePlayer is missing; cannot preview.", this);
                return;
            }

            TimelineConfig source = FindTimeline(selections[selectedSlot]);
            if (source == null)
            {
                Debug.LogWarning($"[Timeline] Selected slot has unknown timeline id '{selections[selectedSlot]}'.", this);
                return;
            }

            StopAllActivity();
            int startNode = fromStart ? 0 : selectedSlot;
            isPreviewing = true;
            CurrentStage = "Previewing";
            if (logFlow) Debug.Log($"[Timeline] Preview starting: source timeline '{source.id}', from slot {startNode + 1}, selected slot {selectedSlot + 1}.");
            SelectionChanged?.Invoke();
            previewRoutine = StartCoroutine(PreviewRoutine(selectedSlot, source, startNode));
        }

        private IEnumerator PreviewRoutine(int selected, TimelineConfig source, int startNode)
        {
            float totalDuration = config.TotalDuration;
            float elapsed = 0f;
            for (int i = 0; i < startNode && i < config.nodes.Count; i++)
            {
                if (config.nodes[i] != null) elapsed += Mathf.Max(0f, config.nodes[i].duration);
            }

            for (int i = startNode; i < config.nodes.Count; i++)
            {
                NodeConfig node = config.nodes[i];
                if (node == null) continue;

                currentNodeIndex = i;
                NodeEntered?.Invoke(i);
                if (logFlow) Debug.Log($"[Timeline] Preview '{source.id}' at slot {i + 1}.");
                float normalizedStart = totalDuration > 0f ? Mathf.Clamp01(elapsed / totalDuration) : 0f;
                timelinePlayer.PlaySegment(source, normalizedStart);

                float wait = Mathf.Max(0f, node.duration);
                if (wait > 0f) yield return new WaitForSeconds(wait);
                elapsed += wait;
            }

            isPreviewing = false;
            previewRoutine = null;
            CurrentStage = "Choosing";
            currentNodeIndex = selected;
            ShowSelectedSlotFrame();
            if (logFlow) Debug.Log($"[Timeline] Preview finished; back to selected slot {selectedSlot + 1}.");
            SelectionChanged?.Invoke();
        }

        // ---------------------------------------------------------------------
        // Formal run
        // ---------------------------------------------------------------------

        /// <summary>
        /// Start a formal run: clear this run's flags/items/state, keep the arrangement,
        /// play the fixed opening, the five arranged slots, the fixed ending, then settle.
        /// </summary>
        public void ConfirmSelection()
        {
            if (phase == Phase.Playing) return;
            if (config == null || config.nodes == null || config.nodes.Count == 0)
            {
                Debug.LogWarning("[Timeline] LevelConfig has no nodes.", this);
                return;
            }
            if (timelinePlayer == null)
            {
                Debug.LogError("[Timeline] TimelinePlayer is missing; cannot start playback.", this);
                return;
            }

            StopAllActivity();
            if (debugAutoSolve)
            {
                FillCorrectArrangement();
                Debug.Log("[Timeline] Debug auto-solve: arrangement set to the correct order.");
            }
            if (!ArrangementIsValid())
            {
                Debug.LogWarning("[Timeline] Arrangement is incomplete or contains an unknown timeline id.", this);
                return;
            }

            // Reset animators while the hero / flag items are still active, then hide them.
            timelinePlayer.StopAll(config);
            ClearRunState();

            phase = Phase.Playing;
            CurrentStage = "Opening";
            if (logFlow) Debug.Log($"[Timeline] Run started. Arrangement: [{string.Join(", ", selections)}]");
            PhaseChanged?.Invoke(phase);
            SelectionChanged?.Invoke();
            playbackRoutine = StartCoroutine(PlayRoutine());
        }

        private IEnumerator PlayRoutine()
        {
            currentNodeIndex = -1;
            if (heroObject != null) heroObject.SetActive(true);

            CurrentStage = "Opening";
            if (logFlow) Debug.Log("[Timeline] Fixed opening.");
            float opening = config != null ? Mathf.Max(0f, config.openingDuration) : 0f;
            if (opening > 0f) yield return new WaitForSeconds(opening);

            CurrentStage = "Nodes";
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
                    Debug.Log($"[Timeline] Enter slot {i + 1} ('{node.nodeId}'): chosen='{chosen}', correct='{node.correctTimelineId}'.");
                }
                NodeEntered?.Invoke(i);

                // Logical flag is decided on entering the slot; its item visuals may reveal later.
                if (!string.IsNullOrEmpty(chosen) && chosen == node.correctTimelineId)
                {
                    RaiseFlags(node.flagsToRaise);
                }
                else if (logFlow)
                {
                    Debug.Log($"[Timeline] Slot {i + 1}: wrong timeline, no flags raised.");
                }

                TimelineConfig timeline = FindTimeline(chosen);
                if (timeline == null)
                {
                    Debug.LogWarning($"[Timeline] Slot {i + 1}: timeline '{chosen}' not found; nothing to play.", this);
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

            currentNodeIndex = -1;
            CurrentStage = "Ending";
            if (logFlow) Debug.Log("[Timeline] Fixed ending.");
            float ending = Mathf.Max(0f, config.endingDuration);
            if (ending > 0f) yield return new WaitForSeconds(ending);

            bool success = IsSuccess();
            lastSuccess = success;
            hasResult = true;
            phase = Phase.Settled;
            CurrentStage = "Settled";

            if (logFlow)
            {
                List<string> sortedFlags = new List<string>(activeFlags);
                sortedFlags.Sort();
                Debug.Log($"[Timeline] Settled: {(success ? "SUCCESS" : "FAILURE")}. Active flags this run: [{string.Join(", ", sortedFlags)}]");
            }

            playbackRoutine = null;
            PhaseChanged?.Invoke(phase);
            Settled?.Invoke(success);
            if (success)
            {
                onSuccess?.Invoke();
                yield break;
            }

            onFailure?.Invoke();
            if (logFlow) Debug.Log($"[Timeline] Failure shown; returning to editing in {FailureReturnDelaySeconds:0.##}s.");
            yield return new WaitForSeconds(FailureReturnDelaySeconds);
            EnterEditingState();
            if (logFlow) Debug.Log($"[Timeline] Auto-returned to editing after failure. Arrangement kept: [{string.Join(", ", selections)}]");
            SelectionChanged?.Invoke();
            PhaseChanged?.Invoke(phase);
        }

        /// <summary>Check the settlement rule: every required flag must be active in this run.</summary>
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

        /// <summary>
        /// Stop the run (or leave the settled result) and go back to editing.
        /// Keeps the player's arrangement, clears flags/items/result and hides the hero.
        /// </summary>
        public void ReturnToEditing()
        {
            StopAllActivity();
            EnterEditingState();
            if (logFlow) Debug.Log($"[Timeline] Returned to editing. Arrangement kept: [{string.Join(", ", selections)}]");
            SelectionChanged?.Invoke();
            PhaseChanged?.Invoke(phase);
        }

        private void EnterEditingState()
        {
            phase = Phase.Choosing;
            CurrentStage = "Choosing";
            // Reset driven animators (hero, items, timeline elements) before hiding them.
            if (timelinePlayer != null) timelinePlayer.StopAll(config);
            ClearRunState();

            if (selectedSlot >= 0 && selectedSlot < selections.Count)
            {
                currentNodeIndex = selectedSlot;
                ShowSelectedSlotFrame();
            }
            else
            {
                currentNodeIndex = -1;
            }
        }

        private void ClearRunState()
        {
            activeFlags.Clear();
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
            lastSuccess = false;
            hasResult = false;
            if (heroObject != null) heroObject.SetActive(false);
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
                    if (binding.revealDelay > 0f)
                    {
                        StartCoroutine(RevealFlagTargetsAfter(binding, binding.revealDelay));
                        if (logFlow) Debug.Log($"[Timeline] Flag '{flagId}' raised logically; visuals reveal in {binding.revealDelay:0.##}s.");
                    }
                    else
                    {
                        ActivateFlagTargets(binding);
                    }
                }

                if (logFlow)
                {
                    List<string> sortedFlags = new List<string>(activeFlags);
                    sortedFlags.Sort();
                    Debug.Log($"[Timeline] Flag raised: '{flagId}'. Active flags this run: [{string.Join(", ", sortedFlags)}]");
                }
                FlagRaised?.Invoke(flagId);
            }
        }

        private IEnumerator RevealFlagTargetsAfter(FlagBinding binding, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (binding != null && !string.IsNullOrEmpty(binding.flagId) && activeFlags.Contains(binding.flagId))
            {
                ActivateFlagTargets(binding);
            }
        }

        private void ActivateFlagTargets(FlagBinding binding)
        {
            if (binding == null || binding.targets == null) return;
            for (int i = 0; i < binding.targets.Count; i++)
            {
                GameObject target = binding.targets[i];
                if (target != null) target.SetActive(true);
            }
        }

        // ---------------------------------------------------------------------
        // Helpers / debug
        // ---------------------------------------------------------------------

        public string GetSelection(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= selections.Count) return string.Empty;
            return selections[slotIndex] ?? string.Empty;
        }

        /// <summary>Debug helper: set the arrangement to the configured correct order.</summary>
        public void DebugFillCorrectSelections()
        {
            if (phase != Phase.Choosing || config == null || config.nodes == null) return;
            StopAllActivity();
            FillCorrectArrangement();
            CurrentStage = "Choosing";
            if (selectedSlot >= 0 && selectedSlot < selections.Count)
            {
                currentNodeIndex = selectedSlot;
                ShowSelectedSlotFrame();
            }
            Debug.Log("[Timeline] Debug auto-fill: arrangement set to the correct order.");
            SelectionChanged?.Invoke();
        }

        private void FillCorrectArrangement()
        {
            if (config == null || config.nodes == null) return;
            for (int i = 0; i < config.nodes.Count; i++)
            {
                NodeConfig node = config.nodes[i];
                string id = node != null && node.correctTimelineId != null ? node.correctTimelineId : string.Empty;
                if (i < selections.Count) selections[i] = id;
                else selections.Add(id);
            }
            while (selections.Count > config.nodes.Count) selections.RemoveAt(selections.Count - 1);
        }

        private bool ArrangementIsValid()
        {
            if (config == null || config.nodes == null || selections.Count != config.nodes.Count) return false;
            for (int i = 0; i < selections.Count; i++)
            {
                if (string.IsNullOrEmpty(selections[i]) || FindTimeline(selections[i]) == null) return false;
            }
            return selections.Count > 0;
        }

        private void ShowSelectedSlotFrame()
        {
            if (config == null || config.nodes == null || selectedSlot < 0 || selectedSlot >= selections.Count || timelinePlayer == null) return;
            TimelineConfig timeline = FindTimeline(selections[selectedSlot]);
            if (timeline == null) return;
            // Freeze/reset every animated timeline element, not just the one selected now.
            timelinePlayer.StopAll(config);
            float totalDuration = config.TotalDuration;
            float prefix = 0f;
            for (int i = 0; i < selectedSlot && i < config.nodes.Count; i++)
            {
                if (config.nodes[i] != null) prefix += Mathf.Max(0f, config.nodes[i].duration);
            }
            float normalizedStart = totalDuration > 0f ? Mathf.Clamp01(prefix / totalDuration) : 0f;
            timelinePlayer.ShowFrame(timeline, normalizedStart);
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
            if (config.openingDuration < 0f) Debug.LogWarning($"[Timeline] Level '{config.levelId}' openingDuration is negative.", this);
            if (config.endingDuration < 0f) Debug.LogWarning($"[Timeline] Level '{config.levelId}' endingDuration is negative.", this);

            // Scene flag bindings
            HashSet<string> boundFlagIds = new HashSet<string>();
            if (flagBindings != null)
            {
                for (int i = 0; i < flagBindings.Count; i++)
                {
                    FlagBinding binding = flagBindings[i];
                    if (binding == null) continue;
                    if (string.IsNullOrEmpty(binding.flagId))
                        Debug.LogWarning($"[Timeline] Flag binding at index {i} has an empty flagId.", this);
                    else if (!boundFlagIds.Add(binding.flagId))
                        Debug.LogWarning($"[Timeline] Duplicate flag binding '{binding.flagId}'; only the first one is used.", this);
                    if (binding.revealDelay < 0f)
                        Debug.LogWarning($"[Timeline] Flag binding '{binding.flagId}' has a negative revealDelay.", this);
                }
            }

            // Timelines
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

            // Declared flags
            HashSet<string> declaredFlags = new HashSet<string>();
            if (config.flagIds == null || config.flagIds.Count == 0)
                Debug.LogWarning($"[Timeline] Level '{config.levelId}' has no flagIds declared.", this);
            else
            {
                for (int i = 0; i < config.flagIds.Count; i++)
                {
                    string flagId = config.flagIds[i];
                    if (string.IsNullOrEmpty(flagId))
                        Debug.LogWarning($"[Timeline] flagIds[{i}] is empty.", this);
                    else if (!declaredFlags.Add(flagId))
                        Debug.LogWarning($"[Timeline] Duplicate flag id '{flagId}' in flagIds.", this);
                }
            }

            int nodeCount = config.nodes != null ? config.nodes.Count : 0;

            // Initial arrangement
            if (config.initialOrder == null || config.initialOrder.Count != nodeCount)
                Debug.LogWarning($"[Timeline] Level '{config.levelId}' initialOrder count must match nodes count.", this);
            if (config.initialOrder != null)
            {
                HashSet<string> orderSeen = new HashSet<string>();
                for (int i = 0; i < config.initialOrder.Count; i++)
                {
                    string id = config.initialOrder[i];
                    if (string.IsNullOrEmpty(id) || !timelineIds.Contains(id))
                        Debug.LogWarning($"[Timeline] initialOrder[{i}] references unknown timeline '{id}'.", this);
                    else if (!orderSeen.Add(id))
                        Debug.LogWarning($"[Timeline] initialOrder contains duplicate timeline '{id}'.", this);
                }
                if (config.initialOrder.Count == nodeCount && nodeCount > 0 && orderSeen.Count != nodeCount)
                    Debug.LogWarning($"[Timeline] initialOrder should contain each timeline exactly once.", this);
            }

            // Nodes
            HashSet<string> correctSeen = new HashSet<string>();
            if (config.nodes != null)
            {
                for (int i = 0; i < config.nodes.Count; i++)
                {
                    NodeConfig node = config.nodes[i];
                    if (node == null) continue;
                    if (node.duration <= 0f)
                        Debug.LogWarning($"[Timeline] Slot {i + 1} duration must be positive.", this);
                    if (string.IsNullOrEmpty(node.correctTimelineId) || !timelineIds.Contains(node.correctTimelineId))
                        Debug.LogWarning($"[Timeline] Slot {i + 1} correct timeline '{node.correctTimelineId}' does not exist.", this);
                    else if (!correctSeen.Add(node.correctTimelineId))
                        Debug.LogWarning($"[Timeline] Correct timeline '{node.correctTimelineId}' is used by more than one slot.", this);

                    if (node.flagsToRaise != null)
                    {
                        for (int f = 0; f < node.flagsToRaise.Count; f++)
                        {
                            string flagId = node.flagsToRaise[f];
                            if (string.IsNullOrEmpty(flagId)) continue;
                            if (declaredFlags.Count > 0 && !declaredFlags.Contains(flagId))
                                Debug.LogWarning($"[Timeline] Slot {i + 1} raises undeclared flag '{flagId}'.", this);
                            if (FindFlagBinding(flagId) == null)
                                Debug.LogWarning($"[Timeline] Slot {i + 1} raises flag '{flagId}' but there is no scene FlagBinding for it.", this);
                        }
                    }
                }
                if (nodeCount > 0 && correctSeen.Count != nodeCount)
                    Debug.LogWarning("[Timeline] Nodes should each have a unique correctTimelineId.", this);
            }

            // Settlement
            if (config.requiredFlags == null || config.requiredFlags.Count == 0)
                Debug.LogWarning($"[Timeline] Level '{config.levelId}' has no required flags.", this);
            else
            {
                for (int i = 0; i < config.requiredFlags.Count; i++)
                {
                    string flagId = config.requiredFlags[i];
                    if (string.IsNullOrEmpty(flagId)) continue;
                    if (declaredFlags.Count > 0 && !declaredFlags.Contains(flagId))
                        Debug.LogWarning($"[Timeline] Required flag '{flagId}' is not declared in flagIds.", this);
                    if (FindFlagBinding(flagId) == null)
                        Debug.LogWarning($"[Timeline] Required flag '{flagId}' has no scene FlagBinding.", this);
                }
            }
        }
    }
}
