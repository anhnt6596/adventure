using UnityEditor;
using UnityEngine;

// Dev tool: during a match with the Fishing Dog in the deck, land a catch at once instead of waiting for the next.
public class FishingCheatWindow : EditorWindow
{
    [MenuItem("DogvsCat/Cheats/Fishing")]
    static void Open() => GetWindow<FishingCheatWindow>("Fishing");

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        var fisher = EditorApplication.isPlaying ? FindFirstObjectByType<Fisher>() : null;
        if (fisher == null)
        {
            EditorGUILayout.HelpBox("Play a match with the Fishing Dog in the deck to use this.", MessageType.Info);
            return;
        }
        EditorGUILayout.LabelField($"Next catch: {fisher.Progress:P0} of {fisher.Interval:0.#}s, {fisher.Amount} meat");
        if (GUILayout.Button("Catch now", GUILayout.Height(24))) fisher.Catch();
    }
}
