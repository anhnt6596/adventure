using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

// A dev viewer for every model in the card battle: pick one from a list (troops, bosses, card models, emblems), turn
// round it and zoom (drag, wheel), and play its moves: the ones every figure has, and a boss's named ones. Everything
// is built in code at Play; the scene holds this, its directional light and its Lighting settings (ambient, fog),
// see DogvsCat/Gallery. Stood on a plain floor, at the battle's hour or any other picked here: outside daylight the
// scene's light and ambient are dimmed, nothing else changes.
public class ModelGallery : MonoBehaviour
{
    public CardBattleConfig config;
    [Tooltip("The game's UI panel, for the scenes of the stage map.")]
    public PanelSettings panel;

    [Header("Day and night")]
    [Range(0f, 24f)] public float startHour = 10f;
    [Range(0f, 24f)] public float sunriseHour = 6f;
    [Range(0f, 24f)] public float sunsetHour = 19f;
    [Tooltip("Hours either side of sunrise and sunset over which the light dims.")]
    [Min(0.01f)] public float twilightHours = 1f;
    [Tooltip("The light's intensity at night, as a share of the scene's.")]
    [Range(0f, 1f)] public float nightLight = 0.25f;
    [Tooltip("The ambient at night, as a share of the scene's.")]
    [Range(0f, 1f)] public float nightAmbient = 0.4f;

    const float PanelWidth = 230f;
    static readonly TroopFigure[] Bosses =
    {
        TroopFigure.PersianCat, TroopFigure.MonkCat, TroopFigure.ZitherCat,
        TroopFigure.NinjaCat, TroopFigure.SamuraiCat,
    };
    static readonly string[] Tabs = { "Troops", "Bosses", "Cards", "Emblems", "Bases", "Admirals", "Islands", "Map scenes" };

    readonly struct Entry
    {
        public readonly string Label;
        public readonly System.Func<Transform, Bounds?> Build;
        public Entry(string label, System.Func<Transform, Bounds?> build) { Label = label; Build = build; }
    }

    readonly List<Entry>[] _lists = System.Array.ConvertAll(Tabs, _ => new List<Entry>());
    int _tab, _picked = -1;
    Vector2 _scroll, _lightScroll;
    bool _lighting;
    Transform _stage;
    BlockFigure _figure;
    SmokeBomb _smoke;
    HoundFigure[] _hounds;
    bool _thirdHound;
    IBossSkills _boss;
    DogShip _ship;
    AdmiralFigure _admiral;
    DragonPalmVisual _dragon;
    ChiefSkills _chief;
    FrostSkills _frost;
    SkillCats _cats;
    static readonly string[] Commanders = { "Bang", "Chief", "Frost" };
    static readonly string[] CommanderLabels = { "Bang chủ", "Tù trưởng", "Bà Sương" };
    string _commander = "Bang";
    bool _reseat;
    int _pack = 2, _freeze = 2;
    int _fragments = 5;
    bool _followDragon = true;
    CatIsland _island;
    DogIsland _preview;
    CatIslandMix _mix;
    IslandRecipe _recipe;
    readonly bool[] _keep = new bool[IslandRecipe.Parts];   // the parts a roll leaves as they are
    readonly System.Random _roll = new System.Random();
    bool _previewShip, _previewLight;
    Vector3 _overview;
    float _overviewWidth;
    UniversalRenderPipelineAsset _previewPipeline;
    float _savedShadowDistance;
    CatFortPreview _fort;
    Vector3 _fortFocus;
    GameObject _floor;
    Camera _cam;
    float _hour = 12f, _litHour = -1f;
    Light _sun;
    float _sunIntensity, _ambientIntensity, _noonPitch, _noonYaw;
    Color _ambientSky, _ambientEquator, _ambientGround;
    System.Action _restoreDaylight;
    float _yaw = 200f, _pitch = 20f, _distance = 4f;
    Vector3 _focus = Vector3.up * 0.5f;
    ShotMark _target;   // in front of the model


