using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>uGUI pointer/drag adapter for one adjustable slot card.</summary>
    public class SlotCardView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private SelectionUI owner;
        private int slotIndex;
        private Image background;
        private Outline highlight;
        private Text labelText;

        public RectTransform RectTransform { get; private set; }

        public void Setup(SelectionUI owner, int slotIndex, Image background, Outline highlight, Text labelText)
        {
            this.owner = owner;
            this.slotIndex = slotIndex;
            this.background = background;
            this.highlight = highlight;
            this.labelText = labelText;
            RectTransform = GetComponent<RectTransform>();
        }

        public void SetContent(string label, Color color)
        {
            if (background != null) background.color = color;
            if (labelText != null) labelText.text = label;
        }

        public void SetHighlight(bool on, Color color)
        {
            if (highlight == null) return;
            highlight.enabled = on;
            if (on) highlight.effectColor = color;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (owner != null) owner.HandleCardClick(slotIndex);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (owner != null) owner.HandleDragStart(slotIndex, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (owner != null) owner.HandleDrag(slotIndex, eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (owner != null) owner.HandleDragEnd(slotIndex, eventData);
        }
    }
}
