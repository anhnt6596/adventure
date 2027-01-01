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

    // None if the kit is not baked. light: a scene may have trees and soil of its own (snow), whatever the island.
    static IslandRecipe? Art(string island, BattleLights.Look light)
    {
        if (!CatIslandKit.Load()) return null;
        var art = CatIslandKit.Preset(island);
        if (light == null) return art;
        art.tree = CatIslandKit.Choice(CatIslandKit.TreePart, light.trees, art.tree);
        art.soil = CatIslandKit.Choice(CatIslandKit.SoilPart, light.soil, art.soil);
        return art;
    }

    // The loaded map laid so that the cats' base, of that size, has its front a square behind the cats' last row; and its bridge
    // the strip of squares the battle is on, so that all of it can be stood on. Before anything asks the map where one can stand.
    public static void Fit(GameObject map, float fortSize)
    {
        CatIsland.LayMap(map.transform, fortSize);
        var field = new BattleField(CatIsland.BridgeFoot);
        foreach (var bridge in map.GetComponentsInChildren<Bridge>(true))
        {
            if (!(bridge.Shape is DeckRect deck)) continue;
            bridge.enabled = false;   // on again it takes its new place at once
            bridge.transform.position = field.Middle;
            (deck.width, deck.length) = (BattleField.Size.x / CatIsland.MapScale, BattleField.Size.y / CatIsland.MapScale);
            bridge.enabled = true;
        }
    }

    // The cats' base as that island has it: its fort, in its paint.
    public static CatFort.Style Fort(string name, BattleLights.Look light) => Art(name, light) is IslandRecipe art
        ? new CatFort.Style { Number = art.fort + 1, Paint = CatIslandKit.PaintOf(art) }
        : default;

    public static CatIsland Build(GameObject map, string name, BattleLights.Look light)
    {
        // The map's own art is deleted from the loaded copy, so it costs nothing: every renderer and its mesh, and the
        // grass, which draws itself with no renderer. What the battle reads from the map (the grid, the bridges, the
        // markers) has no art of its own and stays; the prefab itself is left as it is.
        foreach (var r in map.GetComponentsInChildren<Renderer>(true)) Object.Destroy(r);
        foreach (var f in map.GetComponentsInChildren<MeshFilter>(true)) Object.Destroy(f);
        foreach (var g in map.GetComponentsInChildren<GrassField>(true)) Object.Destroy(g);
        var holder = new GameObject("Island") { layer = BattleVisual.Layer }.transform;
        // Without the cat fort: it is the enemy base's own, which BattleWorld builds on the same cells.
        var island = CatIsland.Create(holder, Art(name, light) ?? default);
        island.LightSea(light);
        return island;
    }

    // The sun stands as in the Gallery's scene (DogvsCat/Gallery) at 10h; how bright it is, the ambient's colours and the fog's are
    // the home island's at noon (Resources/DayLights/DayLightIsland), so that both islands lie in the same sunshine; there is more of the
    // ambient (DayFill), for the troops' faces turned from the sun. The fog's
    // curve and the detail culling are as ModelGallery.EdgeFog sets them.
    const float NoonPitch = 64.3f, NoonYaw = 68.3f, Sunrise = 6f, Sunset = 19f, Hour = 10f, HorizonPitch = 8f;
    const float DayFill = 0.55f;
    const float ShadowBias = 0.05f, ShadowNormalBias = 0.4f;
    const float FogStart = 40f, FogEnd = 100f;

    // The one light of everything outside the lobby: the opening at sea, the ship's arrival and every battle.
    // look: the scene of the battle's chapter; null by day.
    // sunAt: the side it shines from, if not that (LevelDef.sunAt); its height stays, and the sky's disc and the sea's glint follow it.
    // turned: how far round the scene stands from a battle, degrees: the sun goes with it, and stays over the same side of the island.
    public static void Light(Camera cam, BattleLights.Look look = null, float sunAt = 0f, float turned = 0f)
    {
        var dayNight = Object.FindFirstObjectByType<DayNightLighting>();
        if (dayNight != null) dayNight.enabled = false;

        EnvironmentState light = AssetService.Get<DayLightConfig>("DayLights/DayLightIsland").Evaluate(0.5f);
        light.hemisphereIntensity = DayFill;
        float fogStart = FogStart, fogEnd = FogEnd;
        if (look != null)
        {
            (light.lightColor, light.lightIntensity) = (look.sun, look.sunPower);
            (light.skyColor, light.groundColor, light.hemisphereIntensity) = (look.sky, look.ground, look.fill);
            (light.fogColor, fogStart, fogEnd) = (look.fog, look.fogStart, look.fogEnd);
        }
        var sun = RenderSettings.sun;   // set in the scene (Lighting > Environment > Sun Source)
        float t = (Hour - Sunrise) / (Sunset - Sunrise);
        sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(HorizonPitch, NoonPitch, Mathf.Sin(t * Mathf.PI)),
            turned + (sunAt > 0f ? sunAt * 30f + 180f : NoonYaw - 90f + 180f * t), 0f);
        sun.color = light.lightColor;
        sun.intensity = light.lightIntensity;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = CatIsland.ShadowStrength;   // the same as the Gallery's island
        sun.shadowBias = ShadowBias;
        sun.shadowNormalBias = ShadowNormalBias;

        var (sky, equator, ground) = light.Ambient;
        SceneLighting.Ambient(sky, equator, ground);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = light.fogColor;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;

        // Fog by distance from the camera only, squared; none at the map's edge (the old MapEdgeFog, unused here).
        Shader.SetGlobalFloat("_MapEdgeBand", 0f);
        Shader.SetGlobalFloat("_GameFogCurve", 1f);
        // What still draws with the old Battle shaders (markers, rings) is lit by the same sky and ground.
        Shader.SetGlobalVector("_BattleSkyColor", sky.linear);
        Shader.SetGlobalVector("_BattleGroundColor", ground.linear);

        if (cam == null) return;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = light.fogColor;
        cam.farClipPlane = FogEnd + 10f;   // past the fog's end there is only its colour
        var cull = new float[32];
        cull[CatIsland.DetailLayer] = CatIsland.DetailCullDistance;
        cam.layerCullDistances = cull;
    }
}
