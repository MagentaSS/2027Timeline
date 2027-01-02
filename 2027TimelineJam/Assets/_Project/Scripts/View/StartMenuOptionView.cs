using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>轮盘里的一个圆形选项按钮。只负责显示和把点击转发给 StartMenuView。</summary>
    public class StartMenuOptionView : MonoBehaviour, IPointerClickHandler
    {
        private static readonly int FadeSideId = Shader.PropertyToID("_FadeSide");
        private static readonly int FadeStrengthId = Shader.PropertyToID("_FadeStrength");
        private static readonly int FadeRatioId = Shader.PropertyToID("_FadeRatio");
        private static readonly int UVRectId = Shader.PropertyToID("_UVRect");

        [SerializeField] private Image m_background;
        [SerializeField] private CanvasGroup m_group;

        private StartMenuView m_owner;
        private RectTransform m_rect;
        private Material m_sourceMaterial;
        private Material m_fadeMaterial;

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
            EnsureFadeMaterial();
        }

        private void EnsureFadeMaterial()
        {
            if (m_fadeMaterial != null || m_background == null) return;
            if (m_background != null && m_background.material != null)
            {
                // 每个选项要有自己的左右状态，所以运行时复制一份材质实例；只改材质参数，不创建 UI。
                m_sourceMaterial = m_background.material;
                m_fadeMaterial = new Material(m_sourceMaterial);
                m_background.material = m_fadeMaterial;
            }
        }

        private void Update()
        {
            // Fade Ratio 是材质资产上的人调参数；每帧抄到本选项的实例，Play 中调材质也能立即生效。
            if (m_fadeMaterial == null || m_sourceMaterial == null) return;
            float ratio = m_sourceMaterial.GetFloat(FadeRatioId);
            if (!Mathf.Approximately(m_fadeMaterial.GetFloat(FadeRatioId), ratio))
                m_fadeMaterial.SetFloat(FadeRatioId, ratio);
        }

        private void OnDestroy()
        {
            if (m_fadeMaterial != null) Destroy(m_fadeMaterial);
        }

        public void Bind(Sprite icon)
        {
            if (m_background == null || icon == null) return;
            m_background.sprite = icon;
            EnsureFadeMaterial();
            if (m_fadeMaterial == null) return;

            // 图集子精灵的 UV 只覆盖自己那一块；用它算横向进度才能在每个圆钮内部从 0 到 1。
            Vector4 uvRect = new Vector4(0f, 0f, 1f, 1f);
            Vector2[] uv = icon.uv;
            if (uv != null && uv.Length >= 2)
            {
                Vector2 min = uv[0];
                Vector2 max = uv[0];
                for (int i = 1; i < uv.Length; i++)
                {
                    min = Vector2.Min(min, uv[i]);
                    max = Vector2.Max(max, uv[i]);
                }
                uvRect = new Vector4(min.x, min.y, max.x, max.y);
            }
            else if (icon.texture != null && icon.texture.width > 0 && icon.texture.height > 0)
            {
                Rect rect = icon.textureRect;
                uvRect = new Vector4(rect.x / icon.texture.width, rect.y / icon.texture.height,
                    (rect.x + rect.width) / icon.texture.width, (rect.y + rect.height) / icon.texture.height);
            }
            m_fadeMaterial.SetVector(UVRectId, uvRect);
        }

        public void SetVisual(Vector2 anchoredPosition, float scale, float alpha, float offset)
        {
            RectTransform localRect = RectTransform;
            localRect.anchoredPosition = anchoredPosition;
            localRect.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            if (m_group != null)
            {
                m_group.alpha = Mathf.Clamp01(alpha);
                m_group.blocksRaycasts = m_group.alpha > 0.05f;
            }
            EnsureFadeMaterial();
            if (m_fadeMaterial != null)
            {
                // 中间（offset=0）不淡出；越往一侧走，对应外半侧的渐隐越强，完全到位时为整半侧淡出。
                m_fadeMaterial.SetFloat(FadeSideId, offset < 0f ? -1f : 1f);
                m_fadeMaterial.SetFloat(FadeStrengthId, Mathf.Clamp01(Mathf.Abs(offset)));
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (m_owner != null) m_owner.ClickOption(this);
        }
    }
}