    void Start()
    {
        _hour = startHour;
        _cam = GalleryCamera();
        TakeDaylight();
        _floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        _floor.name = "Floor";
        Destroy(_floor.GetComponent<Collider>());
        _floor.transform.localScale = new Vector3(4f, 1f, 4f);
        var floor = new Material(AssetService.Get<Material>("Look/Ground"));
        floor.SetColor("_BaseColor", new Color(0.55f, 0.62f, 0.48f));
        _floor.GetComponent<Renderer>().sharedMaterial = floor;
        _stage = new GameObject("Stage") { layer = BattleVisual.Layer }.transform;
        _stage.position = Vector3.zero;
        _target = new ShotMark();

        var bosses = new HashSet<TroopFigure>(Bosses);
        foreach (TroopFigure kind in System.Enum.GetValues(typeof(TroopFigure)))
            if (kind != TroopFigure.Capsule && !bosses.Contains(kind)) _lists[0].Add(Figure(kind));
        foreach (var kind in Bosses) _lists[1].Add(Figure(kind));
        if (config != null)
            foreach (var card in config.deck)
            {
                if (card == null || card.kind == CardKind.Troop) continue;
                var c = card;
                _lists[c.kind == CardKind.Passive ? 3 : 2].Add(new Entry($"{c.displayName} ({c.id})",
                    parent => CardPortrait.Build(c, parent, out var b) ? b : (Bounds?)null));
            }
        // The starter admirals in one and the same chair at one and the same table (AdmiralChair, the first chair's),
        // the table laid with his own things, the feet's level on the floor; the view framed on the chair and table, so
        // it stays put from one admiral to the next. Stand up / Sit down plays the move.
        foreach (var (who, label) in new[] { ("Chief", "Tù trưởng"), ("Bang", "Bang chủ"), ("Frost", "Bà Sương") })
            _lists[5].Add(new Entry(label, parent =>
            {
                // Set here, not found under the stage after building: the one picked before is destroyed only at the
                // frame's end, and would be found first.
                var seat = new GameObject("Seat") { layer = parent.gameObject.layer }.transform;
                seat.SetParent(parent, false);
                _admiral = AdmiralFigure.Create(who, seat);
                if (_admiral == null) return null;
                seat.localPosition = Vector3.up * _admiral.FloorDepth;
                var chair = AdmiralFigure.Model("AdmiralChair", seat);
                var kit = new GameObject("Kit") { layer = parent.gameObject.layer }.transform;
                kit.SetParent(seat, false);
                kit.SetLocalPositionAndRotation(_admiral.Table.position, _admiral.Table.rotation);
                AdmiralFigure.Model("Admiral" + who + "Kit", kit);
                if (who == "Bang") _dragon = _admiral.gameObject.AddComponent<DragonPalmVisual>();
                return chair != null ? Bounds(chair.transform) : Bounds(seat);
            }));
        // The three admirals on the island's ship, the one picked in the middle chair: only he casts the main skill;
        // every one's passive can run. Practice cats walk down the main axis for the skills to hit.
        _lists[5].Add(new Entry("Đô đốc · Island", parent =>
        {
            var island = FirstIsland(parent);
            var sides = System.Array.FindAll(new[] { "Bang", "Frost", "Chief" }, who => who != _commander);
            island.Ship.SeatOfficers(_commander, sides[0], sides[1]);
            _cats = new SkillCats(island.transform) { Shown = true };
            _dragon = island.Ship.Officer("Bang").gameObject.AddComponent<DragonPalmVisual>();
            (_chief = island.Ship.Officer("Chief").gameObject.AddComponent<ChiefSkills>()).Setup(island.transform, _cats, _cats);
            (_frost = island.Ship.Officer("Frost").gameObject.AddComponent<FrostSkills>()).Setup(island.transform, _cats);
            return new Bounds(CatIsland.BridgeMiddle, Vector3.one);
        }));
        _lists[5].Add(new Entry("Tù trưởng · Chó săn", parent =>
        {
            _hounds = new HoundFigure[3];
            for (int i = 0; i < _hounds.Length; i++)
                _hounds[i] = HoundFigure.Create((HoundFigure.Coat)i, parent, .558f);
            ArrangeHounds(false);
            return new Bounds(parent.position + Vector3.up * .4f, new Vector3(2.25f, 1f, 1.65f));
        }));
        // The dogs' ship at the base's battle size (1.8 tiles of 2 units), at sea.
        _lists[4].Add(new Entry("DogShip", parent =>
        {
            // Its bow toward the gallery's opening view.
            var ship = DogShip.Create(parent, 3.6f, BattleColors.PlayerStructure, Vector3.forward);
            Sea(parent, DogShip.WaterY * 3.6f);
            return Bounds(ship.transform);
        }));
        // The cats' first island as the battle has it, the ship at its bridge.
        _lists[4].Add(new Entry("Cat island 1", parent =>
        {
            FirstIsland(parent);
            return new Bounds(CatIsland.BridgeMiddle, Vector3.one);
        }));
        for (int i = 0; i < CatFortPreview.Labels.Length; i++)
        {
            int number = i + 1;
            _lists[4].Add(new Entry($"{number:00} · {CatFortPreview.Labels[i]}", parent =>
            {
                _fort = new CatFortPreview(parent, number);
                return new Bounds(parent.position + Vector3.up * 2.1f, new Vector3(4, 4.8f, 4));
            }));
        }
        AddIsland("Đảo Chó", "DogIsland", new Vector3(-2,5,0), 82);
        AddIsland("Tàu Chó · Sơn hải quân", "DogShipPaint", new Vector3(0,.9f,0), 9);
        if (CatIslandKit.Load())
            foreach (var (label, recipe) in CatIslandKit.Presets)
                _lists[6].Add(new Entry(label, parent =>
                {
                    System.Array.Clear(_keep, 0, _keep.Length);
                    return Mix(parent, recipe);
                }));
        if (panel != null && config != null)
            foreach (string scene in MapScene.Names)
                _lists[7].Add(new Entry(SceneLabels.TryGetValue(scene, out var label) ? label : scene, _ =>
                {
                    ShowMap(scene);
                    return new Bounds(Vector3.zero, Vector3.one);
                }));
        Pick(0);
    }

    static CatIsland FirstIsland(Transform parent) =>
        CatIsland.Create(parent, CatIslandKit.Load() ? CatIslandKit.Presets[0].Recipe : default, fort: true);

    // ---- the scenes behind the stage map's wheel ----

    static readonly Dictionary<string, string> SceneLabels = new Dictionary<string, string>
    {
        ["day"] = "Nắng", ["night"] = "Đêm", ["rain"] = "Mưa", ["rainNight"] = "Mưa đêm", ["snow"] = "Tuyết", ["snowNight"] = "Tuyết đêm",
        ["fullMoon"] = "Trăng rằm", ["dusk"] = "Hoàng hôn", ["aurora"] = "Cực quang", ["volcano"] = "Núi lửa",
    };

    VisualElement _mapRoot;
    MapHelm _helm;
    bool _onMap;

    // The game's own wheel and scene, between the gallery's panels; from one scene to the next the light fades over, as between chapters.
    void ShowMap(string scene)
    {
        if (_helm == null)
        {
            var holder = new GameObject("Map");
            holder.SetActive(false);
            var document = holder.AddComponent<UIDocument>();
            document.panelSettings = panel;
            holder.SetActive(true);
            _mapRoot = document.rootVisualElement;
            _mapRoot.styleSheets.Add(Kit.Style("StageMap"));
            _mapRoot.AddToClassList("kit");
            int count = config.chapterSize;
            _helm = new MapHelm(count);
            _helm.style.top = 0f;
            var looks = new ShipWheel.Look[count];
            var stars = new int[count];
            for (int i = 0; i < count; i++)
            {
                looks[i] = i < 5 ? ShipWheel.Look.Won : i == 5 ? ShipWheel.Look.Now : ShipWheel.Look.Shut;
                stars[i] = i < 5 ? 3 : 0;
            }
            _helm.Wheel.Show(config.chapters[0].color, i => config.LevelCode(i), looks, stars);
            _helm.Set(5);
            _helm.Tapped += place => _helm.Bring(place, null);
        }
        if (_helm.parent == null) _mapRoot.Add(_helm);
        _onMap = true;
        _helm.Scene.Show(scene);
    }

