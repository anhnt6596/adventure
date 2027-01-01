using UnityEngine;

// A cats' island as the battle stands on it: the land and its sea (CatIslandMix, as cat-island.html builds it), the
// dogs' ship at the bridge's foot, which can sail in from the fog (Arrive, SailIn), and the squares the fight is on.
//
// A square of the battle is as wide as a tile of the land, which is 2 units in the mockup: the land stands at LandScale of that,
// its bridge's end at sea (LandFoot) on BridgeFoot. The map (CardBattle_L1: the grid, the markers) is laid over it on its own
// (LayMap), for the cats' base to stand where the land has room for it. Everything here is in this object's own frame, world
// units; OnLand turns a place on the land into it.
public class CatIsland : MonoBehaviour
{
    const float Tile = 2f, LandScale = BattleField.Side / Tile;
    public static readonly Vector3 BridgeFoot = new Vector3(40f, 0f, 38f);   // its end at sea, which stays where the map has it
    static readonly Vector3 LandFoot = new Vector3(41f, 0f, 40f);            // the same on the land (cat-island.html: Mid, Quay)

    static Vector3 OnLand(Vector3 land) => BridgeFoot + (land - LandFoot) * LandScale;

    public const float MapScale = 0.6f;
    static readonly Vector3 MapBase = new Vector3(40f, 0f, 50f);   // the cats' base on the map
    const float FortFront = 1.152f;      // from the base's middle to its front, at its own size (cat-forts.js)
    const int BossRows = 1;              // free before it, where a boss steps out

    // The middle of the cats' base: its front stands behind the cats' last row and the boss's.
    public static Vector3 FortAt(float size) =>
        BridgeFoot + Vector3.forward * ((BattleField.BridgeRows + BossRows) * BattleField.Side + FortFront * size);

    // The map laid so that its base is there.
    public static void LayMap(Transform map, float fortSize)
    {
        map.localPosition = FortAt(fortSize) - MapBase * MapScale;
        map.localScale = Vector3.one * MapScale;
    }

    const float ShipWidth = 3.6f;       // the dogs' base
    public const float MapSize = 80f;   // 40 cells
    public const float ShadowStrength = 0.4f;   // how dark the sun's shadows are on the island (1: the full ambient-only dark)
    public const float EdgeFogMargin = 0f;   // the map's edge fog lies right on the map's border
    public const int DetailLayer = 9;                   // an unnamed layer (TagManager), for the small details
    public const float DetailCullDistance = 60f;
    // Where the battle camera looks as the ship comes in: the middle of the squares.
    public static readonly Vector3 BattleFocus = new BattleField(BridgeFoot).Middle;
    // How far inside the map's border the battle camera's view is kept on the island, per side: left (-x), right (+x),
    // behind the ship's stern (-z), toward the cats' house (+z).
    public const float CameraInsetLeft = 14f * MapScale, CameraInsetRight = 23f * MapScale,
        CameraInsetStern = 21f * MapScale, CameraInsetCats = 8f * MapScale;

    // The squares, as the bridge's stones and the deck's boards are laid (cat-island.html, ship-model.js).
    public BattleField Field => new BattleField(transform.TransformPoint(BridgeFoot));

    public DogShip Ship { get; private set; }
    Transform _land;

    // fort: with the cats' base on it; the battle builds its own.
    public static CatIsland Create(Transform parent, IslandRecipe art, bool fort = false)
    {
        var go = new GameObject("CatIsland") { layer = parent.gameObject.layer };
        go.transform.SetParent(parent, false);
        var island = go.AddComponent<CatIsland>();
        island._land = new GameObject("Land") { layer = go.layer }.transform;
        island._land.SetParent(go.transform, false);
        island._land.localPosition = OnLand(Vector3.zero);
        island._land.localScale = Vector3.one * LandScale;
        island.DockShip(CatIslandMix.Create(island._land, art, fort, ship: false));
        return island;
    }

    // ---------- the dogs' ship: docked at the bridge, or sailing in ----------

