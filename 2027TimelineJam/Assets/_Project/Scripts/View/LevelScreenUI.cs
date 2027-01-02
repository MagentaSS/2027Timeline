using UnityEngine;

namespace TimelineJam
{
    /// <summary>
    /// 单个关卡的 UI 流程：封面 → 玩法 HUD ↔ 玩法弹窗。
    /// 只协调已经存在的 Prefab 面板，不创建任何 UI 节点。
    /// </summary>
    public class LevelScreenUI : MonoBehaviour
    {
        [Header("Scene controller")]
        [SerializeField] private LevelController m_controller;

        [Header("Prefab panels")]
        [SerializeField] private CoverView m_cover;
        [SerializeField] private RulesDialogView m_rules;
        [SerializeField] private SelectionUI m_hud;

        private bool m_rulesOpen;
        private float m_timeScaleBeforeRules = 1f;

        private void Awake()
        {
            if (m_controller == null) m_controller = GetComponentInParent<LevelController>();
            if (m_controller == null) m_controller = FindObjectOfType<LevelController>();

            LevelPresentation presentation = m_controller != null ? m_controller.Presentation : null;
            if (presentation == null)
                Debug.LogWarning("[Timeline] LevelScreenUI has no LevelPresentation from LevelController.", this);

            if (m_cover != null)
            {
                m_cover.Bind(presentation);
                m_cover.StartRequested += OnStartRequested;
                m_cover.GuideRequested += OpenRules;
            }
            if (m_rules != null)
            {
                m_rules.Bind(presentation);
                m_rules.OkRequested += CloseRules;
                m_rules.Hide();
            }
            if (m_hud != null)
            {
                m_hud.Bind(m_controller, presentation);
                m_hud.GuideRequested += OpenRules;
                m_hud.CoverRequested += ShowCover;
            }

            if (m_cover != null) m_cover.Show();
            if (m_hud != null) m_hud.Hide();
        }

        private void OnDestroy()
        {
            if (m_rulesOpen) Time.timeScale = m_timeScaleBeforeRules > 0f ? m_timeScaleBeforeRules : 1f;
        }

        private void OnStartRequested()
        {
            CloseRules();
            if (m_cover != null) m_cover.Hide();
            if (m_hud != null)
            {
                m_hud.Show();
                m_hud.PrepareForNewGame();
            }
            if (m_controller != null) m_controller.NewGame();
        }

        private void ShowCover()
        {
            CloseRules();
            if (m_controller != null) m_controller.ReturnToEditing();
            if (m_hud != null) m_hud.Hide();
            if (m_cover != null) m_cover.Show();
        }

        private void OpenRules()
        {
            if (m_rules == null) return;
            if (!m_rulesOpen)
            {
                m_timeScaleBeforeRules = Time.timeScale;
                if (m_timeScaleBeforeRules <= 0f) m_timeScaleBeforeRules = 1f;
                Time.timeScale = 0f;
                m_rulesOpen = true;
            }
            m_rules.Show();
        }

        private void CloseRules()
        {
            if (m_rules != null) m_rules.Hide();
            if (!m_rulesOpen) return;
            m_rulesOpen = false;
            Time.timeScale = m_timeScaleBeforeRules;
        }
    }
}