    void AddIsland(string label, string resource, Vector3 center, float width)
    {
        _lists[6].Add(new Entry(label, parent =>
        {
            var area = resource=="DogIsland" ? new Vector4(-64,-64,128,128) : new Vector4(-48,-24,176,176);
            _preview = DogIsland.Preview(parent, resource, area);
            _previewShip = resource=="DogShipPaint";
            if (_previewShip) Sea(parent, CatIslandMix.SeaLevel);
            _overview = parent.TransformPoint(center);
            _overviewWidth = width;
            return new Bounds(_overview, Vector3.one);
        }));
    }

    Bounds? Mix(Transform parent, IslandRecipe recipe)
    {
        _recipe = recipe;
        _mix = CatIslandMix.Create(parent, recipe);
        var (center, width) = CatIslandKit.Shapes[recipe.shape].Key switch
        {
            "dream" => (new Vector3(25, 3, 51), 75f),
            "magic" => (new Vector3(54, 3, 51), 75f),
            "cube" => (new Vector3(31, 4, 52), 75f),
            "karst" => (new Vector3(44, 2, 55), 75f),
            "tiny" => (new Vector3(40, 1.5f, 48), 40f),
            "halong" => (new Vector3(41, 4, 56), 86f),
            "mekong" => (new Vector3(47, 2, 54), 78f),
            "basalt" => (new Vector3(44, 2, 52), 72f),
            "bay" or "cove" or "ridge" => (new Vector3(40, 2, 51), 60f),
            _ => (new Vector3(40, 2, 51), 75f),
        };
        _previewShip = false;
        _overview = parent.TransformPoint(center);
        _overviewWidth = width;
        return new Bounds(_overview, Vector3.one);
    }

    // The camera stays where it is unless the island's shape changes.
    void Remix(IslandRecipe recipe)
    {
        bool moved = recipe.shape != _recipe.shape;
        if (_mix != null)
        {
            _mix.gameObject.SetActive(false);
            Destroy(_mix.gameObject);
        }
        Mix(_stage, recipe);
        if (moved) IslandOverview();
    }

    // The mockup's panel: each part with its choice and whether a roll keeps it, and the cats' base.
    void MixPanel()
    {
        GUILayout.Label($"{_mix.TriangleCount:N0} tris");
        var next = _recipe;
        if (GUILayout.Button("Trộn ngẫu nhiên")) next = CatIslandKit.Roll(_roll, _recipe, _keep);
        GUILayout.Label("Tích để giữ khi trộn");
        for (int part = 0; part < IslandRecipe.Parts; part++)
        {
            _keep[part] = GUILayout.Toggle(_keep[part], CatIslandKit.PartNames[part]);
            next[part] = Step(next[part], CatIslandKit.Count(part), CatIslandKit.Label(part, next[part]));
        }
        GUILayout.Label("Nhà chính");
        next.fort = Step(next.fort, CatIslandKit.Forts.Length, CatIslandKit.Forts[next.fort]);
        if (!next.Equals(_recipe)) Remix(next);
    }