    // The ship comes out of the fog at the map's edge (z 0) and sails in on a curve, slowing as it comes. It still has a
    // little way on at the bridge: it runs on a touch past its mark and drifts back, pitching and rolling. As soon as it
    // is back on its mark it lands (sails furl, masts go down, the plank comes down from the bow onto the bridge), the
    // rocking still dying away under it. As the mockup's (Docs/ui-mockups/cat-island.html).
    const float ArriveTime = 7f;
    const float SailSpeed = 4.5f;       // units a second, on average, straight in (SailIn)
    const float Coast = 0.7f;           // how much of the run in is eased to a stop; the rest is the way it still has on at the bridge
    const float SurgeDecay = 0.25f;     // seconds for the run past its mark to drop to a third; short: her bow stops a hand from the bridge
    const float SettleDecay = 0.9f;     // seconds for the swaying to drop to a third
    const float LandAfter = 0.9f;       // seconds from reaching its mark to the order to land (it is back on its mark by then)
    const float SwayTime = 5f;          // seconds after which the sway is too small to matter
    const float SurgeRate = 4f, PitchRate = 2.6f, RollRate = 1.9f;        // radians a second of the dying sway
    const float PitchKick = 0.03f, RollKick = 0.035f, HeaveKick = 0.06f;    // how hard the stop sets it pitching (rad), rolling (rad), bobbing
    const float IdleRoll = 0.012f, IdleHeave = 0.03f;                       // the gentle rocking at sea

    Vector3 _dock, _arriveFrom, _arriveVia, _along;
    float _arrival = -1f, _settle = -1f, _arriveTime = ArriveTime, _idleSway, _arriveSpeed, _heading;

    void DockShip(CatIslandMix land)
    {
        // Its bow toward the island; the plank comes down on the bridge's end, its deck level with the bridge.
        Ship = DogShip.Create(transform, ShipWidth, BattleColors.PlayerStructure, Vector3.forward);
        _dock = BridgeFoot + new Vector3(0f, -DogShip.Deck, DogShip.Bow - DogShip.RampLength) * ShipWidth;
        Ship.Struck += hard => (_knock, _knocked) = (hard, 0f);
        Ship.Waterline = CatIslandMix.SeaLevel * LandScale / ShipWidth + DogShip.Deck;   // from her own frame: her deck lies at 0
        Ship.Landed = true;
        Ship.Settle();
        FromTheFog();
        PlaceShip(1f);
        Sway(0f);
        if (land != null)
            Ship.AnchorOn(at => land.transform.TransformPoint(Vector3.up * land.SeabedAt(land.transform.InverseTransformPoint(at))).y);
        _sea = land?.Sea;
        _wake = ShipWake.Create(transform, CatIslandMix.SeaLevel * LandScale, WakeSpeed, WakeLife);
        LightSea(null);
    }

    // The ship docked at the land's bridge, the land not in a battle: in the land's own frame.
    public static DogShip DockAt(Transform land)
    {
        const float Width = ShipWidth / LandScale;
        var ship = DogShip.Create(land, Width, BattleColors.PlayerStructure, Vector3.forward);
        ship.transform.localPosition = LandFoot + new Vector3(0f, -DogShip.Deck, DogShip.Bow - DogShip.RampLength) * Width;
        ship.Landed = true;
        ship.Settle();
        return ship;
    }

    // The scene's light on the water, which takes none of its own; null by day.
    public void LightSea(BattleLights.Look light)
    {
        if (_sea == null) return;
        _sea.Light(light);
        _wake.Light(_sea.Lit);
    }

    // Out of the distance fog (thick 100 from the battle camera), on a curve, to the dock.
    void FromTheFog() =>
        Course(new Vector3(_dock.x + 18f, _dock.y, -8f), new Vector3(_dock.x, _dock.y, (_dock.z - 8f) / 2f), ArriveTime);

    void Course(Vector3 from, Vector3 via, float seconds)
    {
        (_arriveFrom, _arriveVia, _arriveTime) = (from, via, seconds);
        _along = (_dock - _arriveVia).normalized;
        float length = 0f;
        Vector3 p = _arriveFrom;
        for (int i = 1; i <= 64; i++) { Vector3 q = OnCurve(i / 64f); length += Vector3.Distance(p, q); p = q; }
        _arriveSpeed = (1f - Coast) * length / _arriveTime;   // units a second, as it reaches its mark
    }

