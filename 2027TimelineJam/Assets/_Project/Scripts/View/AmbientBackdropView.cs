using UnityEngine;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>
    /// HUD 最底层的大背景。只把关卡展示数据里的固定背景图套到 UGUI Image 上，
    /// 由 Image 上的模糊材质负责虚化；核心场景/UI 都在它之上，不参与遮罩。
    /// </summary>
    public class AmbientBackdropView : MonoBehaviour
    {
        private static readonly int TexelSizeId = Shader.PropertyToID("_TexelSize");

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

            // 模糊材质按源贴图像素计算抽样步长；Image 的材质不经过 Renderer，_MainTex_TexelSize 不保证可用，
            // 所以这里显式写入 1/尺寸，换背景图时模糊强度保持稳定。
            Texture texture = sprite.texture;
            Material material = m_backgroundImage.material;
            if (texture != null && material != null)
            {
                Vector4 texelSize = new Vector4(1f / texture.width, 1f / texture.height, texture.width, texture.height);
                if (material.GetVector(TexelSizeId) != texelSize) material.SetVector(TexelSizeId, texelSize);
            }
        }
    }
}
