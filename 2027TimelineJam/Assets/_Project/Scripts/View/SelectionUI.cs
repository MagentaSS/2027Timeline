using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>
    /// uGUI view for the first playable prototype.
    /// The root Canvas uses CanvasScaler "Scale With Screen Size" (1920x1080 reference),
    /// so text and cards scale together on 1080p / 2K / 4K screens.
    /// All game state lives in LevelController; this class only draws and forwards input.
    /// </summary>
    public class SelectionUI : MonoBehaviour
    {
        [SerializeField] private LevelController controller;
        [SerializeField] private Canvas uiCanvas;
        [SerializeField] private bool visible = true;

        private static readonly Color[] TimelinePalette =
        {
            new Color(0.24f, 0.45f, 0.78f),
            new Color(0.16f, 0.58f, 0.52f),
            new Color(0.78f, 0.58f, 0.22f),
            new Color(0.65f, 0.34f, 0.58f),
            new Color(0.45f, 0.55f, 0.28f),
            new Color(0.25f, 0.55f, 0.75f)
        };

        private Canvas canvas;
        private RectTransform canvasRect;
        private Camera eventCamera;
        private GameObject createdEventSystem;
        private Font font;

        private readonly List<SlotCardView> cards = new List<SlotCardView>();
        private Button runButton;
        private Button stopButton;
        private Button returnButton;
        private Button fromStartButton;
        private Button continueButton;
        private Image runButtonImage;
        private Image stopButtonImage;
        private Image returnButtonImage;
        private Image fromStartImage;
        private Image continueImage;
        private Text statusText;

        private GameObject ghostRoot;
        private RectTransform ghostRect;
        private Image ghostImage;
        private Text ghostLabel;

        private bool built;
        private bool buildFailed;
        private bool autoSelectedInitialSlot;
        private int draggingSlot = -1;
        private int hoverSlot = -1;

        private void Awake()
        {
            if (controller == null) controller = GetComponent<LevelController>();
        }

        private void Start()
        {
            TryBuild();
        }

        private void OnDestroy()
        {
            if (createdEventSystem != null) Destroy(createdEventSystem);
        }

        private void Update()
        {
            if (controller == null) return;
            LevelConfig config = controller.Config;
            if (!visible) return;
            if (!built)
            {
                if (config == null || config.nodes == null || config.nodes.Count == 0) return;
                TryBuild();
            }
            if (!built || config == null || config.nodes == null) return;

            if (!autoSelectedInitialSlot && config.nodes.Count > 0
                && controller.CurrentPhase == LevelController.Phase.Choosing && controller.SelectedSlot < 0)
            {
                autoSelectedInitialSlot = true;
                controller.SelectSlot(0);
            }

            RefreshView(config);
        }

        private void TryBuild()
        {
            if (built || buildFailed || !visible || controller == null) return;
            LevelConfig config = controller.Config;
            if (config == null || config.nodes == null || config.nodes.Count == 0) return;
            BuildUi(config);
        }

        private void BuildUi(LevelConfig config)
        {
            canvas = uiCanvas != null ? uiCanvas : GetComponentInChildren<Canvas>(true);
            if (canvas == null)
            {
                Debug.LogError("[SelectionUI] No Canvas assigned. Put a Canvas in the scene and assign it to uiCanvas.", this);
                buildFailed = true;
                return;
            }
            canvasRect = canvas.GetComponent<RectTransform>();
            eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : (canvas.worldCamera != null ? canvas.worldCamera : Camera.main);
            built = true;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Microsoft YaHei" }, 24);
            if (font == null) Debug.LogWarning("[SelectionUI] No usable font found; UI text may be invisible.", this);

            if (EventSystem.current == null)
            {
                createdEventSystem = new GameObject("EventSystem");
                createdEventSystem.AddComponent<EventSystem>();
                createdEventSystem.AddComponent<StandaloneInputModule>();
            }

            // Top bar
            RectTransform topBar = CreatePanel(canvasRect, "TopBar", new Color(0.05f, 0.07f, 0.12f, 0.86f));
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.anchoredPosition = Vector2.zero;
            topBar.sizeDelta = new Vector2(0f, 84f);

            Text title = CreateText(topBar, "Title", "2027 TIMELINE", 32, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 0f);
            title.rectTransform.anchorMax = new Vector2(0f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(42f, 0f);
            title.rectTransform.sizeDelta = new Vector2(460f, 0f);

            runButton = CreateButton(topBar, "RunButton", "Run Timeline", new Color(0.3f, 0.66f, 0.4f, 1f), 22, OnRunClicked);
            stopButton = CreateButton(topBar, "StopButton", "Stop", new Color(0.82f, 0.42f, 0.36f, 1f), 22, OnReturnClicked);
            returnButton = CreateButton(topBar, "ReturnButton", "Return to Edit", new Color(0.35f, 0.45f, 0.62f, 1f), 22, OnReturnClicked);
            runButtonImage = runButton.GetComponent<Image>();
            stopButtonImage = stopButton.GetComponent<Image>();
            returnButtonImage = returnButton.GetComponent<Image>();

            // Status strip below the top bar
            RectTransform statusBar = CreatePanel(canvasRect, "StatusBar", new Color(0f, 0f, 0f, 0.38f));
            statusBar.anchorMin = new Vector2(0f, 1f);
            statusBar.anchorMax = new Vector2(1f, 1f);
            statusBar.pivot = new Vector2(0.5f, 1f);
            statusBar.anchoredPosition = new Vector2(0f, -84f);
            statusBar.sizeDelta = new Vector2(0f, 46f);
            statusText = CreateText(statusBar, "StatusText", "", 24, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            Stretch(statusText.rectTransform, 42f, 42f, 0f, 0f);

            // Bottom panel with the timeline row and preview buttons
            RectTransform bottom = CreatePanel(canvasRect, "BottomPanel", new Color(0.03f, 0.04f, 0.07f, 0.86f));
            bottom.anchorMin = new Vector2(0f, 0f);
            bottom.anchorMax = new Vector2(1f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.anchoredPosition = Vector2.zero;
            bottom.sizeDelta = new Vector2(0f, 254f);

            RectTransform row = new GameObject("TimelineRow", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(bottom, false);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -24f);
            row.sizeDelta = new Vector2(-100f, 150f);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            CreateLockedCard(row, "START");
            for (int i = 0; i < config.nodes.Count; i++)
            {
                cards.Add(CreateSlotCard(row, i));
            }
            CreateLockedCard(row, "END");

            fromStartButton = CreateButton(bottom, "FromStartButton", "From Start Preview", new Color(0.5f, 0.65f, 0.85f, 1f), 22, OnFromStartPreviewClicked);
            fromStartImage = fromStartButton.GetComponent<Image>();
            continueButton = CreateButton(bottom, "ContinueButton", "Continue Preview", new Color(0.5f, 0.65f, 0.85f, 1f), 22, OnContinuePreviewClicked);
            continueImage = continueButton.GetComponent<Image>();
            SetBottomCentered(fromStartButton.GetComponent<RectTransform>(), -172f, 14f, 320f, 46f);
            SetBottomCentered(continueButton.GetComponent<RectTransform>(), 172f, 14f, 320f, 46f);

            // Dragged card ghost, drawn last so it is on top
            ghostRoot = new GameObject("DragGhost", typeof(RectTransform));
            ghostRoot.transform.SetParent(canvas.transform, false);
            ghostRect = ghostRoot.GetComponent<RectTransform>();
            ghostRect.anchorMin = new Vector2(0.5f, 0.5f);
            ghostRect.anchorMax = new Vector2(0.5f, 0.5f);
            ghostRect.pivot = new Vector2(0.5f, 0.5f);
            ghostRect.sizeDelta = new Vector2(250f, 150f);
            ghostImage = ghostRoot.AddComponent<Image>();
            ghostImage.raycastTarget = false;
            ghostLabel = CreateText(ghostRoot.transform, "Label", "", 64, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(ghostLabel.rectTransform, 0f, 0f, 0f, 0f);
            ghostRoot.SetActive(false);

            RefreshView(config);
        }

        private SlotCardView CreateSlotCard(RectTransform row, int index)
        {
            GameObject go = new GameObject("SlotCard" + (index + 1), typeof(RectTransform));
            go.transform.SetParent(row, false);
            Image background = go.AddComponent<Image>();
            background.color = new Color(0.3f, 0.32f, 0.38f, 1f);
            background.raycastTarget = true;
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.3f, 1f, 0.48f, 1f);
            outline.effectDistance = new Vector2(5f, -5f);
            outline.enabled = false;

            Text label = CreateText(go.transform, "Label", "?", 64, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.rectTransform.anchorMin = new Vector2(0f, 0.28f);
            label.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;

            Text slotText = CreateText(go.transform, "SlotLabel", "SLOT " + (index + 1), 22, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter, FontStyle.Normal);
            slotText.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            slotText.rectTransform.anchorMax = new Vector2(1f, 0.32f);
            slotText.rectTransform.offsetMin = Vector2.zero;
            slotText.rectTransform.offsetMax = Vector2.zero;

            SlotCardView view = go.AddComponent<SlotCardView>();
            view.Setup(this, index, background, outline, label);
            return view;
        }

        private void CreateLockedCard(RectTransform row, string label)
        {
            GameObject go = new GameObject("Locked" + label, typeof(RectTransform));
            go.transform.SetParent(row, false);
            Image background = go.AddComponent<Image>();
            background.color = new Color(0.2f, 0.22f, 0.27f, 0.95f);
            background.raycastTarget = false;

            Text title = CreateText(go.transform, "Label", label, 38, new Color(0.8f, 0.83f, 0.9f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 0.3f);
            title.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            Text sub = CreateText(go.transform, "SubLabel", "LOCKED", 20, new Color(0.68f, 0.71f, 0.78f, 1f), TextAnchor.MiddleCenter, FontStyle.Normal);
            sub.rectTransform.anchorMin = new Vector2(0f, 0.05f);
            sub.rectTransform.anchorMax = new Vector2(1f, 0.32f);
            sub.rectTransform.offsetMin = Vector2.zero;
            sub.rectTransform.offsetMax = Vector2.zero;
        }

        private void RefreshView(LevelConfig config)
        {
            LevelController.Phase phase = controller.CurrentPhase;
            int highlightSlot = -1;
            if (phase == LevelController.Phase.Choosing)
                highlightSlot = controller.IsPreviewing ? controller.CurrentNodeIndex : controller.SelectedSlot;

            for (int i = 0; i < cards.Count; i++)
            {
                string id = controller.GetSelection(i);
                string label = TimelineLabel(config, id);
                Color color = TimelineColor(config, id);
                float dim = draggingSlot == i ? 0.45f : 1f;
                cards[i].SetContent(label, new Color(color.r * dim, color.g * dim, color.b * dim, 1f));

                bool baseHighlight = highlightSlot == i;
                bool dropHighlight = draggingSlot >= 0 && hoverSlot == i && i != draggingSlot;
                if (dropHighlight)
                    cards[i].SetHighlight(true, new Color(1f, 0.86f, 0.3f, 1f));
                else
                    cards[i].SetHighlight(baseHighlight, new Color(0.3f, 1f, 0.48f, 1f));
            }

            bool playing = phase == LevelController.Phase.Playing;
            bool settled = phase == LevelController.Phase.Settled;

            runButton.gameObject.SetActive(!playing);
            stopButton.gameObject.SetActive(playing);
            returnButton.gameObject.SetActive(settled);

            SetTopButton(runButton, settled ? -282f : -36f);
            SetTopButton(stopButton, -36f);
            SetTopButton(returnButton, -36f);

            bool canPreview = phase == LevelController.Phase.Choosing && controller.SelectedSlot >= 0 && config.nodes.Count > 0;
            fromStartButton.interactable = canPreview;
            continueButton.interactable = canPreview;
            fromStartImage.color = canPreview ? new Color(0.5f, 0.65f, 0.85f, 1f) : new Color(0.32f, 0.35f, 0.42f, 0.65f);
            continueImage.color = canPreview ? new Color(0.5f, 0.65f, 0.85f, 1f) : new Color(0.32f, 0.35f, 0.42f, 0.65f);

            Color statusColor = Color.white;
            if (settled && controller.HasResult)
                statusColor = controller.LastSuccess ? new Color(0.55f, 1f, 0.65f) : new Color(1f, 0.5f, 0.45f);
            statusText.text = BuildStatusText(config, config.nodes.Count);
            statusText.color = statusColor;
        }

        private void SetTopButton(Button button, float x)
        {
            RectTransform rt = button.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(230f, 52f);
            rt.anchoredPosition = new Vector2(x, 0f);
        }

        private void SetBottomCentered(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(x, y);
        }

        private void OnRunClicked()
        {
            if (controller != null) controller.ConfirmSelection();
        }

        private void OnReturnClicked()
        {
            if (controller != null) controller.ReturnToEditing();
        }

        private void OnFromStartPreviewClicked()
        {
            if (controller != null) controller.Preview(true);
        }

        private void OnContinuePreviewClicked()
        {
            if (controller != null) controller.Preview(false);
        }

        // Called by SlotCardView (uGUI drag / click handlers)
        public void HandleCardClick(int slotIndex)
        {
            if (controller != null && controller.CurrentPhase == LevelController.Phase.Choosing)
                controller.SelectSlot(slotIndex);
        }

        public void HandleDragStart(int slotIndex, PointerEventData eventData)
        {
            if (controller == null || controller.CurrentPhase != LevelController.Phase.Choosing) return;
            draggingSlot = slotIndex;
            hoverSlot = -1;
            controller.SelectSlot(slotIndex);
            ShowGhost(slotIndex);
            UpdateGhostPosition(eventData.position);
        }

        public void HandleDrag(int slotIndex, PointerEventData eventData)
        {
            if (slotIndex != draggingSlot) return;
            UpdateGhostPosition(eventData.position);
            hoverSlot = SlotAtScreen(eventData.position);
        }

        public void HandleDragEnd(int slotIndex, PointerEventData eventData)
        {
            if (slotIndex != draggingSlot) return;
            int target = SlotAtScreen(eventData.position);
            HideGhost();
            draggingSlot = -1;
            hoverSlot = -1;
            if (target >= 0 && target != slotIndex && controller != null && controller.CurrentPhase == LevelController.Phase.Choosing)
                controller.SwapSlots(slotIndex, target);
        }

        private int SlotAtScreen(Vector2 screenPosition)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null && cards[i].RectTransform != null
                    && RectTransformUtility.RectangleContainsScreenPoint(cards[i].RectTransform, screenPosition, eventCamera))
                {
                    return i;
                }
            }
            return -1;
        }

        private void ShowGhost(int slotIndex)
        {
            if (ghostRoot == null || controller == null) return;
            LevelConfig config = controller.Config;
            string id = controller.GetSelection(slotIndex);
            Color color = TimelineColor(config, id);
            ghostImage.color = new Color(color.r, color.g, color.b, 0.86f);
            ghostLabel.text = TimelineLabel(config, id);
            if (slotIndex >= 0 && slotIndex < cards.Count && cards[slotIndex] != null)
            {
                Vector2 size = cards[slotIndex].RectTransform.rect.size;
                if (size.x > 1f && size.y > 1f) ghostRect.sizeDelta = size;
            }
            ghostRoot.transform.SetAsLastSibling();
            ghostRoot.SetActive(true);
        }

        private void UpdateGhostPosition(Vector2 screenPosition)
        {
            if (ghostRect == null || canvasRect == null) return;
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, eventCamera, out local))
                ghostRect.anchoredPosition = local;
        }

        private void HideGhost()
        {
            if (ghostRoot != null) ghostRoot.SetActive(false);
        }

        private string BuildStatusText(LevelConfig config, int count)
        {
            if (controller.CurrentPhase == LevelController.Phase.Choosing)
            {
                if (controller.IsPreviewing)
                {
                    string id = controller.SelectedSlot >= 0 ? controller.GetSelection(controller.SelectedSlot) : string.Empty;
                    int node = controller.CurrentNodeIndex;
                    return "Previewing " + TimelineLabel(config, id) + "  |  slot " + (node + 1) + "/" + count + "  |  no hero, no flags";
                }
                if (controller.SelectedSlot >= 0)
                {
                    string id = controller.GetSelection(controller.SelectedSlot);
                    return "Inspecting " + TimelineLabel(config, id) + "  |  slot " + (controller.SelectedSlot + 1) + "/" + count + "  |  click a card, drag onto another to swap";
                }
                return "Click a slot card to inspect  |  drag one slot onto another to swap";
            }

            if (controller.CurrentPhase == LevelController.Phase.Playing)
            {
                int flagTotal = config.flagIds != null ? config.flagIds.Count : 0;
                if (controller.CurrentStage == "Nodes" && controller.CurrentNodeIndex >= 0)
                    return "Running  |  slot " + (controller.CurrentNodeIndex + 1) + "/" + count + "  |  flags " + controller.ActiveFlags.Count + "/" + flagTotal;
                return "Running  |  " + controller.CurrentStage + "  |  flags " + controller.ActiveFlags.Count + "/" + flagTotal;
            }

            if (controller.HasResult)
            {
                int flagTotal2 = config.flagIds != null ? config.flagIds.Count : 0;
                return (controller.LastSuccess ? "RESULT: SUCCESS" : "RESULT: FAILURE") + "  |  flags this run: " + controller.ActiveFlags.Count + "/" + flagTotal2;
            }
            return "Settled";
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
                    if (timeline != null && timeline.id == id) return TimelinePalette[i % TimelinePalette.Length];
                }
            }
            return new Color(0.3f, 0.32f, 0.38f);
        }

        // -----------------------------------------------------------------
        // uGUI builders
        // -----------------------------------------------------------------

        private RectTransform CreatePanel(RectTransform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor anchor, FontStyle style)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.fontStyle = style;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private Button CreateButton(Transform parent, string name, string label, Color color, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            Text text = CreateText(go.transform, "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(text.rectTransform, 8f, 8f, 2f, 2f);
            return button;
        }

        private void Stretch(RectTransform rect, float left, float right, float top, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
