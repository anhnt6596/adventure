using UnityEditor;
using UnityEngine;

// Dev tool: the running scene's light, live. Any edit holds the shown values over the day palette until "Back to
// palette"; "Log values" prints them in the palette's terms, to be typed into the DayLightConfig asset.
public class LightingCheatWindow : EditorWindow
{
    [MenuItem("DogvsCat/Cheats/Lighting")]
    static void Open() => GetWindow<LightingCheatWindow>("Lighting");

    void OnInspectorUpdate() => Repaint();

    void OnGUI()
    {
        var lighting = EditorApplication.isPlaying ? DayNightLighting.Active : null;
        if (lighting == null || lighting.Config == null)
        {
            EditorGUILayout.HelpBox("Enter play mode in a battle or the gallery to use this.", MessageType.Info);
            return;
        }

        EnvironmentState env = lighting.Current;
        EditorGUILayout.LabelField(lighting.Override.HasValue ? "Holding edited values" : "Following the day palette", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();

        EditorGUILayout.LabelField("Sun / moon", EditorStyles.boldLabel);
        env.lightFrom = EditorGUILayout.Vector3Field("Shines from", env.lightFrom);
        env.lightColor = EditorGUILayout.ColorField("Colour", env.lightColor);
        env.lightIntensity = EditorGUILayout.Slider("Intensity", env.lightIntensity, 0f, 4f);
        env.shadowStrength = EditorGUILayout.Slider("Shadow strength", env.shadowStrength, 0f, 1f);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Hemisphere", EditorStyles.boldLabel);
        env.skyColor = EditorGUILayout.ColorField("Sky", env.skyColor);
        env.groundColor = EditorGUILayout.ColorField("Ground", env.groundColor);
        env.hemisphereIntensity = EditorGUILayout.Slider("Intensity", env.hemisphereIntensity, 0f, 4f);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Fog", EditorStyles.boldLabel);
        env.fogColor = EditorGUILayout.ColorField("Colour", env.fogColor);
        env.fogStart = EditorGUILayout.FloatField("Start", env.fogStart);
        env.fogEnd = EditorGUILayout.FloatField("End", env.fogEnd);

        if (EditorGUI.EndChangeCheck()) lighting.Override = env;

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        using (new EditorGUI.DisabledScope(!lighting.Override.HasValue))
            if (GUILayout.Button("Back to palette")) lighting.Override = null;
        if (GUILayout.Button("Log values")) Debug.Log(Describe(env));
        EditorGUILayout.EndHorizontal();
    }

    static string Describe(EnvironmentState e) =>
        "[Lighting]\n" +
        $"shines from: {V(e.lightFrom)}\n" +
        $"light colour: {C(e.lightColor)}  intensity: {e.lightIntensity:0.###}  shadow strength: {e.shadowStrength:0.###}\n" +
        $"sky: {C(e.skyColor)}  ground: {C(e.groundColor)}  hemisphere intensity: {e.hemisphereIntensity:0.###}\n" +
        $"fog colour: {C(e.fogColor)}  start: {e.fogStart:0.##}  end: {e.fogEnd:0.##}";

    static string V(Vector3 v) => $"({v.x:0.###}, {v.y:0.###}, {v.z:0.###})";
    static string C(Color c) => $"#{ColorUtility.ToHtmlStringRGB(c)} ({c.r:0.###}, {c.g:0.###}, {c.b:0.###})";
}
