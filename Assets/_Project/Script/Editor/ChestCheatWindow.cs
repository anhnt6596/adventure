using UnityEditor;
using UnityEngine;

// Dev tool: a window with a button for each shop chest. In play, on the home menu, a press opens that chest at once,
// whatever its timer or price, and the game shows the popup of what it gave.
public class ChestCheatWindow : EditorWindow
{
    CardBattleConfig _config;

    [MenuItem("DogvsCat/Cheats/Open Chest")]
    static void Open() => GetWindow<ChestCheatWindow>("Open Chest");

    void OnGUI()
    {
        if (_config == null)
        {
            var found = AssetDatabase.FindAssets("t:CardBattleConfig");
            if (found.Length > 0) _config = AssetDatabase.LoadAssetAtPath<CardBattleConfig>(AssetDatabase.GUIDToAssetPath(found[0]));
        }
        if (_config == null)
        {
            EditorGUILayout.HelpBox("No CardBattleConfig in the project.", MessageType.Warning);
            return;
        }
        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter play mode and open the home menu to use this.", MessageType.Info);
            return;
        }
        if (HomeView.Current == null)
        {
            EditorGUILayout.HelpBox("The home menu is not up: leave the battle first.", MessageType.Info);
            return;
        }

        foreach (var chest in _config.chests)
        {
            if (chest == null) continue;
            if (GUILayout.Button(chest.displayName, GUILayout.Height(32))) HomeView.Current.DebugOpenChest(chest);
        }
    }

    void OnInspectorUpdate() => Repaint();
}
