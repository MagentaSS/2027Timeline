using System;
using System.Collections.Generic;
using UnityEngine;

namespace TimelineJam
{
    /// <summary>开始菜单的标题、背景和可循环选择的切片列表。</summary>
    [CreateAssetMenu(fileName = "StartMenuConfig", menuName = "TimelineJam/Start Menu Config")]
    public class StartMenuConfig : ScriptableObject
    {
        [Header("Header")]
        public string kicker = "2027 TIMELINE";
        public string title = "时间轴";
        [TextArea] public string hint = "点击箭头切换 · 点击中间进入";
        public Sprite backgroundSprite;

        [Header("Options")]
        [Min(0)] public int initialIndex = 0;
        public List<StartMenuOptionConfig> options = new List<StartMenuOptionConfig>();
    }

    [Serializable]
    public class StartMenuOptionConfig
    {
        [Tooltip("Scene flow uses this id: start / settings / exit.")]
        public string id;
        public string label;
        public string subtitle;
        [Tooltip("圆形选项按钮的图标；没有图标时保留 Prefab 里的默认图。")]
        public Sprite icon;
    }
}
