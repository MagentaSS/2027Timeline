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
        private Outline outline;
        private Text labelText;
        private Image iconImage;

        public RectTransform RectTransform { get; private set; }

        public void Setup(SelectionUI owner, int slotIndex, Image background, Outline outline, Text labelText, Image iconImage)
        {
            this.owner = owner;
            this.slotIndex = slotIndex;
            this.background = background;
            this.outline = outline;
            this.labelText = labelText;
            this.iconImage = iconImage;
            RectTransform = GetComponent<RectTransform>();
        }

        public void SetStyle(string label, Color backgroundColor, Color textColor, Color outlineColor, float outlineWidth, Color iconColor)
        {
            if (background != null) background.color = backgroundColor;
            if (labelText != null)
            {
                labelText.text = label;
                labelText.color = textColor;
            }
            if (outline != null)
            {
                outline.enabled = true;
                outline.effectColor = outlineColor;
                outline.effectDistance = new Vector2(outlineWidth, -outlineWidth);
            }
            if (iconImage != null) iconImage.color = iconColor;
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
