using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering;

// DogvsCat/Profile: while the game plays, records a few seconds with the profiler and writes what the frames went on to
// Logs/profile.txt: the CPU and GPU time of a frame, what is drawn, and the heaviest markers by their own time.
public static class ProfileReport
{
    const string File = "Logs/profile.txt";
    const int Frames = 200, Listed = 45;
    static int _left;
    static bool _wasOn;
    static double _cpu, _main, _render, _gpu;
    static int _timed;
    // Counters need a frame or two to come round, so the highest seen is the one kept.
    static readonly string[] Counters = { "Batches Count", "SetPass Calls Count", "Triangles Count", "Shadow Casters Count" };
    static readonly long[] _counts = new long[Counters.Length];
    static ProfilerRecorder[] _recorders;
    static readonly FrameTiming[] Timing = new FrameTiming[1];

    [MenuItem("DogvsCat/Profile", true)]
    static bool Ready() => EditorApplication.isPlaying && _left == 0;

    [MenuItem("DogvsCat/Profile")]
    public static void Run()
    {
        _wasOn = ProfilerDriver.enabled;
        ProfilerDriver.ClearAllFrames();
        ProfilerDriver.profileEditor = false;
        ProfilerDriver.enabled = true;
        _cpu = _main = _render = _gpu = 0;
        _timed = 0;
        System.Array.Clear(_counts, 0, _counts.Length);
        _left = Frames;
        _recorders = Counters.Select(c => ProfilerRecorder.StartNew(ProfilerCategory.Render, c)).ToArray();
        RenderPipelineManager.endContextRendering += Frame;
        EditorApplication.playModeStateChanged += Stopped;
        Debug.Log("[Profile] recording…");
    }

    static void Stopped(PlayModeStateChange _) => End();

    static int _last;

    static void Frame(ScriptableRenderContext context, List<Camera> cameras)
    {
        if (Time.frameCount == _last) return;
        _last = Time.frameCount;
        for (int i = 0; i < Counters.Length; i++) _counts[i] = System.Math.Max(_counts[i], _recorders[i].LastValue);
        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, Timing) == 1)
        {
            _cpu += Timing[0].cpuFrameTime;
            _main += Timing[0].cpuMainThreadFrameTime;
            _render += Timing[0].cpuRenderThreadFrameTime;
            _gpu += Timing[0].gpuFrameTime;
            _timed++;
        }
        if (--_left > 0) return;
        End();
        EditorApplication.delayCall += Write;
    }

    static void End()
    {
        _left = 0;
        for (int i = 0; i < Counters.Length; i++)
        {
            _recorders[i].Dispose();
        }
        ProfilerDriver.enabled = _wasOn;
        RenderPipelineManager.endContextRendering -= Frame;
        EditorApplication.playModeStateChanged -= Stopped;
    }

    static void Write()
    {
        var text = new StringBuilder();
        text.AppendLine($"{SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, MSAA {GraphicsQuality.Samples}");
        int n = Mathf.Max(1, _timed);
        text.AppendLine($"a frame, ms: cpu {_cpu / n:0.0} (main {_main / n:0.0}, render thread {_render / n:0.0}), gpu {_gpu / n:0.0}, over {_timed} frames");
        text.AppendLine($"at most: {string.Join(", ", Counters.Select((c, i) => $"{_counts[i]} {c}"))}");
        text.AppendLine("cameras: " + string.Join(", ", Camera.allCameras.Select(c =>
            $"{c.name} {c.pixelWidth}x{c.pixelHeight}{(c.targetTexture != null ? " to texture" : "")}")));

        int first = Mathf.Max(ProfilerDriver.firstFrameIndex, ProfilerDriver.lastFrameIndex - Frames + 1), frames = 0;
        var main = new Dictionary<string, (float self, float total, float calls, float garbage)>();
        for (int f = first; f >= 0 && f <= ProfilerDriver.lastFrameIndex; f++)
        {
            using var view = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                HierarchyFrameDataView.columnSelfTime, false);
            if (view == null || !view.valid) continue;
            frames++;
            Add(view, view.GetRootItemID(), main);
        }
        text.AppendLine().AppendLine($"main thread over {frames} frames, a frame: own ms | with children ms | calls | garbage bytes");
        foreach (var m in main.OrderByDescending(m => m.Value.self).Take(Listed))
            text.AppendLine($"{m.Value.self / frames,7:0.00} {m.Value.total / frames,7:0.00} {m.Value.calls / frames,7:0.0} {m.Value.garbage / frames,9:0}  {m.Key}");
        System.IO.File.WriteAllText(File, text.ToString());
        Debug.Log($"[Profile] written to {File}\n{text}");
    }

    static readonly List<int> Children = new();

    static void Add(HierarchyFrameDataView view, int item, Dictionary<string, (float self, float total, float calls, float garbage)> into)
    {
        view.GetItemChildren(item, Children);
        foreach (int child in Children.ToArray())
        {
            string name = view.GetItemName(child);
            into.TryGetValue(name, out var sum);
            into[name] = (sum.self + view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnSelfTime),
                sum.total + view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnTotalTime),
                sum.calls + view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnCalls),
                sum.garbage + view.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnGcMemory));
            Add(view, child, into);
        }
    }
}
