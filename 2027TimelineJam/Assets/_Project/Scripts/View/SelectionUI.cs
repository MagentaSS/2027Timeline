using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>
    /// 场景/预制体里已经搭好的时间线 UI 控制器。
    /// 所有界面元素、字体、Prefab 都在资产中；这里只做序列化引用绑定、文本刷新和输入转发。
    /// </summary>
    public class SelectionUI : MonoBehaviour
    {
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

        [Header("工具栏与配置显示")]
        [SerializeField] private GameObject m_lookGroup;
        [SerializeField] private GameObject m_transportGroup;
        [SerializeField] private TMP_Text m_modeBadge;
        [SerializeField] private TMP_Text m_readout;
        [SerializeField] private TMP_Text m_hint;
        [SerializeField] private TMP_Text m_ageNote;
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

        private static readonly string[] FallbackAgeLabels = { "6 岁", "16 岁", "46 岁", "56 岁", "66 岁" };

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
            Hex("#b5794f"),
            Hex("#5f9b7c"),
            Hex("#7e8fb0"),
            Hex("#9d6a63"),
            Hex("#6d8790"),
            Hex("#b08a55")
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
                m_controller.SelectSlot(0);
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
                m_cards[i].SetStyle(label, bg, fg, border, width, iconColor);
            }

            for (int i = 0; i < m_ageTexts.Count; i++)
            {
                m_ageTexts[i].color = activeSlot == i ? Leaf : Gold;
            }

            if (m_runLabel != null)
                m_runLabel.text = underway ? "停止运行" : ended ? "再运行一次" : "运行时间轴";

            if (m_lookGroup != null) m_lookGroup.SetActive(editing);
            if (m_ageNote != null) m_ageNote.gameObject.SetActive(editing);
            if (m_transportGroup != null) m_transportGroup.SetActive(!editing);
            if (m_transportLabel != null && !editing)
            {
                m_transportLabel.text = previewing ? "停止预览" : underway ? "返回排列" : ended ? (m_controller.LastSuccess ? "再试一次" : "重新排列") : "返回排列";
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
            UpdateAltTexts(config);
        }

        private string BuildModeText(LevelConfig config, int activeSlot, bool underway, bool ended)
        {
            int count = config.nodes != null ? config.nodes.Count : 0;
            if (count == 0) return "观察";
            if (underway)
            {
                if (m_controller.CurrentStage == "Opening") return AgeLabel(config, 0) + " · 约定";
                if (m_controller.CurrentStage == "Ending") return AgeLabel(config, count - 1) + " · 相册";
                int i = m_controller.CurrentNodeIndex;
                if (i >= 0 && i < count)
                    return AgeLabel(config, i) + " · " + TimelineLabel(config, m_controller.GetSelection(i));
                return AgeLabel(config, 0) + " · 约定";
            }
            if (ended)
                return AgeLabel(config, count - 1) + " · " + (m_controller.LastSuccess ? "两张合影" : "相册缺页");

            int slot = m_controller.IsPreviewing ? m_controller.CurrentNodeIndex : m_controller.SelectedSlot;
            if (slot < 0) slot = 0;
            slot = Mathf.Clamp(slot, 0, count - 1);
            string selectedTitle = TimelineLabel(config, m_controller.GetSelection(Mathf.Clamp(m_controller.SelectedSlot, 0, count - 1)));
            return "观察 · " + selectedTitle + " · " + AgeLabel(config, slot);
        }

        private string BuildReadoutText(LevelConfig config, bool previewing, bool underway, bool ended)
        {
            int count = config.nodes != null ? config.nodes.Count : 0;
            if (count == 0) return string.Empty;
            if (underway)
            {
                if (m_controller.CurrentStage == "Opening") return "“月桂开花那晚，我们再拍一张，好吗？”";
                if (m_controller.CurrentStage == "Ending") return "“这么多年了，你怎么一点也没长高呀？”";
                int i = Mathf.Clamp(m_controller.CurrentNodeIndex, 0, count - 1);
                return SceneLine(TimelineLabel(config, m_controller.GetSelection(i)), i);
            }
            if (ended) return m_controller.LastSuccess ? "“这么多年了，你怎么一点也没长高呀？”" : "相册还缺一页。";
            int slot = previewing ? m_controller.CurrentNodeIndex : m_controller.SelectedSlot;
            if (slot < 0) slot = 0;
            slot = Mathf.Clamp(slot, 0, count - 1);
            string selectedTitle = TimelineLabel(config, m_controller.GetSelection(Mathf.Clamp(m_controller.SelectedSlot, 0, count - 1)));
            return SceneLine(selectedTitle, slot);
        }

        private string BuildHintText(LevelConfig config, bool previewing, bool underway, bool ended)
        {
            int count = config.nodes != null ? config.nodes.Count : 0;
            if (underway) return "正在运行时间轴";
            if (previewing)
            {
                string title = TimelineLabel(config, m_controller.GetSelection(Mathf.Clamp(m_controller.SelectedSlot, 0, Mathf.Max(0, count - 1))));
                return "只看「" + title + "」· 月灵不在场";
            }
            if (ended) return m_controller.LastSuccess ? "约定达成 · 还有另一年能赴约" : "试试把两张卡片换个位置";
            return "预览时月灵不会出现";
        }

        private void UpdateAltTexts(LevelConfig config)
        {
            bool planted = HasRaisedFlagForTitle(config, "种月桂");
            bool film = HasRaisedFlagForTitle(config, "取底片");
            if (m_budText != null)
                m_budText.text = "<color=#116459><b>月桂</b></color>  " + (planted ? "已种下（6 岁）" : "未种下");
            if (m_emberText != null)
                m_emberText.text = "<color=#864f20><b>底片</b></color>  " + (film ? "已取出（46 岁）" : "未取出");
        }

        private bool HasRaisedFlagForTitle(LevelConfig config, string title)
        {
            if (config == null || config.timelines == null || config.nodes == null) return false;
            for (int t = 0; t < config.timelines.Count; t++)
            {
                TimelineConfig timeline = config.timelines[t];
                if (timeline == null) continue;
                string name = string.IsNullOrEmpty(timeline.displayName) ? timeline.id : timeline.displayName;
                if (name != title) continue;
                for (int n = 0; n < config.nodes.Count; n++)
                {
                    NodeConfig node = config.nodes[n];
                    if (node == null || node.correctTimelineId != timeline.id || node.flagsToRaise == null) continue;
                    for (int f = 0; f < node.flagsToRaise.Count; f++)
                    {
                        if (m_controller.ActiveFlags.Contains(node.flagsToRaise[f])) return true;
                    }
                }
            }
            return false;
        }

        private string SceneLine(string title, int slot)
        {
            string[] lines;
            switch (title)
            {
                case "取旧照":
                    lines = new[] { "她踮着脚，想和月灵一样高。", "门框上已经多了一道刻痕。", "她把头发盘了起来。", "发间有了几缕白。", "红发带还在，辫子早已拆了。" };
                    break;
                case "种月桂":
                    lines = new[] { "她为树苗留了院子里最亮的位置。", "十年过去，石阶上开始长草。", "远处的山脚盖起了新房。", "旧屋的檐角已经爬满青藤。", "一甲子过去，还是这个院子。" };
                    break;
                case "取底片":
                    lines = new[] { "月光底片一经取出，只能保存十年。", "下一次相见，要等三十年。", "她已经有了第一缕白发。", "她想起当年那架相机。", "红发带旁，头发全白了。" };
                    break;
                case "拍合影":
                    lines = new[] { "她的头才刚刚碰到第一道刻痕。", "她比六岁那年高出许多。", "她还记得当年站在谁的右边。", "她把红发带重新系好。", "她又站回六岁时的地方。" };
                    break;
                case "装相框":
                    lines = new[] { "门框上记着她六岁时的身高。", "木匠要照着旧相片的尺寸做相框。", "人长高了，相框还照着旧相片的大小。", "檐下的青藤长过了门楣。", "双联相框，一边放童年，一边放花开。" };
                    break;
                default:
                    return title;
            }
            if (slot < 0) slot = 0;
            if (slot >= lines.Length) slot = lines.Length - 1;
            return lines[slot];
        }

        private string AgeLabel(LevelConfig config, int index)
        {
            if (config != null && config.nodes != null && index >= 0 && index < config.nodes.Count)
            {
                NodeConfig node = config.nodes[index];
                if (node != null && !string.IsNullOrEmpty(node.nodeId)) return node.nodeId;
            }
            return FallbackAgeLabels[Mathf.Clamp(index, 0, FallbackAgeLabels.Length - 1)];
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
            m_hoverSlot = SlotAtScreen(eventData.position);
        }

        public void HandleDragEnd(int slotIndex, PointerEventData eventData)
        {
            if (slotIndex != m_draggingSlot) return;
            int target = SlotAtScreen(eventData.position);
            HideGhost();
            m_draggingSlot = -1;
            m_hoverSlot = -1;
            if (target >= 0 && target != slotIndex && m_controller != null && m_controller.CurrentPhase == LevelController.Phase.Choosing)
                m_controller.SwapSlots(slotIndex, target);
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
            if (m_ghostImage != null) m_ghostImage.color = Blend(Back, Leaf, 0.1f);
            if (m_ghostIcon != null) m_ghostIcon.color = color;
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

        private void ShowGame()
        {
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
        // 数据查找
        // -----------------------------------------------------------------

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
