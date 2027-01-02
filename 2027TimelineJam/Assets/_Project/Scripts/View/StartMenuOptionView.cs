using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>轮盘里的一个选项切片。只把点击/拖拽转发给 StartMenuView。</summary>
    public class StartMenuOptionView : MonoBehaviour,
        IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        [SerializeField] private Image m_background;
        [SerializeField] private Outline m_outline;
        [SerializeField] private TMP_Text m_label;
        [SerializeField] private TMP_Text m_subtitle;
        [SerializeField] private CanvasGroup m_group;

        private StartMenuView m_owner;
        private RectTransform m_rect;

        public RectTransform RectTransform
        {
            get
            {
                if (m_rect == null) m_rect = GetComponent<RectTransform>();
                return m_rect;
            }
        }

        private void Awake()
        {
            m_rect = GetComponent<RectTransform>();
            m_owner = GetComponentInParent<StartMenuView>();
            if (m_group == null) m_group = GetComponent<CanvasGroup>();
        }

        public void Bind(string label, string subtitle)
        {
            if (m_label != null) m_label.text = label ?? string.Empty;
            if (m_subtitle != null) m_subtitle.text = subtitle ?? string.Empty;
        }

        public void SetVisual(Vector2 anchoredPosition, float scale, float alpha)
        {
            RectTransform localRect = RectTransform;
            localRect.anchoredPosition = anchoredPosition;
            localRect.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            if (m_group != null)
            {
                m_group.alpha = Mathf.Clamp01(alpha);
                m_group.blocksRaycasts = m_group.alpha > 0.05f;
            }
        }

        public void SetBackgroundColor(Color color)
        {
            if (m_background != null) m_background.color = color;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (m_owner != null) m_owner.NotifyPointerDown();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (m_owner != null) m_owner.BeginDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (m_owner != null) m_owner.Drag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (m_owner != null) m_owner.EndDrag(eventData);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (m_owner != null) m_owner.ClickOption(this);
        }
    }
}
