using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>SlotCard.prefab 上的交互组件：把点击/拖拽转发给父级的 SelectionUI。</summary>
    public class SlotCardView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("同一 Prefab 的五个实例在场景里改这个编号")]
        [SerializeField] private int m_slotIndex;

        [Header("Prefab 内部引用")]
        [SerializeField] private Image m_background;
        [SerializeField] private Image m_icon;
        [SerializeField] private Outline m_outline;
        [SerializeField] private TMP_Text m_label;

        private SelectionUI m_owner;
        private RectTransform m_rectTransform;

        public RectTransform RectTransform
        {
            get
            {
                if (m_rectTransform == null) m_rectTransform = GetComponent<RectTransform>();
                return m_rectTransform;
            }
        }

        public int SlotIndex { get { return m_slotIndex; } }

        private void Awake()
        {
            m_rectTransform = GetComponent<RectTransform>();
            m_owner = GetComponentInParent<SelectionUI>();
        }

        public void SetStyle(string label, Color backgroundColor, Color textColor, Color outlineColor, float outlineWidth, Color iconColor, Sprite iconSprite)
        {
            if (m_background != null) m_background.color = backgroundColor;
            if (m_label != null)
            {
                m_label.text = label;
                m_label.color = textColor;
            }
            if (m_outline != null)
            {
                m_outline.enabled = true;
                m_outline.effectColor = outlineColor;
                m_outline.effectDistance = new Vector2(outlineWidth, -outlineWidth);
            }
            if (m_icon != null)
            {
                m_icon.sprite = iconSprite;
                m_icon.color = iconSprite != null ? Color.white : iconColor;
                m_icon.preserveAspect = true;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (m_owner != null) m_owner.HandleCardClick(m_slotIndex);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (m_owner != null) m_owner.HandleDragStart(m_slotIndex, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (m_owner != null) m_owner.HandleDrag(m_slotIndex, eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (m_owner != null) m_owner.HandleDragEnd(m_slotIndex, eventData);
        }
    }
}
