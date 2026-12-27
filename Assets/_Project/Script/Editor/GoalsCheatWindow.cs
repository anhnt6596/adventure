using System;
using UnityEditor;
using UnityEngine;

// Dev tool for daily quests and achievements, in play on the home menu: any count raised, today's quests started
// over, achievements cleared.
public class GoalsCheatWindow : EditorWindow
{
    [MenuItem("DogvsCat/Cheats/Quests")]
    static void Open() => GetWindow<GoalsCheatWindow>("Quests");

    GoalStat _stat;
    long _times = 10;

    void OnGUI()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter play mode and open the home menu to use this.", MessageType.Info);
            return;
        }
        var cards = HomeView.Current?.Cards;
        if (cards == null)
        {
            EditorGUILayout.HelpBox("The home menu is not up: leave the battle first.", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField((cards.QuestsOpen ? "Quests open" : "Quests not open yet: a higher player level") + (cards.AchievementsOpen ? ", achievements open" : ", achievements not open yet: win more stage levels"),
            EditorStyles.boldLabel);
        foreach (GoalStat s in Enum.GetValues(typeof(GoalStat)))
            EditorGUILayout.LabelField(s.ToString(), cards.Lifetime(s).ToString("N0"));

        EditorGUILayout.Space();
        _stat = (GoalStat)EditorGUILayout.EnumPopup("Count", _stat);
        _times = EditorGUILayout.LongField("Times", _times);
        if (GUILayout.Button("Add", GUILayout.Height(28))) cards.DebugCount(_stat, _times);
        if (GUILayout.Button("New day for quests", GUILayout.Height(28))) cards.DebugNewGoalsDay();
        if (GUILayout.Button("Reset achievements", GUILayout.Height(28))) cards.DebugResetAchievements();
    }

    void OnInspectorUpdate() => Repaint();
}
