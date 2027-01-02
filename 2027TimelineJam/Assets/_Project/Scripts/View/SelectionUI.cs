using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>
    /// 可复用玩法 HUD。界面元素全部来自 GameHudPanel Prefab 的序列化引用；
    /// 关卡差异通过 LevelConfig（规则）和 LevelPresentation（封面/场景图/文案）注入。
    /// </summary>
    public class SelectionUI : MonoBehaviour
    {
        [Header("控制器与展示数据")]
        [SerializeField] private LevelController m_controller;
        [SerializeField] private LevelPresentation m_presentation;
        [SerializeField] private StagePanelView m_stagePanel;
        [SerializeField] private AmbientBackdropView m_backdrop;
        [SerializeField] private TMP_Text m_titleText;
        [SerializeField] private TMP_Text m_routeStartLabel;
        [SerializeField] private TMP_Text m_routeEndLabel;

        [Header("时间线")]
        [SerializeField] private List<SlotCardView> m_cards = new List<SlotCardView>();
        [SerializeField] private List<TMP_Text> m_ageTexts = new List<TMP_Text>();
        [SerializeField] private Button m_runButton;
        [SerializeField] private TMP_Text m_runLabel;
        [SerializeField] private Button m_fromStartButton;
        [SerializeField] private Button m_continueButton;
        [SerializeField] private Button m_transportButton;
        [SerializeField] private TMP_Text m_transportLabel;

        [Header("风力 / 播放")]
        [SerializeField] private Button m_windButton;
        [SerializeField] private TMP_Text m_windLabel;
        [SerializeField] private Button m_speedButton;
        [SerializeField] private TMP_Text m_speedLabel;
        [SerializeField] private Button m_pauseButton;
        [SerializeField] private TMP_Text m_pauseLabel;
        [SerializeField] private GameObject m_playbackGroup;
        [SerializeField] private ProgressBarView m_progressBar;
        [SerializeField] private TMP_Text m_timeLabel;

        [Header("工具栏与状态")]
        [SerializeField] private GameObject m_lookGroup;
        [SerializeField] private GameObject m_transportGroup;
        [SerializeField] private TMP_Text m_hint;
        [SerializeField] private TMP_Text m_intentText;
        [SerializeField] private TMP_Text m_budText;
        [SerializeField] private TMP_Text m_emberText;

        [Header("菜单按钮")]
        [SerializeField] private Button m_menuGuideButton;
        [SerializeField] private Button m_menuCoverButton;

        [Header("拖拽幽灵")]
        [SerializeField] private GameObject m_ghostRoot;
        [SerializeField] private RectTransform m_ghostRect;
        [SerializeField] private Image m_ghostImage;
        [SerializeField] private Image m_ghostIcon;
        [SerializeField] private TMP_Text m_ghostLabel;

        public event Action GuideRequested;
        public event Action CoverRequested;

        private static readonly string[] FallbackAgeLabels = { "第 1 格", "第 2 格", "第 3 格", "第 4 格", "第 5 格" };

        private static readonly Color Back = Hex("#fcf8ed");
        private static readonly Color Ink = Hex("#203f45");
        private static readonly Color InkSub = Hex("#435c61");
        private static readonly Color Gold = Hex("#864f20");
        private static readonly Color Leaf = Hex("#116459");
        private static readonly Color Fruit = Hex("#f4ce84");
        private static readonly Color Line = Hex("#ccc5af");
        // 面板底色去掉后，直接放在场景背景上的文字改用浅色；原有米黄底卡片/按钮仍用深色 Ink。
        private static readonly Color BackdropInk = Hex("#fcf8ed");
        private static readonly Color BackdropMuted = Hex("#e6dcc6");
        private static readonly Color BackdropGold = Hex("#f4ce84");
        private static readonly Color BackdropLeaf = Hex("#a9dcc4");
        private static readonly Color DisabledButtonBg = new Color(0.78f, 0.76f, 0.7f, 0.5f);

        private static readonly Color[] IconPalette =
        {
            Hex("#7fb58f"), Hex("#85c6d9"), Hex("#9aabb0"), Hex("#ef9449"), Hex("#b4a15f")
        };

        private Canvas m_canvas;
        private Camera m_eventCamera;
        private bool m_autoSelectedInitialSlot;
        private int m_draggingSlot = -1;
        private int m_hoverSlot = -1;
        private RectTransform m_trackRow;
        private HorizontalLayoutGroup m_trackLayout;
        private Vector2[] m_restPositions;
        private Rect[] m_slotCanvasRects;
        private Vector2[] m_cardVelocities;
        private bool m_dragLayoutActive;
        private const float CardMotionSmoothTime = 0.12f;

        private void Awake()
        {
            if (m_controller == null) m_controller = GetComponentInParent<LevelController>();
            if (m_controller == null) m_controller = FindObjectOfType<LevelController>();
            if (m_presentation == null && m_controller != null) m_presentation = m_controller.Presentation;
            Bind(m_controller, m_presentation);
            m_canvas = GetComponentInParent<Canvas>();
            if (m_canvas != null)
            {
                m_eventCamera = m_canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : (m_canvas.worldCamera != null ? m_canvas.worldCamera : Camera.main);
            }
            if (m_ghostRoot != null) m_ghostRoot.SetActive(false);
            WireButtons();
        }

        public void Bind(LevelController controller, LevelPresentation presentation)
        {
            m_controller = controller;
            m_presentation = presentation;
            if (m_stagePanel != null) m_stagePanel.Bind(presentation);
            if (m_backdrop != null) m_backdrop.Bind(presentation);
            if (m_titleText != null && presentation != null) m_titleText.text = presentation.hudTitle ?? string.Empty;
            if (m_routeStartLabel != null && presentation != null) m_routeStartLabel.text = presentation.routeStartLabel ?? string.Empty;
            if (m_routeEndLabel != null && presentation != null) m_routeEndLabel.text = presentation.routeEndLabel ?? string.Empty;
            if (m_intentText != null && presentation != null) m_intentText.text = presentation.intentText ?? string.Empty;
        }

        public void Show()
        {
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void PrepareForNewGame()
        {
            m_autoSelectedInitialSlot = false;
        }

        private void WireButtons()
        {
            if (m_runButton != null) m_runButton.onClick.AddListener(OnRunButtonClicked);
            if (m_fromStartButton != null) m_fromStartButton.onClick.AddListener(OnFromStartPreviewClicked);
            if (m_continueButton != null) m_continueButton.onClick.AddListener(OnContinuePreviewClicked);
            if (m_transportButton != null) m_transportButton.onClick.AddListener(OnReturnClicked);
            if (m_windButton != null) m_windButton.onClick.AddListener(OnWindClicked);
            if (m_speedButton != null) m_speedButton.onClick.AddListener(OnSpeedClicked);
            if (m_pauseButton != null) m_pauseButton.onClick.AddListener(OnPauseClicked);
            if (m_menuGuideButton != null) m_menuGuideButton.onClick.AddListener(() => GuideRequested?.Invoke());
            if (m_menuCoverButton != null) m_menuCoverButton.onClick.AddListener(() => CoverRequested?.Invoke());
            if (m_progressBar != null) m_progressBar.ValueChanged += OnProgressChanged;
        }

        private void Update()
        {
            if (m_controller == null) return;
            if (m_presentation == null)
            {
                m_presentation = m_controller.Presentation;
                if (m_stagePanel != null) m_stagePanel.Bind(m_presentation);
                if (m_backdrop != null) m_backdrop.Bind(m_presentation);
            }
            LevelConfig config = m_controller.Config;
            if (config == null || config.nodes == null) return;

            if (!m_autoSelectedInitialSlot && config.nodes.Count > 0
                && m_controller.CurrentPhase == LevelController.Phase.Choosing && m_controller.SelectedSlot < 0)
            {
                m_autoSelectedInitialSlot = true;
                m_controller.SelectSlot(Mathf.Clamp(2, 0, config.nodes.Count - 1));
            }

            RefreshView(config);
            UpdateCardMotion();
        }

        private void OnDisable()
        {
            if (m_ghostRoot != null) m_ghostRoot.SetActive(false);
            m_draggingSlot = -1;
            m_hoverSlot = -1;
            if (m_dragLayoutActive) FinishCardMotionImmediately();
        }

        private void RefreshView(LevelConfig config)
        {
            LevelPresentation p = m_presentation;
            LevelController.Phase phase = m_controller.CurrentPhase;
            bool choosing = phase == LevelController.Phase.Choosing;
            bool previewing = m_controller.IsPreviewing;
            bool editing = choosing && !previewing;
            bool underway = phase == LevelController.Phase.Playing;
            bool ended = phase == LevelController.Phase.Settled;
            int count = config.nodes != null ? config.nodes.Count : 0;

            int activeSlot = -1;
            if (choosing) activeSlot = previewing ? m_controller.CurrentNodeIndex : m_controller.SelectedSlot;
            else if (underway) activeSlot = m_controller.CurrentNodeIndex;

            for (int i = 0; i < m_cards.Count && i < count; i++)
            {
                string id = m_controller.GetSelection(i);
                string label = TimelineLabel(config, id);
                Color iconColor = TimelineColor(config, id);
                LevelTimelinePresentation timelinePresentation = p != null ? p.FindTimeline(id) : null;
                Color bg = Back;
                Color fg = Ink;
                Color border = Line;
                float width = 1.6f;

                if (activeSlot == i)
                {
                    bg = Blend(Back, Leaf, 0.1f);
                    fg = Leaf;
                    border = Leaf;
                    width = 3f;
                }
                if (m_draggingSlot >= 0 && m_hoverSlot == i && i != m_draggingSlot)
                {
                    bg = Blend(Back, Fruit, 0.4f);
                    border = Gold;
                    width = 2.4f;
                }
                if (m_draggingSlot == i) bg = new Color(bg.r, bg.g, bg.b, 0.55f);
                m_cards[i].SetStyle(label, bg, fg, border, width, iconColor,
                    timelinePresentation != null ? timelinePresentation.icon : null);
            }

            for (int i = 0; i < m_ageTexts.Count; i++)
            {
                m_ageTexts[i].text = SlotLabel(p, i);
                m_ageTexts[i].color = activeSlot == i ? BackdropInk : BackdropGold;
            }

            if (m_runLabel != null)
                m_runLabel.text = underway ? "停止运行" : ended ? "再运行一次" : "运行时间轴";

            if (m_lookGroup != null) m_lookGroup.SetActive(editing);
            if (m_transportGroup != null) m_transportGroup.SetActive(!editing);
            if (m_transportLabel != null && !editing)
                m_transportLabel.text = previewing ? "停止预览" : "返回排列";

            if (m_speedButton != null && m_speedLabel != null)
            {
                m_speedButton.gameObject.SetActive(!ended);
                m_speedLabel.text = Mathf.RoundToInt(m_controller.PlaybackSpeed) + "x";
            }
            if (m_pauseButton != null && m_pauseLabel != null)
            {
                m_pauseButton.gameObject.SetActive(!ended);
                m_pauseLabel.text = m_controller.IsPlaybackPaused ? "继续" : "暂停";
            }
            if (m_playbackGroup != null) m_playbackGroup.SetActive(underway || ended);
            if (m_progressBar != null)
            {
                float total = m_controller.RunTotalDuration;
                float progress = total > 0f ? Mathf.Clamp01(m_controller.RunTime / total) : 0f;
                m_progressBar.SetValueWithoutNotify(progress);
            }
            if (m_timeLabel != null) m_timeLabel.text = m_controller.RunTime.ToString("0.0") + " 秒";

            bool canToggleWind = !underway && !previewing;
            if (m_windButton != null) m_windButton.interactable = canToggleWind;
            if (m_windLabel != null)
            {
                string windName = m_controller.CurrentWind == 1
                    ? T(p != null ? p.windyWindName : null, "风夜")
                    : T(p != null ? p.calmWindName : null, "静夜");
                string windHint = m_controller.CurrentWind == 1
                    ? T(p != null ? p.windyWindHint : null, "火燃一格")
                    : T(p != null ? p.calmWindHint : null, "火燃两格");
                m_windLabel.text = "风力：" + windName + " · " + windHint;
                m_windLabel.alpha = canToggleWind ? 1f : 0.55f;
            }
            if (m_intentText != null && p != null) m_intentText.text = p.intentText ?? string.Empty;

            bool canPreview = choosing && m_controller.SelectedSlot >= 0;
            if (m_fromStartButton != null)
            {
                m_fromStartButton.interactable = canPreview;
                if (m_fromStartButton.image != null)
                    m_fromStartButton.image.color = canPreview ? Back : DisabledButtonBg;
            }
            if (m_continueButton != null)
            {
                m_continueButton.interactable = canPreview;
                if (m_continueButton.image != null)
                    m_continueButton.image.color = canPreview ? Back : DisabledButtonBg;
            }

            if (m_stagePanel != null)
            {
                m_stagePanel.SetModeText(BuildModeText(config, underway, ended));
                m_stagePanel.SetReadout(BuildReadoutText(config, previewing, underway, ended));
            }
            if (m_hint != null) m_hint.text = BuildHintText(p, previewing, underway, ended);
            UpdateAltTexts(config, p, choosing, previewing, underway, ended);
            UpdateStageImage(config, p, choosing, previewing, underway, ended);
        }

        private string BuildModeText(LevelConfig config, bool underway, bool ended)
        {
            LevelPresentation p = m_presentation;
            int count = config.nodes != null ? config.nodes.Count : 0;
            string observe = T(p != null ? p.observeLabel : null, "观察");
            string separator = T(p != null ? p.separator : null, " · ");
            if (count == 0) return observe;

            if (underway)
            {
                if (m_controller.CurrentStage == "Opening")
                    return T(p != null ? p.openingBadge : null, "月升 · 出发");
                if (m_controller.CurrentStage == "Ending")
                {
                    float endingElapsed = m_controller.RunTime - m_controller.EndingStartTime;
                    if (endingElapsed < 0.87f) return T(p != null ? p.endingBadge : null, "月落 · 归途");
                    return m_controller.IsSuccess()
                        ? T(p != null ? p.successBadge : null, "渡过山谷")
                        : T(p != null ? p.failureBadge : null, "未能渡过");
                }
                int i = m_controller.CurrentNodeIndex;
                if (i >= 0 && i < count)
                    return SlotLabel(p, i) + separator + TimelineLabel(config, m_controller.GetSelection(i));
                return T(p != null ? p.openingBadge : null, "月升 · 出发");
            }
            if (ended)
                return m_controller.LastSuccess
                    ? T(p != null ? p.successBadge : null, "渡过山谷")
                    : T(p != null ? p.failureBadge : null, "未能渡过");

            int slot = m_controller.IsPreviewing ? m_controller.CurrentNodeIndex : m_controller.SelectedSlot;
            if (slot < 0) slot = 0;
            slot = Mathf.Clamp(slot, 0, count - 1);
            int focus = Mathf.Clamp(m_controller.SelectedSlot, 0, count - 1);
            return observe + separator + TimelineLabel(config, m_controller.GetSelection(focus)) + separator + SlotLabel(p, slot);
        }

        private string BuildReadoutText(LevelConfig config, bool previewing, bool underway, bool ended)
        {
            LevelPresentation p = m_presentation;
            int count = config.nodes != null ? config.nodes.Count : 0;
            if (count == 0) return string.Empty;
            if (underway)
            {
                if (m_controller.CurrentStage == "Opening")
                    return T(p != null ? p.openingLine : null, string.Empty);
                if (m_controller.CurrentStage == "Ending")
                {
                    float endingElapsed = m_controller.RunTime - m_controller.EndingStartTime;
                    return endingElapsed < 0.76f
                        ? T(p != null ? p.endingLine : null, string.Empty)
                        : m_controller.ResultLine;
                }
                int i = Mathf.Clamp(m_controller.CurrentNodeIndex, 0, count - 1);
                LevelController.RunEvent runEvent = m_controller.GetRunEvent(i);
                if (runEvent == null) return string.Empty;
                float u = m_controller.CurrentNodeProgress;
                if (u > 0.6f && !string.IsNullOrEmpty(runEvent.lateHint)) return runEvent.lateHint;
                if (u < 0.32f) return ArrivalLine(p, runEvent.timelineId);
                return runEvent.phrase;
            }
            if (ended) return m_controller.ResultLine;

            int slot = previewing ? m_controller.CurrentNodeIndex : m_controller.SelectedSlot;
            if (slot < 0) slot = 0;
            slot = Mathf.Clamp(slot, 0, count - 1);
            int focus = Mathf.Clamp(m_controller.SelectedSlot, 0, count - 1);
            return InspectLine(p, m_controller.GetSelection(focus), slot);
        }

        private string BuildHintText(LevelPresentation p, bool previewing, bool underway, bool ended)
        {
            if (underway) return T(p != null ? p.hintRun : null, "拖动进度条回看旅程");
            if (previewing) return T(p != null ? p.hintPreview : null, "单独观察 · 旅人不在场");
            if (ended)
            {
                if (!m_controller.LastSuccess) return T(p != null ? p.hintRetry : null, "拖动换位 · 再走一次");
                return m_controller.CurrentWind == 2
                    ? T(p != null ? p.hintSuccessCalm : null, "试试风夜，火只能再燃一格")
                    : T(p != null ? p.hintSuccessWindy : null, "风夜归途 · 已通关");
            }
            return T(p != null ? p.hintEdit : null, "拖动看变化 · 松手换位");
        }

        private void UpdateAltTexts(LevelConfig config, LevelPresentation p, bool choosing, bool previewing, bool underway, bool ended)
        {
            if (m_budText == null || m_emberText == null) return;
            string flowerLabel = T(p != null ? p.flowerLabel : null, "月花");
            string fireLabel = T(p != null ? p.fireLabel : null, "火种");
            string bridgeLabel = T(p != null ? p.bridgeLabel : null, "石桥");
            string gateLabel = T(p != null ? p.gateLabel : null, "荆棘门");

            if (choosing || previewing)
            {
                string fireHint = m_controller.CurrentWind == 1
                    ? T(p != null ? p.fireInspectHintWindy : null, "取火后能走一格")
                    : T(p != null ? p.fireInspectHintCalm : null, "取火后能走两格");
                m_budText.text = "<color=#a9dcc4><b>" + flowerLabel + "</b></color>  "
                    + T(p != null ? p.flowerInspectHint : null, "浇水后再过一格开放");
                m_emberText.text = "<color=#f4ce84><b>" + fireLabel + "</b></color>  " + fireHint;
                return;
            }

            if (ended || m_controller.CurrentStage == "Ending")
            {
                m_budText.text = "<color=#a9dcc4><b>" + bridgeLabel + "</b></color>  "
                    + (m_controller.HasFlag("Stone")
                        ? T(p != null ? p.bridgeAwake : null, "巨人已醒")
                        : T(p != null ? p.bridgeAsleep : null, "巨人沉睡"));
                m_emberText.text = "<color=#f4ce84><b>" + gateLabel + "</b></color>  "
                    + (m_controller.HasFlag("Gate")
                        ? T(p != null ? p.gateOpen : null, "门已打开")
                        : T(p != null ? p.gateClosed : null, "门仍紧闭"));
                return;
            }

            if (m_controller.CurrentStage == "Opening")
            {
                string none = T(p != null ? p.flowerStatusNone : null, "尚未取得");
                m_budText.text = "<color=#a9dcc4><b>" + flowerLabel + "</b></color>  " + none;
                m_emberText.text = "<color=#f4ce84><b>" + fireLabel + "</b></color>  " + none;
                return;
            }

            string flower;
            if (m_controller.HasFlag("Stone")) flower = T(p != null ? p.flowerStatusGiven : null, "已赠给巨人");
            else if (!m_controller.HasFlag("Seed")) flower = T(p != null ? p.flowerStatusNone : null, "尚未取得");
            else if (m_controller.HasFlag("Bloom")) flower = T(p != null ? p.flowerStatusBloom : null, "盛开");
            else if (m_controller.HasFlag("Bud"))
            {
                LevelController.RunEvent ev = m_controller.GetRunEvent(m_controller.CurrentNodeIndex);
                flower = ev != null && ev.opens && m_controller.CurrentNodeProgress > 0.6f
                    ? T(p != null ? p.flowerStatusOpening : null, "正在绽开")
                    : T(p != null ? p.flowerStatusBud : null, "含苞");
            }
            else if (m_controller.HasFlag("Well")) flower = T(p != null ? p.flowerStatusBud : null, "含苞");
            else flower = T(p != null ? p.flowerStatusSeed : null, "种子");

            string fire;
            if (m_controller.HasFlag("Gate"))
            {
                fire = T(p != null ? p.fireStatusUsed : null, "已烧开门");
            }
            else
            {
                int remaining = m_controller.GetFlagRemaining("Fire");
                int node = m_controller.CurrentNodeIndex;
                string currentId = node >= 0 && config.nodes != null && node < config.nodes.Count
                    ? m_controller.GetSelection(node)
                    : string.Empty;
                if (remaining > 0)
                {
                    if (currentId == "fire")
                    {
                        fire = m_controller.CurrentWind == 1
                            ? T(p != null ? p.fireStatusAtAltarWindy : null, "还能走 一 格")
                            : T(p != null ? p.fireStatusAtAltarCalm : null, "还能走 两 格");
                    }
                    else if (remaining == 1)
                    {
                        fire = T(p != null ? p.fireStatusLast : null, "最后一格");
                    }
                    else
                    {
                        fire = T(p != null ? p.fireStatusRemainingPrefix : null, "剩 ") + remaining
                            + T(p != null ? p.fireStatusRemainingSuffix : null, " 格");
                    }
                }
                else
                {
                    fire = m_controller.HasFlag("FireTaken")
                        ? T(p != null ? p.fireStatusExtinguished : null, "熄灭")
                        : T(p != null ? p.fireStatusNone : null, "尚未取得");
                }
            }

            m_budText.text = "<color=#a9dcc4><b>" + flowerLabel + "</b></color>  " + flower;
            m_emberText.text = "<color=#f4ce84><b>" + fireLabel + "</b></color>  " + fire;
        }

        private void UpdateStageImage(LevelConfig config, LevelPresentation p, bool choosing, bool previewing, bool underway, bool ended)
        {
            if (m_stagePanel == null || p == null) return;

            if (ended)
            {
                m_stagePanel.ShowSprite(m_controller.LastSuccess ? p.endingWinSprite : p.endingFailSprite);
                return;
            }
            if (underway)
            {
                if (m_controller.CurrentStage == "Opening")
                {
                    m_stagePanel.ShowSprite(p.openingSprite);
                    return;
                }
                if (m_controller.CurrentStage == "Ending")
                {
                    m_stagePanel.ShowSprite(m_controller.IsSuccess() ? p.endingWinSprite : p.endingFailSprite);
                    return;
                }
                int i = m_controller.CurrentNodeIndex;
                if (i < 0 || i >= config.nodes.Count) return;
                m_stagePanel.ShowStage(m_controller.GetSelection(i), i, m_controller.CurrentWind);
                return;
            }
            if (choosing)
            {
                int slot = previewing ? m_controller.CurrentNodeIndex : m_controller.SelectedSlot;
                int count = config.nodes != null ? config.nodes.Count : 0;
                if (slot < 0 || slot >= count) return;
                int focus = Mathf.Clamp(m_controller.SelectedSlot, 0, count - 1);
                m_stagePanel.ShowStage(m_controller.GetSelection(focus), slot, m_controller.CurrentWind);
            }
        }

        // -----------------------------------------------------------------
        // SlotCardView 转发过来的点击 / 拖拽
        // -----------------------------------------------------------------

        public void HandleCardClick(int slotIndex)
        {
            if (m_draggingSlot >= 0) return;
            if (m_controller != null && m_controller.CurrentPhase == LevelController.Phase.Choosing)
                m_controller.SelectSlot(slotIndex);
        }

        public void HandleDragStart(int slotIndex, PointerEventData eventData)
        {
            if (m_controller == null || m_controller.CurrentPhase != LevelController.Phase.Choosing) return;
            if (m_draggingSlot >= 0) return;
            if (m_dragLayoutActive) FinishCardMotionImmediately();

            EnsureTrackReferences();
            if (m_trackRow == null) return;

            // 布局系统只在拖动时暂停；先记录每格静止位置和屏幕矩形，之后卡片用自己的 RectTransform 做动画。
            if (m_trackLayout != null) m_trackLayout.enabled = true;
            LayoutRebuilder.ForceRebuildLayoutImmediate(m_trackRow);
            CaptureDragSlots();
            if (m_trackLayout != null) m_trackLayout.enabled = false;
            m_dragLayoutActive = true;

            m_draggingSlot = slotIndex;
            m_hoverSlot = -1;
            m_controller.SelectSlot(slotIndex);
            if (slotIndex >= 0 && slotIndex < m_cards.Count && m_cards[slotIndex] != null)
                m_cards[slotIndex].RectTransform.localScale = Vector3.zero;
            ShowGhost(slotIndex);
            UpdateGhostPosition(eventData.position);
        }

        public void HandleDrag(int slotIndex, PointerEventData eventData)
        {
            if (m_draggingSlot < 0 || m_controller == null
                || m_controller.CurrentPhase != LevelController.Phase.Choosing) return;
            UpdateGhostPosition(eventData.position);
            int hover = SlotAtScreen(eventData.position);
            if (hover >= 0 && hover != m_draggingSlot) SwapDuringDrag(hover);
        }

        public void HandleDragEnd(int slotIndex, PointerEventData eventData)
        {
            if (m_draggingSlot < 0) return;
            int hole = m_draggingSlot;
            Vector2 ghostCanvas = m_ghostRect != null ? m_ghostRect.anchoredPosition : Vector2.zero;
            Vector2 restCanvas = m_slotCanvasRects != null && hole < m_slotCanvasRects.Length
                ? m_slotCanvasRects[hole].center
                : Vector2.zero;
            HideGhost();

            if (hole >= 0 && hole < m_cards.Count && m_cards[hole] != null
                && m_restPositions != null && hole < m_restPositions.Length)
            {
                RectTransform holeRect = m_cards[hole].RectTransform;
                holeRect.anchoredPosition = m_restPositions[hole] + (ghostCanvas - restCanvas);
                holeRect.localScale = Vector3.one;
                if (m_cardVelocities != null && hole < m_cardVelocities.Length)
                    m_cardVelocities[hole] = Vector2.zero;
            }

            m_draggingSlot = -1;
            m_hoverSlot = -1;
        }

        private void EnsureTrackReferences()
        {
            if (m_trackRow != null || m_cards.Count == 0 || m_cards[0] == null) return;
            m_trackRow = m_cards[0].RectTransform.parent as RectTransform;
            if (m_trackRow != null) m_trackLayout = m_trackRow.GetComponent<HorizontalLayoutGroup>();
        }

        private void CaptureDragSlots()
        {
            int count = m_cards.Count;
            m_restPositions = new Vector2[count];
            m_cardVelocities = new Vector2[count];
            m_slotCanvasRects = new Rect[count];
            RectTransform canvasRect = m_canvas != null ? m_canvas.GetComponent<RectTransform>() : null;
            Vector3[] corners = new Vector3[4];

            for (int i = 0; i < count; i++)
            {
                if (m_cards[i] == null) continue;
                RectTransform rect = m_cards[i].RectTransform;
                m_restPositions[i] = rect.anchoredPosition;
                if (canvasRect == null) continue;

                rect.GetWorldCorners(corners);
                Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
                Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
                for (int c = 0; c < 4; c++)
                {
                    Vector2 local = canvasRect.InverseTransformPoint(corners[c]);
                    min = Vector2.Min(min, local);
                    max = Vector2.Max(max, local);
                }
                m_slotCanvasRects[i] = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
        }

        private void SwapDuringDrag(int target)
        {
            int old = m_draggingSlot;
            if (old < 0 || target < 0 || old == target || target >= m_cards.Count) return;
            if (m_cards[old] == null || m_cards[target] == null) return;

            RectTransform oldRect = m_cards[old].RectTransform;
            RectTransform targetRect = m_cards[target].RectTransform;
            // 被拖走的时间线留在手里，另一张卡从它原来的位置滑向刚空出来的格子。
            Vector2 displacedStart = targetRect.anchoredPosition;
            m_controller.SwapSlots(old, target);
            oldRect.anchoredPosition = displacedStart;
            oldRect.localScale = Vector3.one;
            if (m_cardVelocities != null && old < m_cardVelocities.Length)
                m_cardVelocities[old] = Vector2.zero;
            targetRect.localScale = Vector3.zero;
            m_draggingSlot = target;
            m_controller.SelectSlot(target);
        }

        private void UpdateCardMotion()
        {
            if (!m_dragLayoutActive || m_restPositions == null || m_cards.Count == 0) return;

            bool moving = false;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < m_cards.Count && i < m_restPositions.Length; i++)
            {
                if (m_cards[i] == null || i == m_draggingSlot) continue;
                RectTransform rect = m_cards[i].RectTransform;
                Vector2 target = m_restPositions[i];
                Vector2 current = rect.anchoredPosition;
                if (Vector2.Distance(current, target) > 0.01f)
                {
                    if (m_cardVelocities == null || i >= m_cardVelocities.Length) continue;
                    rect.anchoredPosition = Vector2.SmoothDamp(
                        current, target, ref m_cardVelocities[i],
                        Mathf.Max(0.01f, CardMotionSmoothTime), Mathf.Infinity, dt);
                    moving = true;
                }
                else
                {
                    rect.anchoredPosition = target;
                    if (m_cardVelocities != null && i < m_cardVelocities.Length) m_cardVelocities[i] = Vector2.zero;
                }
            }

            if (!moving && m_draggingSlot < 0) FinishCardMotionImmediately();
        }

        private void FinishCardMotionImmediately()
        {
            if (m_restPositions != null)
            {
                for (int i = 0; i < m_cards.Count && i < m_restPositions.Length; i++)
                {
                    if (m_cards[i] == null) continue;
                    m_cards[i].RectTransform.anchoredPosition = m_restPositions[i];
                    m_cards[i].RectTransform.localScale = Vector3.one;
                    if (m_cardVelocities != null && i < m_cardVelocities.Length) m_cardVelocities[i] = Vector2.zero;
                }
            }
            if (m_trackLayout != null) m_trackLayout.enabled = true;
            m_dragLayoutActive = false;
        }

        private int SlotAtScreen(Vector2 screenPosition)
        {
            if (m_draggingSlot < 0 || m_slotCanvasRects == null || m_canvas == null) return -1;
            RectTransform canvasRect = m_canvas.GetComponent<RectTransform>();
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, m_eventCamera, out local))
                return -1;
            for (int i = 0; i < m_slotCanvasRects.Length; i++)
            {
                if (m_slotCanvasRects[i].Contains(local)) return i;
            }
            return -1;
        }

        private void ShowGhost(int slotIndex)
        {
            if (m_ghostRoot == null || m_controller == null) return;
            LevelConfig config = m_controller.Config;
            string id = m_controller.GetSelection(slotIndex);
            Color color = TimelineColor(config, id);
            LevelTimelinePresentation timelinePresentation = m_presentation != null ? m_presentation.FindTimeline(id) : null;
            if (m_ghostImage != null) m_ghostImage.color = Blend(Back, Leaf, 0.1f);
            if (m_ghostIcon != null)
            {
                m_ghostIcon.sprite = timelinePresentation != null ? timelinePresentation.icon : null;
                m_ghostIcon.color = timelinePresentation != null && timelinePresentation.icon != null ? Color.white : color;
                m_ghostIcon.preserveAspect = true;
            }
            if (m_ghostLabel != null) m_ghostLabel.text = TimelineLabel(config, id);
            if (m_ghostRect != null && slotIndex >= 0 && slotIndex < m_cards.Count && m_cards[slotIndex] != null)
            {
                Vector2 size = m_cards[slotIndex].RectTransform.rect.size;
                if (size.x > 1f && size.y > 1f) m_ghostRect.sizeDelta = size;
            }
            m_ghostRoot.transform.SetAsLastSibling();
            m_ghostRoot.SetActive(true);
        }

        private void UpdateGhostPosition(Vector2 screenPosition)
        {
            if (m_ghostRect == null || m_canvas == null) return;
            RectTransform canvasRect = m_canvas.GetComponent<RectTransform>();
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, m_eventCamera, out local))
                m_ghostRect.anchoredPosition = local;
        }

        private void HideGhost()
        {
            if (m_ghostRoot != null) m_ghostRoot.SetActive(false);
        }

        // -----------------------------------------------------------------
        // 按钮逻辑
        // -----------------------------------------------------------------

        private void OnRunButtonClicked()
        {
            if (m_controller == null) return;
            if (m_controller.CurrentPhase == LevelController.Phase.Playing) m_controller.ReturnToEditing();
            else m_controller.ConfirmSelection();
        }

        private void OnReturnClicked()
        {
            if (m_controller != null) m_controller.ReturnToEditing();
        }

        private void OnFromStartPreviewClicked()
        {
            if (m_controller != null) m_controller.Preview(true);
        }

        private void OnContinuePreviewClicked()
        {
            if (m_controller != null) m_controller.Preview(false);
        }

        private void OnWindClicked()
        {
            if (m_controller == null) return;
            m_controller.SetWind(m_controller.CurrentWind == 2 ? 1 : 2);
        }

        private void OnSpeedClicked()
        {
            if (m_controller == null) return;
            m_controller.SetPlaybackSpeed(m_controller.PlaybackSpeed >= 1.5f ? 1f : 2f);
        }

        private void OnPauseClicked()
        {
            if (m_controller != null) m_controller.TogglePause();
        }

        private void OnProgressChanged(float normalized)
        {
            if (m_controller == null || m_controller.IsPreviewing) return;
            m_controller.SeekRunTime(normalized * m_controller.RunTotalDuration);
        }

        // -----------------------------------------------------------------
        // 数据查找 / 文本
        // -----------------------------------------------------------------

        private string SlotLabel(LevelPresentation p, int slot)
        {
            string prefix = T(p != null ? p.slotPrefix : null, "第");
            string suffix = T(p != null ? p.slotSuffix : null, " 格");
            return prefix + (slot + 1) + suffix;
        }

        private string ArrivalLine(LevelPresentation p, string timelineId)
        {
            LevelTimelinePresentation entry = p != null ? p.FindTimeline(timelineId) : null;
            return entry != null ? (entry.arrivalLine ?? string.Empty) : string.Empty;
        }

        private string InspectLine(LevelPresentation p, string timelineId, int slot)
        {
            if (p == null) return timelineId ?? string.Empty;
            LevelTimelinePresentation entry = p.FindTimeline(timelineId);
            if (entry == null) return timelineId ?? string.Empty;
            List<string> lines = m_controller.CurrentWind == 1 && entry.windyInspectLines != null && entry.windyInspectLines.Count > 0
                ? entry.windyInspectLines
                : entry.inspectLines;
            if (lines == null || lines.Count == 0) return timelineId ?? string.Empty;
            if (slot < 0) slot = 0;
            if (slot >= lines.Count) slot = lines.Count - 1;
            return lines[slot] ?? string.Empty;
        }

        private string TimelineLabel(LevelConfig config, string id)
        {
            TimelineConfig timeline = FindTimeline(config, id);
            if (timeline == null) return string.IsNullOrEmpty(id) ? "?" : id;
            return string.IsNullOrEmpty(timeline.displayName) ? timeline.id : timeline.displayName;
        }

        private TimelineConfig FindTimeline(LevelConfig config, string id)
        {
            if (config == null || config.timelines == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < config.timelines.Count; i++)
            {
                TimelineConfig timeline = config.timelines[i];
                if (timeline != null && timeline.id == id) return timeline;
            }
            return null;
        }

        private Color TimelineColor(LevelConfig config, string id)
        {
            if (config != null && config.timelines != null)
            {
                for (int i = 0; i < config.timelines.Count; i++)
                {
                    TimelineConfig timeline = config.timelines[i];
                    if (timeline != null && timeline.id == id) return IconPalette[i % IconPalette.Length];
                }
            }
            return new Color(0.3f, 0.32f, 0.38f);
        }

        private static string T(string value, string fallback)
        {
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        private static Color Hex(string hex)
        {
            Color color;
            if (ColorUtility.TryParseHtmlString(hex, out color)) return color;
            return Color.magenta;
        }

        private static Color Blend(Color a, Color b, float t)
        {
            return new Color(Mathf.Lerp(a.r, b.r, t), Mathf.Lerp(a.g, b.g, t), Mathf.Lerp(a.b, b.b, t), Mathf.Lerp(a.a, b.a, t));
        }
    }
}
