using UnityEngine;

// The light of one place across a day, keyed on normalized time t (0 = midnight, 0.5 = noon, 1 = next midnight).
// DayNightLighting turns an instant of it into the real light: one directional light (the sun by day, the moon by
// night: every night is full moon), a sky/ground hemisphere ambient, the shadow strength and the distance fog.
//
// Intensities are Unity's own: the light's intensity, and the hemisphere's as URP Lit takes its ambient.
[CreateAssetMenu(menuName = "Environment/Day Light")]
public class DayLightConfig : ScriptableObject
{
    [Header("Light direction (world position the light shines from, toward the origin)")]
    public Vector3 sunFrom;
    public Vector3 moonFrom;
    [Tooltip("Where the sun stands at noon; zero: at Sun From all day.")]
    public Vector3 noonFrom;
    [Tooltip("Hours either side of noon over which the sun moves between Sun From and Noon From.")]
    [Min(0.01f)] public float noonHours = 3f;
    [Range(0f, 24f)] public float sunriseHour;
    [Range(0f, 24f)] public float sunsetHour;
    [Tooltip("Hours either side of sunrise and sunset over which the light turns from the moon to the sun.")]
    [Min(0.01f)] public float twilightHours;

    [Header("Over the day (t: 0 = midnight, 0.5 = noon)")]
    public Gradient lightColor;
    public AnimationCurve lightIntensity;
    public Gradient skyColor;
    public Gradient groundColor;
    public AnimationCurve hemisphereIntensity;
    public Gradient fogColor;

    [Header("Shadows and fog")]
    [Range(0f, 1f)] public float shadowStrength;
    public float fogStart;
    public float fogEnd;
    [Tooltip("Width, in cells, of the fog that closes in over the map's border.")]
    [Min(0f)] public float edgeFogCells;

    [Header("Shadows of clouds passing over")]
    [Tooltip("How dark they are; 0: none.")]
    [Range(0f, 1f)] public float cloudShade;
    [Tooltip("The share of the sky that has clouds.")]
    [Range(0f, 1f)] public float cloudCover;
    [Tooltip("Units a second, along x and z.")]
    public Vector2 cloudDrift;

    public EnvironmentState Evaluate(float t)
    {
        float hour = Mathf.Repeat(t, 1f) * 24f;
        float sun = Mathf.Min(Ramp(hour, sunriseHour), 1f - Ramp(hour, sunsetHour));
        Vector3 day = sunFrom.normalized;
        if (noonFrom != Vector3.zero)
            day = Vector3.Slerp(noonFrom.normalized, day, Mathf.SmoothStep(0f, 1f, Mathf.Abs(hour - 12f) / Mathf.Max(noonHours, 0.01f)));
        Vector3 from = Vector3.Slerp(moonFrom.normalized, day, Mathf.SmoothStep(0f, 1f, sun));
        return new EnvironmentState
        {
            lightFrom = from,
            lightColor = lightColor.Evaluate(t),
            lightIntensity = lightIntensity.Evaluate(t),
            skyColor = skyColor.Evaluate(t),
            groundColor = groundColor.Evaluate(t),
            hemisphereIntensity = hemisphereIntensity.Evaluate(t),
            shadowStrength = shadowStrength,
            fogColor = fogColor.Evaluate(t),
            fogStart = fogStart,
            fogEnd = fogEnd,
            cloudShade = cloudShade,
            cloudCover = cloudCover,
            cloudDrift = cloudDrift,
        };
    }

    // 0 before the edge, 1 after it, across the twilight window centred on it.
    float Ramp(float hour, float edge) => Mathf.Clamp01((hour - edge) / (2f * Mathf.Max(twilightHours, 0.01f)) + 0.5f);

