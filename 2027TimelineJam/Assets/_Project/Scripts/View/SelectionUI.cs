using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>
    /// uGUI view modeled after GPT's HTML mockup (你怎么没长高.html):
    /// paper-toned card, Chinese title, age line, seven-slot timeline, night scene,
    /// alt readings, preview tools and notice. SVG/illustration assets are placeholders.
    /// Game state still lives in LevelController.
    /// </summary>
    public class SelectionUI : MonoBehaviour
    {
        [SerializeField] private LevelController controller;
        [SerializeField] private Canvas uiCanvas;
        [SerializeField] private bool visible = true;

        private static readonly string[] FallbackAgeLabels = { "6 岁", "16 岁", "46 岁", "56 岁", "66 岁" };

        private static readonly Color Paper = Hex("#f2ecd9");
        private static readonly Color Back = Hex("#fcf8ed");
        private static readonly Color Ink = Hex("#203f45");
        private static readonly Color InkSub = Hex("#435c61");
        private static readonly Color Gold = Hex("#864f20");
        private static readonly Color Leaf = Hex("#116459");
        private static readonly Color Fruit = Hex("#f4ce84");
        private static readonly Color Line = Hex("#ccc5af");
        private static readonly Color Night = Hex("#142a38");
        private static readonly Color NightPanel = Hex("#0a192d");
        private static readonly Color CoverBg = Hex("#0b1a2d");
        private static readonly Color CoverPanel = Hex("#101c30");
        private static readonly Color RunBg = Hex("#16524b");
        private static readonly Color CreamText = Hex("#fff3cd");
        private static readonly Color GoldLight = Hex("#f1d294");
        private static readonly Color TitleLight = Hex("#ffedbd");
        private static readonly Color AltRowBg = Hex("#e9e2cd");

        private static readonly Color[] IconPalette =
        {
            Hex("#b5794f"),
            Hex("#5f9b7c"),
            Hex("#7e8fb0"),
            Hex("#9d6a63"),
            Hex("#6d8790"),
            Hex("#b08a55")
        };

        private Canvas canvas;
        private RectTransform canvasRect;
        private Camera eventCamera;
        private GameObject createdEventSystem;
        private GameObject uiRoot;
        private GameObject coverRoot;
        private GameObject rulesRoot;
        private Font titleFont;
        private Font bodyFont;
        private Sprite circleSprite;

        private RectTransform topPanel;
        private RectTransform bottomPanel;
        private RectTransform sceneOverlay;
        private RectTransform lookGroup;
        private RectTransform transportGroup;

        private readonly List<SlotCardView> cards = new List<SlotCardView>();
        private readonly List<Text> ageTexts = new List<Text>();

        private Button runButton;
        private Text runButtonText;
        private Button fromStartButton;
        private Button continueButton;
        private Button transportButton;
        private Image fromStartImage;
        private Image continueImage;
        private Text transportText;

        private Text modeBadgeText;
        private Text readoutText;
        private Text hintText;
        private Text ageNoteText;
        private Text budText;
        private Text emberText;

        private GameObject ghostRoot;
        private RectTransform ghostRect;
        private Image ghostImage;
        private Image ghostIcon;
        private Text ghostLabel;

        private bool built;
        private bool buildFailed;
        private bool autoSelectedInitialSlot;
        private bool rulesOpen;
        private float timeScaleBeforeRules = 1f;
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
            if (rulesOpen) Time.timeScale = timeScaleBeforeRules > 0f ? timeScaleBeforeRules : 1f;
            if (uiRoot != null) Destroy(uiRoot);
            if (createdEventSystem != null) Destroy(createdEventSystem);
            if (circleSprite != null) Destroy(circleSprite.texture);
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

            InitFonts();
            CreateCircleSprite();

            if (EventSystem.current == null)
            {
                createdEventSystem = new GameObject("EventSystem");
                createdEventSystem.AddComponent<EventSystem>();
                createdEventSystem.AddComponent<StandaloneInputModule>();
            }

            uiRoot = new GameObject("TimelineUI", typeof(RectTransform));
            uiRoot.transform.SetParent(canvas.transform, false);
            Stretch(uiRoot.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

            BuildMainUi(config);
            BuildCoverUi();
            BuildRulesUi();

            built = true;
            RefreshView(config);
        }

        // -----------------------------------------------------------------
        // Main game screen
        // -----------------------------------------------------------------

        private void BuildMainUi(LevelConfig config)
        {
            int count = config.nodes.Count;

            topPanel = CreatePanel(uiRoot.transform, "TopPanel", Paper).rectTransform;
            TopStretch(topPanel, 80f, 80f, 0f, 254f);

            bottomPanel = CreatePanel(uiRoot.transform, "BottomPanel", Paper).rectTransform;
            BottomStretch(bottomPanel, 80f, 80f, 0f, 184f);

            sceneOverlay = CreateRect(uiRoot.transform, "SceneOverlay");
            sceneOverlay.anchorMin = Vector2.zero;
            sceneOverlay.anchorMax = Vector2.one;
            sceneOverlay.pivot = new Vector2(0.5f, 0.5f);
            sceneOverlay.offsetMin = new Vector2(80f, 184f);
            sceneOverlay.offsetMax = new Vector2(-80f, -254f);

            // ---- Top row: title, run button, menu
            RectTransform topRow = CreateRect(topPanel, "TopRow");
            TopStretch(topRow, 32f, 32f, 14f, 56f);

            RectTransform titleGroup = CreateRect(topRow, "TitleGroup");
            AnchorLeftMiddle(titleGroup, 0f, 620f, 56f);
            RectTransform moon = CreateRect(titleGroup, "Moon");
            AnchorLeftMiddle(moon, 0f, 46f, 46f);
            Image moonGold = CreateImage(moon, "MoonGold", Gold, circleSprite);
            AnchorLeftMiddle(moonGold.rectTransform, 0f, 36f, 36f);
            Image moonCut = CreateImage(moon, "MoonCut", Paper, circleSprite);
            AnchorLeftMiddle(moonCut.rectTransform, 12f, 34f, 34f);
            moonCut.rectTransform.anchoredPosition = new Vector2(12f, 4f);

            Text title = CreateText(titleGroup, "Title", "你怎么没长高", titleFont, 38, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            AnchorLeftMiddle(title.rectTransform, 58f, 560f, 56f);

            runButton = CreateButton(topRow, "RunButton", "▶ 运行时间轴", bodyFont, 24, RunBg, CreamText, RunBg, OnRunButtonClicked);
            CenterIn(runButton.GetComponent<RectTransform>(), 270f, 52f);
            runButtonText = runButton.GetComponentInChildren<Text>();

            RectTransform menu = CreateRect(topRow, "Menu");
            AnchorRightMiddle(menu, 0f, 196f, 42f);
            HorizontalLayoutGroup menuLayout = menu.gameObject.AddComponent<HorizontalLayoutGroup>();
            menuLayout.spacing = 8f;
            menuLayout.childAlignment = TextAnchor.MiddleRight;
            menuLayout.childControlWidth = true;
            menuLayout.childControlHeight = true;
            menuLayout.childForceExpandWidth = true;
            menuLayout.childForceExpandHeight = true;
            CreateButton(menu, "GuideButton", "玩法", bodyFont, 19, Back, Ink, Line, OpenRules);
            CreateButton(menu, "CoverButton", "封面", bodyFont, 19, Back, Ink, Line, ShowCover);

            // ---- Age line
            RectTransform ageRow = CreateRect(topPanel, "AgeRow");
            TopStretch(ageRow, 36f, 36f, 82f, 34f);
            HorizontalLayoutGroup ageLayout = ageRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ageLayout.spacing = 8f;
            ageLayout.childAlignment = TextAnchor.MiddleCenter;
            ageLayout.childControlWidth = true;
            ageLayout.childControlHeight = true;
            ageLayout.childForceExpandWidth = true;
            ageLayout.childForceExpandHeight = true;
            ageTexts.Clear();
            for (int i = 0; i < count + 2; i++)
            {
                bool edge = i == 0 || i == count + 1;
                Text age = CreateText(ageRow, "Age" + i, edge ? string.Empty : AgeLabel(config, i - 1), bodyFont, 20, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                LayoutElement le = age.gameObject.AddComponent<LayoutElement>();
                le.flexibleWidth = edge ? 0.59f : 1f;
                le.preferredWidth = 0f;
                le.minWidth = 0f;
                if (!edge) ageTexts.Add(age);
            }

            // ---- Timeline track (locked start/end + five cards)
            RectTransform trackRow = CreateRect(topPanel, "TrackRow");
            TopStretch(trackRow, 36f, 36f, 120f, 122f);
            HorizontalLayoutGroup trackLayout = trackRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            trackLayout.spacing = 8f;
            trackLayout.childAlignment = TextAnchor.MiddleCenter;
            trackLayout.childControlWidth = true;
            trackLayout.childControlHeight = true;
            trackLayout.childForceExpandWidth = true;
            trackLayout.childForceExpandHeight = true;

            CreateLockedCard(trackRow, "约定");
            cards.Clear();
            for (int i = 0; i < count; i++) cards.Add(CreateSlotCard(trackRow, i));
            CreateLockedCard(trackRow, "相册");

            // ---- Scene overlay: mode badge and readout
            Image badge = CreatePanel(sceneOverlay, "ModeBadge", NightPanel);
            badge.color = NightPanel;
            AnchorTopLeft(badge.rectTransform, 24f, -18f, 620f, 42f);
            modeBadgeText = CreateText(badge.transform, "Text", "观察", bodyFont, 20, CreamText, TextAnchor.MiddleLeft, FontStyle.Normal);
            Stretch(modeBadgeText.rectTransform, 14f, 12f, 0f, 0f);

            Image readout = CreatePanel(sceneOverlay, "Readout", Night);
            readout.rectTransform.anchorMin = new Vector2(0f, 0f);
            readout.rectTransform.anchorMax = new Vector2(1f, 0f);
            readout.rectTransform.pivot = new Vector2(0.5f, 0f);
            readout.rectTransform.anchoredPosition = Vector2.zero;
            readout.rectTransform.sizeDelta = new Vector2(0f, 58f);
            readoutText = CreateText(readout.transform, "Text", "", titleFont, 25, CreamText, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(readoutText.rectTransform, 20f, 20f, 0f, 0f);

            // ---- Bottom: alt row
            Image altRow = CreatePanel(bottomPanel, "AltRow", AltRowBg);
            TopStretch(altRow.rectTransform, 0f, 0f, 0f, 46f);
            budText = CreateText(altRow.transform, "BudText", "", bodyFont, 19, InkSub, TextAnchor.MiddleLeft, FontStyle.Normal);
            budText.supportRichText = true;
            AnchorLeftMiddle(budText.rectTransform, 32f, 700f, 46f);
            emberText = CreateText(altRow.transform, "EmberText", "", bodyFont, 19, InkSub, TextAnchor.MiddleRight, FontStyle.Normal);
            emberText.supportRichText = true;
            AnchorRightMiddle(emberText.rectTransform, -32f, 700f, 46f);

            // ---- Tools row
            RectTransform toolsRow = CreateRect(bottomPanel, "ToolsRow");
            TopStretch(toolsRow, 28f, 28f, 54f, 60f);

            ageNoteText = CreateText(toolsRow, "AgeNote", "点选一格观察，拖动卡片交换年份。", bodyFont, 19, Leaf, TextAnchor.MiddleLeft, FontStyle.Normal);
            AnchorLeftMiddle(ageNoteText.rectTransform, 0f, 900f, 60f);

            lookGroup = CreateRect(toolsRow, "LookGroup");
            AnchorRightMiddle(lookGroup, 0f, 340f, 44f);
            HorizontalLayoutGroup lookLayout = lookGroup.gameObject.AddComponent<HorizontalLayoutGroup>();
            lookLayout.spacing = 10f;
            lookLayout.childAlignment = TextAnchor.MiddleRight;
            lookLayout.childControlWidth = true;
            lookLayout.childControlHeight = true;
            lookLayout.childForceExpandWidth = true;
            lookLayout.childForceExpandHeight = true;
            fromStartButton = CreateButton(lookGroup, "FromStartButton", "↶ 从头预览", bodyFont, 19, Back, Ink, Line, OnFromStartPreviewClicked);
            continueButton = CreateButton(lookGroup, "ContinueButton", "▷ 继续预览", bodyFont, 19, Back, Ink, Line, OnContinuePreviewClicked);
            fromStartImage = fromStartButton.GetComponent<Image>();
            continueImage = continueButton.GetComponent<Image>();

            transportGroup = CreateRect(toolsRow, "TransportGroup");
            AnchorRightMiddle(transportGroup, 0f, 210f, 44f);
            transportButton = CreateButton(transportGroup, "TransportButton", "返回排列", bodyFont, 19, Back, Ink, Line, OnReturnClicked);
            Stretch(transportButton.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            transportText = transportButton.GetComponentInChildren<Text>();

            // ---- Notice row
            RectTransform noticeRow = CreateRect(bottomPanel, "NoticeRow");
            TopStretch(noticeRow, 28f, 28f, 120f, 46f);
            Text intent = CreateText(noticeRow, "Intent", "让童年与花开的两张合影装进同一副相框", bodyFont, 18, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            AnchorLeftMiddle(intent.rectTransform, 0f, 820f, 46f);
            hintText = CreateText(noticeRow, "Hint", "", bodyFont, 18, InkSub, TextAnchor.MiddleRight, FontStyle.Normal);
            AnchorRightMiddle(hintText.rectTransform, 0f, 820f, 46f);

            // ---- Drag ghost (last sibling so it draws on top of the main UI)
            BuildGhost();
            ghostRoot.transform.SetAsLastSibling();
        }

        private SlotCardView CreateSlotCard(RectTransform row, int index)
        {
            GameObject go = new GameObject("SlotCard" + (index + 1), typeof(RectTransform));
            go.transform.SetParent(row, false);

            Image background = go.AddComponent<Image>();
            background.color = Back;
            background.raycastTarget = true;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = Line;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = false;
            outline.enabled = true;

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.preferredWidth = 0f;
            le.minWidth = 0f;

            Image icon = CreateImage(go.transform, "IconPlaceholder", IconPalette[index % IconPalette.Length], null);
            icon.raycastTarget = false;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 1f);
            iconRect.anchorMax = new Vector2(0.5f, 1f);
            iconRect.pivot = new Vector2(0.5f, 1f);
            iconRect.anchoredPosition = new Vector2(0f, -10f);
            iconRect.sizeDelta = new Vector2(52f, 44f);

            Text label = CreateText(go.transform, "Label", "", bodyFont, 20, Ink, TextAnchor.MiddleCenter, FontStyle.Normal);
            label.rectTransform.anchorMin = new Vector2(0f, 0f);
            label.rectTransform.anchorMax = new Vector2(1f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 0f);
            label.rectTransform.anchoredPosition = new Vector2(0f, 4f);
            label.rectTransform.sizeDelta = new Vector2(0f, 30f);

            SlotCardView view = go.AddComponent<SlotCardView>();
            view.Setup(this, index, background, outline, label, icon);
            return view;
        }

        private void CreateLockedCard(RectTransform row, string label)
        {
            GameObject go = new GameObject("Locked" + label, typeof(RectTransform));
            go.transform.SetParent(row, false);

            Image background = go.AddComponent<Image>();
            background.color = Paper;
            background.raycastTarget = false;
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = Line;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = false;
            outline.enabled = true;

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.flexibleWidth = 0.59f;
            le.preferredWidth = 0f;
            le.minWidth = 0f;

            Text lockText = CreateText(go.transform, "LockPlaceholder", "锁", bodyFont, 19, InkSub, TextAnchor.MiddleCenter, FontStyle.Bold);
            lockText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            lockText.rectTransform.anchorMax = new Vector2(1f, 1f);
            lockText.rectTransform.offsetMin = new Vector2(0f, 0f);
            lockText.rectTransform.offsetMax = new Vector2(0f, -8f);

            Text title = CreateText(go.transform, "Label", label, bodyFont, 19, InkSub, TextAnchor.MiddleCenter, FontStyle.Normal);
            title.rectTransform.anchorMin = new Vector2(0f, 0f);
            title.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            title.rectTransform.offsetMin = new Vector2(0f, 2f);
            title.rectTransform.offsetMax = new Vector2(0f, 0f);
        }

        private void BuildGhost()
        {
            ghostRoot = new GameObject("DragGhost", typeof(RectTransform));
            ghostRoot.transform.SetParent(uiRoot.transform, false);
            ghostRect = ghostRoot.GetComponent<RectTransform>();
            ghostRect.anchorMin = new Vector2(0.5f, 0.5f);
            ghostRect.anchorMax = new Vector2(0.5f, 0.5f);
            ghostRect.pivot = new Vector2(0.5f, 0.5f);
            ghostRect.sizeDelta = new Vector2(250f, 122f);
            ghostImage = ghostRoot.AddComponent<Image>();
            ghostImage.color = Back;
            ghostImage.raycastTarget = false;
            Outline outline = ghostRoot.AddComponent<Outline>();
            outline.effectColor = Leaf;
            outline.effectDistance = new Vector2(3f, -3f);
            outline.useGraphicAlpha = false;

            ghostIcon = CreateImage(ghostRoot.transform, "IconPlaceholder", IconPalette[0], null);
            ghostIcon.raycastTarget = false;
            ghostIcon.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            ghostIcon.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            ghostIcon.rectTransform.pivot = new Vector2(0.5f, 1f);
            ghostIcon.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            ghostIcon.rectTransform.sizeDelta = new Vector2(52f, 44f);

            ghostLabel = CreateText(ghostRoot.transform, "Label", "", bodyFont, 20, Leaf, TextAnchor.MiddleCenter, FontStyle.Bold);
            ghostLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            ghostLabel.rectTransform.anchorMax = new Vector2(1f, 0f);
            ghostLabel.rectTransform.pivot = new Vector2(0.5f, 0f);
            ghostLabel.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            ghostLabel.rectTransform.sizeDelta = new Vector2(0f, 30f);

            ghostRoot.SetActive(false);
        }

        // -----------------------------------------------------------------
        // Cover
        // -----------------------------------------------------------------

        private void BuildCoverUi()
        {
            Image cover = CreatePanel(uiRoot.transform, "CoverRoot", CoverBg);
            cover.raycastTarget = true;
            coverRoot = cover.gameObject;
            Stretch(cover.rectTransform, 0f, 0f, 0f, 0f);

            Text kicker = CreateText(coverRoot.transform, "Kicker", "阿禾与月灵", titleFont, 28, GoldLight, TextAnchor.MiddleCenter, FontStyle.Normal);
            CenterAt(kicker.rectTransform, 0f, 352f, 900f, 42f);

            Text heading = CreateText(coverRoot.transform, "Heading", "你怎么没长高", titleFont, 88, TitleLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            CenterAt(heading.rectTransform, 0f, 250f, 1400f, 130f);

            Image art = CreatePanel(coverRoot.transform, "CoverArtPlaceholder", Night);
            CenterAt(art.rectTransform, 0f, 6f, 1180f, 392f);
            Outline artOutline = art.gameObject.AddComponent<Outline>();
            artOutline.effectColor = new Color(0.78f, 0.64f, 0.4f, 0.55f);
            artOutline.effectDistance = new Vector2(2f, -2f);
            artOutline.useGraphicAlpha = false;
            Text artText = CreateText(art.transform, "PlaceholderText", "封面插画占位\n月夜 · 老屋 · 月桂", titleFont, 34, GoldLight, TextAnchor.MiddleCenter, FontStyle.Normal);
            Stretch(artText.rectTransform, 20f, 20f, 20f, 20f);

            Text quote = CreateText(coverRoot.transform, "Quote", "“月桂开花那晚，我们再拍一张，好吗？”", titleFont, 28, Hex("#ffedc5"), TextAnchor.MiddleCenter, FontStyle.Normal);
            CenterAt(quote.rectTransform, 0f, -238f, 1400f, 54f);

            RectTransform actions = CreateRect(coverRoot.transform, "StartActions");
            CenterAt(actions, 0f, -330f, 520f, 64f);
            HorizontalLayoutGroup actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 16f;
            actionLayout.childAlignment = TextAnchor.MiddleCenter;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = false;
            actionLayout.childForceExpandHeight = true;

            Button start = CreateButton(actions, "StartButton", "开始游戏", bodyFont, 27, Hex("#edbb6a"), Hex("#342c25"), Hex("#80532f"), ShowGame);
            LayoutElement startLe = start.gameObject.AddComponent<LayoutElement>();
            startLe.preferredWidth = 240f;
            startLe.flexibleWidth = 0f;
            Button guide = CreateButton(actions, "CoverGuideButton", "怎么玩", bodyFont, 26, Hex("#102239"), Hex("#faddaa"), Hex("#b99b67"), OpenRules);
            LayoutElement guideLe = guide.gameObject.AddComponent<LayoutElement>();
            guideLe.preferredWidth = 200f;
            guideLe.flexibleWidth = 0f;
        }

        // -----------------------------------------------------------------
        // Rules modal
        // -----------------------------------------------------------------

        private void BuildRulesUi()
        {
            Image overlay = CreatePanel(uiRoot.transform, "RulesRoot", new Color(0.03f, 0.10f, 0.16f, 0.86f));
            overlay.raycastTarget = true;
            rulesRoot = overlay.gameObject;
            Stretch(overlay.rectTransform, 0f, 0f, 0f, 0f);

            Image dialog = CreatePanel(rulesRoot.transform, "RulesDialog", Hex("#f8f1dd"));
            dialog.raycastTarget = true;
            CenterAt(dialog.rectTransform, 0f, 0f, 920f, 760f);
            Outline dialogOutline = dialog.gameObject.AddComponent<Outline>();
            dialogOutline.effectColor = Hex("#d4b06b");
            dialogOutline.effectDistance = new Vector2(2f, -2f);
            dialogOutline.useGraphicAlpha = false;

            Text heading = CreateText(dialog.transform, "Title", "六十年，五次相见", titleFont, 38, Hex("#1a4d49"), TextAnchor.MiddleLeft, FontStyle.Bold);
            heading.rectTransform.anchorMin = new Vector2(0f, 1f);
            heading.rectTransform.anchorMax = new Vector2(1f, 1f);
            heading.rectTransform.pivot = new Vector2(0.5f, 1f);
            heading.rectTransform.anchoredPosition = new Vector2(0f, -28f);
            heading.rectTransform.sizeDelta = new Vector2(-84f, 56f);

            string body =
                "六岁的阿禾和不会长大的月灵拍了张合照。他们约好，等月桂开花，再回到院里拍一张。\n\n" +
                "<color=#12564e><b>你来安排月灵每次赴约要做的事。</b></color>把童年和花开的两张照片放进同一副相框，就能完成约定。\n\n" +
                "· 栽下月桂，整整<color=#12564e><b>五十年后</b></color>，它只开一夜。\n" +
                "· 先取回童年旧照。木匠要照它的尺寸做相框，拍合影时也要对照两人当年的位置。\n" +
                "· 月光底片取出后能用<color=#12564e><b>十年</b></color>，第十年仍能拍照。\n\n" +
                "拖动中间的卡片交换位置。点选卡片后用下方按钮观察阿禾，点击上方「运行时间轴」让月灵赴约。每次运行都从六岁那年重新开始。\n\n" +
                "用 Tab 选中卡片，按 Shift 和左右方向键换位。播放时按空格暂停或继续，按 Esc 返回排列。";
            Text bodyText = CreateText(dialog.transform, "Body", body, bodyFont, 23, Hex("#263e44"), TextAnchor.UpperLeft, FontStyle.Normal);
            bodyText.supportRichText = true;
            bodyText.lineSpacing = 1.08f;
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            bodyText.rectTransform.anchorMin = new Vector2(0f, 0f);
            bodyText.rectTransform.anchorMax = new Vector2(1f, 1f);
            bodyText.rectTransform.offsetMin = new Vector2(42f, 96f);
            bodyText.rectTransform.offsetMax = new Vector2(-42f, -96f);

            Button ok = CreateButton(dialog.transform, "OkButton", "知道了", bodyFont, 24, Hex("#edbb6a"), Hex("#342c25"), Hex("#80532f"), CloseRules);
            ok.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0f);
            ok.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0f);
            ok.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            ok.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 28f);
            ok.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 54f);

            rulesRoot.SetActive(false);
        }

        // -----------------------------------------------------------------
        // State refresh
        // -----------------------------------------------------------------

        private void RefreshView(LevelConfig config)
        {
            LevelController.Phase phase = controller.CurrentPhase;
            bool choosing = phase == LevelController.Phase.Choosing;
            bool previewing = controller.IsPreviewing;
            bool editing = choosing && !previewing;
            bool underway = phase == LevelController.Phase.Playing;
            bool ended = phase == LevelController.Phase.Settled;
            int count = config.nodes != null ? config.nodes.Count : 0;

            int activeSlot = -1;
            if (choosing) activeSlot = previewing ? controller.CurrentNodeIndex : controller.SelectedSlot;
            else if (underway) activeSlot = controller.CurrentNodeIndex;

            for (int i = 0; i < cards.Count && i < count; i++)
            {
                string id = controller.GetSelection(i);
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
                if (draggingSlot >= 0 && hoverSlot == i && i != draggingSlot)
                {
                    bg = Blend(Back, Fruit, 0.4f);
                    border = Gold;
                    width = 2.4f;
                }
                if (draggingSlot == i) bg = new Color(bg.r, bg.g, bg.b, 0.55f);
                cards[i].SetStyle(label, bg, fg, border, width, iconColor);
            }

            for (int i = 0; i < ageTexts.Count; i++)
            {
                ageTexts[i].color = activeSlot == i ? Leaf : Gold;
            }

            runButtonText.text = underway ? "■ 停止运行" : ended ? "▶ 再运行一次" : "▶ 运行时间轴";

            lookGroup.gameObject.SetActive(editing);
            ageNoteText.gameObject.SetActive(editing);
            transportGroup.gameObject.SetActive(!editing);
            if (!editing)
            {
                transportText.text = previewing ? "停止预览" : underway ? "返回排列" : ended ? (controller.LastSuccess ? "再试一次" : "重新排列") : "返回排列";
            }

            bool canPreview = choosing && controller.SelectedSlot >= 0;
            fromStartButton.interactable = canPreview;
            continueButton.interactable = canPreview;
            Color previewBg = canPreview ? Back : new Color(0.78f, 0.76f, 0.7f, 0.5f);
            fromStartImage.color = previewBg;
            continueImage.color = previewBg;

            modeBadgeText.text = BuildModeText(config, activeSlot, previewing, underway, ended);
            readoutText.text = BuildReadoutText(config, previewing, underway, ended);
            hintText.text = BuildHintText(config, previewing, underway, ended);
            UpdateAltTexts(config);
        }

        private string BuildModeText(LevelConfig config, int activeSlot, bool previewing, bool underway, bool ended)
        {
            int count = config.nodes != null ? config.nodes.Count : 0;
            if (count == 0) return "观察";
            if (underway)
            {
                if (controller.CurrentStage == "Opening") return AgeLabel(config, 0) + " · 约定";
                if (controller.CurrentStage == "Ending") return AgeLabel(config, count - 1) + " · 相册";
                int i = controller.CurrentNodeIndex;
                if (i >= 0 && i < count)
                    return AgeLabel(config, i) + " · " + TimelineLabel(config, controller.GetSelection(i));
                return AgeLabel(config, 0) + " · 约定";
            }
            if (ended)
            {
                return AgeLabel(config, count - 1) + " · " + (controller.LastSuccess ? "两张合影" : "相册缺页");
            }
            int slot = previewing ? controller.CurrentNodeIndex : controller.SelectedSlot;
            if (slot < 0) slot = 0;
            slot = Mathf.Clamp(slot, 0, count - 1);
            string selectedTitle = TimelineLabel(config, controller.GetSelection(Mathf.Clamp(controller.SelectedSlot, 0, count - 1)));
            return "观察 · " + selectedTitle + " · " + AgeLabel(config, slot);
        }

        private string BuildReadoutText(LevelConfig config, bool previewing, bool underway, bool ended)
        {
            int count = config.nodes != null ? config.nodes.Count : 0;
            if (count == 0) return string.Empty;
            if (underway)
            {
                if (controller.CurrentStage == "Opening") return "“月桂开花那晚，我们再拍一张，好吗？”";
                if (controller.CurrentStage == "Ending") return "“这么多年了，你怎么一点也没长高呀？”";
                int i = Mathf.Clamp(controller.CurrentNodeIndex, 0, count - 1);
                string title = TimelineLabel(config, controller.GetSelection(i));
                return SceneLine(title, i);
            }
            if (ended) return controller.LastSuccess ? "“这么多年了，你怎么一点也没长高呀？”" : "相册还缺一页。";
            int slot = previewing ? controller.CurrentNodeIndex : controller.SelectedSlot;
            if (slot < 0) slot = 0;
            slot = Mathf.Clamp(slot, 0, count - 1);
            string selectedTitle = TimelineLabel(config, controller.GetSelection(Mathf.Clamp(controller.SelectedSlot, 0, count - 1)));
            return SceneLine(selectedTitle, slot);
        }

        private string BuildHintText(LevelConfig config, bool previewing, bool underway, bool ended)
        {
            int count = config.nodes != null ? config.nodes.Count : 0;
            if (underway) return "正在运行时间轴";
            if (previewing)
            {
                string title = TimelineLabel(config, controller.GetSelection(Mathf.Clamp(controller.SelectedSlot, 0, Mathf.Max(0, count - 1))));
                return "只看「" + title + "」· 月灵不在场";
            }
            if (ended) return controller.LastSuccess ? "约定达成 · 还有另一年能赴约" : "试试把两张卡片换个位置";
            return "预览时月灵不会出现";
        }

        private void UpdateAltTexts(LevelConfig config)
        {
            bool planted = HasRaisedFlagForTitle(config, "种月桂");
            bool film = HasRaisedFlagForTitle(config, "取底片");
            budText.text = "<color=#116459><b>月桂</b></color>  " + (planted ? "已种下（6 岁）" : "未种下");
            emberText.text = "<color=#864f20><b>底片</b></color>  " + (film ? "已取出（46 岁）" : "未取出");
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
                        if (controller.ActiveFlags.Contains(node.flagsToRaise[f])) return true;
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
        // Pointer / drag handlers (called by SlotCardView)
        // -----------------------------------------------------------------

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
            string label = TimelineLabel(config, id);
            Color color = TimelineColor(config, id);
            ghostImage.color = Blend(Back, Leaf, 0.1f);
            ghostIcon.color = color;
            ghostLabel.text = label;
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

        // -----------------------------------------------------------------
        // Button handlers
        // -----------------------------------------------------------------

        private void OnRunButtonClicked()
        {
            if (controller == null) return;
            if (controller.CurrentPhase == LevelController.Phase.Playing) controller.ReturnToEditing();
            else controller.ConfirmSelection();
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

        private void ShowGame()
        {
            if (coverRoot != null) coverRoot.SetActive(false);
        }

        private void ShowCover()
        {
            CloseRules();
            if (controller != null) controller.ReturnToEditing();
            if (coverRoot != null) coverRoot.SetActive(true);
        }

        private void OpenRules()
        {
            if (rulesRoot == null) return;
            if (!rulesOpen)
            {
                timeScaleBeforeRules = Time.timeScale;
                if (timeScaleBeforeRules <= 0f) timeScaleBeforeRules = 1f;
                Time.timeScale = 0f;
                rulesOpen = true;
            }
            rulesRoot.SetActive(true);
            rulesRoot.transform.SetAsLastSibling();
        }

        private void CloseRules()
        {
            if (rulesRoot == null) return;
            rulesRoot.SetActive(false);
            if (rulesOpen)
            {
                rulesOpen = false;
                Time.timeScale = timeScaleBeforeRules;
            }
        }

        // -----------------------------------------------------------------
        // Helpers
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

        private void InitFonts()
        {
            titleFont = Font.CreateDynamicFontFromOSFont(new[] { "KaiTi", "STKaiti", "SimSun", "Microsoft YaHei" }, 32);
            if (titleFont == null) titleFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bodyFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "PingFang SC", "SimHei", "Arial" }, 24);
            if (bodyFont == null) bodyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void CreateCircleSprite()
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float radius = 30.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 31.5f;
                    float dy = y - 31.5f;
                    pixels[y * size + x] = dx * dx + dy * dy <= radius * radius
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(255, 255, 255, 0);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            circleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private Image CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Image CreateImage(Transform parent, string name, Color color, Sprite sprite)
        {
            Image image = CreatePanel(parent, name, color);
            if (sprite != null) image.sprite = sprite;
            return image;
        }

        private RectTransform CreateRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private Text CreateText(Transform parent, string name, string content, Font font, int fontSize, Color color, TextAnchor anchor, FontStyle style)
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

        private Button CreateButton(Transform parent, string name, string label, Font font, int fontSize, Color bg, Color fg, Color border, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = bg;
            image.raycastTarget = true;
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(1.6f, -1.6f);
            outline.useGraphicAlpha = false;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            Text text = CreateText(go.transform, "Label", label, font, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(text.rectTransform, 6f, 6f, 0f, 0f);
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

        private void TopStretch(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(-(left + right), height);
        }

        private void BottomStretch(RectTransform rect, float left, float right, float bottom, float height)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, bottom);
            rect.sizeDelta = new Vector2(-(left + right), height);
        }

        private void CenterIn(RectTransform rect, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);
        }

        private void CenterAt(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private void AnchorLeftMiddle(RectTransform rect, float x, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(width, height);
        }

        private void AnchorRightMiddle(RectTransform rect, float x, float width, float height)
        {
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(width, height);
        }

        private void AnchorTopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
