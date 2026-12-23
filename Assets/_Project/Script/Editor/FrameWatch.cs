using System;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

// While the game plays in the editor, a line every ten seconds in Logs/frames.txt: the frame rate, and the counts that
// would grow if something were left behind. When the rate has fallen well below its best, the profiler's report is
// taken once by itself (ProfileReport).
[InitializeOnLoad]
public static class FrameWatch
{
    const string Path = "Logs/frames.txt";
    const float Every = 10f, Fallen = .8f;

    static readonly (string name, ProfilerCategory category, string counter, float unit)[] Watched =
    {
        ("main ms", ProfilerCategory.Internal, "Main Thread", 1e6f),
        ("used MB", ProfilerCategory.Memory, "Total Used Memory", 1048576f),
        ("gc MB", ProfilerCategory.Memory, "GC Used Memory", 1048576f),
        ("gfx MB", ProfilerCategory.Memory, "Gfx Used Memory", 1048576f),
        ("objects", ProfilerCategory.Memory, "Object Count", 1f),
        ("game objects", ProfilerCategory.Memory, "Game Object Count", 1f),
        ("materials", ProfilerCategory.Memory, "Material Count", 1f),
        ("meshes", ProfilerCategory.Memory, "Mesh Count", 1f),
        ("textures", ProfilerCategory.Memory, "Texture Count", 1f),
        ("tris", ProfilerCategory.Render, "Triangles Count", 1f),
    };

    static ProfilerRecorder[] _recorders;
    static double _from;
    static int _frame;
    static float _best;
    static bool _told;

    static FrameWatch() => EditorApplication.playModeStateChanged += state =>
    {
        if (state == PlayModeStateChange.EnteredPlayMode) Begin();
        else if (state == PlayModeStateChange.ExitingPlayMode) End();
    };

    static void Begin()
    {
        _recorders = Watched.Select(w => ProfilerRecorder.StartNew(w.category, w.counter)).ToArray();
        _from = EditorApplication.timeSinceStartup;
        _frame = Time.frameCount;
        _best = 0f;
        _told = false;
        File.WriteAllText(Path, "time | fps | " + string.Join(" | ", Watched.Select(w => w.name)) + " | ui elements | cameras\n");
        EditorApplication.update += Watch;
    }

    static void End()
    {
        EditorApplication.update -= Watch;
        if (_recorders == null) return;
        foreach (var recorder in _recorders) recorder.Dispose();
        _recorders = null;
    }

    static void Watch()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now - _from < Every) return;
        float fps = (float)((Time.frameCount - _frame) / (now - _from));
        (_from, _frame) = (now, Time.frameCount);
        if (EditorApplication.isPaused) return;
        int elements = UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None)
            .Sum(d => d.rootVisualElement?.Query().ToList().Count ?? 0);
        File.AppendAllText(Path, $"{DateTime.Now:HH:mm:ss} | {fps:0} | "
            + string.Join(" | ", _recorders.Select((r, i) => (r.LastValue / Watched[i].unit).ToString("0.#")))
            + $" | {elements} | {string.Join(", ", Camera.allCameras.Select(c => c.name))}\n");
        _best = Mathf.Max(_best, fps);
        if (_told || fps > _best * Fallen) return;
        _told = true;
        ProfileReport.Run();
    }
}
