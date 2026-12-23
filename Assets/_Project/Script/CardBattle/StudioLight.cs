using UnityEngine;
using UnityEngine.Rendering;

// The light of a model shown in the UI, whatever hour and scene it is shown over: mostly a bright ambient, with a soft
// light from over the camera's left shoulder and no shadows. On the camera that films it.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class StudioLight : MonoBehaviour
{
    static readonly Quaternion From = Quaternion.Euler(35f, 25f, 0f);   // from the camera's own facing
    static readonly Color Tint = new Color(1f, .97f, .92f);
    const float Intensity = .3f;
    static readonly Color Sky = new Color(.86f, .87f, .9f), Equator = new Color(.8f, .8f, .82f), Ground = new Color(.7f, .68f, .67f);

    readonly SceneLighting _scene = new SceneLighting();
    Camera _camera;

    void Awake() => _camera = GetComponent<Camera>();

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
        _scene.Shine(Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f) * From, Tint, Intensity, LightShadows.None);
        SceneLighting.Ambient(Sky, Equator, Ground);
        SceneLighting.Fog(Sky, 1000f, 1100f, Vector4.zero);   // far past anything on a stage
    }

    void End(ScriptableRenderContext context, Camera cam)
    {
        if (cam == _camera) _scene.Release();
    }
}
