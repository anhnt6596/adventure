using UnityEngine;
using UnityEngine.Rendering;

// Lights the lobby's island with the scene's one sun (Lighting > Environment > Sun Source): turned to the island's hour
// (Resources/DayLights/DayLightIsland) while its camera draws, and put back after. URP reads the lights and the shadow distance after beginCameraRendering.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class DogIslandLight : MonoBehaviour
{
    readonly SceneLighting _scene = new SceneLighting();
    Camera _camera;
    // From the camera to what it looks at: that is always clear of the haze, the island far behind it is not.
    public float Distance { get; set; }
    public float Hour { get; set; }
    // The sky with its sun behind the island; false: the fog's colour alone, for a camera that never sees over the sea.
    public bool Sky { set => _camera.clearFlags = value ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor; }
    DayLightConfig _day;
    public Vector3 SunFrom => _day.Evaluate(Hour / 24f).lightFrom.normalized;   // toward it

    void Awake()
    {
        _camera = GetComponent<Camera>();
        gameObject.AddComponent<Skybox>().material = AssetService.Get<Material>("Look/Sky");
        Sky = false;
        _day = AssetService.Get<DayLightConfig>("DayLights/DayLightIsland");
        if (_day == null) Debug.LogError($"[{nameof(DogIslandLight)}] Resources/DayLights/DayLightIsland is missing.", this);
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += Begin;
        RenderPipelineManager.endCameraRendering += End;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Begin;
        RenderPipelineManager.endCameraRendering -= End;
        _scene.Release();
    }

    void Begin(ScriptableRenderContext context, Camera cam)
    {
        if (cam != _camera || !_scene.Hold()) return;
        EnvironmentState day = _day.Evaluate(Hour / 24f);
        _scene.Shine(Quaternion.LookRotation(-day.lightFrom), day.lightColor, day.lightIntensity, LightShadows.Soft);
        _scene.Sun.shadowStrength = day.shadowStrength;
        _scene.Sun.shadowNormalBias = .025f;
        _camera.backgroundColor = day.fogColor;
        var (sky, equator, ground) = day.Ambient;
        SceneLighting.Ambient(sky, equator, ground);
        float start = Mathf.Max(day.fogStart, Distance + 36f);
        Vector2 drift = day.cloudDrift * Time.unscaledTime;
        SceneLighting.Fog(day.fogColor, start, start + day.fogEnd - day.fogStart,
            new Vector4(day.cloudShade, day.cloudCover, drift.x, drift.y));
        if (_scene.Pipeline == null) return;
        _scene.Pipeline.shadowDistance = Mathf.Max(_scene.ShadowDistance, cam.transform.localPosition.magnitude + 55f);
        // The island lies all at about one distance: cascades would leave their near ones empty, and draw what casts once for each.
        _scene.Pipeline.shadowCascadeCount = 1;
    }

    void End(ScriptableRenderContext context, Camera cam)
    {
        if (cam == _camera) _scene.Release();
    }
}
