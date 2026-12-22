using UnityEditor;
using UnityEngine;

// Dev tool for the opening, in play: the ship at sea and the choice of the first admiral again, without clearing the
// save; the camera goes with each skill's first cast again. It goes on into the first battle, as for a new player.
public class OpeningCheatWindow : EditorWindow
{
    bool _askLanguage = true;

    [MenuItem("DogvsCat/Cheats/Opening")]
    static void Open() => GetWindow<OpeningCheatWindow>("Opening");

    void OnGUI()
    {
        var hud = EditorApplication.isPlaying ? FindFirstObjectByType<CardBattleHUD>() : null;
        if (hud == null)
        {
            EditorGUILayout.HelpBox("Enter play mode and reach the home menu or a battle to use this.", MessageType.Info);
            return;
        }
        _askLanguage = EditorGUILayout.Toggle("Ask the language", _askLanguage);
        if (GUILayout.Button("Replay the opening", GUILayout.Height(28))) hud.DebugReplayOpening(_askLanguage);
    }
}
