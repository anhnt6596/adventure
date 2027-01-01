using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The scene's one sun (Lighting > Environment > Sun Source), ambient and fog as they stand, held while one camera
// draws under a light of its own, and put back after.
public sealed class SceneLighting
{
    static readonly int CloudShade = Shader.PropertyToID("_CloudShade");
    static readonly int FogCurve = Shader.PropertyToID("_GameFogCurve");
    static readonly int EdgeBand = Shader.PropertyToID("_MapEdgeBand");

    public Light Sun { get; private set; }
    public UniversalRenderPipelineAsset Pipeline { get; private set; }
    public float ShadowDistance { get; private set; }
    public bool Held { get; private set; }

    Quaternion _sunTurn;
    Color _sunColor, _sky, _equator, _ground, _fogColor;
    LightShadows _sunShadows;
    float _sunIntensity, _sunStrength, _sunBias, _intensity, _start, _end, _curve, _band;
    AmbientMode _mode;
    FogMode _fogMode;
    bool _sunOn, _fog;
    Vector4 _clouds;
    int _cascades;

    // False when it is held already.
    public bool Hold()
    {
        if (Held) return false;
        Sun = RenderSettings.sun;
        _sunOn = Sun.enabled;
        _sunTurn = Sun.transform.rotation;
        _sunColor = Sun.color;
        _sunIntensity = Sun.intensity;
        _sunShadows = Sun.shadows;
        _sunStrength = Sun.shadowStrength;
        _sunBias = Sun.shadowNormalBias;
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
        _clouds = Shader.GetGlobalVector(CloudShade);
        _curve = Shader.GetGlobalFloat(FogCurve);
        _band = Shader.GetGlobalFloat(EdgeBand);
        Pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (Pipeline != null) (ShadowDistance, _cascades) = (Pipeline.shadowDistance, Pipeline.shadowCascadeCount);
        return Held = true;
    }

    // While it is held: the sun on, shining this way.
    public void Shine(Quaternion turn, Color color, float intensity, LightShadows shadows)
    {
        Sun.transform.rotation = turn;
        Sun.color = color;
        Sun.intensity = intensity;
        Sun.shadows = shadows;
        Sun.enabled = true;
    }

    // Colours as the pickers have them.
    public static void Ambient(Color sky, Color equator, Color ground)
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.ambientSkyColor = sky;
        RenderSettings.ambientEquatorColor = equator;
        RenderSettings.ambientGroundColor = ground;
    }

    // By distance only, with no fog at a map's edge. clouds: as GameLit.hlsl takes them, zero for none.
    public static void Fog(Color color, float start, float end, Vector4 clouds)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = color;
        RenderSettings.fogStartDistance = start;
        RenderSettings.fogEndDistance = end;
        Shader.SetGlobalVector(CloudShade, clouds);
        Shader.SetGlobalFloat(FogCurve, 0f);
        Shader.SetGlobalFloat(EdgeBand, 0f);
    }

    public void Release()
    {
        if (!Held) return;
        Held = false;
        if (Sun != null)   // gone already when the scene is closing
        {
            Shine(_sunTurn, _sunColor, _sunIntensity, _sunShadows);
            Sun.enabled = _sunOn;
            Sun.shadowStrength = _sunStrength;
            Sun.shadowNormalBias = _sunBias;
        }
        if (Pipeline != null) (Pipeline.shadowDistance, Pipeline.shadowCascadeCount) = (ShadowDistance, _cascades);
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
        Shader.SetGlobalVector(CloudShade, _clouds);
        Shader.SetGlobalFloat(FogCurve, _curve);
        Shader.SetGlobalFloat(EdgeBand, _band);
    }
}