    // Under a camera that stays where it is: straight in from just outside its view, then lands as ever. Answers the
    // seconds until it lands.
    public float SailIn(Camera view)
    {
        const float Bow = -DogShip.Bow * ShipWidth, BowSide = 2.5f, Least = 8f, Most = 30f;   // the bow, from the ship's middle; how far out it may start
        float away = Least;
        bool Seen(float side) =>
            view.WorldToViewportPoint(transform.TransformPoint(_dock + new Vector3(side, 0f, Bow - away))).x > 0f;
        while (away < Most && (Seen(BowSide) || Seen(-BowSide))) away += 0.5f;
        Vector3 from = _dock + Vector3.back * away;
        Course(from, (from + _dock) / 2f, away / SailSpeed);
        PutToSea();
        return _arriveTime + LandAfter;
    }

    public void Arrive()
    {
        FromTheFog();
        PutToSea();
    }

    void PutToSea()
    {
        Ship.Landed = false;
        Ship.Settle();
        _arrival = 0f;
        _settle = -1f;
        _idleSway = 1f;
        PlaceShip(0f);
        _washedAt = _shipAt;
        _wake.Clear();
    }

    // Stops an arrival under way at the dock.
    public void StopArrival()
    {
        StopShot();
        if (_arrival < 0f && _settle < 0f) return;
        _arrival = _settle = -1f;
        PlaceShip(1f);
    }

    Vector3 OnCurve(float s)
    {
        float a = 1f - s;
        return a * a * _arriveFrom + 2f * a * s * _arriveVia + s * s * _dock;
    }

    void PlaceShip(float s, float surge = 0f)
    {
        float a = 1f - s;
        Vector3 tangent = 2f * a * (_arriveVia - _arriveFrom) + 2f * s * (_dock - _arriveVia);
        _shipAt = OnCurve(s) + _along * surge;
        // Its bow is its local -z.
        _heading = Mathf.Atan2(-tangent.x, -tangent.z) * Mathf.Rad2Deg;
    }

    Vector3 _shipAt;

    void Arrival(float dt)
    {
        if (_arrival >= 0f)
        {
            _arrival += dt;
            if (_arrival < _arriveTime)
            {
                float u = _arrival / _arriveTime;
                PlaceShip(Coast * (1f - (1f - u) * (1f - u)) + (1f - Coast) * u);
            }
            else { _settle = _arrival - _arriveTime; _arrival = -1f; }
        }
        else if (_settle >= 0f) _settle += dt;
        if (_settle >= 0f)
        {
            // Past its mark and back: starts at the speed it came in with, dying away; the sway goes on dying under the
            // landing.
            PlaceShip(1f, _arriveSpeed / SurgeRate * Mathf.Exp(-_settle / SurgeDecay) * Mathf.Sin(SurgeRate * _settle));
            if (_settle >= LandAfter && !Ship.Landed) Ship.Landed = true;
            if (_settle >= SwayTime) { _settle = -1f; PlaceShip(1f); }
        }
        // The rocking at sea fades out as it comes in to stop, and back in when it puts to sea.
        float idle = Ship.Landed || _settle >= 0f || _arrival >= _arriveTime * 0.7f ? 0f : 1f;
        _idleSway += (idle - _idleSway) * Mathf.Min(1f, dt / 1.2f);
    }

    // The ship's wake on the sea: laid as she comes in, breaking up once she is there.
    const float WakeSpeed = 3f, WakeLife = 7f;
    DepthSea _sea;
    ShipWake _wake;
    Vector3 _washedAt;

    void Wash(float dt)
    {
        if (dt <= 0f) return;
        Vector3 ahead = Quaternion.Euler(0f, _heading, 0f) * Vector3.back;   // her bow is her -z
        float speed = Vector3.Dot(_shipAt - _washedAt, ahead) / dt;          // drifting back she lays none
        _washedAt = _shipAt;
        _wake.Sail(dt, new Vector2(_shipAt.x, _shipAt.z), _heading + 180f, speed);
    }

