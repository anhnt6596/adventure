using UnityEngine;

// The battle on a cats' island in the new 3D look, exactly as the Gallery shows it (Docs/art/RENDER.md): the
// island and its sea as the level's preset mixes them (LevelDef.island, CatIslandMix), and the dogs' ship
// (CatIsland), in place of the map's flat art; the Gallery's light, ambient and fog
// at its opening hour; the battle camera's angle on the bridge's middle; and, before the Ready, the ship sailing in,
// straight under that camera (CatIsland.SailIn) or, in the game's first match, with the camera riding it (PlayShot). The map prefab still gives the grid, the bridge and the markers, laid
// over the land (Fit): only its own art is hidden. The old day-night lighting stays in the scene, switched off here.
public static class BattleIsland
{
    // The maps the island stands in for: CatIsland is laid out on CardBattle_L1's cells.
    public static bool For(string mapId) => mapId == "CardBattle_L1";

    static IslandRecipe? Art(string island) => CatIslandKit.Load() ? CatIslandKit.Preset(island) : null;   // none if the kit is not baked

    // The loaded map laid over the island's land, its bridge the strip of squares the battle is on, so that all of it can
    // be stood on. Before anything asks the map where one can stand.
    public static void Fit(GameObject map)
    {
        CatIsland.LayOnLand(map.transform);
        var field = new BattleField(CatIsland.OnLand(new Vector3(40f, 0f, 38f)));
        foreach (var bridge in map.GetComponentsInChildren<Bridge>(true))
        {
            if (!(bridge.Shape is DeckRect deck)) continue;
            bridge.enabled = false;   // on again it takes its new place at once
            bridge.transform.position = field.Middle;
            (deck.width, deck.length) = (BattleField.Size.x / CatIsland.LandScale, BattleField.Size.y / CatIsland.LandScale);
            bridge.enabled = true;
        }
    }

    // The cats' base as that island has it: its fort, in its paint.
    public static CatFort.Style Fort(string name) => Art(name) is IslandRecipe art
        ? new CatFort.Style { Number = art.fort + 1, Paint = CatIslandKit.PaintOf(art) }
        : default;

    public static CatIsland Build(GameObject map, string name)
    {
        // The map's own art is deleted from the loaded copy, so it costs nothing: every renderer and its mesh, and the
        // grass, which draws itself with no renderer. What the battle reads from the map (the grid, the bridges, the
        // markers) has no art of its own and stays; the prefab itself is left as it is.
        foreach (var r in map.GetComponentsInChildren<Renderer>(true)) Object.Destroy(r);
        foreach (var f in map.GetComponentsInChildren<MeshFilter>(true)) Object.Destroy(f);
        foreach (var g in map.GetComponentsInChildren<GrassField>(true)) Object.Destroy(g);
        var holder = new GameObject("Island") { layer = BattleVisual.Layer }.transform;
        // Without the cat fort: it is the enemy base's own, which BattleWorld builds on the same cells.
        return CatIsland.Create(holder, Art(name) ?? default);
    }

    // The Gallery's scene (DogvsCat/Gallery) at its opening hour, 10h: its sun, ambient and fog, as ModelGallery
    // reads and dims them; the island's fog curve and detail culling as ModelGallery.EdgeFog sets them.
    const float NoonPitch = 64.3f, NoonYaw = 68.3f, Sunrise = 6f, Sunset = 19f, Hour = 10f, HorizonPitch = 8f;
    const float SunIntensity = 0.509f, ShadowBias = 0.05f, ShadowNormalBias = 0.4f;
    static readonly Color AmbientSky = new Color(0.6263f, 0.6263f, 0.6263f);
    static readonly Color AmbientEquator = new Color(0.5045f, 0.5325f, 0.4928f);
    static readonly Color AmbientGround = new Color(0.325f, 0.411f, 0.282f);
    static readonly Color FogColor = new Color(0.6235f, 0.8275f, 0.9333f);
    const float FogStart = 40f, FogEnd = 100f;

    // From the battle's light (0) to a scene's bright noon (1), the home island's own (Resources/DayLights/DayLightIsland).
    // After Light, whose sun's direction and fog's distances stay.
    public static void Sunny(Camera cam, float k)
    {
        var noon = AssetService.Get<DayLightConfig>("DayLights/DayLightIsland").Evaluate(0.5f);
        var sun = RenderSettings.sun;
        sun.color = Color.Lerp(Color.white, noon.lightColor, k);
        sun.intensity = Mathf.Lerp(SunIntensity, noon.lightIntensity, k);
        sun.shadowStrength = Mathf.Lerp(CatIsland.ShadowStrength, noon.shadowStrength, k);
        var (sky, equator, ground) = noon.Ambient;
        SceneLighting.Ambient(Color.Lerp(AmbientSky, sky, k), Color.Lerp(AmbientEquator, equator, k), Color.Lerp(AmbientGround, ground, k));
        RenderSettings.fogColor = Color.Lerp(FogColor, noon.fogColor, k);
        cam.backgroundColor = RenderSettings.fogColor;
    }

    public static void Light(Camera cam)
    {
        var dayNight = Object.FindFirstObjectByType<DayNightLighting>();
        if (dayNight != null) dayNight.enabled = false;

        var sun = RenderSettings.sun;   // set in the scene (Lighting > Environment > Sun Source)
        float t = (Hour - Sunrise) / (Sunset - Sunrise);
        sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(HorizonPitch, NoonPitch, Mathf.Sin(t * Mathf.PI)), NoonYaw - 90f + 180f * t, 0f);
        sun.color = Color.white;
        sun.intensity = SunIntensity;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = CatIsland.ShadowStrength;   // the same as the Gallery's island
        sun.shadowBias = ShadowBias;
        sun.shadowNormalBias = ShadowNormalBias;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.ambientSkyColor = AmbientSky;
        RenderSettings.ambientEquatorColor = AmbientEquator;
        RenderSettings.ambientGroundColor = AmbientGround;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = FogColor;
        RenderSettings.fogStartDistance = FogStart;
        RenderSettings.fogEndDistance = FogEnd;

        // Fog by distance from the camera only, squared; none at the map's edge (the old MapEdgeFog, unused here).
        Shader.SetGlobalFloat("_MapEdgeBand", 0f);
        Shader.SetGlobalFloat("_GameFogCurve", 1f);
        // What still draws with the old Battle shaders (markers, rings) is lit by the same sky and ground.
        Shader.SetGlobalVector("_BattleSkyColor", AmbientSky.linear);
        Shader.SetGlobalVector("_BattleGroundColor", AmbientGround.linear);

        if (cam == null) return;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = FogColor;
        cam.farClipPlane = FogEnd + 10f;   // past the fog's end there is only its colour
        var cull = new float[32];
        cull[CatIsland.DetailLayer] = CatIsland.DetailCullDistance;
        cam.layerCullDistances = cull;
    }
}
