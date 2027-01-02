using UnityEngine;

namespace TimelineJam
{
    /// <summary>
    /// 开始菜单 Canvas 上的人工排版微调器。只在 Inspector 暴露范围滑杆，不创建任何 UI；
    /// 控制的是 Canvas 下 StartMenuPanel/Carousel 这一整排（三枚圆钮、两侧箭头和间距）。
    /// </summary>
    [ExecuteAlways]
    public class StartMenuLayoutTuner : MonoBehaviour
    {
        [Header("按钮组排版（手动微调）")]
        [SerializeField] private RectTransform m_optionRow;
        [SerializeField, Range(0.5f, 2.5f)] private float m_rowScale = 1.3f;
        [SerializeField, Range(-300f, 300f)] private float m_rowOffsetX = 0f;
        [SerializeField, Range(-520f, -180f)] private float m_rowOffsetY = -360f;

        private void OnEnable()
        {
            ApplyLayout();
        }

        private void OnValidate()
        {
            ApplyLayout();
#if UNITY_EDITOR
            if (Application.isPlaying || m_optionRow == null) return;
            // Inspector 里拖动滑杆是在编辑场景里的 Prefab 实例，要记录成实例覆盖才能随场景保存。
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(m_optionRow);
            UnityEditor.EditorUtility.SetDirty(m_optionRow);
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        public void ApplyLayout()
        {
            if (m_optionRow == null) return;
            float scale = Mathf.Max(0.01f, m_rowScale);
            m_optionRow.localScale = new Vector3(scale, scale, 1f);
            m_optionRow.anchoredPosition = new Vector2(m_rowOffsetX, m_rowOffsetY);
        }
    }
}
