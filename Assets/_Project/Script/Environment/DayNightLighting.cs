using UnityEngine;
using VContainer;

// Reads the clock and lights the world to match: the one directional light (sun by day, moon by night), the
// sky/ground hemisphere ambient the Battle shaders read (_BattleSkyColor, _BattleGroundColor), the distance fog, the
// fog over the map's border, and the camera's clear colour (the fog's, so the world fades into it).
//
// ITimeOfDay, not DayNightClock: inside an arena the run's own clock is the one in charge, and this must follow
// it without knowing that gates exist. See ActiveTimeOfDay.
[DisallowMultipleComponent]
public class DayNightLighting : MonoBehaviour
{
    // The loaded map's own palette, or null to use the scene default. Written on every swap, null included: a map
    // with no palette of its own must fall back to the scene's rather than inherit the last place's sky.
    public static DayLightConfig MapPalette;

    // The loaded map, whose border the edge fog closes over; null for none. Set by whatever loads the map.
    public static TerrainGrid Terrain;

    // The one running in the scene, for the Lighting cheat window.
    public static DayNightLighting Active { get; private set; }

    // While set, shown instead of the palette: the cheat window's live edit.
    public EnvironmentState? Override;

    static readonly int SkyId = Shader.PropertyToID("_BattleSkyColor");
    static readonly int GroundId = Shader.PropertyToID("_BattleGroundColor");
    static readonly int MapRectId = Shader.PropertyToID("_MapEdgeRect");
    static readonly int MapAxisId = Shader.PropertyToID("_MapEdgeAxis");
    static readonly int EdgeBandId = Shader.PropertyToID("_MapEdgeBand");

    ITimeOfDay _clock;
    DayLightConfig _sceneDefault;
    Light _light;

    [Inject]
    public void Construct(ITimeOfDay clock, DayLightConfig config)
    {
        _clock = clock;
        _sceneDefault = config;
    }

    public DayLightConfig Config => MapPalette != null ? MapPalette : _sceneDefault;

    // What is lit right now: the cheat's values while it holds them, else the palette at the clock's hour.
    public EnvironmentState Current => Override ?? Config.Evaluate(_clock.Time01);

    void OnEnable() => Active = this;

    void OnDisable()
    {
        if (Active == this) Active = null;
    }

    void Start()
    {
        if (_sceneDefault == null) Debug.LogError($"[{nameof(DayNightLighting)}] DayLightConfig not injected — assign it on the scope.", this);
        if (_clock == null) Debug.LogError($"[{nameof(DayNightLighting)}] {nameof(ITimeOfDay)} not injected — add this GameObject to the scope's Auto Inject list.", this);
    }

    void LateUpdate()
    {
        if (Config == null || _clock == null) return;
        EnvironmentState env = Current;

        var light = Sun();
        Vector3 travel = -env.lightFrom.normalized;
        light.transform.rotation = Quaternion.LookRotation(travel);
        light.color = env.lightColor;
        light.intensity = env.lightIntensity;
        light.shadowStrength = env.shadowStrength;

        Color sky = env.skyColor.linear * (env.hemisphereIntensity);
        Color ground = env.groundColor.linear * (env.hemisphereIntensity);
        Shader.SetGlobalVector(SkyId, sky);
        Shader.SetGlobalVector(GroundId, ground);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = env.fogColor;
        RenderSettings.fogStartDistance = env.fogStart;
        RenderSettings.fogEndDistance = env.fogEnd;

        var cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = env.fogColor;
        }

        EdgeFog(Config.edgeFogCells);
    }

    // The scene's directional light, made here when the scene has none.
    Light Sun()
    {
        if (_light != null) return _light;
        _light = RenderSettings.sun;
        if (_light == null)
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { _light = l; break; }
        if (_light == null)
        {
            _light = new GameObject("Sun").AddComponent<Light>();
            _light.type = LightType.Directional;
        }
        _light.shadows = LightShadows.Soft;
        RenderSettings.sun = _light;
        return _light;
    }

    // Rings the loaded map's border with fog (MapEdgeFog.hlsl).
    static void EdgeFog(float bandCells)
    {
        var grid = Terrain;
        if (grid == null)
        {
            Shader.SetGlobalFloat(EdgeBandId, 0f);
            return;
        }
        var tf = grid.transform;
        Vector3 origin = tf.TransformPoint(Vector3.zero);
        Vector3 alongX = tf.TransformVector(new Vector3(grid.Width * grid.CellSize, 0f, 0f));
        Vector3 alongZ = tf.TransformVector(new Vector3(0f, 0f, grid.Height * grid.CellSize));
        var flatX = new Vector2(alongX.x, alongX.z);
        var flatZ = new Vector2(alongZ.x, alongZ.z);
        float sizeX = flatX.magnitude, sizeZ = flatZ.magnitude;
        if (sizeX < 1e-4f || sizeZ < 1e-4f)
        {
            Shader.SetGlobalFloat(EdgeBandId, 0f);
            return;
        }
        flatX /= sizeX;
        flatZ /= sizeZ;
        Shader.SetGlobalVector(MapRectId, new Vector4(origin.x, origin.z, sizeX, sizeZ));
        Shader.SetGlobalVector(MapAxisId, new Vector4(flatX.x, flatX.y, flatZ.x, flatZ.y));
        Shader.SetGlobalFloat(EdgeBandId, bandCells * sizeX / Mathf.Max(grid.Width, 1));
    }
}
