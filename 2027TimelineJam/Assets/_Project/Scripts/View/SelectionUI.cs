using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>
    /// 场景/预制体里已经搭好的时间线 UI 控制器。
    /// 所有界面元素、字体、Prefab 和场景图都在资产中；这里只做序列化引用绑定、文本刷新和输入转发。
    /// </summary>
    public class SelectionUI : MonoBehaviour
    {
        [Serializable]
        public class TimelineSpriteSet
        {
            public string timelineId;
            public Sprite icon;
            public List<Sprite> stages = new List<Sprite>();
            public List<Sprite> windyStages = new List<Sprite>();
        }

        [Header("控制器")]
        [SerializeField] private LevelController m_controller;

        [Header("根节点")]
        [SerializeField] private GameObject m_coverRoot;
        [SerializeField] private GameObject m_rulesRoot;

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

        [Header("工具栏与配置显示")]
        [SerializeField] private GameObject m_lookGroup;
        [SerializeField] private GameObject m_transportGroup;
        [SerializeField] private TMP_Text m_modeBadge;
        [SerializeField] private TMP_Text m_readout;
        [SerializeField] private TMP_Text m_hint;
        [SerializeField] private TMP_Text m_intentText;
        [SerializeField] private TMP_Text m_budText;
        [SerializeField] private TMP_Text m_emberText;

        [Header("封面 / 玩法弹窗按钮")]
        [SerializeField] private Button m_menuGuideButton;
        [SerializeField] private Button m_menuCoverButton;
        [SerializeField] private Button m_startButton;
        [SerializeField] private Button m_coverGuideButton;
        [SerializeField] private Button m_rulesOkButton;

        [Header("拖拽幽灵")]
        [SerializeField] private GameObject m_ghostRoot;
        [SerializeField] private RectTransform m_ghostRect;
        [SerializeField] private Image m_ghostImage;
        [SerializeField] private Image m_ghostIcon;
        [SerializeField] private TMP_Text m_ghostLabel;

        [Header("场景图（由 HTML canvas 导出的 Sprite）")]
        [SerializeField] private Image m_stageImage;
        [SerializeField] private List<TimelineSpriteSet> m_timelineSprites = new List<TimelineSpriteSet>();
        [SerializeField] private Sprite m_openingSprite;
        [SerializeField] private Sprite m_endingWinSprite;
        [SerializeField] private Sprite m_endingFailSprite;

        private static readonly string[] FallbackAgeLabels = { "第 1 格", "第 2 格", "第 3 格", "第 4 格", "第 5 格" };

        private static readonly string[] FlowerInspectLines =
        {
            "花开满藤架，叶心托着一粒种子。",
            "花瓣纷纷飘落。种子还在等一滴井水。",
            "藤叶开始泛黄，种子仍没发芽。",
            "落叶铺满石阶。现在摘种，还来得及开花吗？",
            "藤上只剩一粒种子，月亮就要落下了。"
        };

        private static readonly string[] WellInspectLines =
        {
            "井边落着一粒种子。",
            "井水漫过石沿，浇湿了种子。",
            "这一格，花苞还紧紧合着。",
            "等过一整格，月花终于开了。",
            "水流渐细，井边已开满月花。"
        };

        private static readonly string[] GiantInspectLines =
        {
            "巨人睡得正沉。他梦见一粒种子。",
            "一滴井水落进了巨人的梦里。",
            "梦里还是花苞，巨人闻不到花香。",
            "巨人梦见一朵盛开的月花，轻轻嗅了嗅。",
            "梦里，石桥随着花香浮出了水面。"
        };

        private static readonly string[] GateInspectLines =
        {
            "青藤缠住门脚，尖刺挡住了去路。",
            "藤蔓攀上门环，叶缘渐渐发黄。",
            "荆棘越缠越密，干叶落了一地。",
            "尖刺爬上门楣，枯藤一碰火星就会燃起。",
            "荆棘裹住了整扇门。火种能撑到这里吗？"
        };

        private static readonly Color Back = Hex("#fcf8ed");
        private static readonly Color Ink = Hex("#203f45");
        private static readonly Color InkSub = Hex("#435c61");
        private static readonly Color Gold = Hex("#864f20");
        private static readonly Color Leaf = Hex("#116459");
        private static readonly Color Fruit = Hex("#f4ce84");
        private static readonly Color Line = Hex("#ccc5af");
        private static readonly Color DisabledButtonBg = new Color(0.78f, 0.76f, 0.7f, 0.5f);

        private static readonly Color[] IconPalette =
        {
            Hex("#7fb58f"),
            Hex("#85c6d9"),
            Hex("#9aabb0"),
            Hex("#ef9449"),
            Hex("#b4a15f")
        };

        private Canvas m_canvas;
        private Camera m_eventCamera;
        private bool m_autoSelectedInitialSlot;
        private bool m_rulesOpen;
        private float m_timeScaleBeforeRules = 1f;
        private int m_draggingSlot = -1;
        private int m_hoverSlot = -1;

        private void Awake()
        {
            if (m_controller == null) m_controller = GetComponentInParent<LevelController>();
            if (m_controller == null) m_controller = FindObjectOfType<LevelController>();
            m_canvas = GetComponentInParent<Canvas>();
            if (m_canvas != null)
            {
                m_eventCamera = m_canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : (m_canvas.worldCamera != null ? m_canvas.worldCamera : Camera.main);
            }

            if (m_rulesRoot != null) m_rulesRoot.SetActive(false);
            if (m_ghostRoot != null) m_ghostRoot.SetActive(false);
            WireButtons();
        }

        private void OnDestroy()
        {
            if (m_rulesOpen) Time.timeScale = m_timeScaleBeforeRules > 0f ? m_timeScaleBeforeRules : 1f;
        }

        private void WireButtons()
        {
            if (m_runButton != null) m_runButton.onClick.AddListener(OnRunButtonClicked);
            if (m_fromStartButton != null) m_fromStartButton.onClick.AddListener(OnFromStartPreviewClicked);
            if (m_continueButton != null) m_continueButton.onClick.AddListener(OnContinuePreviewClicked);
            if (m_transportButton != null) m_transportButton.onClick.AddListener(OnReturnClicked);
            if (m_menuGuideButton != null) m_menuGuideButton.onClick.AddListener(OpenRules);
            if (m_menuCoverButton != null) m_menuCoverButton.onClick.AddListener(ShowCover);
            if (m_startButton != null) m_startButton.onClick.AddListener(ShowGame);
            if (m_coverGuideButton != null) m_coverGuideButton.onClick.AddListener(OpenRules);
            if (m_rulesOkButton != null) m_rulesOkButton.onClick.AddListener(CloseRules);
            if (m_windButton != null) m_windButton.onClick.AddListener(OnWindClicked);
            if (m_speedButton != null) m_speedButton.onClick.AddListener(OnSpeedClicked);
            if (m_pauseButton != null) m_pauseButton.onClick.AddListener(OnPauseClicked);
            if (m_progressBar != null) m_progressBar.ValueChanged += OnProgressChanged;
        }

        private void Update()
        {
            if (m_controller == null) return;
            LevelConfig config = m_controller.Config;
            if (config == null || config.nodes == null) return;

            if (!m_autoSelectedInitialSlot && config.nodes.Count > 0
                && m_controller.CurrentPhase == LevelController.Phase.Choosing && m_controller.SelectedSlot < 0)
            {
                m_autoSelectedInitialSlot = true;
                // HTML 新游戏默认选中第 3 格（巨人）。
                m_controller.SelectSlot(Mathf.Clamp(2, 0, config.nodes.Count - 1));
            }

            RefreshView(config);
        }

        private void RefreshView(LevelConfig config)
        {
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
                TimelineSpriteSet spriteSet = FindSpriteSet(id);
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
                m_cards[i].SetStyle(label, bg, fg, border, width, iconColor, spriteSet != null ? spriteSet.icon : null);
            }

            for (int i = 0; i < m_ageTexts.Count; i++)
                m_ageTexts[i].color = activeSlot == i ? Leaf : Gold;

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
                m_windLabel.text = m_controller.CurrentWind == 1 ? "风力：风夜 · 火燃一格" : "风力：静夜 · 火燃两格";
                m_windLabel.alpha = canToggleWind ? 1f : 0.55f;
            }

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

            if (m_modeBadge != null) m_modeBadge.text = BuildModeText(config, activeSlot, underway, ended);
            if (m_readout != null) m_readout.text = BuildReadoutText(config, previewing, underway, ended);
            if (m_hint != null) m_hint.text = BuildHintText(config, previewing, underway, ended);
            UpdateAltTexts(config, choosing, previewing, underway, ended);
            UpdateStageImage(config, choosing, previewing, underway, ended);
        }

        private string BuildModeText(LevelConfig config, int activeSlot, bool underway, bool ended)
        {
            int count = config.nodes != null ? config.nodes.Count : 0;
            if (count == 0) return "观察";
            if (underway)
            {
                if (m_controller.CurrentStage == "Opening") return "月升 · 出发";
                if (m_controller.CurrentStage == "Ending")
                {
                    float endingElapsed = m_controller.RunTime - m_controller.EndingStartTime;
                    if (endingElapsed < 0.87f) return "月落 · 归途";
                    return m_controller.IsSuccess() ? "渡过山谷" : "未能渡过";
                }
                int i = m_controller.CurrentNodeIndex;
                if (i >= 0 && i < count)
                    return "第 " + (i + 1) + " 格 · " + TimelineLabel(config, m_controller.GetSelection(i));
                return "月升 · 出发";
            }
            if (ended) return m_controller.LastSuccess ? "渡过山谷" : "未能渡过";

            int slot = m_controller.IsPreviewing ? m_controller.CurrentNodeIndex : m_controller.SelectedSlot;
            if (slot < 0) slot = 0;
            slot = Mathf.Clamp(slot, 0, count - 1);
            int focus = Mathf.Clamp(m_controller.SelectedSlot, 0, count - 1);
            return "观察 · " + TimelineLabel(config, m_controller.GetSelection(focus)) + " · 第 " + (slot + 1) + " 格";
        }

        private string BuildReadoutText(LevelConfig config, bool previewing, bool underway, bool ended)
        {
            int count = config.nodes != null ? config.nodes.Count : 0;
            if (count == 0) return string.Empty;
            if (underway)
            {
                if (m_controller.CurrentStage == "Opening") return "月落前，唤醒守桥人，点燃门上的荆棘。";
                if (m_controller.CurrentStage == "Ending")
                {
                    float endingElapsed = m_controller.RunTime - m_controller.EndingStartTime;
                    return endingElapsed < 0.76f ? "月亮沉入山谷。" : m_controller.ResultLine;
                }
                int i = Mathf.Clamp(m_controller.CurrentNodeIndex, 0, count - 1);
                LevelController.RunEvent runEvent = m_controller.GetRunEvent(i);
                if (runEvent == null) return string.Empty;
                float u = m_controller.CurrentNodeProgress;
                if (u > 0.6f && !string.IsNullOrEmpty(runEvent.lateHint)) return runEvent.lateHint;
                if (u < 0.32f) return ArrivalLine(runEvent.timelineId);
                return runEvent.phrase;
            }
            if (ended) return m_controller.ResultLine;

            int slot = previewing ? m_controller.CurrentNodeIndex : m_controller.SelectedSlot;
            if (slot < 0) slot = 0;
            slot = Mathf.Clamp(slot, 0, count - 1);
            int focus = Mathf.Clamp(m_controller.SelectedSlot, 0, count - 1);
            string title = TimelineLabel(config, m_controller.GetSelection(focus));
            return InspectLine(title, slot);
        }

        private string BuildHintText(LevelConfig config, bool previewing, bool underway, bool ended)
        {
            if (underway) return "拖动进度条回看旅程";
            if (previewing) return "单独观察 · 旅人不在场";
            if (ended)
            {
                if (!m_controller.LastSuccess) return "拖动换位 · 再走一次";
                return m_controller.CurrentWind == 2 ? "试试风夜，火只能再燃一格" : "风夜归途 · 已通关";
            }
            return "拖动看变化 · 松手换位";
        }

        private void UpdateAltTexts(LevelConfig config, bool choosing, bool previewing, bool underway, bool ended)
        {
            if (m_budText == null || m_emberText == null) return;

            if (choosing || previewing)
            {
                string fireHint = m_controller.CurrentWind == 1 ? "取火后能走一格" : "取火后能走两格";
                m_budText.text = "<color=#116459><b>月花</b></color>  浇水后再过一格开放";
                m_emberText.text = "<color=#864f20><b>火种</b></color>  " + fireHint;
                return;
            }

            if (ended || m_controller.CurrentStage == "Ending")
            {
                m_budText.text = "<color=#116459><b>石桥</b></color>  " + (m_controller.HasFlag("Stone") ? "巨人已醒" : "巨人沉睡");
                m_emberText.text = "<color=#864f20><b>荆棘门</b></color>  " + (m_controller.HasFlag("Gate") ? "门已打开" : "门仍紧闭");
                return;
            }

            if (m_controller.CurrentStage == "Opening")
            {
                m_budText.text = "<color=#116459><b>月花</b></color>  尚未取得";
                m_emberText.text = "<color=#864f20><b>火种</b></color>  尚未取得";
                return;
            }

            string flower;
            if (m_controller.HasFlag("Stone")) flower = "已赠给巨人";
            else if (!m_controller.HasFlag("Seed")) flower = "尚未取得";
            else if (m_controller.HasFlag("Bloom")) flower = "盛开";
            else if (m_controller.HasFlag("Bud"))
            {
                LevelController.RunEvent ev = m_controller.GetRunEvent(m_controller.CurrentNodeIndex);
                flower = ev != null && ev.opens && m_controller.CurrentNodeProgress > 0.6f ? "正在绽开" : "含苞";
            }
            else if (m_controller.HasFlag("Well")) flower = "含苞";
            else flower = "种子";

            string fire;
            if (m_controller.HasFlag("Gate"))
            {
                fire = "已烧开门";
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
                    if (currentId == "fire") fire = "还能走 " + (m_controller.CurrentWind == 1 ? "一" : "两") + " 格";
                    else if (remaining == 1) fire = "最后一格";
                    else fire = "剩 " + remaining + " 格";
                }
                else
                {
                    fire = m_controller.HasFlag("FireTaken") ? "熄灭" : "尚未取得";
                }
            }

            m_budText.text = "<color=#116459><b>月花</b></color>  " + flower;
            m_emberText.text = "<color=#864f20><b>火种</b></color>  " + fire;
        }

        private void UpdateStageImage(LevelConfig config, bool choosing, bool previewing, bool underway, bool ended)
        {
            if (m_stageImage == null) return;

            if (ended)
            {
                SetStageSprite(m_controller.LastSuccess ? m_endingWinSprite : m_endingFailSprite);
                return;
            }
            if (underway)
            {
                if (m_controller.CurrentStage == "Opening")
                {
                    SetStageSprite(m_openingSprite);
                    return;
                }
                if (m_controller.CurrentStage == "Ending")
                {
                    SetStageSprite(m_controller.IsSuccess() ? m_endingWinSprite : m_endingFailSprite);
                    return;
                }
                int i = m_controller.CurrentNodeIndex;
                if (i < 0 || i >= config.nodes.Count) return;
                string id = m_controller.GetSelection(i);
                SetStageSprite(GetStageSprite(id, i, m_controller.CurrentWind));
                return;
            }
            if (choosing)
            {
                int slot = previewing ? m_controller.CurrentNodeIndex : m_controller.SelectedSlot;
                int count = config.nodes != null ? config.nodes.Count : 0;
                if (slot < 0 || slot >= count) return;
                int focus = Mathf.Clamp(m_controller.SelectedSlot, 0, count - 1);
                string id = m_controller.GetSelection(focus);
                SetStageSprite(GetStageSprite(id, slot, m_controller.CurrentWind));
            }
        }

        private void SetStageSprite(Sprite sprite)
        {
            if (m_stageImage != null && sprite != null) m_stageImage.sprite = sprite;
        }

        private Sprite GetStageSprite(string timelineId, int stageIndex, int wind)
        {
            TimelineSpriteSet set = FindSpriteSet(timelineId);
            if (set == null) return null;
            List<Sprite> list = set.stages;
            if (wind == 1 && set.windyStages != null && set.windyStages.Count == 5) list = set.windyStages;
            if (list == null || list.Count == 0) return null;
            return list[Mathf.Clamp(stageIndex, 0, list.Count - 1)];
        }

        private TimelineSpriteSet FindSpriteSet(string timelineId)
        {
            if (m_timelineSprites == null || string.IsNullOrEmpty(timelineId)) return null;
            for (int i = 0; i < m_timelineSprites.Count; i++)
            {
                TimelineSpriteSet set = m_timelineSprites[i];
                if (set != null && set.timelineId == timelineId) return set;
            }
            return null;
        }

        // -----------------------------------------------------------------
        // SlotCardView 转发过来的点击 / 拖拽
        // -----------------------------------------------------------------

        public void HandleCardClick(int slotIndex)
        {
            if (m_controller != null && m_controller.CurrentPhase == LevelController.Phase.Choosing)
                m_controller.SelectSlot(slotIndex);
        }

        public void HandleDragStart(int slotIndex, PointerEventData eventData)
        {
            if (m_controller == null || m_controller.CurrentPhase != LevelController.Phase.Choosing) return;
            m_draggingSlot = slotIndex;
            m_hoverSlot = -1;
            m_controller.SelectSlot(slotIndex);
            ShowGhost(slotIndex);
            UpdateGhostPosition(eventData.position);
        }

        public void HandleDrag(int slotIndex, PointerEventData eventData)
        {
            if (slotIndex != m_draggingSlot) return;
            UpdateGhostPosition(eventData.position);
            int hover = SlotAtScreen(eventData.position);
            if (hover != m_hoverSlot)
            {
                m_hoverSlot = hover;
                // HTML 拖动时会实时看指针所在格对应的「同一地点、不同时刻」。
                if (hover >= 0 && hover != m_draggingSlot && m_controller != null
                    && m_controller.CurrentPhase == LevelController.Phase.Choosing)
                {
                    m_controller.SelectSlot(hover);
                }
            }
        }

        public void HandleDragEnd(int slotIndex, PointerEventData eventData)
        {
            if (slotIndex != m_draggingSlot) return;
            int target = SlotAtScreen(eventData.position);
            HideGhost();
            m_draggingSlot = -1;
            m_hoverSlot = -1;
            if (m_controller == null || m_controller.CurrentPhase != LevelController.Phase.Choosing) return;

            if (target >= 0 && target != slotIndex)
                m_controller.SwapSlots(slotIndex, target);
            else
                m_controller.SelectSlot(slotIndex);
        }

        private int SlotAtScreen(Vector2 screenPosition)
        {
            for (int i = 0; i < m_cards.Count; i++)
            {
                if (m_cards[i] != null && m_cards[i].RectTransform != null
                    && RectTransformUtility.RectangleContainsScreenPoint(m_cards[i].RectTransform, screenPosition, m_eventCamera))
                {
                    return i;
                }
            }
            return -1;
        }

        private void ShowGhost(int slotIndex)
        {
            if (m_ghostRoot == null || m_controller == null) return;
            LevelConfig config = m_controller.Config;
            string id = m_controller.GetSelection(slotIndex);
            Color color = TimelineColor(config, id);
            TimelineSpriteSet spriteSet = FindSpriteSet(id);
            if (m_ghostImage != null) m_ghostImage.color = Blend(Back, Leaf, 0.1f);
            if (m_ghostIcon != null)
            {
                m_ghostIcon.sprite = spriteSet != null ? spriteSet.icon : null;
                m_ghostIcon.color = spriteSet != null && spriteSet.icon != null ? Color.white : color;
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

        private void ShowGame()
        {
            if (m_controller != null) m_controller.NewGame();
            m_autoSelectedInitialSlot = false;
            if (m_coverRoot != null) m_coverRoot.SetActive(false);
        }

        private void ShowCover()
        {
            CloseRules();
            if (m_controller != null) m_controller.ReturnToEditing();
            if (m_coverRoot != null) m_coverRoot.SetActive(true);
        }

        private void OpenRules()
        {
            if (m_rulesRoot == null) return;
            if (!m_rulesOpen)
            {
                m_timeScaleBeforeRules = Time.timeScale;
                if (m_timeScaleBeforeRules <= 0f) m_timeScaleBeforeRules = 1f;
                Time.timeScale = 0f;
                m_rulesOpen = true;
            }
            m_rulesRoot.SetActive(true);
            m_rulesRoot.transform.SetAsLastSibling();
        }

        private void CloseRules()
        {
            if (m_rulesRoot == null) return;
            m_rulesRoot.SetActive(false);
            if (m_rulesOpen)
            {
                m_rulesOpen = false;
                Time.timeScale = m_timeScaleBeforeRules;
            }
        }

        // -----------------------------------------------------------------
        // 数据查找 / 文本
        // -----------------------------------------------------------------

        private string ArrivalLine(string timelineId)
        {
            switch (timelineId)
            {
                case "seed": return "林间的叶片托着一粒种子。";
                case "well": return "井口悬着一滴水。";
                case "stone": return "旅人向巨人摊开手掌。";
                case "fire": return "旅人伸手取火。";
                case "gate": return "干枯的荆棘缠住了门。";
                default: return string.Empty;
            }
        }

        private string InspectLine(string title, int slot)
        {
            string[] lines;
            switch (title)
            {
                case "花园": lines = FlowerInspectLines; break;
                case "古井": lines = WellInspectLines; break;
                case "巨人": lines = GiantInspectLines; break;
                case "祭坛": lines = FireInspectLines(); break;
                case "荆棘门": lines = GateInspectLines; break;
                default: return title;
            }
            if (slot < 0) slot = 0;
            if (slot >= lines.Length) slot = lines.Length - 1;
            return lines[slot];
        }

        private string[] FireInspectLines()
        {
            bool windy = m_controller != null && m_controller.CurrentWind == 1;
            return new[]
            {
                "石碗里，火种烧得正旺。",
                "一簇火苗离开石碗，随风飘远。",
                windy ? "风急，飘出一格的火苗已快熄灭。" : "飘出一格，火苗还亮着。",
                windy ? "飘出两格，只剩一缕烟。" : "飘出两格，火苗只剩最后一点。",
                windy ? "烟散了，只有石碗里的火还在烧。" : "飘出三格，火苗熄灭了。"
            };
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
