using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// The one door to assets found by name. A key is the path inside Resources ("CardPortraits/bone_basher"), and becomes the
// asset's address when Addressables take over: only this class changes then. Those cannot be had at once on the web, so
// what a scene needs is to be Preloaded while it loads. Get still loads what was not, and a development build lists
// those keys when the scene goes. Folders and names: Docs/tech/ARCHITECTURE.md, "Assets".
public static class AssetService
{
    static readonly Dictionary<(string key, Type type), Object> Loaded = new Dictionary<(string, Type), Object>();
    static readonly HashSet<(string key, Type type)> Missing = new HashSet<(string, Type)>();   // asked for once, not there
    static readonly List<string> OnTheSpot = new List<string>();
    static bool _watching;

    public static UniTask Preload<T>(params string[] keys) where T : Object
    {
        var loads = new List<UniTask>();
        foreach (var key in keys)
            if (!Has<T>(key, out _)) loads.Add(LoadAsync<T>(key));
        return UniTask.WhenAll(loads);
    }

    // Null if there is none; the caller says what that means.
    public static T Get<T>(string key) where T : Object
    {
        if (Has<T>(key, out var asset)) return asset;
        if (Missing.Contains((key, typeof(T)))) return null;
        asset = Resources.Load<T>(key);
        if (asset == null)
        {
            Missing.Add((key, typeof(T)));
            return null;
        }
        Loaded[(key, typeof(T))] = asset;
        if (Debug.isDebugBuild) Note(key);
        return asset;
    }

    // Lets go of an asset once nothing made from it is left.
    public static void Release<T>(string key) where T : Object => Loaded.Remove((key, typeof(T)));

    static async UniTask LoadAsync<T>(string key) where T : Object
    {
        var request = Resources.LoadAsync<T>(key);
        await request;
        if (request.asset != null) Loaded[(key, typeof(T))] = request.asset;
    }

    static bool Has<T>(string key, out T asset) where T : Object
    {
        asset = Loaded.TryGetValue((key, typeof(T)), out var found) ? found as T : null;
        return asset != null;
    }

    static void Note(string key)
    {
        OnTheSpot.Add(key);
        if (_watching) return;
        _watching = true;
        SceneManager.sceneUnloaded += scene =>
        {
            if (OnTheSpot.Count == 0) return;
            Debug.LogWarning($"[AssetService] {OnTheSpot.Count} assets not preloaded by '{scene.name}': {string.Join(", ", OnTheSpot)}");
            OnTheSpot.Clear();
        };
    }
}
