using UnityEngine;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>
    /// HUD 最底层的大背景。只把关卡展示数据里的固定背景图套到 UGUI Image 上，
    /// 磨砂覆盖层和核心场景/UI 都在它之上，不参与遮罩。
    /// </summary>
    public class AmbientBackdropView : MonoBehaviour
    {
        [SerializeField] private Image m_backgroundImage;
        [SerializeField] private AspectRatioFitter m_aspectFitter;

        public void Bind(LevelPresentation presentation)
        {
            if (presentation == null || m_backgroundImage == null) return;
            Sprite sprite = presentation.ambientBackgroundSprite;
            if (sprite == null) return;

            m_backgroundImage.sprite = sprite;
            if (m_aspectFitter != null)
            {
                Rect rect = sprite.rect;
                if (rect.height > 0.01f) m_aspectFitter.aspectRatio = rect.width / rect.height;
            }
        }
    }
}
