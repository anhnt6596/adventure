using UnityEditor;
using UnityEngine;

// Dev tool for the daily features, in play on the home menu: the login board moved on a day (or a whole cycle)
// as if the time had passed, and the lucky wheel's spins for today back.
public class DailyCheatWindow : EditorWindow
{
    [MenuItem("DogvsCat/Cheats/Daily")]
    static void Open() => GetWindow<DailyCheatWindow>("Daily");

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

        EditorGUILayout.LabelField("Daily login", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"Day {cards.LoginDay + 1}, featuring {cards.LoginCard}, " +
                                   (cards.LoginReady ? "today not claimed" : "today claimed"));
        if (GUILayout.Button("Next day", GUILayout.Height(28))) cards.DebugLoginDays(1);
        if (GUILayout.Button("Skip 7 days", GUILayout.Height(28))) cards.DebugLoginDays(7);
        if (GUILayout.Button("New cycle", GUILayout.Height(28))) cards.DebugLoginNewCycle();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Lucky wheel", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"{cards.WheelFreeLeft} free, {cards.WheelAdsLeft} ad spins left today");
        if (GUILayout.Button("Spins back", GUILayout.Height(28))) cards.DebugWheelReset();
    }

    void OnInspectorUpdate() => Repaint();
}
