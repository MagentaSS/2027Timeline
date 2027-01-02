using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>
    /// 一条由 Prefab 搭好的回看进度条，只负责把点击/拖动换算成 0..1 的数值。
    /// 真正的运行时间跳转仍由 LevelController 处理。
    /// </summary>
    public class ProgressBarView : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        [SerializeField] private RectTransform m_track;
        [SerializeField] private RectTransform m_fill;
        [SerializeField] private RectTransform m_handle;
        [SerializeField] private Image m_fillImage;

        public event Action<float> ValueChanged;

        private Canvas m_canvas;
        private float m_value;

        private void Awake()
        {
            m_canvas = GetComponentInParent<Canvas>();
            if (m_track == null) m_track = GetComponent<RectTransform>();
        }

        public void SetValueWithoutNotify(float normalizedValue)
        {
            m_value = Mathf.Clamp01(normalizedValue);
            if (m_fill != null)
            {
                m_fill.anchorMin = new Vector2(0f, 0f);
                m_fill.anchorMax = new Vector2(m_value, 1f);
                m_fill.offsetMin = Vector2.zero;
                m_fill.offsetMax = Vector2.zero;
            }
            if (m_handle != null && m_track != null)
            {
                float width = m_track.rect.width;
                m_handle.anchoredPosition = new Vector2(m_value * width, 0f);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            UpdateFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateFromPointer(eventData);
        }

        private void UpdateFromPointer(PointerEventData eventData)
        {
            if (m_track == null) return;
            Camera eventCamera = m_canvas != null && m_canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? m_canvas.worldCamera
                : null;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(m_track, eventData.position, eventCamera, out local))
                return;
            Rect rect = m_track.rect;
            float normalized = Mathf.InverseLerp(rect.xMin, rect.xMax, local.x);
            SetValueWithoutNotify(normalized);
            ValueChanged?.Invoke(m_value);
        }
    }
}
