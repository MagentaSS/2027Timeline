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
    /// This prototype mirrors the "月亮落下之前" HTML: timeline locations own five visual moments,
    /// while a formal run resolves the traveller's five events using timed flags.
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

        [Serializable]
        public class RunEvent
        {
            public string timelineId;
            public bool success;
            public string phrase = string.Empty;
            public string lateHint = string.Empty;

            public bool hasSeed;
            public bool wet;
            public bool hadFire;
            public bool used;
            public bool gave;
            public bool grown;
            public bool opens;
            public bool expires;
            public int heat;
        }

        [Header("References")]
        [SerializeField] private LevelConfig config;
        [Tooltip("Presentation data for this level: cover, rules, scene sprites and display text.")]
        [SerializeField] private LevelPresentation presentation;
        [SerializeField] private TimelinePlayer timelinePlayer;

        [Header("Optional scene presentation")]
        [Tooltip("Shown only during a formal run (and while settled); hidden while inspecting/previewing/editing.")]
        [SerializeField] private GameObject heroObject;

        [Header("Scene flag bindings (flagId -> objects)")]
        [SerializeField] private List<FlagBinding> flagBindings = new List<FlagBinding>();

        [Header("Debug")]
        [SerializeField] private bool debugAutoSolve = false;
        [SerializeField] private bool logFlow = true;

        private const float TimeEpsilon = 0.0001f;

        [Header("View hooks (optional)")]
        public UnityEvent onSuccess = new UnityEvent();
        public UnityEvent onFailure = new UnityEvent();

        // Optional lightweight events for views. Plain C# events, no global bus.
        public event Action<Phase> PhaseChanged;
        public event Action<int> NodeEntered;
        public event Action<string> FlagRaised;
        public event Action<string> FlagRemoved;
        public event Action SelectionChanged;
        public event Action<bool> Settled;

        private readonly List<string> selections = new List<string>();
        // duration < 0 means permanent; duration > 0 is how many more slot actions it can survive.
        private readonly Dictionary<string, int> flagDurations = new Dictionary<string, int>();
        private readonly HashSet<string> flagsRaisedThisAction = new HashSet<string>();
        private readonly List<RunEvent> runEvents = new List<RunEvent>();

        private Phase phase = Phase.Choosing;
        private int selectedSlot = -1;
        private int currentNodeIndex = -1;
        private bool isPreviewing;
        private Coroutine playbackRoutine;
        private Coroutine previewRoutine;
        private bool lastSuccess;
        private bool hasResult;
        private string resultLine = string.Empty;

        private float runTime;
        private bool playbackPaused;
        private float playbackSpeed = 1f;
        private int wind = 2;
        private int runEnteredCount;
        private int runExitedCount;

        public LevelConfig Config { get { return config; } }
        public LevelPresentation Presentation { get { return presentation; } }
        public Phase CurrentPhase { get { return phase; } }
        public string CurrentStage { get; private set; }
        public int SelectedSlot { get { return selectedSlot; } }
        public int CurrentNodeIndex { get { return currentNodeIndex; } }
        public bool IsPreviewing { get { return isPreviewing; } }
        public IReadOnlyList<string> SelectedTimelines { get { return selections; } }
        public IReadOnlyCollection<string> ActiveFlags { get { return flagDurations.Keys; } }
        public bool LastSuccess { get { return lastSuccess; } }
        public bool HasResult { get { return hasResult; } }
        public int CurrentWind { get { return wind; } }
        public float PlaybackSpeed { get { return playbackSpeed; } }
        public bool IsPlaybackPaused { get { return playbackPaused; } }
        public float RunTime { get { return runTime; } }
        public float RunTotalDuration { get { return config != null ? config.RunTotalDuration : 0f; } }
        public float EndingStartTime { get { return config != null && config.nodes != null && config.nodes.Count > 0 ? config.NodeEndTime(config.nodes.Count - 1) : 0f; } }

        public float CurrentNodeProgress
        {
            get
            {
                if (config == null || config.nodes == null || CurrentStage != "Nodes") return 0f;
                if (currentNodeIndex < 0 || currentNodeIndex >= config.nodes.Count) return 0f;
                float start = config.NodeStartTime(currentNodeIndex);
                float end = config.NodeEndTime(currentNodeIndex);
                if (end <= start) return 0f;
                return Mathf.Clamp01((runTime - start) / (end - start));
            }
        }

        public string ResultLine
        {
            get
            {
                if (hasResult) return resultLine;
                if (config != null && phase == Phase.Playing && runTime >= EndingStartTime - TimeEpsilon)
                    return BuildResultLine();
                return resultLine;
            }
        }

        public bool DebugAutoSolve
        {
            get { return debugAutoSolve; }
            set { debugAutoSolve = value; }
        }

        public void SetPresentation(LevelPresentation value)
        {
            presentation = value;
        }

        private void Awake()
        {
            if (timelinePlayer == null) timelinePlayer = GetComponent<TimelinePlayer>();
            InitializeLevelState();
        }

        private void Start()
        {
            ValidateConfig();
            if (presentation == null)
                Debug.LogWarning($"[Timeline] Level '{config?.levelId}' has no LevelPresentation assigned.", this);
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
            playbackPaused = false;
            playbackSpeed = 1f;
            wind = config != null ? Mathf.Clamp(config.initialWind, 1, 2) : 2;
            phase = Phase.Choosing;
            CurrentStage = "Choosing";
            selectedSlot = -1;
            currentNodeIndex = -1;
            runTime = 0f;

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
            playbackPaused = false;
        }

        // ---------------------------------------------------------------------
        // Choosing: inspect, swap, preview, wind
        // ---------------------------------------------------------------------

        /// <summary>Single click: inspect this slot's location at this position's moment.</summary>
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

        /// <summary>Wind is a level-wide rule variant. It can only change while not previewing or running.</summary>
        public void SetWind(int newWind)
        {
            if (config == null || phase == Phase.Playing || isPreviewing) return;
            int clamped = newWind == 1 ? 1 : 2;
            if (wind == clamped) return;

            wind = clamped;
            if (phase == Phase.Settled)
            {
                EnterEditingState();
            }
            else if (selectedSlot >= 0 && selectedSlot < selections.Count)
            {
                StopAllActivity();
                currentNodeIndex = selectedSlot;
                CurrentStage = "Choosing";
                ShowSelectedSlotFrame();
            }
            if (logFlow) Debug.Log($"[Timeline] Wind set to {(wind == 1 ? "风夜（火燃一格）" : "静夜（火燃两格）")}.");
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
                if (timelinePlayer != null && source.tracks != null && source.tracks.Count > 0)
                {
                    float normalizedStart = totalDuration > 0f ? Mathf.Clamp01(elapsed / totalDuration) : 0f;
                    timelinePlayer.PlaySegment(source, normalizedStart);
                }

                float wait = Mathf.Max(0f, node.duration);
                if (wait > 0f) yield return WaitPlayback(wait);
                elapsed += wait;
            }

            isPreviewing = false;
            previewRoutine = null;
            playbackPaused = false;
            CurrentStage = "Choosing";
            currentNodeIndex = selected;
            ShowSelectedSlotFrame();
            if (logFlow) Debug.Log($"[Timeline] Preview finished; back to selected slot {selectedSlot + 1}.");
            SelectionChanged?.Invoke();
        }

        private IEnumerator WaitPlayback(float seconds)
        {
            float remaining = Mathf.Max(0f, seconds);
            while (remaining > 0f)
            {
                if (!playbackPaused && playbackSpeed > 0f)
                    remaining -= Time.deltaTime * playbackSpeed;
                yield return null;
            }
        }

        // ---------------------------------------------------------------------
        // Formal run
        // ---------------------------------------------------------------------

        /// <summary>
        /// Start a fresh formal run: clear this run's flags/items/state, keep the arrangement,
        /// play opening -> five arranged slots -> ending, then settle.
        /// </summary>
        public void ConfirmSelection()
        {
            if (phase == Phase.Playing) return;
            if (config == null || config.nodes == null || config.nodes.Count == 0)
            {
                Debug.LogWarning("[Timeline] LevelConfig has no nodes.", this);
                return;
            }

            if (debugAutoSolve)
            {
                FillDebugArrangement();
                Debug.Log("[Timeline] Debug auto-solve: arrangement set to a known solution.");
            }
            if (!ArrangementIsValid())
            {
                Debug.LogWarning("[Timeline] Arrangement is incomplete or contains an unknown timeline id.", this);
                return;
            }

            BeginRunAt(0f, false);
            if (logFlow) Debug.Log($"[Timeline] Run started. Arrangement: [{string.Join(", ", selections)}], wind={(wind == 1 ? "风夜" : "静夜")}.");
        }

        /// <summary>Jump the formal run to a specific time. Used by the progress scrubber.</summary>
        public void SeekRunTime(float seconds)
        {
            if (config == null || isPreviewing) return;
            if (phase != Phase.Playing && phase != Phase.Settled) return;
            BeginRunAt(seconds, true);
            if (logFlow) Debug.Log($"[Timeline] Run seek -> {runTime:0.##}s; playback paused.");
        }

        private void BeginRunAt(float targetTime, bool paused)
        {
            StopAllActivity();
            if (timelinePlayer != null) timelinePlayer.StopAll(config);
            ClearRunState();

            float total = config.RunTotalDuration;
            runTime = Mathf.Clamp(targetTime, 0f, total);
            playbackPaused = paused;
            phase = Phase.Playing;
            runEnteredCount = 0;
            runExitedCount = 0;

            int count = config.nodes.Count;
            for (int i = 0; i < count; i++)
            {
                float start = config.NodeStartTime(i);
                float end = config.NodeEndTime(i);
                if (runTime + TimeEpsilon >= start)
                {
                    ResolveArrival(i);
                    runEnteredCount = i + 1;
                    if (runTime + TimeEpsilon >= end)
                    {
                        AdvanceFlagTimers(i);
                        runExitedCount = i + 1;
                    }
                    else
                    {
                        break;
                    }
                }
                else
                {
                    break;
                }
            }

            UpdateRunStage();
            if (runTime >= total - TimeEpsilon)
            {
                FinishRun();
                return;
            }

            PhaseChanged?.Invoke(phase);
            SelectionChanged?.Invoke();
            playbackRoutine = StartCoroutine(RunRoutine());
        }

        private IEnumerator RunRoutine()
        {
            while (true)
            {
                UpdateRunStage();
                if (runTime >= config.RunTotalDuration - TimeEpsilon)
                {
                    FinishRun();
                    yield break;
                }

                if (!playbackPaused && playbackSpeed > 0f)
                {
                    float boundary = NextRunBoundary(runTime);
                    float dt = Time.deltaTime * playbackSpeed;
                    if (dt > 0f)
                    {
                        float next = Mathf.Min(runTime + dt, boundary);
                        if (next <= runTime + TimeEpsilon) next = Mathf.Min(boundary, runTime + TimeEpsilon);
                        runTime = next;

                        int count = config.nodes.Count;
                        while (runEnteredCount < count && runTime + TimeEpsilon >= config.NodeStartTime(runEnteredCount))
                        {
                            ResolveArrival(runEnteredCount);
                            runEnteredCount++;
                        }
                        while (runExitedCount < runEnteredCount && runTime + TimeEpsilon >= config.NodeEndTime(runExitedCount))
                        {
                            AdvanceFlagTimers(runExitedCount);
                            runExitedCount++;
                        }
                    }
                }

                yield return null;
            }
        }

        private float NextRunBoundary(float time)
        {
            float next = config.RunTotalDuration;
            if (config.nodes != null)
            {
                for (int i = 0; i < config.nodes.Count; i++)
                {
                    float start = config.NodeStartTime(i);
                    float end = config.NodeEndTime(i);
                    if (start > time + TimeEpsilon) next = Mathf.Min(next, start);
                    if (end > time + TimeEpsilon) next = Mathf.Min(next, end);
                }
            }
            return next;
        }

        private void UpdateRunStage()
        {
            if (config == null || config.nodes == null || config.nodes.Count == 0) return;
            float openingEnd = config.NodeStartTime(0);
            float nodesEnd = config.NodeEndTime(config.nodes.Count - 1);

            if (runTime < openingEnd - TimeEpsilon)
            {
                CurrentStage = "Opening";
                currentNodeIndex = -1;
                return;
            }
            if (runTime < nodesEnd - TimeEpsilon)
            {
                CurrentStage = "Nodes";
                int index = -1;
                for (int i = 0; i < config.nodes.Count; i++)
                {
                    if (runTime + TimeEpsilon >= config.NodeStartTime(i)) index = i;
                    else break;
                }
                currentNodeIndex = index;
                return;
            }
            CurrentStage = "Ending";
            currentNodeIndex = -1;
        }

        private void ResolveArrival(int slot)
        {
            if (config == null || config.nodes == null || slot < 0 || slot >= config.nodes.Count) return;
            string chosen = slot < selections.Count ? (selections[slot] ?? string.Empty) : string.Empty;

            RunEvent ev = new RunEvent();
            ev.timelineId = chosen;
            ev.hasSeed = HasFlag("Seed");
            ev.wet = HasFlag("Well");
            ev.grown = HasFlag("Bloom");
            ev.hadFire = HasFlag("FireTaken");
            ev.heat = Mathf.Max(0, GetFlagRemaining("Fire"));
            runEvents[slot] = ev;
            flagsRaisedThisAction.Clear();

            bool preSeed = ev.hasSeed;
            bool preWell = ev.wet;
            bool preBloom = ev.grown;
            bool preStone = HasFlag("Stone");
            bool preFireTaken = ev.hadFire;
            int preFireRemaining = GetFlagRemaining("Fire");
            LevelPresentation p = presentation;

            switch (chosen)
            {
                case "seed":
                    ev.success = true;
                    ev.phrase = Pick(p != null ? p.seedSuccess : null, "旅人接住了月花的种子。");
                    RaiseFlag("Seed", -1);
                    break;
                case "well":
                    ev.success = preSeed;
                    if (ev.success)
                    {
                        ev.phrase = Pick(p != null ? p.wellSuccess : null, "一滴井水，催出了小小的花苞。");
                        RaiseFlag("Well", -1);
                        RaiseFlag("Bud", 1);
                    }
                    else
                    {
                        ev.phrase = Pick(p != null ? p.wellNoSeed : null, "手中没有种子，井水从指缝间流走。");
                    }
                    break;
                case "stone":
                    ev.success = preBloom;
                    if (ev.success)
                    {
                        ev.phrase = Pick(p != null ? p.stoneSuccess : null, "花香飘进石缝，巨人睁开了眼。");
                        ev.gave = true;
                        RaiseFlag("Stone", -1);
                    }
                    else if (preWell)
                    {
                        ev.phrase = Pick(p != null ? p.stoneBudding : null, "巨人闻了闻，花苞还没有打开。");
                        ev.lateHint = Pick(p != null ? p.stoneLate : null, "走过巨人身边，月花才开了。");
                    }
                    else if (preSeed)
                    {
                        ev.phrase = Pick(p != null ? p.stoneDrySeed : null, "干燥的种子唤不醒巨人。");
                    }
                    else
                    {
                        ev.phrase = Pick(p != null ? p.stoneNoItems : null, "巨人等着一朵月花。");
                    }
                    break;
                case "fire":
                    ev.success = true;
                    ev.phrase = wind == 2
                        ? Pick(p != null ? p.fireSuccessCalm : null, "取到火种。它还能照亮接下来的两格。")
                        : Pick(p != null ? p.fireSuccessWindy : null, "风刮起来了，火种只能再撑一格。");
                    RaiseFlag("FireTaken", -1);
                    RaiseFlag("Fire", config.FireLifetime(wind));
                    break;
                case "gate":
                    ev.success = preFireRemaining > 0;
                    if (ev.success)
                    {
                        ev.phrase = Pick(p != null ? p.gateSuccess : null, "火苗攀上荆棘，门开了。");
                        ev.used = true;
                        RemoveFlag("Fire");
                        RaiseFlag("Gate", -1);
                    }
                    else if (preFireTaken)
                    {
                        ev.phrase = Pick(p != null ? p.gateEmber : null, "旅人举起火把，只剩一缕青烟。");
                    }
                    else
                    {
                        ev.phrase = Pick(p != null ? p.gateNoFire : null, "荆棘挡住了路，旅人手中没有火。");
                    }
                    break;
                default:
                    ev.success = false;
                    ev.phrase = string.Empty;
                    break;
            }

            ev.opens = preWell && !preBloom && !preStone;
            ev.expires = preFireRemaining == 1 && !ev.used;
            if (ev.opens && string.IsNullOrEmpty(ev.lateHint))
                ev.lateHint = Pick(p != null ? p.lateBloom : null, "走完这一格，月花开了。");
            if (ev.expires && string.IsNullOrEmpty(ev.lateHint))
                ev.lateHint = Pick(p != null ? p.lateFireExpire : null, "最后一点火星被风吹散了。");

            currentNodeIndex = slot;
            NodeEntered?.Invoke(slot);
            if (logFlow)
            {
                Debug.Log($"[Timeline] Enter slot {slot + 1}: '{chosen}' -> {(ev.success ? "success" : "miss")}: {ev.phrase}");
            }
        }

        /// <summary>
        /// Every flag duration counts the future slot actions it can survive.
        /// A flag raised in this action is skipped now, then loses 1 at the end of each following action.
        /// </summary>
        private void AdvanceFlagTimers(int slot)
        {
            List<string> keys = new List<string>(flagDurations.Keys);
            List<string> expired = new List<string>();
            for (int i = 0; i < keys.Count; i++)
            {
                string id = keys[i];
                int remaining;
                if (!flagDurations.TryGetValue(id, out remaining) || remaining <= 0) continue;
                if (flagsRaisedThisAction.Contains(id)) continue;

                remaining--;
                flagDurations[id] = remaining;
                if (remaining <= 0) expired.Add(id);
            }

            for (int i = 0; i < expired.Count; i++)
            {
                string id = expired[i];
                RemoveFlag(id);
                if (logFlow) Debug.Log($"[Timeline] Flag '{id}' expired after slot {slot + 1}.");
                if (config != null && config.flagExpiryRules != null)
                {
                    for (int r = 0; r < config.flagExpiryRules.Count; r++)
                    {
                        FlagExpiryRule rule = config.flagExpiryRules[r];
                        if (rule == null || rule.flagId != id || rule.flagsToRaiseOnExpire == null) continue;
                        for (int f = 0; f < rule.flagsToRaiseOnExpire.Count; f++)
                            RaiseFlag(rule.flagsToRaiseOnExpire[f], -1);
                    }
                }
            }
        }

        private void FinishRun()
        {
            runTime = config.RunTotalDuration;
            UpdateRunStage();
            lastSuccess = IsSuccess();
            hasResult = true;
            resultLine = BuildResultLine();
            phase = Phase.Settled;
            CurrentStage = "Settled";
            currentNodeIndex = -1;
            playbackPaused = true;
            playbackRoutine = null;

            if (logFlow)
            {
                List<string> sortedFlags = new List<string>(flagDurations.Keys);
                sortedFlags.Sort();
                Debug.Log($"[Timeline] Settled: {(lastSuccess ? "SUCCESS" : "FAILURE")}. Result: {resultLine} Flags this run: [{string.Join(", ", sortedFlags)}]");
            }

            PhaseChanged?.Invoke(phase);
            Settled?.Invoke(lastSuccess);
            SelectionChanged?.Invoke();
            if (lastSuccess) onSuccess?.Invoke();
            else onFailure?.Invoke();
        }

        public void TogglePause()
        {
            if (!isPreviewing && phase != Phase.Playing) return;
            playbackPaused = !playbackPaused;
        }

        public void SetPlaybackSpeed(float speed)
        {
            if (!isPreviewing && phase != Phase.Playing) return;
            playbackSpeed = speed >= 1.5f ? 2f : 1f;
        }

        /// <summary>Check the settlement rule: every required flag must still exist in this run.</summary>
        public bool IsSuccess()
        {
            if (config == null || config.requiredFlags == null) return false;
            for (int i = 0; i < config.requiredFlags.Count; i++)
            {
                string flagId = config.requiredFlags[i];
                if (string.IsNullOrEmpty(flagId)) continue;
                if (!HasFlag(flagId)) return false;
            }
            return true;
        }

        private string BuildResultLine()
        {
            LevelPresentation p = presentation;
            if (IsSuccess()) return Pick(p != null ? p.resultSuccess : null, "石桥托住了最后一束月光。旅人到家了。");
            if (!HasFlag("Well")) return Pick(p != null ? p.resultNoWell : null, "种子没喝到井水，巨人还在沉睡。");
            if (!HasFlag("Stone") && !HasFlag("Gate"))
                return Pick(p != null ? p.resultNoStoneOrGate : null, "巨人还在沉睡，门上的荆棘也还在。");
            if (!HasFlag("Stone"))
            {
                int watered = FindSelectionIndex("well");
                int stone = FindSelectionIndex("stone");
                return watered < stone
                    ? Pick(p != null ? p.resultFlowerLate : null, "花开晚了。门已开，石桥仍在水下。")
                    : Pick(p != null ? p.resultNeverWatered : null, "旅人见到巨人时，还没浇过花。");
            }
            int lit = FindSelectionIndex("fire");
            int gate = FindSelectionIndex("gate");
            return lit < gate
                ? Pick(p != null ? p.resultFireExpired : null, "桥已升起，火却在抵达门前熄灭了。")
                : Pick(p != null ? p.resultNoFireBeforeGate : null, "桥已升起，旅人经过门时还没取火。");
        }

        private static string Pick(string value, string fallback)
        {
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        private int FindSelectionIndex(string timelineId)
        {
            for (int i = 0; i < selections.Count; i++)
                if (selections[i] == timelineId) return i;
            return -1;
        }

        /// <summary>
        /// Stop the run/preview and go back to editing.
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
            playbackPaused = false;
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

        /// <summary>Start the level over from the cover: initial order, calm wind and normal speed.</summary>
        public void NewGame()
        {
            InitializeLevelState();
            PhaseChanged?.Invoke(phase);
            SelectionChanged?.Invoke();
        }

        private void ClearRunState()
        {
            flagDurations.Clear();
            flagsRaisedThisAction.Clear();
            runEvents.Clear();
            if (config != null && config.nodes != null)
            {
                for (int i = 0; i < config.nodes.Count; i++) runEvents.Add(null);
            }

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
            resultLine = string.Empty;
            runTime = 0f;
            runEnteredCount = 0;
            runExitedCount = 0;
            if (heroObject != null) heroObject.SetActive(false);
        }

        private void RaiseFlag(string flagId, int duration)
        {
            if (string.IsNullOrEmpty(flagId)) return;
            int stored = duration <= 0 ? -1 : duration;

            if (flagDurations.TryGetValue(flagId, out int existing))
            {
                flagDurations[flagId] = existing < 0 || stored < 0 ? -1 : Mathf.Max(existing, stored);
                flagsRaisedThisAction.Add(flagId);
                return;
            }

            flagDurations.Add(flagId, stored);
            flagsRaisedThisAction.Add(flagId);

            FlagBinding binding = FindFlagBinding(flagId);
            if (binding == null)
            {
                // 新故事的状态主要由 UI（月花/火种/石桥/荆棘门）展示；场景绑定是可选的。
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
                Debug.Log($"[Timeline] Flag raised: '{flagId}' (duration {(stored < 0 ? "permanent" : stored.ToString())}).");
            FlagRaised?.Invoke(flagId);
        }

        private void RemoveFlag(string flagId)
        {
            if (string.IsNullOrEmpty(flagId)) return;
            if (!flagDurations.Remove(flagId)) return;
            flagsRaisedThisAction.Remove(flagId);
            FlagBinding binding = FindFlagBinding(flagId);
            if (binding != null && binding.targets != null)
            {
                for (int t = 0; t < binding.targets.Count; t++)
                {
                    GameObject target = binding.targets[t];
                    if (target != null) target.SetActive(false);
                }
            }
            FlagRemoved?.Invoke(flagId);
        }

        private IEnumerator RevealFlagTargetsAfter(FlagBinding binding, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (binding != null && !string.IsNullOrEmpty(binding.flagId) && HasFlag(binding.flagId))
                ActivateFlagTargets(binding);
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

        public bool HasFlag(string flagId)
        {
            return !string.IsNullOrEmpty(flagId) && flagDurations.ContainsKey(flagId);
        }

        /// <summary>Returns -1 for permanent, 0 when absent, otherwise remaining future actions.</summary>
        public int GetFlagRemaining(string flagId)
        {
            if (string.IsNullOrEmpty(flagId)) return 0;
            int remaining;
            if (!flagDurations.TryGetValue(flagId, out remaining)) return 0;
            return remaining < 0 ? -1 : remaining;
        }

        public RunEvent GetRunEvent(int slot)
        {
            if (slot < 0 || slot >= runEvents.Count) return null;
            return runEvents[slot];
        }

        // ---------------------------------------------------------------------
        // Helpers / debug
        // ---------------------------------------------------------------------

        public string GetSelection(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= selections.Count) return string.Empty;
            return selections[slotIndex] ?? string.Empty;
        }

        /// <summary>Debug helper: set the arrangement to a known winning order for the current wind.</summary>
        public void DebugFillCorrectSelections()
        {
            if (phase != Phase.Choosing || config == null || config.nodes == null) return;
            StopAllActivity();
            FillDebugArrangement();
            CurrentStage = "Choosing";
            if (selectedSlot >= 0 && selectedSlot < selections.Count)
            {
                currentNodeIndex = selectedSlot;
                ShowSelectedSlotFrame();
            }
            Debug.Log("[Timeline] Debug auto-fill: arrangement set to a known solution.");
            SelectionChanged?.Invoke();
        }

        private void FillDebugArrangement()
        {
            if (config == null || config.nodes == null || config.nodes.Count != 5) return;
            string[] solution = wind == 1
                ? new[] { "seed", "well", "fire", "gate", "stone" }
                : new[] { "seed", "well", "fire", "stone", "gate" };
            for (int i = 0; i < solution.Length; i++)
            {
                if (FindTimeline(solution[i]) == null) return;
            }
            selections.Clear();
            selections.AddRange(solution);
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
            if (config == null || config.nodes == null || selectedSlot < 0 || selectedSlot >= selections.Count) return;
            if (timelinePlayer == null) return;
            TimelineConfig timeline = FindTimeline(selections[selectedSlot]);
            if (timeline == null || timeline.tracks == null || timeline.tracks.Count == 0) return;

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

            if (config.nodes != null)
            {
                for (int i = 0; i < config.nodes.Count; i++)
                {
                    NodeConfig node = config.nodes[i];
                    if (node == null) continue;
                    if (node.duration <= 0f)
                        Debug.LogWarning($"[Timeline] Slot {i + 1} duration must be positive.", this);
                }
            }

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
                }
            }

            if (config.flagExpiryRules != null)
            {
                for (int i = 0; i < config.flagExpiryRules.Count; i++)
                {
                    FlagExpiryRule rule = config.flagExpiryRules[i];
                    if (rule == null) continue;
                    if (declaredFlags.Count > 0 && !declaredFlags.Contains(rule.flagId))
                        Debug.LogWarning($"[Timeline] Expiry rule references undeclared flag '{rule.flagId}'.", this);
                    if (rule.flagsToRaiseOnExpire != null)
                    {
                        for (int f = 0; f < rule.flagsToRaiseOnExpire.Count; f++)
                        {
                            string id = rule.flagsToRaiseOnExpire[f];
                            if (declaredFlags.Count > 0 && !declaredFlags.Contains(id))
                                Debug.LogWarning($"[Timeline] Expiry rule raises undeclared flag '{id}'.", this);
                        }
                    }
                }
            }
        }
    }
}
