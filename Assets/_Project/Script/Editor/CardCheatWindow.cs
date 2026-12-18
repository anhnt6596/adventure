using UnityEditor;
using UnityEngine;

// Dev tool: every card in the config with its level and shards, and buttons to unlock it or add shards. In play,
// on the home menu, the change goes straight into the player's collection (and so the save).
public class CardCheatWindow : EditorWindow
{
    CardBattleConfig _config;
    Vector2 _scroll;

    [MenuItem("DogvsCat/Cheats/Cards")]
    static void Open() => GetWindow<CardCheatWindow>("Cards");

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
        var cards = EditorApplication.isPlaying && HomeView.Current != null ? HomeView.Current.Cards : null;
        if (cards == null)
        {
            EditorGUILayout.HelpBox("Enter play mode and open the home menu to use this.", MessageType.Info);
            return;
        }

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Player Lv {cards.PlayerLevel}  ({cards.Xp}/{cards.XpToNext} XP)", GUILayout.Width(220));
        if (GUILayout.Button("+50 XP", GUILayout.Width(70))) cards.DebugAddXp(50);
        if (GUILayout.Button("Level up", GUILayout.Width(80))) cards.DebugAddXp(Mathf.Max(1, cards.XpToNext - cards.Xp));
        if (GUILayout.Button("Replay tutorials", GUILayout.Width(120))) cards.DebugResetTutorials();
        if (GUILayout.Button("Open all levels", GUILayout.Width(110))) cards.DebugOpenAllLevels();
        if (GUILayout.Button("+5 every item", GUILayout.Width(100))) cards.DebugAllItems(5);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();

        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        foreach (var card in _config.deck)
        {
            if (card == null) continue;
            EditorGUILayout.BeginHorizontal();
            bool owned = cards.Owns(card.id);
            EditorGUILayout.LabelField($"{card.displayName}  [{card.startStars}★]", GUILayout.Width(160));
            EditorGUILayout.LabelField(owned ? $"Lv {cards.Level(card.id)} ★{cards.Rank(card.id)}" : "locked", GUILayout.Width(75));
            EditorGUILayout.LabelField($"{cards.Shards(card.id)} shards", GUILayout.Width(75));
            using (new EditorGUI.DisabledScope(owned))
                if (GUILayout.Button("Unlock", GUILayout.Width(60))) cards.DebugUnlock(card.id);
            if (GUILayout.Button("+1", GUILayout.Width(36))) cards.DebugAddShards(card.id, 1);
            if (GUILayout.Button("+5", GUILayout.Width(36))) cards.DebugAddShards(card.id, 5);
            if (GUILayout.Button("+10", GUILayout.Width(40))) cards.DebugAddShards(card.id, 10);
            using (new EditorGUI.DisabledScope(!owned))
                if (GUILayout.Button("+★", GUILayout.Width(40))) cards.DebugRankUp(card);
            if (card.kind == CardKind.Admiral)
                using (new EditorGUI.DisabledScope(!owned || cards.Admiral == card.id))
                    if (GUILayout.Button(cards.Admiral == card.id ? "Admiral" : "Set admiral", GUILayout.Width(90)))
                        cards.SetAdmiral(card.id);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }

    void OnInspectorUpdate() => Repaint();
}
