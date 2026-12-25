using UnityEngine;
using UnityEngine.Rendering;

// The light of a model shown in the UI, whatever hour and scene it is shown over: the home island's (DayLightIsland, at the
// lobby's hour), so its colours are the ones seen there, but the sun always over the camera's left shoulder, a little more
// light on the shaded sides, and no shadows. On the camera that films it.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class StudioLight : MonoBehaviour
{
    static readonly Quaternion From = Quaternion.Euler(42f, 35f, 0f);   // from the camera's own facing
    const float Fill = 1.35f;   // the island's sky and ground light, times this
    static readonly Color Floor = new Color(.78f, .68f, .6f);   // in place of its grass, which would tint the shaded sides green

    readonly SceneLighting _scene = new SceneLighting();
    Camera _camera;
    EnvironmentState _day;

    void Awake()
    {
        _camera = GetComponent<Camera>();
        _day = AssetService.Get<DayLightConfig>("DayLights/DayLightIsland").Evaluate(DogIsland.LobbyHour / 24f);
        _day.hemisphereIntensity *= Fill;
        _day.groundColor = Floor;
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
        _scene.Shine(Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f) * From, _day.lightColor, _day.lightIntensity, LightShadows.None);
        var (sky, equator, ground) = _day.Ambient;
        SceneLighting.Ambient(sky, equator, ground);
        SceneLighting.Fog(_day.fogColor, 1000f, 1100f, Vector4.zero);   // far past anything on a stage
    }

    void End(ScriptableRenderContext context, Camera cam)
    {
        if (cam == _camera) _scene.Release();
    }
}
