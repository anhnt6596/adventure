using UnityEngine;

// The game keeps running when its window loses focus, in the editor's play mode as well as in a build. Set from
// code at startup so it does not depend on an editor that is holding stale Player Settings in memory.
public static class RunInBackground
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Enable() => Application.runInBackground = true;
}
