using UnityEngine;
using UnityEngine.SceneManagement;

namespace TimelineJam
{
    /// <summary>
    /// 开始菜单场景的流程：开始加载关卡场景，设置等待后续面板，退出结束运行。
    /// 开始菜单和关卡各自是独立场景，不把总菜单挂在关卡 Canvas 下。
    /// </summary>
    public class StartMenuFlow : MonoBehaviour
    {
        [SerializeField] private StartMenuView m_menu;
        [SerializeField] private string m_levelSceneName = "Prototype";

        private void Awake()
        {
            Time.timeScale = 1f;
            if (m_menu == null) m_menu = FindObjectOfType<StartMenuView>();
            if (m_menu != null) m_menu.OptionActivated += OnOptionActivated;
        }

        private void OnDestroy()
        {
            if (m_menu != null) m_menu.OptionActivated -= OnOptionActivated;
        }

        private void OnOptionActivated(string optionId)
        {
            switch ((optionId ?? string.Empty).ToLowerInvariant())
            {
                case "start":
                    if (!string.IsNullOrEmpty(m_levelSceneName))
                        SceneManager.LoadScene(m_levelSceneName);
                    break;
                case "settings":
                    Debug.LogWarning("[StartMenu] Settings has no panel yet; option event received.", this);
                    break;
                case "exit":
                    QuitGame();
                    break;
            }
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
