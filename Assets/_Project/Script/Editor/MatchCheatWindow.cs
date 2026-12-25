using UnityEditor;
using UnityEngine;

// Dev tool, during a match: gold, how it ends, how fast everyone strikes, and the battlefield's cells shown on the ground.
public class MatchCheatWindow : EditorWindow
{
    [MenuItem("DogvsCat/Cheats/Match")]
    static void Open() => GetWindow<MatchCheatWindow>("Match");

    float _attackSpeed = 1f;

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
        _attackSpeed = EditorGUILayout.Slider("Attack speed, times", _attackSpeed, 0.25f, 4f);
        if (GUILayout.Button("Give it to all on the field", GUILayout.Height(24)))
            foreach (var troop in FindObjectsByType<Troop>(FindObjectsSortMode.None)) troop.AttackSpeed = _attackSpeed;
        if (GUILayout.Button("Every blow on the field a critical one", GUILayout.Height(24)))
            foreach (var troop in FindObjectsByType<Troop>(FindObjectsSortMode.None)) troop.CritChance = 1f;
        if (GUILayout.Button("Fill everyone's mana", GUILayout.Height(24)))
            foreach (var troop in FindObjectsByType<Troop>(FindObjectsSortMode.None)) troop.FillMana();
        if (match.State == MatchState.Forming)
        {
            int color = EditorGUILayout.Popup("Enemy color", match.World.EnemyColor, CardCollection.ColorNames);
            if (color != match.World.EnemyColor) match.DebugEnemyColor(color);
        }
        bool shown = EditorGUILayout.Toggle("Show the battlefield", match.World.BattlefieldShown);
        if (shown != match.World.BattlefieldShown) match.World.ShowBattlefield(shown);
    }
}
