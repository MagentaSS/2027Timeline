using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>
    /// 开始菜单的循环选项：左右箭头切换，只有停在中间的那一项可以点击进入。
    /// 所有选项节点都是 StartMenuPanel Prefab 里摆好的 StartMenuOptionView 实例，不在运行时创建 UI。
    /// </summary>
    public class StartMenuView : MonoBehaviour
    {
        [SerializeField] private StartMenuConfig m_config;
        [SerializeField] private TMP_Text m_kicker;
        [SerializeField] private TMP_Text m_title;
        [SerializeField] private TMP_Text m_hint;
        [SerializeField] private Image m_background;
        [SerializeField] private Button m_previousButton;
        [SerializeField] private Button m_nextButton;
        [SerializeField] private List<StartMenuOptionView> m_options = new List<StartMenuOptionView>();
        [Min(1f)] [SerializeField] private float m_optionSpacing = 170f;
        [Min(0.01f)] [SerializeField] private float m_snapSmoothTime = 0.18f;

        public event Action<string> OptionActivated;

        private int m_activeCount;
        private float m_scroll;
        private float m_targetScroll;
        private float m_snapVelocity;
        private bool m_snapping;

        public int SelectedIndex
        {
            get
            {
                if (m_activeCount <= 0) return -1;
                int index = Mathf.RoundToInt(m_scroll) % m_activeCount;
                if (index < 0) index += m_activeCount;
                return index;
            }
        }

        public string SelectedOptionId
        {
            get
            {
                int index = SelectedIndex;
                if (m_config == null || index < 0 || index >= m_config.options.Count) return string.Empty;
                return m_config.options[index].id ?? string.Empty;
            }
        }

        private void Awake()
        {
            if (m_config != null) Bind(m_config);
            if (m_previousButton != null) m_previousButton.onClick.AddListener(SelectPrevious);
            if (m_nextButton != null) m_nextButton.onClick.AddListener(SelectNext);
        }

        private void OnDestroy()
        {
            if (m_previousButton != null) m_previousButton.onClick.RemoveListener(SelectPrevious);
            if (m_nextButton != null) m_nextButton.onClick.RemoveListener(SelectNext);
        }

        public void Bind(StartMenuConfig config)
        {
            m_config = config;
            if (config == null) return;

            if (m_kicker != null) m_kicker.text = config.kicker ?? string.Empty;
            if (m_title != null) m_title.text = config.title ?? string.Empty;
            if (m_hint != null) m_hint.text = config.hint ?? string.Empty;
            if (m_background != null)
            {
                m_background.sprite = config.backgroundSprite;
                m_background.color = config.backgroundSprite != null ? Color.white : new Color(0.04f, 0.10f, 0.18f, 1f);
                m_background.preserveAspect = true;
            }

            int configured = config.options != null ? config.options.Count : 0;
            m_activeCount = Mathf.Min(configured, m_options.Count);
            if (configured > m_options.Count)
            {
                Debug.LogWarning($"[StartMenu] Config has {configured} options but prefab only has {m_options.Count} slices.", this);
            }

            for (int i = 0; i < m_options.Count; i++)
            {
                StartMenuOptionView option = m_options[i];
                if (option == null) continue;
                bool active = i < m_activeCount;
                option.gameObject.SetActive(active);
                if (active) option.Bind(config.options[i].icon);
            }

            if (m_activeCount <= 0)
            {
                m_scroll = 0f;
                m_targetScroll = 0f;
                m_snapping = false;
                m_snapVelocity = 0f;
                return;
            }

            m_scroll = Mathf.Repeat(config.initialIndex, m_activeCount);
            m_targetScroll = m_scroll;
            m_snapping = false;
            m_snapVelocity = 0f;
            LayoutOptions();
        }

        private void Update()
        {
            if (m_activeCount <= 0 || !m_snapping) return;

            m_scroll = Mathf.SmoothDamp(
                m_scroll, m_targetScroll, ref m_snapVelocity,
                Mathf.Max(0.01f, m_snapSmoothTime), Mathf.Infinity, Time.unscaledDeltaTime);

            if (Mathf.Abs(m_scroll - m_targetScroll) <= 0.002f)
            {
                m_scroll = m_targetScroll;
                m_snapping = false;
                m_snapVelocity = 0f;
                m_scroll = Mathf.Repeat(m_scroll, m_activeCount);
                m_targetScroll = m_scroll;
            }
            LayoutOptions();
        }

        private void LayoutOptions()
        {
            if (m_activeCount <= 0) return;

            float half = m_activeCount * 0.5f;
            float fadeEnd = Mathf.Min(1.45f, half);
            float fadeStart = Mathf.Max(0.05f, fadeEnd - 0.5f);
            for (int i = 0; i < m_activeCount; i++)
            {
                StartMenuOptionView option = m_options[i];
                if (option == null) continue;

                float offset = Mathf.Repeat(i - m_scroll + half, m_activeCount) - half;
                float abs = Mathf.Abs(offset);
                float edgeFade = Mathf.Clamp01((fadeEnd - abs) / Mathf.Max(0.0001f, fadeEnd - fadeStart));
                float depthDim = Mathf.Lerp(1f, 0.62f, Mathf.InverseLerp(0.7f, fadeEnd, abs));
                float alpha = edgeFade * depthDim;
                float scale = Mathf.Lerp(1.08f, 0.92f, Mathf.Clamp01(abs));
                option.SetVisual(new Vector2(offset * m_optionSpacing, 0f), scale, alpha);
            }
        }

        public void SelectPrevious()
        {
            StepSelection(-1);
        }

        public void SelectNext()
        {
            StepSelection(1);
        }

        private void StepSelection(int direction)
        {
            if (m_activeCount < 2) return;
            // 连续点击时以目标格为基准继续走，避免基于尚未完成的中间位置回弹。
            m_targetScroll = Mathf.Round(m_targetScroll) + direction;
            m_snapping = true;
            m_snapVelocity = 0f;
        }

        public void ClickOption(StartMenuOptionView option)
        {
            // 只有停在中间且已经吸附完成的选项可以进入；两侧半露的选项只作展示。
            if (m_snapping) return;
            int index = m_options.IndexOf(option);
            if (index >= 0 && index == SelectedIndex) ActivateOption(index);
        }

        /// <summary>Trigger an option directly. Kept public for keyboard/automation and future flow code.</summary>
        public void ActivateOption(int index)
        {
            if (m_config == null || index < 0 || index >= m_activeCount) return;
            StartMenuOptionConfig option = m_config.options[index];
            if (option == null) return;
            OptionActivated?.Invoke(option.id);
        }
    }
}
