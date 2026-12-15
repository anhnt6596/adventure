using System.IO;
using UnityEditor;
using UnityEngine;

// Dev tool: wipe the save files so a test starts fresh. SaveService writes one JSON per key into
// persistentDataPath, so clearing *.json there resets everything (cards, levels, tutorials, ...). Not while
// playing: the running game would write its state straight back when it stops.
public static class SaveTools
{
    const string Menu = "DogvsCat/Save/Clear";

    [MenuItem(Menu, true)]
    static bool CanClearSave() => !EditorApplication.isPlaying;

    [MenuItem(Menu)]
    static void ClearSave()
    {
        string dir = Application.persistentDataPath;
        string[] files = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.json") : new string[0];

        if (files.Length == 0)
        {
            Debug.Log($"[Clear Save] nothing to clear in {dir}");
            return;
        }

        if (!EditorUtility.DisplayDialog("Clear Save",
                $"Delete {files.Length} save file(s) in:\n{dir}?", "Delete", "Cancel"))
            return;

        foreach (var f in files) File.Delete(f);
        Debug.Log($"[Clear Save] deleted {files.Length} file(s) from {dir}");
    }
}