    // Her plank striking the bridge gives her bow a kick, and the camera a jolt while it is on the docking shot.
    const float KnockPitch = 0.016f, KnockJolt = 0.07f;
    float _knock, _knocked;   // how hard, 0 before the first, and seconds since

    void Sway(float t)
    {
        _knocked += Time.deltaTime;
        float pitch = 0f, roll = Mathf.Sin(t * 0.9f) * IdleRoll * _idleSway, heave = Mathf.Sin(t * 1.3f) * IdleHeave * _idleSway;
        if (_settle >= 0f)
        {
            float k = _settle, fade = Mathf.Exp(-k / SettleDecay);
            pitch = -PitchKick * fade * Mathf.Sin(PitchRate * k);   // the bow (its -z) dips as it stops, then rocks back
            roll += RollKick * fade * Mathf.Sin(RollRate * k);
            heave -= HeaveKick * fade * Mathf.Sin(PitchRate * k);
        }
        pitch += KnockPitch * _knock * Mathf.Exp(-_knocked / 0.22f) * Mathf.Sin(11f * _knocked);
        Ship.transform.localPosition = _shipAt + Vector3.up * heave;
        Ship.transform.localRotation = Quaternion.Euler(0f, _heading, 0f) * Quaternion.Euler(pitch * Mathf.Rad2Deg, 0f, roll * Mathf.Rad2Deg);
    }

    // ---------- the docking shot ----------

    // Played over Arrive(), in one sweep with no stops: over the helmsman's shoulder, he at the picture's edge from the first and the island
    // growing beyond the bow, riding with the ship; from the first moment drawing back and up into the air behind it, toward the cat base; round into the battle
    // camera's angle but aimed at the ship as it comes in, rocks and lands; drifting in on the admiral on
    // his dais; then, the angle kept, over to the battle camera's centre. Each pose follows the
    // ship as it moves; the camera runs through them on one smooth curve in time (Catmull-Rom), easing in only at the
    // start and out only at the end.
    static readonly float[] ShotKeys = { 0f, 5f, 7.5f, ArriveTime + LandAfter + 2.4f, ArriveTime + LandAfter + 5f };   // helm, air, ship, admiral, battle
    // From the helmsman's feet, hold widths: over the shoulder the island is on; ahead over the bow.
    static readonly Vector3 HelmEye = DogShip.Helm + new Vector3(-0.26f, 0.24f, 0.396f), HelmLook = DogShip.Helm + new Vector3(0.12f, 0.12f, -2.384f);
    static readonly Vector3 AdmiralAt = new Vector3(0f, 0.3f, 0.09f);   // over the dais
    const float AirBack = 13f, AirUp = 9f;   // units behind (astern of) and above the ship
    const float ShipFocusUp = 1.2f;          // the point watched on the ship, above its deck
    const float AdmiralNear = 0.8f;          // how much closer than the battle camera on the admiral
    const float HelmFov = 46f, AirFov = 38f;
    static readonly Vector3 CatBase = FortAt(1f);

    Camera _shotCam;
    Vector3 _battleOffset;
    float _battleFov, _shot = -1f;
    Vector3? _focus;
    float _hold;   // seconds left before the shot and the ship start: both stand at their start

    public bool Shooting => _shot >= 0f;
    // How long the shot runs, start to the battle camera.
    public static float ShotLength => ShotKeys[ShotKeys.Length - 1];
    // Called when the shot ends on the battle camera.
    public event System.Action ShotDone;