    // The mockup's daylight through the day, a warm low sun at dawn and dusk, a bluish full moon at night.
    void Reset()
    {
        sunFrom = new Vector3(-6f, 10f, 4f);
        moonFrom = new Vector3(5f, 10f, 6f);
        sunriseHour = 6f;
        sunsetHour = 19f;
        twilightHours = 1f;
        shadowStrength = 1f;
        fogStart = 40f;
        fogEnd = 100f;
        edgeFogCells = 1.2f;

        var moon = new Color(0.62f, 0.72f, 1f);
        var dusk = new Color(1f, 0.72f, 0.5f);
        lightColor = Grad((0.2f, moon), (0.27f, dusk), (0.32f, Color.white), (0.75f, Color.white), (0.8f, dusk), (0.86f, moon));
        lightIntensity = Linear((0f, 0.375f), (0.2f, 0.375f), (0.27f, 0.75f), (0.32f, 1.2f), (0.75f, 1.2f), (0.8f, 0.75f), (0.86f, 0.375f), (1f, 0.375f));

        var nightSky = new Color(0.4f, 0.48f, 0.7f);
        var nightGround = new Color(0.2f, 0.26f, 0.3f);
        var ground = new Color32(0x88, 0xaa, 0x77, 0xff);
        skyColor = Grad((0.2f, nightSky), (0.32f, Color.white), (0.75f, Color.white), (0.86f, nightSky));
        groundColor = Grad((0.2f, nightGround), (0.32f, ground), (0.75f, ground), (0.86f, nightGround));
        hemisphereIntensity = Linear((0f, 0.3f), (0.2f, 0.3f), (0.32f, 0.55f), (0.75f, 0.55f), (0.86f, 0.3f), (1f, 0.3f));

        var dayFog = new Color32(0x9f, 0xd3, 0xee, 0xff);
        var nightFog = new Color(0.1f, 0.14f, 0.24f);
        fogColor = Grad((0.2f, nightFog), (0.27f, new Color(0.85f, 0.7f, 0.6f)), (0.32f, dayFog), (0.75f, dayFog),
                        (0.8f, new Color(0.85f, 0.62f, 0.5f)), (0.86f, nightFog));
    }

    [ContextMenu("Fill Default Palette")]
    void FillDefaultPalette() => Reset();

    static Gradient Grad(params (float t, Color c)[] stops)
    {
        var g = new Gradient();
        var ck = new GradientColorKey[stops.Length];
        var ak = new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) };
        for (int i = 0; i < stops.Length; i++) ck[i] = new GradientColorKey(stops[i].c, stops[i].t);
        g.SetKeys(ck, ak);
        return g;
    }

    // Straight between keys, so a plateau holds its value exactly instead of bulging past it.
    static AnimationCurve Linear(params (float t, float v)[] keys)
    {
        var frames = new Keyframe[keys.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            float slopeIn = i > 0 ? (keys[i].v - keys[i - 1].v) / (keys[i].t - keys[i - 1].t) : 0f;
            float slopeOut = i < keys.Length - 1 ? (keys[i + 1].v - keys[i].v) / (keys[i + 1].t - keys[i].t) : 0f;
            frames[i] = new Keyframe(keys[i].t, keys[i].v, slopeIn, slopeOut);
        }
        return new AnimationCurve(frames);
    }
}

// The light at one instant. Colours are as authored (sRGB); intensities in mockup units (see DayLightConfig).
public struct EnvironmentState
{
    public Vector3 lightFrom;
    public Color lightColor;
    public float lightIntensity;
    public Color skyColor;
    public Color groundColor;
    public float hemisphereIntensity;
    public float shadowStrength;
    public Color fogColor;
    public float fogStart;
    public float fogEnd;
    public float cloudShade;
    public float cloudCover;
    public Vector2 cloudDrift;

    // Its sky and ground as the ambient's three colours (SceneLighting.Ambient).
    public (Color sky, Color equator, Color ground) Ambient
    {
        get
        {
            Color sky = skyColor.linear * hemisphereIntensity, ground = groundColor.linear * hemisphereIntensity;
            sky.a = ground.a = 1f;
            return (sky.gamma, Color.Lerp(sky, ground, .5f).gamma, ground.gamma);
        }
    }
}
