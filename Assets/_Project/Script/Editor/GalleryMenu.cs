using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

// DogvsCat/Gallery: opens the model gallery scene, making it the first time (one object holding ModelGallery and the
// card battle config, and a directional light), and plays it straight from that scene rather than from the loading
// scene.
public static class GalleryMenu
{
    const string ScenePath = "Assets/_Project/Scenes/Gallery.unity";

    [MenuItem("DogvsCat/Gallery")]
    static void Open()
    {
        if (EditorApplication.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        else Make();
        // Playing from this scene; PlayFromLoading puts its own start scene back on the next reload.
        EditorSceneManager.playModeStartScene = null;
        EditorApplication.EnterPlaymode();
    }

    static void Make()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var gallery = new GameObject("Gallery").AddComponent<ModelGallery>();
        var sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.intensity = 1.2f;
        sun.color = new Color(1f, 0.96f, 0.88f);
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.sun = sun;
        var guids = AssetDatabase.FindAssets("t:CardBattleConfig");
        if (guids.Length > 0)
            gallery.config = AssetDatabase.LoadAssetAtPath<CardBattleConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
        else Debug.LogWarning("[Gallery] no CardBattleConfig found: card models and emblems will be empty.");
        gallery.panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/Settings/Panel Settings.asset");
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        EditorSceneManager.SaveScene(scene, ScenePath);
    }
}
