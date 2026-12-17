using UnityEditor;
using UnityEngine;

// Dev tool: in a boss level, send the boss flying at once or take a share of its health, to try its later parts
// without fighting through the waves.
public class BossCheatWindow : EditorWindow
{
    [MenuItem("DogvsCat/Cheats/Boss")]
    static void Open() => GetWindow<BossCheatWindow>("Boss");

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        var boss = EditorApplication.isPlaying ? BossCat.Current : null;
        if (boss == null)
        {
            EditorGUILayout.HelpBox("Play a boss level to use this. Cards cheats → Open all levels reaches it.", MessageType.Info);
            return;
        }
        if (GUILayout.Button("Fly now", GUILayout.Height(28))) boss.DebugFly();
        if (GUILayout.Button("-25% health", GUILayout.Height(28))) boss.DebugHurt(0.25f);
    }
}
