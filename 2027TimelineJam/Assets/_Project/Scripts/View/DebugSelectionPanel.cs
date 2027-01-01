using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TimelineJam
{
    /// <summary>
    /// Temporary View used until the real selection UI is designed.
    /// It only calls LevelController and reads its debug properties.
    /// </summary>
    public class DebugSelectionPanel : MonoBehaviour
    {
        [SerializeField] private LevelController controller;
        [SerializeField] private bool visible = true;

        private void Awake()
        {
            if (controller == null) controller = GetComponent<LevelController>();
        }

        private void OnGUI()
        {
            if (!visible || controller == null) return;

            LevelConfig config = controller.Config;
            GUILayout.BeginArea(new Rect(12f, 12f, 560f, 640f), GUI.skin.box);
            GUILayout.Label("2027Timeline - Debug Selection");

            if (config == null)
            {
                GUILayout.Label("No LevelConfig assigned.");
                GUILayout.EndArea();
                return;
            }

            string currentNode = controller.CurrentNodeIndex >= 0 ? controller.CurrentNodeIndex.ToString() : "-";
            GUILayout.Label($"Phase: {controller.CurrentPhase}    Current node: {currentNode}");
            GUILayout.Space(4f);

            bool canSelect = controller.CurrentPhase == LevelController.Phase.Choosing;

            if (config.nodes != null)
            {
                for (int i = 0; i < config.nodes.Count; i++)
                {
                    NodeConfig node = config.nodes[i];
                    if (node == null) continue;

                    GUILayout.BeginHorizontal();
                    string marker = controller.CurrentNodeIndex == i ? ">" : " ";
                    GUILayout.Label($"{marker} Node {i} ({node.duration:0.##}s)", GUILayout.Width(150f));

                    if (config.timelines != null)
                    {
                        for (int t = 0; t < config.timelines.Count; t++)
                        {
                            TimelineConfig timeline = config.timelines[t];
                            if (timeline == null) continue;

                            string id = timeline.id;
                            string label = string.IsNullOrEmpty(timeline.displayName) ? id : timeline.displayName;
                            bool selected = controller.GetSelection(i) == id;

                            bool oldEnabled = GUI.enabled;
                            Color oldColor = GUI.backgroundColor;
                            GUI.enabled = canSelect;
                            if (selected) GUI.backgroundColor = new Color(0.55f, 0.9f, 0.55f, 1f);

                            if (GUILayout.Button(selected ? "[" + label + "]" : label, GUILayout.Width(80f)))
                                controller.SelectNode(i, id);

                            GUI.backgroundColor = oldColor;
                            GUI.enabled = oldEnabled;
                        }
                    }
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            bool previousEnabled = GUI.enabled;
            GUI.enabled = canSelect;
            if (GUILayout.Button("Confirm", GUILayout.Width(120f))) controller.ConfirmSelection();
            GUI.enabled = previousEnabled;
            if (GUILayout.Button("Restart", GUILayout.Width(100f))) controller.Restart();
            controller.DebugAutoSolve = GUILayout.Toggle(controller.DebugAutoSolve, " Debug Auto-Solve");
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("Selections: " + FormatSelections(config));
            List<string> sortedFlags = new List<string>(controller.ActiveFlags);
            sortedFlags.Sort();
            GUILayout.Label("Active flags: " + (sortedFlags.Count == 0 ? "(none)" : string.Join(", ", sortedFlags)));

            if (controller.HasResult)
                GUILayout.Label(controller.LastSuccess ? "RESULT: SUCCESS" : "RESULT: FAILURE");

            GUILayout.EndArea();
        }

        private string FormatSelections(LevelConfig config)
        {
            if (config.nodes == null || config.nodes.Count == 0) return "(no nodes)";
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < config.nodes.Count; i++)
            {
                if (i > 0) builder.Append(", ");
                string chosen = controller.GetSelection(i);
                builder.Append(string.IsNullOrEmpty(chosen) ? "-" : chosen);
            }
            return builder.ToString();
        }
    }
}
