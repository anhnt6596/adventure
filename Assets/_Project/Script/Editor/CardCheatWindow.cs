using UnityEditor;
using UnityEngine;

// Dev tool, in play: any card had at once at a level, star and color of choice, and every card in the config with its
// level and shards. It goes straight into the player's collection (and so the save); in a match a card that is played
// joins the hand at once too.
public class CardCheatWindow : EditorWindow
{
    CardBattleConfig _config;
    Vector2 _scroll;
    int _pick = -1, _level = 1, _star = 1, _color;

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
        var hud = EditorApplication.isPlaying ? FindFirstObjectByType<CardBattleHUD>() : null;
        var match = hud != null ? hud.Match : null;
        if (match == null)
        {
            EditorGUILayout.HelpBox("Enter play mode to use this.", MessageType.Info);
            return;
        }
        var cards = match.Collection;
        Give(match, cards);
        EditorGUILayout.Space();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Player Lv {cards.PlayerLevel}  ({cards.Xp}/{cards.XpToNext} XP)", GUILayout.Width(220));
        if (GUILayout.Button("+50 XP", GUILayout.Width(70))) cards.DebugAddXp(50);
        if (GUILayout.Button("Level up", GUILayout.Width(80))) cards.DebugAddXp(Mathf.Max(1, cards.XpToNext - cards.Xp));
        if (GUILayout.Button("Replay tutorials", GUILayout.Width(120))) cards.DebugResetTutorials();
        if (GUILayout.Button("Open all levels", GUILayout.Width(110))) cards.DebugOpenAllLevels();
        if (GUILayout.Button("+5 every item", GUILayout.Width(100))) cards.DebugAllItems(5);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+1000 Dog Coins")) cards.DebugAddCoins(1000);
        if (GUILayout.Button("+100 Gems")) cards.DebugAddGems(100);
        if (GUILayout.Button("+10 shards each")) cards.DebugShardsAll(10);
        if (GUILayout.Button("Unlock all")) cards.DebugUnlockAll();
        if (GUILayout.Button("Reset")) cards.DebugReset();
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

    void Give(CardBattleMatch match, CardCollection cards)
    {
        var all = System.Array.FindAll(_config.deck, c => c != null);
        if (all.Length == 0) return;
        EditorGUILayout.LabelField("Give a card", EditorStyles.boldLabel);
        int pick = EditorGUILayout.Popup("Card", Mathf.Clamp(_pick, 0, all.Length - 1),
            System.Array.ConvertAll(all, c => $"{c.kind}/{c.displayName} ({c.id})"));
        var card = all[pick];
        if (pick != _pick)   // start from what the player has of it
        {
            _pick = pick;
            _level = Mathf.Max(1, cards.Level(card.id));
            _star = Mathf.Max(card.startStars, cards.Rank(card.id));
            _color = cards.Color(card.id);
        }
        // A card is never below the star it is unlocked at.
        int least = Mathf.Max(1, card.startStars), most = Mathf.Max(least, cards.MaxRank(card));
        _level = EditorGUILayout.IntSlider("Level", _level, 1, Mathf.Max(_config.playerLevelXp.Length + 1, _level));
        _star = EditorGUILayout.IntSlider("Star", _star, least, most);
        var colors = new string[card.colors.Length + 1];
        for (int i = 0; i < colors.Length; i++) colors[i] = card.ColorName(i);
        _color = EditorGUILayout.Popup("Color", Mathf.Clamp(_color, 0, card.colors.Length), colors);

        bool fighting = match.Hand != null, joins = match.DebugCanDeal(card);
        if (GUILayout.Button(joins ? "Give, and into this match's hand" : "Give", GUILayout.Height(26)))
        {
            cards.DebugSet(card, _level, _star, _color);
            match.DebugDeal(card);
        }
        if (fighting && !joins)
            EditorGUILayout.HelpBox("This card cannot join the hand of this match now: it goes into the collection only.", MessageType.Info);
    }

    void OnInspectorUpdate() => Repaint();
}