    static int Step(int value, int count, string label)
    {
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("‹", GUILayout.Width(28f))) value = (value + count - 1) % count;
        GUILayout.Label(label);
        if (GUILayout.Button("›", GUILayout.Width(28f))) value = (value + 1) % count;
        GUILayout.EndHorizontal();
        return value;
    }

    bool OnIsland => _preview != null || _mix != null;

    // Do not frame the sea mesh, which extends all the way to the horizon.
    void IslandOverview()
    {
        _focus = _overview;
        _pitch = _previewShip ? 26f : 33f;
        _yaw = _previewShip ? -35f : -14f;
        _cam.fieldOfView = 32f;
        float aspect = Mathf.Max(.48f,(ViewWidth - 2*PanelWidth) / ViewHeight);
        _distance = Mathf.Max(_previewShip ? 20f : _overviewWidth * 1.42f,
            _overviewWidth / (2 * aspect * Mathf.Tan(_cam.fieldOfView * Mathf.Deg2Rad * .5f)));
    }

    static Entry Figure(TroopFigure kind) => new Entry(kind.ToString(), parent =>
    {
        var figure = BlockFigure.Create(kind, parent, 1f);
        return Bounds(figure.transform);
    });

    void Pick(int index)
    {
        var list = _lists[_tab];
        if (index < 0 || index >= list.Count) return;
        _picked = index;
        bool keepView = _admiral != null;   // from one admiral to the next the camera stays where it is
        Clear();
        var bounds = list[index].Build(_stage) ?? Bounds(_stage);
        if (!_onMap) _helm?.RemoveFromHierarchy();
        _figure = _stage.GetComponentInChildren<BlockFigure>();
        _boss = _stage.GetComponentInChildren<IBossSkills>();
        _ship = _stage.GetComponentInChildren<DogShip>();
        _island = _stage.GetComponentInChildren<CatIsland>();
        if (_ship == null && _island != null) _ship = _island.Ship;   // the island's ship: its arrival, docking shot and landing
        // The ship floats on its own sea, not on the floor.
        _floor.SetActive(_ship == null);
        if (!(keepView && _admiral != null))
        {
            _focus = bounds.center;
            _distance = Mathf.Max(1.5f, bounds.extents.magnitude * 3f);
        }
        _cam.fieldOfView = GalleryFov;
        if (OnIsland)
        {
            _floor.SetActive(false);
            IslandOverview();
            if (_sun != null && _restoreDaylight == null)
            {
                ToggleIslandLight();
                _previewLight = true;
            }
        }
        if (_fort != null)
        {
            _fortFocus = _focus;
            _yaw = -26f;
            _pitch = 20f;
        }
        if (_island != null)
        {
            BattleView();
            EdgeFog(true);
            if (_sun != null && _restoreDaylight == null) _sun.shadowStrength = CatIsland.ShadowStrength;
            _island.ShotDone += BattleView;
        }
    }

    // The battle's opening angle.
    CameraView Opening => config != null ? config.openingView : new CameraView { pitch = 30f, yaw = -45f, distance = 30f };

    void PlayShot() => _island.PlayShot(_cam, Opening.pitch, Opening.yaw, Opening.distance, config != null ? config.cameraFov : 20f, _island.transform.TransformPoint(CatIsland.BattleFocus));

    // The battle camera on the island, on the battle's focus, back
    // from the bridge's middle toward the ship.
    void BattleView()
    {
        _focus = _island != null ? _island.transform.TransformPoint(CatIsland.BattleFocus) : CatIsland.BattleFocus;
        (_pitch, _yaw, _distance) = (Opening.pitch, Opening.yaw, Opening.distance);
        _cam.fieldOfView = config != null ? config.cameraFov : 20f;
    }

    // The island's fog, as its mockup has it; off for everything else. The fog over the map's border (MapEdgeFog.hlsl)
    // is off: the island fogs by distance from the camera only (the old MapEdgeFog stays in the game, unused here); the
    // distance fog's amount squared (clearer near, as thick far). Past the fog's end there is only its colour, so the
    // camera draws no further; the small details stop at DetailCullDistance, deep in the fog.
    void EdgeFog(bool on)
    {
        float m = CatIsland.EdgeFogMargin;
        Shader.SetGlobalVector("_MapEdgeRect", new Vector4(-m, -m, CatIsland.MapSize + 2f * m, CatIsland.MapSize + 2f * m));
        Shader.SetGlobalVector("_MapEdgeAxis", new Vector4(1f, 0f, 0f, 1f));
        Shader.SetGlobalFloat("_MapEdgeBand", 0f);   // no fog at the map's edge: the island fogs by distance from the camera only
        Shader.SetGlobalFloat("_GameFogCurve", on && _restoreDaylight == null ? 1f : 0f);
        var cull = new float[32];
        if (on && _restoreDaylight == null) cull[CatIsland.DetailLayer] = CatIsland.DetailCullDistance;
        _cam.layerCullDistances = cull;
    }

    void ArrangeHounds(bool third)
    {
        _thirdHound = third;
        for (int i = 0; i < _hounds.Length; i++)
        {
            var dog = _hounds[i];
            dog.transform.localPosition = i == 2 ? Vector3.forward * .25f :
                Vector3.right * ((i == 0 ? -1f : 1f) * (third ? .84f : .48f));
            dog.Show(false, false);
            dog.gameObject.SetActive(i < 2 || third);
            if (dog.gameObject.activeSelf) dog.Show(true);
        }
    }

    bool SkillCamera => (_dragon != null && _dragon.Following) || (_chief != null && _chief.Following) ||
                        (_frost != null && _frost.Following);

    void EndSkillShots()
    {
        if (_dragon != null) _dragon.EndShot();
        if (_chief != null) _chief.EndShot();
        if (_frost != null) _frost.EndShot();
    }

    void Clear()
    {
        EndSkillShots();
        _onMap = false;
        if (_previewLight && _restoreDaylight != null) ToggleIslandLight();
        _previewLight = false;
        _preview = null;
        _mix = null;
        // Destroy is deferred. Exclude outgoing models from this frame's component searches.
        for (int i = _stage.childCount - 1; i >= 0; i--)
        {
            var child = _stage.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
        _figure = null;
        _smoke = null;
        _hounds = null;
        _boss = null;
        _ship = null;
        _admiral = null;
        _dragon = null;
        _chief = null;
        _frost = null;
        _cats = null;
        _island = null;
        _fort = null;
        EdgeFog(false);
        _floor.SetActive(true);
    }

    const float GalleryFov = 35f;

    // Cleared to the fog's colour (set every frame, as the fog can be tuned), so the world fades into it.
    static Camera GalleryCamera()
    {
        var cam = new GameObject("GalleryCamera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = RenderSettings.fogColor;
        cam.fieldOfView = GalleryFov;
        cam.nearClipPlane = 0.05f;
        return cam;
    }

    // The scene's light and ambient as authored: the full daylight the hour dims from.
    void TakeDaylight()
    {
        _sun = RenderSettings.sun;
        if (_sun == null)
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { _sun = l; break; }
        if (_sun == null) Debug.LogWarning("[Gallery] the scene has no directional light.");
        else
        {
            _sunIntensity = _sun.intensity;
            var noon = _sun.transform.eulerAngles;
            _noonPitch = noon.x;
            _noonYaw = noon.y;
        }
        _ambientIntensity = RenderSettings.ambientIntensity;
        _ambientSky = RenderSettings.ambientSkyColor;
        _ambientEquator = RenderSettings.ambientEquatorColor;
        _ambientGround = RenderSettings.ambientGroundColor;
    }

    // 1 in daylight, 0 at night, ramping across the twilight either side of sunrise and sunset.
    float Daylight(float hour)
    {
        float window = 2f * Mathf.Max(twilightHours, 0.01f);
        float rise = Mathf.Clamp01((hour - sunriseHour) / window + 0.5f);
        float set = Mathf.Clamp01((hour - sunsetHour) / window + 0.5f);
        return Mathf.SmoothStep(0f, 1f, Mathf.Min(rise, 1f - set));
    }

    // The light crosses the sky from east to west: the sun by day, the moon by night along the same arc. The scene's
    // light as authored is where it stands at the top of its arc; it rises and sets HorizonPitch above the horizon.
    const float HorizonPitch = 8f;

    Quaternion SkyPath(float hour)
    {
        float span = sunsetHour - sunriseHour;
        float t = hour >= sunriseHour && hour <= sunsetHour
            ? (hour - sunriseHour) / span
            : Mathf.Repeat(hour - sunsetHour, 24f) / (24f - span);
        float pitch = Mathf.Lerp(HorizonPitch, _noonPitch, Mathf.Sin(t * Mathf.PI));
        float yaw = _noonYaw - 90f + 180f * t;
        return Quaternion.Euler(pitch, yaw, 0f);
    }

    // Only when the hour moves, so the light and ambient stay free to tune live in between.
    void Dim()
    {
        if (Mathf.Approximately(_hour, _litHour)) return;
        _litHour = _hour;
        float day = Daylight(_hour);
        if (_sun != null)
        {
            _sun.intensity = _sunIntensity * Mathf.Lerp(nightLight, 1f, day);
            _sun.transform.rotation = SkyPath(_hour);
        }
        float ambient = Mathf.Lerp(nightAmbient, 1f, day);
        RenderSettings.ambientIntensity = _ambientIntensity * ambient;
        RenderSettings.ambientSkyColor = _ambientSky * ambient;
        RenderSettings.ambientEquatorColor = _ambientEquator * ambient;
        RenderSettings.ambientGroundColor = _ambientGround * ambient;
    }

    // A flat sea at height y round the stage, as the ship's mockup has: see-through, so the hull shows under it, and
    // taking the ship's shadow.
    static void Sea(Transform parent, float y)
    {
        var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
        sea.name = "Sea";
        Destroy(sea.GetComponent<Collider>());
        sea.layer = parent.gameObject.layer;
        sea.transform.SetParent(parent, false);
        sea.transform.localPosition = new Vector3(0f, y, 0f);
        sea.transform.localScale = new Vector3(20f, 1f, 20f);
        sea.GetComponent<Renderer>().sharedMaterial = AssetService.Get<Material>("Look/Sea");
    }

    void Update()
    {
        Dim();
        if (_fort != null)
        {
            _fort.Tick(Time.deltaTime);
            if (_fort.Deployed)
            {
                _yaw -= _fort.CameraTurn;
                _focus = Vector3.Lerp(_focus, _fort.Focus, 1f - Mathf.Exp(-7f * Time.deltaTime));
            }
        }
        if (_reseat) { _reseat = false; Pick(_picked); }
        _cats?.Tick(Time.deltaTime, _cam);
        if (_onMap) _helm.style.left = _helm.style.right = Length.Percent(100f * PanelWidth / ViewWidth);
        if (SkillCamera || _onMap) return;
        var mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 at = mouse.position.ReadValue();
            float panel = PanelWidth * UiScale;
            bool overPanel = at.x < panel || at.x > Screen.width - panel * (_lighting ? 2f : 1f);
            if (!overPanel && (mouse.leftButton.isPressed || mouse.rightButton.isPressed))
            {
                Vector2 d = mouse.delta.ReadValue();
                _yaw += d.x * 0.3f;
                _pitch = Mathf.Clamp(_pitch - d.y * 0.3f, OnIsland || _fort != null ? 12f : -10f, 85f);
            }
            float wheel = mouse.scroll.ReadValue().y;
            if (!overPanel && Mathf.Abs(wheel) > 0.01f)
                _distance = Mathf.Clamp(_distance * (wheel > 0f ? 0.9f : 1.1f), 0.5f, OnIsland ? 340f : 60f);
        }
        if (_previewLight && _restoreDaylight != null)
        {
            RenderSettings.fogStartDistance = Mathf.Max(125f, _distance + 36f);
            RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + 140f;
        }
        _cam.backgroundColor = RenderSettings.fogColor;
        if (_island != null && _island.Shooting) return;   // the docking shot has the camera
        _cam.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        _cam.transform.position = _focus - _cam.transform.forward * _distance;
        _cam.farClipPlane = _island != null ? RenderSettings.fogEndDistance + 10f : _distance * 10f + 50f;
        if (_figure != null) _target.Position = _figure.transform.position + _figure.transform.forward * 3f + Vector3.up * 0.4f;
    }

    // The panels are laid out on a virtual screen at least 800 by 600 and stretched to the real one, so they keep the
    // same size against the view whatever its resolution, and on a large one are not left tiny.
    const float RefWidth = 800f, RefHeight = 600f;
    GUISkin _skin;

    float UiScale => Mathf.Max(1f, Mathf.Min(Screen.width / RefWidth, Screen.height / RefHeight));
    float ViewWidth => Screen.width / UiScale;
    float ViewHeight => Screen.height / UiScale;

    // A copy of the default skin with bigger text and taller buttons, easier to read and to hit.
    GUISkin Skin()
    {
        if (_skin != null) return _skin;
        _skin = Instantiate(GUI.skin);
        foreach (var s in new[] { _skin.label, _skin.button, _skin.box, _skin.toggle }) s.fontSize = 15;
        _skin.button.padding = new RectOffset(8, 8, 9, 9);
        _skin.button.margin = new RectOffset(4, 4, 3, 3);
        _skin.horizontalSlider.fixedHeight = 18f;
        _skin.horizontalSlider.margin = new RectOffset(4, 4, 6, 10);
        _skin.horizontalSliderThumb.fixedHeight = 18f;
        _skin.horizontalSliderThumb.fixedWidth = 18f;
        return _skin;
    }

    // The normal shadow cutoff is closer than an overview camera can be.
    // Scope this change to Gallery's camera and its current render only.
    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += BeginIslandRender;
        RenderPipelineManager.endCameraRendering += EndIslandRender;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeginIslandRender;
        RenderPipelineManager.endCameraRendering -= EndIslandRender;
        RestoreShadowDistance();
    }

    void BeginIslandRender(ScriptableRenderContext context, Camera cam)
    {
        if (cam != _cam || !OnIsland || _previewPipeline != null) return;
        _previewPipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (_previewPipeline == null) return;
        _savedShadowDistance = _previewPipeline.shadowDistance;
        _previewPipeline.shadowDistance = Mathf.Max(_savedShadowDistance, _distance + 55f);
    }

    void EndIslandRender(ScriptableRenderContext context, Camera cam)
    {
        if (cam == _cam) RestoreShadowDistance();
    }

    void RestoreShadowDistance()
    {
        if (_previewPipeline != null) _previewPipeline.shadowDistance = _savedShadowDistance;
        _previewPipeline = null;
    }

    void OnDestroy()
    {
        if (_skin != null) Destroy(_skin);
    }

    void OnGUI()
    {
        GUI.skin = Skin();
        GUI.matrix = Matrix4x4.Scale(new Vector3(UiScale, UiScale, 1f));
        float w = ViewWidth, h = ViewHeight;
        GUILayout.BeginArea(new Rect(0f, 0f, PanelWidth, h), GUI.skin.box);
        int tab = GUILayout.SelectionGrid(_tab, Tabs, 3);
        if (tab != _tab)
        {
            _tab = tab;
            _scroll = Vector2.zero;
            Pick(0);
        }
        _scroll = GUILayout.BeginScrollView(_scroll);
        var list = _lists[_tab];
        for (int i = 0; i < list.Count; i++)
        {
            var style = i == _picked ? GUI.skin.box : GUI.skin.button;
            if (GUILayout.Button(list[i].Label, style)) Pick(i);
        }
        if (list.Count == 0) GUILayout.Label(config == null && _tab >= 2 ? "No config set on the Gallery object." : "Nothing here.");
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        GUILayout.BeginArea(new Rect(w - PanelWidth, 0f, PanelWidth, h), GUI.skin.box);
        if (_picked >= 0 && _picked < list.Count) GUILayout.Label(_boss != null ? $"{_boss.Title}\n{list[_picked].Label}" : list[_picked].Label);
        if (GUILayout.Button("Rebuild")) Pick(_picked);
        if (_mix != null) MixPanel();
        if (OnIsland)
        {
            if (_preview != null) GUILayout.Label($"Baked mesh: {_preview.TriangleCount:N0} tris");
            if (GUILayout.Button(_previewShip ? "Toàn tàu" : "Toàn đảo")) IslandOverview();
            if (!_previewShip && GUILayout.Button("Cảng"))
            {
                bool dog = _preview != null;
                _focus = dog ? new Vector3(26,.4f,0) : new Vector3(40,1,33);
                _distance = dog ? 39f : 23f;
                _yaw = dog ? -62f : -38f;
                _pitch = 27f;
            }
        }
        if (_fort != null && _fort.HasBoss && GUILayout.Button(_fort.Deployed ? "Đặt lại" : "Boss xuất trận"))
        {
            _fort.Toggle();
            if (!_fort.Deployed)
            {
                _focus = _fortFocus;
                _yaw = -26f;
                _pitch = 20f;
            }
        }
#if UNITY_EDITOR
        if (GUILayout.Button("Export portraits")) ExportPortraits();
#endif
        if (_hounds != null)
        {
            bool third = GUILayout.Toggle(_thirdHound, "Nâng cấp · 3 chó");
            if (third != _thirdHound) ArrangeHounds(third);
            bool run = GUILayout.Toggle(_hounds[0].Running, "Chạy");
            foreach (var dog in _hounds) dog.Running = run;
            bool shown = _hounds[0].Shown;
            if (GUILayout.Button(shown ? "Thu về" : "Gọi ra"))
                foreach (var dog in _hounds)
                    if (dog.gameObject.activeSelf) dog.Show(!shown);
            if (shown && GUILayout.Button("Vồ cắn"))
                foreach (var dog in _hounds) dog.Bite();
        }
        if (_figure != null)
        {
            GUILayout.Space(8f);
            GUILayout.Label("Moves");
            if (GUILayout.Button(_figure.gameObject.activeSelf ? "Smoke · Hide" : "Smoke · Show"))
            {
                if (!_smoke) _smoke = SmokeBomb.Attach(_figure.gameObject, _figure.transform.lossyScale.y);
                _smoke.Show(!_figure.gameObject.activeSelf);
            }
            GUI.enabled = _figure.gameObject.activeSelf;
            Vector3 ahead = _figure.transform.forward;
            if (GUILayout.Button("Wind-up")) _figure.WindUp(ahead, 0.4f);
            if (GUILayout.Button("Strike")) _figure.Strike(ahead);
            if (GUILayout.Button("Wind-up + Strike")) StartCoroutine(Attack(_figure, ahead));
            if (_figure.Throws && GUILayout.Button("Throw")) _figure.Throw(_target, 8f, 0f, this);
            if (GUILayout.Button("Flash")) _figure.Flash();
            if (GUILayout.Button("Fall")) _figure.Fall();
            if (GUILayout.Button("Detonate"))
                _figure.Detonate(DeathBlast.FuseTime, at => BlastMark.Show(at, 1f, new Color(1f, 0.55f, 0.15f)));
            GUI.enabled = true;
        }
        if (_cats != null) SkillsPanel();
        if (_dragon != null && (_cats == null || _commander == "Bang"))
        {
            GUILayout.Label("Dragon Palm");
            _followDragon = GUILayout.Toggle(_followDragon, "Theo chiêu");
            if (!_followDragon) _dragon.EndShot();
            _fragments = new[] { 0, 3, 5 }[GUILayout.SelectionGrid(_fragments == 0 ? 0 : _fragments == 3 ? 1 : 2,
                new[] { "Off", "3", "5" }, 3)];
            GUI.enabled = _admiral == null || _admiral.Seated;
            if (GUILayout.Button("Tung chưởng"))
            {
                var at = _island != null ? _island.transform.TransformPoint(CatIsland.OnLand(new Vector3(40, .07f, 42)))
                    : _dragon.transform.position + _dragon.transform.forward * 8f;
                _dragon.Cast(at, _fragments, _followDragon ? _cam : null);
            }
            if (GUILayout.Button("Rồng bay dọc")) _dragon.Pass(0);
            _dragon.Repeat = GUILayout.Toggle(_dragon.Repeat, "Auto 3s");
            GUI.enabled = true;
        }
        if (_admiral != null && _ship == null)
        {
            GUILayout.Space(8f);
            GUILayout.Label("Admiral");
            GUI.enabled = _dragon == null || (!_dragon.Busy && !_dragon.Repeat);
            if (GUILayout.Button(_admiral.Standing ? "Sit down" : "Stand up")) _admiral.Standing = !_admiral.Standing;
            GUI.enabled = true;
        }
        if (_ship != null && _dragon == null)
        {
            GUILayout.Space(8f);
            GUILayout.Label("Ship");
            if (GUILayout.Button(_ship.Landed ? "Put to sea" : "Land (battle)"))
            {
                if (_island != null) _island.StopArrival();
                _ship.Landed = !_ship.Landed;
            }
            if (GUILayout.Button($"Admirals: {_ship.Admirals}")) _ship.Admirals = _ship.Admirals % 3 + 1;
            if (GUILayout.Button("Flash")) _ship.Flash();
            // As the mockup: the fishing cards played, 0 to every slot, the first that many slots seated.
            if (GUILayout.Button($"Fishers: {_ship.Fishers}")) _ship.Fishers = (_ship.Fishers + 1) % (_ship.FishSlotCount + 1);
            if (_ship.Fishers > 0 && GUILayout.Button("Catch a fish")) _ship.Catch();
            var sea = _stage.Find("Sea");
            if (sea != null && GUILayout.Button(sea.gameObject.activeSelf ? "Hide sea (see hull)" : "Show sea"))
                sea.gameObject.SetActive(!sea.gameObject.activeSelf);
        }
        if (_island != null)
        {
            GUILayout.Space(8f);
            GUILayout.Label("Island");
            if (_dragon == null && GUILayout.Button("Docking shot (camera)")) PlayShot();
            if (_dragon == null && GUILayout.Button("Ship arrives")) _island.Arrive();
            if (GUILayout.Button("Battle camera"))
            {
                EndSkillShots();
                BattleView();
            }
        }
        if (_boss != null)
        {
            GUILayout.Space(8f);
            GUILayout.Label("Skills");
            foreach (var skill in _boss.Skills)
                if (GUILayout.Button(skill.Name)) skill.Play();
        }
        GUILayout.FlexibleSpace();
        GUILayout.Label($"Hour: {_hour:0.0}");
        _hour = GUILayout.HorizontalSlider(_hour, 0f, 24f);
        if (GUILayout.Button(_lighting ? "Close lighting" : "Lighting")) _lighting = !_lighting;
        GUILayout.Label("Drag: turn   Wheel: zoom");
        GUILayout.EndArea();
        if (_lighting) LightingPanel();
    }

    // The island's admirals: who sits in the middle, his main skill, and the passives of all three.
    void SkillsPanel()
    {
        GUILayout.Space(8f);
        GUILayout.Label("Thủy sư (ghế giữa)");
        int seated = System.Array.IndexOf(Commanders, _commander);
        int pick = GUILayout.SelectionGrid(seated, CommanderLabels, 3);
        if (pick != seated)
        {
            _commander = Commanders[pick];
            _reseat = true;
        }
        if (_commander != "Bang") _followDragon = GUILayout.Toggle(_followDragon, "Theo chiêu");
        var follow = _followDragon ? _cam : null;
        if (_commander == "Chief" && _chief != null)
        {
            GUILayout.Label("Gọi chó săn · số chó");
            _pack = GUILayout.SelectionGrid(_pack - 1, new[] { "1", "2", "3" }, 3) + 1;
            GUI.enabled = !_chief.Busy;
            if (GUILayout.Button("Tung chưởng")) _chief.Cast(_pack, follow);
            GUI.enabled = true;
        }
        if (_commander == "Frost" && _frost != null)
        {
            GUILayout.Label("Mưa băng · đóng băng (giây)");
            _freeze = GUILayout.SelectionGrid(_freeze - 2, new[] { "2", "3", "4" }, 3) + 2;
            _cats.FreezeSeconds = _freeze;
            GUI.enabled = !_frost.Busy;
            if (GUILayout.Button("Tung chưởng")) _frost.Cast(follow);
            GUI.enabled = true;
        }
        GUILayout.Label("Nội tại");
        if (_dragon != null && _commander != "Bang") _dragon.Repeat = GUILayout.Toggle(_dragon.Repeat, "Rồng bay dọc · 3 giây/lần");
        if (_chief != null)
        {
            _chief.FogAuto = GUILayout.Toggle(_chief.FogAuto, "Mây mù · 6 giây/lần");
            if (_chief.FogAuto) GUILayout.Label("   " + _chief.FogInfo);
        }
        if (_frost != null)
        {
            _frost.BeamAuto = GUILayout.Toggle(_frost.BeamAuto, "Tia băng · 4 giây/lần");
            if (_frost.BeamAuto) GUILayout.Label("   " + _frost.BeamInfo);
        }
        bool cats = GUILayout.Toggle(_cats.Shown, "Mèo mục tiêu");
        if (cats != _cats.Shown) _cats.Shown = cats;
    }

    // Live tuning of the daylight the hour dims from: the light at the top of its arc, the ambient and the fog. The
    // hour is applied again on every change, and Log prints the values to copy into the scene.
    // Preview the lobby lighting without changing the scene asset or the battle.
    void ToggleIslandLight()
    {
        if (_restoreDaylight != null)
        {
            _restoreDaylight();
            _restoreDaylight = null;
        }
        else
        {
            var hour = _hour;
            var sun = (_noonPitch, _noonYaw, _sunIntensity, _sun.color, _sun.shadows, _sun.shadowStrength);
            var ambient = (_ambientSky, _ambientEquator, _ambientGround, _ambientIntensity);
            var fog = (RenderSettings.fog, RenderSettings.fogStartDistance, RenderSettings.fogEndDistance, RenderSettings.fogColor);
            _restoreDaylight = () =>
            {
                _hour = hour;
                (_noonPitch, _noonYaw, _sunIntensity, _sun.color, _sun.shadows, _sun.shadowStrength) = sun;
                (_ambientSky, _ambientEquator, _ambientGround, _ambientIntensity) = ambient;
                (RenderSettings.fog, RenderSettings.fogStartDistance, RenderSettings.fogEndDistance, RenderSettings.fogColor) = fog;
            };
            // Mirror Three's Z and point the light from the sun to the origin.
            _hour = (sunriseHour + sunsetHour) * .5f;
            var angles = Quaternion.LookRotation(new Vector3(36f, -58f, 30f)).eulerAngles;
            _noonPitch = angles.x;
            _noonYaw = angles.y;
            _sunIntensity = 1.6f / Mathf.PI;
            _sun.color = Color.white;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 1f;
            _ambientIntensity = 1f;
            var sky = Color.white * (1.1f / Mathf.PI);
            var ground = new Color32(136, 170, 119, 255);
            Color soil = ((Color)ground).linear * (1.1f / Mathf.PI);
            sky.a = soil.a = 1f;
            _ambientSky = sky.gamma;
            _ambientGround = soil.gamma;
            _ambientEquator = Color.Lerp(sky, soil, .5f).gamma;
            RenderSettings.fog = true;
            RenderSettings.fogStartDistance = 125f;
            RenderSettings.fogEndDistance = 265f;
            RenderSettings.fogColor = new Color32(159, 211, 238, 255);
        }
        EdgeFog(_island != null);
        _litHour = -1f;
        Dim();
    }

    void LightingPanel()
    {
        GUILayout.BeginArea(new Rect(ViewWidth - 2f * PanelWidth, 0f, PanelWidth, ViewHeight), GUI.skin.box);
        _lightScroll = GUILayout.BeginScrollView(_lightScroll);
        if (_sun != null && GUILayout.Button(_restoreDaylight == null ? "Dog Island" : "Restore lighting"))
            ToggleIslandLight();
        Retune(() =>
        {
            GUILayout.Label("Sun (at the top of its arc)");
            _noonPitch = Slider("Height", _noonPitch, 5f, 90f);
            _noonYaw = Slider("Turn", _noonYaw, 0f, 360f);
            _sunIntensity = Slider("Intensity", _sunIntensity, 0f, 3f);
            if (_sun != null)
            {
                _sun.color = ColorSliders("Colour", _sun.color);
                _sun.shadowStrength = Slider("Shadow", _sun.shadowStrength, 0f, 1f);
            }
            GUILayout.Space(6f);
            GUILayout.Label("Ambient");
            _ambientSky = ColorSliders("Sky", _ambientSky);
            _ambientEquator = ColorSliders("Horizon", _ambientEquator);
            _ambientGround = ColorSliders("Ground", _ambientGround);
            GUILayout.Space(6f);
            RenderSettings.fog = GUILayout.Toggle(RenderSettings.fog, "Fog");
            RenderSettings.fogStartDistance = Slider("Fog start", RenderSettings.fogStartDistance, 0f, 200f);
            RenderSettings.fogEndDistance = Slider("Fog end", RenderSettings.fogEndDistance, 1f, 300f);
            RenderSettings.fogColor = ColorSliders("Fog colour", RenderSettings.fogColor);
        });
        if (GUILayout.Button("Log values")) LogLighting();
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    void Retune(System.Action draw)
    {
        GUI.changed = false;
        draw();
        if (GUI.changed) _litHour = -1f;
    }

    static float Slider(string label, float value, float min, float max)
    {
        GUILayout.Label($"{label}: {value:0.##}");
        return GUILayout.HorizontalSlider(value, min, max);
    }

    static Color ColorSliders(string label, Color c)
    {
        GUILayout.Label($"{label}: {c.r:0.##} {c.g:0.##} {c.b:0.##}");
        c.r = GUILayout.HorizontalSlider(c.r, 0f, 1f);
        c.g = GUILayout.HorizontalSlider(c.g, 0f, 1f);
        c.b = GUILayout.HorizontalSlider(c.b, 0f, 1f);
        return c;
    }

    void LogLighting()
    {
        string C(Color c) => $"({c.r:0.###}, {c.g:0.###}, {c.b:0.###})";
        Debug.Log($"[Gallery] sun rotation ({_noonPitch:0.#}, {_noonYaw:0.#}, 0), intensity {_sunIntensity:0.###}" +
                  (_sun != null ? $", colour {C(_sun.color)}, shadow {_sun.shadowStrength:0.##}" : "") +
                  $"\nambient sky {C(_ambientSky)}, horizon {C(_ambientEquator)}, ground {C(_ambientGround)}" +
                  $"\nfog {(RenderSettings.fog ? "on" : "off")} {RenderSettings.fogStartDistance:0.#}-{RenderSettings.fogEndDistance:0.#} {C(RenderSettings.fogColor)}");
    }

#if UNITY_EDITOR
    // Shoots every card, figure and item picture afresh and writes each as a PNG under Resources, where CardPortrait
    // takes it in place of shooting at run time. Run it again after a model changes, or the game keeps the old picture.
    void ExportPortraits()
    {
        var written = new List<string>();
        void Write(string folder, string id, Texture2D shot)
        {
            if (shot == null) return;
            string path = $"Assets/_Project/Resources/{folder}/{id}.png";
            System.IO.File.WriteAllBytes(path, shot.EncodeToPNG());
            Destroy(shot);
            written.Add(path);
        }
        if (config != null)
        {
            foreach (var card in config.deck)
                if (card != null) Write(CardPortrait.CardFolder, card.id, CardPortrait.Fresh(card));
        }
        foreach (TroopFigure kind in System.Enum.GetValues(typeof(TroopFigure)))
            if (kind != TroopFigure.Capsule) Write(CardPortrait.FigureFolder, kind.ToString(), CardPortrait.FreshFigure(kind));

        UnityEditor.AssetDatabase.Refresh();
        foreach (var path in written)
            if (UnityEditor.AssetImporter.GetAtPath(path) is UnityEditor.TextureImporter importer)
            {
                importer.textureType = UnityEditor.TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        Debug.Log($"[Gallery] exported {written.Count} portraits");
    }
#endif

    static System.Collections.IEnumerator Attack(BlockFigure figure, Vector3 ahead)
    {
        figure.WindUp(ahead, 0.4f);
        yield return new WaitForSeconds(0.4f);
        if (figure != null) figure.Strike(ahead);
    }

    static Bounds Bounds(Transform t)
    {
        var renderers = t.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(t.position + Vector3.up * 0.5f, Vector3.one);
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}
