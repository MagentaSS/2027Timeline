using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TimelineJam
{
    /// <summary>玩法弹窗。只负责展示规则标题/正文和转发「知道了」。</summary>
    public class RulesDialogView : MonoBehaviour
    {
        [SerializeField] private TMP_Text m_title;
        [SerializeField] private TMP_Text m_body;
        [SerializeField] private Button m_okButton;

        public event Action OkRequested;

        private void Awake()
        {
            if (m_okButton != null) m_okButton.onClick.AddListener(RaiseOk);
        }

        public void Bind(LevelPresentation presentation)
        {
            if (presentation == null) return;
            if (m_title != null) m_title.text = presentation.rulesTitle ?? string.Empty;
            if (m_body != null) m_body.text = presentation.rulesBody ?? string.Empty;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void RaiseOk()
        {
            OkRequested?.Invoke();
        }
    }
}
