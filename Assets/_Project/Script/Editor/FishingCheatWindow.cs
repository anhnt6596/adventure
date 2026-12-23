using UnityEditor;
using UnityEngine;

// Dev tool: during a match with the Fishing Dog in the deck, land a catch at once instead of waiting for the next:
// one fisher's, or every fisher's (on the ship each slot played has its own); or have a fish leap onto the ship.
public class FishingCheatWindow : EditorWindow
{
    [MenuItem("DogvsCat/Cheats/Fishing")]
    static void Open() => GetWindow<FishingCheatWindow>("Fishing");

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        var ship = EditorApplication.isPlaying ? FindFirstObjectByType<DogShip>() : null;
        if (ship != null)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("A fish leaps aboard", GUILayout.Height(24))) ship.FishLeapsIn(8f, big: false);
            if (GUILayout.Button("A big one", GUILayout.Height(24))) ship.FishLeapsIn(8f, big: true);
            EditorGUILayout.EndHorizontal();
        }
        var fishers = EditorApplication.isPlaying
            ? FindObjectsByType<Fisher>()
            : new Fisher[0];
        if (fishers.Length == 0)
        {
            EditorGUILayout.HelpBox(
                "Play a match with the Fishing Dog in the deck to use this (on the ship, play the card into a fishing slot first).",
                MessageType.Info);
            return;
        }
        System.Array.Sort(fishers, (a, b) => a.Slot.CompareTo(b.Slot));
        foreach (var fisher in fishers)
        {
            EditorGUILayout.BeginHorizontal();
            string who = fisher.Slot >= 0 ? $"Slot {fisher.Slot}" : "Base";
            EditorGUILayout.LabelField($"{who}: next catch {fisher.Progress:P0} of {fisher.Interval:0.#}s, {fisher.Amount} meat");
            if (GUILayout.Button("Catch now", GUILayout.Width(90))) fisher.Catch();
            EditorGUILayout.EndHorizontal();
        }
        if (fishers.Length > 1 && GUILayout.Button("Catch all", GUILayout.Height(24)))
            foreach (var fisher in fishers) fisher.Catch();
    }
}
