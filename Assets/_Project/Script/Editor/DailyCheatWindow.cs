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
        if (!cards.LoginOpen) EditorGUILayout.HelpBox("Opens at a higher player level (Cheats/Cards gives XP).", MessageType.Info);
        EditorGUI.BeginDisabledGroup(!cards.LoginOpen);
        if (GUILayout.Button("Next day", GUILayout.Height(28))) cards.DebugLoginDays(1);
        if (GUILayout.Button("Skip 7 days", GUILayout.Height(28))) cards.DebugLoginDays(7);
        if (GUILayout.Button("New cycle", GUILayout.Height(28))) cards.DebugLoginNewCycle();
        EditorGUI.EndDisabledGroup();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Lucky wheel", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"{cards.WheelFreeLeft} free, {cards.WheelAdsLeft} ad spins left today");
        if (!cards.WheelOpen) EditorGUILayout.HelpBox("Shut until its card is had (Cheats/Cards).", MessageType.Info);
        if (GUILayout.Button("Spins back", GUILayout.Height(28))) cards.DebugWheelReset();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Gems for ads", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"{cards.AdGemsLeft} ads left today");
        if (GUILayout.Button("Ads back", GUILayout.Height(28))) cards.DebugAdGemsReset();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Energy", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"{cards.Energy}/{cards.EnergyMax}, refill {cards.RefillGems} Gems, {cards.RefillAdsLeft} ad refills left");
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+30", GUILayout.Height(28))) cards.DebugEnergy(30);
        if (GUILayout.Button("Empty", GUILayout.Height(28))) cards.DebugEnergy(-cards.Energy);
        if (GUILayout.Button("Refills back", GUILayout.Height(28))) cards.DebugRefillsReset();
        EditorGUILayout.EndHorizontal();
        if (GUILayout.Button("3 stars on every won level", GUILayout.Height(28))) cards.DebugThreeStars();
    }

    void OnInspectorUpdate() => Repaint();
}
