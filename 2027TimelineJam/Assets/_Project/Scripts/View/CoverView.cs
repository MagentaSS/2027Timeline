using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>封面屏幕。只负责展示 LevelPresentation 的封面数据和转发按钮点击。</summary>
    public class CoverView : MonoBehaviour
    {
        [SerializeField] private TMP_Text m_kicker;
        [SerializeField] private TMP_Text m_heading;
        [SerializeField] private TMP_Text m_quote;
        [SerializeField] private Image m_art;
        [SerializeField] private Button m_startButton;
        [SerializeField] private Button m_guideButton;

        public event Action StartRequested;
        public event Action GuideRequested;

        private void Awake()
        {
            if (m_startButton != null) m_startButton.onClick.AddListener(RaiseStart);
            if (m_guideButton != null) m_guideButton.onClick.AddListener(RaiseGuide);
        }

        public void Bind(LevelPresentation presentation)
        {
            if (presentation == null) return;
            if (m_kicker != null) m_kicker.text = presentation.kicker ?? string.Empty;
            if (m_heading != null) m_heading.text = presentation.coverTitle ?? string.Empty;
            if (m_quote != null) m_quote.text = presentation.coverQuote ?? string.Empty;
            if (m_art != null)
            {
                m_art.sprite = presentation.coverSprite;
                m_art.color = presentation.coverSprite != null ? Color.white : new Color(0.08f, 0.15f, 0.22f, 1f);
                m_art.preserveAspect = true;
            }
        }

        public void Show()
        {
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void RaiseStart()
        {
            StartRequested?.Invoke();
        }

        private void RaiseGuide()
        {
            GuideRequested?.Invoke();
        }
    }
}
