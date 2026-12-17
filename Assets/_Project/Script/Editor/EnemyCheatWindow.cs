using UnityEditor;
using UnityEngine;

// Dev tool: during a match, let one enemy of a kind out of the enemy's base at once, to see how it looks and fights.
public class EnemyCheatWindow : EditorWindow
{
    [MenuItem("DogvsCat/Cheats/Enemies")]
    static void Open() => GetWindow<EnemyCheatWindow>("Enemies");

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        Barracks gate = null;
        if (EditorApplication.isPlaying)
            foreach (var b in FindObjectsByType<Barracks>(FindObjectsSortMode.None))
                if (b.OnWaves) { gate = b; break; }
        if (gate == null)
        {
            EditorGUILayout.HelpBox("Play a match with enemy waves to use this.", MessageType.Info);
            return;
        }
        if (GUILayout.Button("Raider", GUILayout.Height(24))) gate.SendGroup(1, 0, 0);
        if (GUILayout.Button("Brute", GUILayout.Height(24))) gate.SendGroup(0, 1, 0);
        if (GUILayout.Button("Flyer", GUILayout.Height(24))) gate.SendGroup(0, 0, 1);
        if (GUILayout.Button("Armored raider", GUILayout.Height(24))) gate.SendGroup(0, 0, 0, armoredRaiders: 1);
        if (GUILayout.Button("Armored brute", GUILayout.Height(24))) gate.SendGroup(0, 0, 0, armoredBrutes: 1);
        if (GUILayout.Button("Witch", GUILayout.Height(24))) gate.SendGroup(0, 0, 0, wizards: 1);
        if (GUILayout.Button("Flying witch", GUILayout.Height(24))) gate.SendGroup(0, 0, 0, flyingWizards: 1);
    }
}