    // Runs the arrival with the camera on it; ends on the battle camera (pitch, yaw, distance, fov), looking at focus
    // (a world point), or at the middle of the squares when none is given. For the first hold seconds the camera and the
    // ship stand still at their start, then both set off (ShotLength does not count the hold).
    public void PlayShot(Camera cam, float pitch, float yaw, float distance, float fov, Vector3? focus = null, float hold = 0f)
    {
        _focus = focus;
        _shotCam = cam;
        _battleOffset = -(Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward) * distance;
        _battleFov = fov;
        Arrive();
        _hold = Mathf.Max(0f, hold);
        if (_hold > 0f) _arrival = -1f;   // at its start, not yet under way
        _shot = 0f;
        _shotCam.farClipPlane = RenderSettings.fogEndDistance + 10f;   // past the fog's end there is only its colour
    }

    void StopShot()
    {
        if (_shot < 0f) return;
        _shot = -1f;
        _hold = 0f;
        ShotDone?.Invoke();
    }

    // Cubic Hermite through values at the keys' times, tangents Catmull-Rom (none at the ends): continuous speed through
    // every key.
    static Vector4 Sweep(Vector4[] v, float t)
    {
        var k = ShotKeys;
        int i = 0;
        while (i < k.Length - 2 && t > k[i + 1]) i++;
        float h = k[i + 1] - k[i], u = Mathf.Clamp01((t - k[i]) / h);
        Vector4 Tangent(int j) => j == 0 || j == k.Length - 1 ? Vector4.zero : (v[j + 1] - v[j - 1]) / (k[j + 1] - k[j - 1]);
        float u2 = u * u, u3 = u2 * u;
        return v[i] * (2f * u3 - 3f * u2 + 1f) + Tangent(i) * (h * (u3 - 2f * u2 + u)) + v[i + 1] * (-2f * u3 + 3f * u2) + Tangent(i + 1) * (h * (u3 - u2));
    }

    void Shot(float dt)
    {
        if (_shot < 0f || _shotCam == null) return;
        if (_hold > 0f)
        {
            _hold -= dt;
            if (_hold > 0f) dt = 0f;
            else { dt = -_hold; _hold = 0f; _arrival = dt; }   // under way now, the hold's overshoot counted
        }
        _shot += dt;
        if (_shot >= ShotLength) { StopShot(); return; }
        Transform ship = Ship.transform;
        Vector3 shipPos = ship.position, astern = Vector3.ProjectOnPlane(ship.forward, Vector3.up).normalized;
        Vector3 helmEye = ship.TransformPoint(HelmEye), helmLook = ship.TransformPoint(HelmLook);
        Vector3 airEye = shipPos + astern * AirBack;
        airEye.y = AirUp;
        Vector3 shipFocus = new Vector3(shipPos.x, ShipFocusUp, shipPos.z), shipEye = shipFocus + _battleOffset;
        Vector3 admiral = ship.TransformPoint(AdmiralAt), admiralEye = admiral + _battleOffset * AdmiralNear;
        Vector3 middle = _focus ?? transform.TransformPoint(BattleFocus), battleEye = middle + _battleOffset;
        Vector4 eye = Sweep(new[] { V(helmEye, HelmFov), V(airEye, AirFov), V(shipEye, _battleFov), V(admiralEye, _battleFov), V(battleEye, _battleFov) }, _shot);
        Vector3 look = Sweep(new[] { V(helmLook, 0f), V(transform.TransformPoint(CatBase), 0f), V(shipFocus, 0f), V(admiral, 0f), V(middle, 0f) }, _shot);
        float jolt = KnockJolt * _knock * Mathf.Exp(-_knocked / 0.12f);
        _shotCam.transform.position = (Vector3)eye + _shotCam.transform.rotation * new Vector3(Mathf.Sin(_knocked * 61f) * 0.4f, Mathf.Cos(_knocked * 73f)) * jolt;
        _shotCam.transform.rotation = Quaternion.LookRotation((look - (Vector3)eye).normalized, Vector3.up);
        _shotCam.fieldOfView = eye.w;
    }

    static Vector4 V(Vector3 p, float w) => new Vector4(p.x, p.y, p.z, w);

    void Update()
    {
        Arrival(Time.deltaTime);
        Wash(Time.deltaTime);
        Sway(Time.time);
    }

    // After every Update, the ship's and the gallery camera's, so the camera rides the ship without lagging a frame.
    void LateUpdate() => Shot(Time.deltaTime);
}
