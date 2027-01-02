using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>中间场景展示面板：背景、场景图、观察徽标和读白。</summary>
    public class StagePanelView : MonoBehaviour
    {
        [SerializeField] private Image m_stageImage;
        [SerializeField] private TMP_Text m_modeBadge;
        [SerializeField] private TMP_Text m_readout;

        private LevelPresentation m_presentation;

        public void Bind(LevelPresentation presentation)
        {
            m_presentation = presentation;
        }

        public void SetModeText(string text)
        {
            if (m_modeBadge != null) m_modeBadge.text = text ?? string.Empty;
        }

        public void SetReadout(string text)
        {
            if (m_readout != null) m_readout.text = text ?? string.Empty;
        }

        public void ShowSprite(Sprite sprite)
        {
            if (m_stageImage != null && sprite != null) m_stageImage.sprite = sprite;
        }

        public void ShowStage(string timelineId, int stageIndex, int wind)
        {
            if (m_stageImage == null || m_presentation == null) return;
            LevelTimelinePresentation entry = m_presentation.FindTimeline(timelineId);
            if (entry == null) return;
            System.Collections.Generic.List<Sprite> list = entry.stages;
            if (wind == 1 && entry.windyStages != null && entry.windyStages.Count == 5)
                list = entry.windyStages;
            if (list == null || list.Count == 0) return;
            Sprite sprite = list[Mathf.Clamp(stageIndex, 0, list.Count - 1)];
            if (sprite != null) m_stageImage.sprite = sprite;
        }
    }
}
