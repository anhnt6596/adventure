using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Only the lobby render texture sees the island sun. URP builds its light list and
// camera shadow distance inside the camera rendering callbacks.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class DogIslandLight : MonoBehaviour
{
    static readonly Color Sky = new Color32(159, 211, 238, 255);
    static readonly int FogCurve = Shader.PropertyToID("_GameFogCurve");
    static readonly int EdgeBand = Shader.PropertyToID("_MapEdgeBand");
    Camera _camera;
    Light _light, _previousSun;
    AmbientMode _mode;
    Color _sky, _equator, _ground, _fogColor;
    bool _active, _fog;
    FogMode _fogMode;
    float _intensity, _start, _end, _curve, _band, _shadowDistance;
    UniversalRenderPipelineAsset _pipeline;

    void Awake()
    {
        _camera = GetComponent<Camera>();
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = Sky;
        var sun = new GameObject("Island sun");
        sun.transform.SetParent(transform, false);
        _light = sun.AddComponent<Light>();
        _light.enabled = false;
        _light.type = LightType.Directional;
        _light.color = Color.white;
        _light.intensity = 1.6f / Mathf.PI;
        _light.shadows = LightShadows.Soft;
        _light.shadowNormalBias = .025f;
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
        Restore();
    }

    void Begin(ScriptableRenderContext context, Camera cam)
    {
        if (cam != _camera || _active) return;
        _previousSun = RenderSettings.sun;
        _mode = RenderSettings.ambientMode;
        _intensity = RenderSettings.ambientIntensity;
        _sky = RenderSettings.ambientSkyColor;
        _equator = RenderSettings.ambientEquatorColor;
        _ground = RenderSettings.ambientGroundColor;
        _fog = RenderSettings.fog;
        _fogMode = RenderSettings.fogMode;
        _fogColor = RenderSettings.fogColor;
        _start = RenderSettings.fogStartDistance;
        _end = RenderSettings.fogEndDistance;
        _curve = Shader.GetGlobalFloat(FogCurve);
        _band = Shader.GetGlobalFloat(EdgeBand);
        _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (_pipeline != null) _shadowDistance = _pipeline.shadowDistance;
        _active = true;

        // The web demo mirrors Z once. Keep the sun fixed in world space while orbiting.
        _light.transform.rotation = Quaternion.LookRotation(new Vector3(36f, -58f, 30f));
        _light.cullingMask = cam.cullingMask;
        _light.enabled = true;
        RenderSettings.sun = _light;
        var sky = Color.white * (1.1f / Mathf.PI);
        Color ground = new Color32(136, 170, 119, 255);
        ground = ground.linear * (1.1f / Mathf.PI);
        sky.a = ground.a = 1f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.ambientSkyColor = sky.gamma;
        RenderSettings.ambientEquatorColor = Color.Lerp(sky, ground, .5f).gamma;
        RenderSettings.ambientGroundColor = ground.gamma;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Sky;
        float radius = cam.transform.localPosition.magnitude;
        RenderSettings.fogStartDistance = Mathf.Max(125f, radius + 36f);
        RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + 140f;
        Shader.SetGlobalFloat(FogCurve, 0f);
        Shader.SetGlobalFloat(EdgeBand, 0f);
        if (_pipeline != null) _pipeline.shadowDistance = Mathf.Max(_shadowDistance, radius + 55f);
    }

    void End(ScriptableRenderContext context, Camera cam)
    {
        if (cam == _camera) Restore();
    }

    void Restore()
    {
        if (!_active) return;
        _active = false;
        if (_light != null) _light.enabled = false;
        if (_pipeline != null) _pipeline.shadowDistance = _shadowDistance;
        RenderSettings.sun = _previousSun;
        RenderSettings.ambientMode = _mode;
        RenderSettings.ambientIntensity = _intensity;
        RenderSettings.ambientSkyColor = _sky;
        RenderSettings.ambientEquatorColor = _equator;
        RenderSettings.ambientGroundColor = _ground;
        RenderSettings.fog = _fog;
        RenderSettings.fogMode = _fogMode;
        RenderSettings.fogColor = _fogColor;
        RenderSettings.fogStartDistance = _start;
        RenderSettings.fogEndDistance = _end;
        Shader.SetGlobalFloat(FogCurve, _curve);
        Shader.SetGlobalFloat(EdgeBand, _band);
    }
}
