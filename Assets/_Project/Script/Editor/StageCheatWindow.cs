using UnityEditor;
using UnityEngine;

// Dev tool: the game at any of its stages at one click, from play or not (it presses Play itself), whatever is saved.
public class StageCheatWindow : EditorWindow
{
    const string Pending = "StageCheat.Pending";

    static readonly (GameStage stage, string label)[] Stages =
    {
        (GameStage.Opening, "1. Opening: the ship at sea, choice of the admiral"),
        (GameStage.FirstBattle, "2. First battle: landing and tutorial"),
        (GameStage.Homecoming, "3. Homecoming: the dog island's story"),
        (GameStage.Lobby, "4. Lobby"),
        (GameStage.GemChest, "5. Lesson: the chest for gems (1-6 won, its card taken away)"),
    };

    bool _askLanguage;
    int _admiral;   // 0: as saved, else a starter, from 1
    Vector2 _scroll;
    CardBattleConfig _config;

    static readonly string[] Admirals = { "As saved", "Chief", "Dragon Palm", "Lady Frost" };   // in the order of OpeningSequence.Starters

    string Admiral => _admiral == 0 ? "" : AdmiralFigure.CardOf(OpeningSequence.Starters[_admiral - 1]);

    [MenuItem("DogvsCat/Cheats/Stages")]
    static void Open() => GetWindow<StageCheatWindow>("Stages");

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        var hud = EditorApplication.isPlaying ? FindAnyObjectByType<CardBattleHUD>() : null;
        bool ready = !EditorApplication.isPlayingOrWillChangePlaymode || hud != null && hud.Match != null;
        if (!ready) EditorGUILayout.HelpBox("Wait for the game scene to load.", MessageType.Info);
        using var scroll = new EditorGUILayout.ScrollViewScope(_scroll);
        _scroll = scroll.scrollPosition;
        using var disabled = new EditorGUI.DisabledScope(!ready);
        foreach (var (stage, label) in Stages)
        {
            if (GUILayout.Button(label, GUILayout.Height(28))) Go(hud, stage, 0);
            if (stage == GameStage.Opening) _askLanguage = EditorGUILayout.ToggleLeft("Ask the language", _askLanguage);
            if (stage != GameStage.Opening) continue;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Admiral for the stages below", EditorStyles.boldLabel);
            _admiral = GUILayout.Toolbar(_admiral, Admirals);
        }

        if (_config == null)
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(CardBattleConfig)))
                _config = AssetDatabase.LoadAssetAtPath<CardBattleConfig>(AssetDatabase.GUIDToAssetPath(guid));
        if (_config == null) return;
        EditorGUILayout.Space();
        var scenes = System.Array.ConvertAll(AssetDatabase.LoadAssetAtPath<BattleLights>("Assets/_Project/Resources/DayLights/BattleLights.asset").looks, look => look.scene);
        int scene = System.Array.IndexOf(scenes, BattleLights.Wished) + 1;
        ArrayUtility.Insert(ref scenes, 0, "As the chapter");
        int wished = EditorGUILayout.Popup("Scene of the next battles", scene, scenes);
        if (wished != scene) BattleLights.Wished = wished == 0 ? "" : scenes[wished];
        EditorGUILayout.LabelField("Levels (those not open yet are grey: Cheats/Cards opens them all)", EditorStyles.boldLabel);
        // A row for each chapter.
        foreach (var chapter in _config.chapters)
        {
            using var row = new EditorGUILayout.HorizontalScope();
            foreach (var id in chapter.levels)
            {
                int level = _config.LevelOf(id);
                if (level < 0) continue;
                using var closed = new EditorGUI.DisabledScope(hud != null && hud.Match != null && !hud.Match.Collection.LevelOpen(level));
                if (GUILayout.Button(new GUIContent(_config.LevelCode(level), id), GUILayout.MinWidth(34), GUILayout.Height(28))) Go(hud, GameStage.Level, level);
            }
        }
    }

    void Go(CardBattleHUD hud, GameStage stage, int level)
    {
        if (hud != null)
        {
            hud.JumpTo(stage, level, _askLanguage, Admiral);
            return;
        }
        // Entering play reloads the scripts and forgets statics: the wish waits in the session.
        CardBattleHUD.StartAt(stage, level, _askLanguage, Admiral);
        SessionState.SetString(Pending, $"{(int)stage},{level},{(_askLanguage ? 1 : 0)},{Admiral}");
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Resume()
    {
        string wish = SessionState.GetString(Pending, "");
        if (wish == "") return;
        SessionState.EraseString(Pending);
        if (!EditorApplication.isPlayingOrWillChangePlaymode) return;
        var part = wish.Split(',');
        CardBattleHUD.StartAt((GameStage)int.Parse(part[0]), int.Parse(part[1]), part[2] == "1", part[3]);
    }
}
