using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>轮盘里的一个圆形选项按钮。只负责显示和把点击转发给 StartMenuView。</summary>
    public class StartMenuOptionView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Image m_background;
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

        public void Bind(Sprite icon)
        {
            if (m_background != null && icon != null) m_background.sprite = icon;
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

        public void OnPointerClick(PointerEventData eventData)
        {
            if (m_owner != null) m_owner.ClickOption(this);
        }
    }
}
