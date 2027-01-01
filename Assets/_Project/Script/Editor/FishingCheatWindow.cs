using UnityEditor;
using UnityEngine;

// Dev tool: on the home menu, the fisher's bucket filled or emptied, and what swims round the island called up. During a match with the Fishing Dog in the deck, land a catch at once instead of waiting for the next:
// one fisher's, or every fisher's (on the ship each slot played has its own); or have a fish leap onto the ship.
public class FishingCheatWindow : EditorWindow
{
    [MenuItem("DogvsCat/Cheats/Fishing")]
    static void Open() => GetWindow<FishingCheatWindow>("Fishing");

    void OnInspectorUpdate() => Repaint();

    static void HomeBucket(CardCollection cards)
    {
        var fisher = cards.Fisher;
        EditorGUILayout.LabelField("Fishing by the home island", EditorStyles.boldLabel);
        if (fisher == null)
        {
            EditorGUILayout.HelpBox("The player has no fisher yet.", MessageType.Info);
            if (GUILayout.Button("Give the Fishing Dog", GUILayout.Height(28))) cards.Grant("goldmine");
            return;
        }
        int size = cards.BucketSize(fisher);
        EditorGUILayout.LabelField($"{cards.BucketCatches(fisher)}/{size} caught, one every {cards.CatchEvery(fisher):0}s, next in {cards.NextCatchIn(fisher):0}s");
        if (GUILayout.Button("Catch one", GUILayout.Height(28))) cards.DebugCatch(fisher, 1);
        if (GUILayout.Button("Fill the bucket", GUILayout.Height(28))) cards.DebugCatch(fisher, size);
        if (GUILayout.Button("Empty it", GUILayout.Height(28))) cards.DebugThrowBack(fisher);
    }

    static void SeaByTheIsland()
    {
        var island = FindFirstObjectByType<DogIsland>();
        if (!island) return;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("In the sea round it, the others gone", EditorStyles.boldLabel);
        foreach (SeaLife.Kind kind in System.Enum.GetValues(typeof(SeaLife.Kind)))
            if (GUILayout.Button(kind.ToString(), GUILayout.Height(24))) island.DebugCall(kind);
    }

    void OnGUI()
    {
        var cards = EditorApplication.isPlaying ? HomeView.Current?.Cards : null;
        if (cards != null)
        {
            HomeBucket(cards);
            SeaByTheIsland();
            return;
        }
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
