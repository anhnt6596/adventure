using UnityEditor;
using UnityEngine;

// Dev tool for Truy Quét, in play on the home menu: each ring's rounds cleared set by hand, its runs for today back, a run begun at once.
public class HuntCheatWindow : EditorWindow
{
    [MenuItem("DogvsCat/Cheats/Hunt")]
    static void Open() => GetWindow<HuntCheatWindow>("Hunt");

    void OnGUI()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter play mode and open the home menu to use this.", MessageType.Info);
            return;
        }
        var home = HomeView.Current;
        var cards = home?.Cards;
        var hud = FindAnyObjectByType<CardBattleHUD>();
        if (cards == null || hud == null)
        {
            EditorGUILayout.HelpBox("The home menu is not up: leave the battle first.", MessageType.Info);
            return;
        }
        var config = hud.Config;
        if (config.hunts.Length == 0) EditorGUILayout.HelpBox("The config has no hunts.", MessageType.Info);
        if (GUILayout.Button("Finish every chapter (opens every ring)", GUILayout.Height(28))) cards.DebugOpenAllLevels();

        for (int i = 0; i < config.hunts.Length; i++)
        {
            var hunt = config.hunts[i];
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"{hunt.chapter}: {cards.HuntBest(hunt)}/{hunt.rounds.Length} cleared", EditorStyles.boldLabel);
            if (!cards.HuntOpen(hunt))
            {
                EditorGUILayout.LabelField("Shut: its chapter is not finished.");
                continue;
            }
            EditorGUILayout.LabelField($"{cards.HuntTurnsLeft(hunt)} runs left today, {cards.HuntAdsLeft(hunt)} for ads");
            int best = EditorGUILayout.IntSlider("Rounds cleared", cards.HuntBest(hunt), 0, hunt.rounds.Length);
            if (best != cards.HuntBest(hunt)) cards.DebugHunt(hunt, best);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Runs back", GUILayout.Height(28))) cards.DebugHuntTurns(hunt);
            EditorGUI.BeginDisabledGroup(cards.HuntTurnsLeft(hunt) <= 0);
            if (GUILayout.Button("Run now", GUILayout.Height(28))) hud.Match.BeginHunt(i);
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
        }
    }

    void OnInspectorUpdate() => Repaint();
}
