using UnityEditor;
using UnityEngine;

// Dev tool, during a match: gold, how it ends, and the battlefield's cells shown on the ground.
public class MatchCheatWindow : EditorWindow
{
    [MenuItem("DogvsCat/Cheats/Match")]
    static void Open() => GetWindow<MatchCheatWindow>("Match");

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        var hud = EditorApplication.isPlaying ? FindFirstObjectByType<CardBattleHUD>() : null;
        var match = hud != null ? hud.Match : null;
        if (match == null || match.World == null)
        {
            EditorGUILayout.HelpBox("Play a match to use this.", MessageType.Info);
            return;
        }
        if (GUILayout.Button("+50 gold", GUILayout.Height(24))) match.DebugAddGold(50f);
        if (match.Rounds > 1 && GUILayout.Button($"Win round {match.Round + 1} of {match.Rounds}", GUILayout.Height(24))) match.DebugClearRound();
        if (GUILayout.Button("Win", GUILayout.Height(24))) match.DebugEnd(true);
        if (GUILayout.Button("Lose", GUILayout.Height(24))) match.DebugEnd(false);
        if (GUILayout.Button("Restart", GUILayout.Height(24))) match.Restart();
        bool shown = EditorGUILayout.Toggle("Show the battlefield", match.World.BattlefieldShown);
        if (shown != match.World.BattlefieldShown) match.World.ShowBattlefield(shown);
    }
}
