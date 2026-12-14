using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

public enum MatchState { Preparing, Playing, Won, Lost }

// One card-battle match: loads the map, runs mana and the hand, turns clicks into deployments, and decides
// the result when a base falls.
public class CardBattleMatch : IStartable, ITickable
{
    const float PanSpeed = 12f;
    const float PanThreshold = 12f;   // screen pixels a press must travel before it pans instead of tapping
    const float ZoomStep = 1.15f;     // distance factor per scroll notch
    const float GlideDamping = 5f;    // how fast a released drag slows down, per second
    const float GlideSampling = 0.4f; // weight of the newest frame in the release velocity

    readonly CardBattleConfig _config;
    readonly IObjectResolver _resolver;
    readonly CameraRig _camera;

    Transform _root;
    Transform _pivot;
    Bounds _bounds;
    bool _fieldPress;
    Vector2 _pressScreen;
    Vector3 _grab;   // the ground point the current press took hold of
    Vector3 _glide;  // pivot velocity carried past the release of a drag
    public bool Panning { get; private set; }
    GameObject _preview;
    readonly System.Collections.Generic.Dictionary<CardKind, GameObject> _ghosts =
        new System.Collections.Generic.Dictionary<CardKind, GameObject>();
    Camera _view;

    public MatchEconomy Economy { get; }
    public Hand Hand { get; }
    public BattleWorld World { get; private set; }
    public MatchState State { get; private set; } = MatchState.Preparing;
    public int Selected { get; private set; } = -1;

    // Set by the HUD so a click on a card is not also read as a click on the ground.
    public Func<Vector2, bool> IsOverUi { get; set; }

    [Inject]
    public CardBattleMatch(CardBattleConfig config, IObjectResolver resolver, CameraRig camera)
    {
        _config = config;
        _resolver = resolver;
        _camera = camera;
        Economy = new MatchEconomy(config.startGold);
        Hand = new Hand(config.deck);
    }

    public void Start() => Load().Forget();

    async UniTaskVoid Load()
    {
        var req = Resources.LoadAsync<GameObject>($"Maps/{_config.mapId}");
        await req;
        if (req.asset is not GameObject prefab)
        {
            Debug.LogError($"[CardBattle] no map prefab at Resources/Maps/{_config.mapId}.");
            return;
        }

        var map = UnityEngine.Object.Instantiate(prefab);
        _resolver.InjectGameObject(map);

        var descriptor = map.GetComponent<Map>();
        DayNightLighting.MapPalette = descriptor != null ? descriptor.Lighting : null;
        var terrain = map.GetComponentInChildren<TerrainGrid>(true);
        MapBorderFog.Terrain = terrain;
        if (terrain != null) CollisionSystem.Instance?.SetTerrain(terrain);
        else Debug.LogWarning($"[CardBattle] map '{_config.mapId}' has no TerrainGrid — no tile collision.", map);

        _root = new GameObject("Battle").transform;
        World = new BattleWorld(_config, Economy, _root);
        if (!World.Build(map, terrain)) return;
        if (terrain != null)
        {
            var tf = terrain.transform;
            _bounds = new Bounds(tf.position, Vector3.zero);
            _bounds.Encapsulate(tf.TransformPoint(new Vector3(terrain.Width * terrain.CellSize, 0f, terrain.Height * terrain.CellSize)));
        }

        _pivot = new GameObject("CameraPivot").transform;
        _pivot.position = World.PlayerBasePosition + Vector3.forward * _config.cameraLead;
        if (_camera != null)
        {
            _camera.Pitch = _config.cameraPitch;
            _camera.Yaw = Mathf.Repeat(_config.cameraYaw, 360f);
            _camera.Distance = _config.cameraDistance;
            var view = _camera.GetComponent<Camera>();
            if (view != null)
            {
                view.fieldOfView = _config.cameraFov;
                view.farClipPlane = Mathf.Max(view.farClipPlane, _config.cameraMaxDistance * 3f);
            }
            _pivot.position = Framed(_pivot.position);
            _camera.Target = _pivot;
            _camera.SetMode(new BattleCameraMode());
            _camera.SnapToTarget();
        }

        _preview = BattleVisual.Disc(_root, 0.6f, BattleColors.Valid);
        _preview.SetActive(false);

        World.Playing = true;
        State = MatchState.Playing;
    }

    public void Tick()
    {
        if (State != MatchState.Playing) return;

        Economy.Tick(Time.deltaTime);
        Hand.Tick(Time.deltaTime);
        World.Tick();

        if (World.EnemyBase == null) End(MatchState.Won);
        else if (World.PlayerBase == null) End(MatchState.Lost);
        if (State != MatchState.Playing) return;

        ReadKeys();
        Pan();
        UpdatePlacement();
    }

    public void Select(int slot)
    {
        Dragging = false;
        Selected = Selected == slot || Hand.Get(slot) == null ? -1 : slot;
        var card = Hand.Get(Selected);
        if (card != null) { PickedNode = null; PickedPedestal = -1; }
        World?.ShowForbidden(card != null && card.kind == CardKind.Troop);
    }

    // Extractor cards are played by tapping an empty cell of a deposit and picking one from the panel over it.
    public ResourceNode PickedNode { get; private set; }
    int _pickedSlot;
    public Vector3 PickedAt => PickedNode != null ? PickedNode.SlotPosition(_pickedSlot) : default;

    public bool CanPlayOnPicked(int slot)
    {
        var card = Hand.Get(slot);
        return State == MatchState.Playing && card != null && card.kind == CardKind.Extractor && Hand.Ready(slot)
               && PickedNode != null && PickedNode.SlotFree(_pickedSlot) && Economy.CanAfford(card.cost);
    }

    public void PlayOnPicked(int slot)
    {
        if (!CanPlayOnPicked(slot) || !Economy.TrySpend(Hand.Get(slot).cost)) return;
        World.BuildExtractor(PickedNode, PickedAt);
        Hand.Play(slot);
        PickedNode = null;
    }

    // Towers are built by tapping an empty pedestal and picking one from the panel over it; tapping a pedestal with a
    // tower on it offers that tower's next upgrade.
    public int PickedPedestal { get; private set; } = -1;
    // Where the panel opens: over the top of the tower, or of the bare pedestal.
    public Vector3 PickedPedestalAt =>
        World.PedestalPosition(PickedPedestal) + Vector3.up * (PickedTower != null ? PedestalPickHeight : 0.2f);
    public Watchtower PickedTower => PickedPedestal >= 0 ? World.TowerOn(PickedPedestal) : null;
    public TowerDef[] Towers => _config.towers;

    public bool CanBuildTower(TowerDef def) =>
        State == MatchState.Playing && PickedPedestal >= 0 && World.PedestalFree(PickedPedestal) && Economy.CanAfford(def.cost);

    public void BuildTower(TowerDef def)
    {
        if (!CanBuildTower(def) || !Economy.TrySpend(def.cost)) return;
        World.BuildTowerOnPedestal(def, PickedPedestal);
        PickedPedestal = -1;
    }

    public bool CanUpgradeTower()
    {
        var next = PickedTower != null ? PickedTower.NextUpgrade : null;
        return State == MatchState.Playing && next != null && Economy.CanAfford(next.cost);
    }

    public void UpgradeTower()
    {
        if (!CanUpgradeTower() || !Economy.TrySpend(PickedTower.NextUpgrade.cost)) return;
        PickedTower.Upgrade();
        PickedPedestal = -1;
    }

    public bool PickedRuin(out TowerDef def, out int level, out int repairCost)
    {
        def = null; level = 0; repairCost = 0;
        return PickedPedestal >= 0 && World.Ruined(PickedPedestal, out def, out level, out repairCost);
    }

    public bool CanRepairTower() =>
        State == MatchState.Playing && PickedRuin(out _, out _, out int cost) && Economy.CanAfford(cost);

    public void RepairTower()
    {
        if (!PickedRuin(out _, out _, out int cost) || !CanRepairTower() || !Economy.TrySpend(cost)) return;
        World.RepairTower(PickedPedestal);
        PickedPedestal = -1;
    }

    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    public void DebugAddGold(float amount) => Economy.Add(ResourceKind.Gold, amount);
    public void DebugAddResources(float amount)
    {
        Economy.Add(ResourceKind.Steel, amount);
        Economy.Add(ResourceKind.Spirit, amount);
    }
    public void DebugEnd(bool won) { if (State == MatchState.Playing) End(won ? MatchState.Won : MatchState.Lost); }

    void End(MatchState result)
    {
        State = result;
        World.Playing = false;
        Select(-1);
        PickedNode = null;
        PickedPedestal = -1;
        if (_preview != null) _preview.SetActive(false);
        foreach (var g in _ghosts.Values) g.SetActive(false);
    }

    void ReadKeys()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        for (int i = 0; i < Hand.BarSlots.Count && i < 9; i++)
            if (kb[UnityEngine.InputSystem.Key.Digit1 + i].wasPressedThisFrame) Select(Hand.BarSlots[i]);
        if (kb.escapeKey.wasPressedThisFrame) Select(-1);
    }

    // Drag the field to move the camera; a press that never travels far is a tap (see UpdatePlacement).
    // The pan is measured on the ground under the pointer, so the grabbed spot stays under the finger.
    void Pan()
    {
        if (_pivot == null || _camera == null) return;

        var pointer = Pointer.current;
        if (pointer != null && !Dragging)
        {
            Vector2 screen = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                _fieldPress = (IsOverUi == null || !IsOverUi(screen)) && PanGround(screen, out _grab);
                _pressScreen = screen;
                _glide = Vector3.zero;
                Panning = false;
            }
            else if (_fieldPress && pointer.press.isPressed)
            {
                if (!Panning && (screen - _pressScreen).sqrMagnitude > PanThreshold * PanThreshold) Panning = true;
                if (Panning && PanGround(screen, out Vector3 under))
                {
                    var step = _grab - under;
                    MovePivot(step);
                    if (Time.unscaledDeltaTime > 0f)
                        _glide = Vector3.Lerp(_glide, step / Time.unscaledDeltaTime, GlideSampling);
                }
            }
            else if (pointer.press.wasReleasedThisFrame && !Panning) _glide = Vector3.zero;
        }

        // Let go mid-drag and the field keeps sliding, slowing to a stop.
        if (!(pointer != null && pointer.press.isPressed) && _glide.sqrMagnitude > 0.01f)
        {
            float dt = Time.unscaledDeltaTime;
            MovePivot(_glide * dt);
            _glide *= Mathf.Exp(-GlideDamping * dt);
        }

        var mouse = Mouse.current;
        float scroll = mouse != null ? mouse.scroll.ReadValue().y : 0f;
        if (scroll != 0f && (IsOverUi == null || !IsOverUi(mouse.position.ReadValue())))
            _camera.Distance = Mathf.Clamp(_camera.Distance * Mathf.Pow(ZoomStep, -Mathf.Sign(scroll)),
                _config.cameraMinDistance, _config.cameraMaxDistance);
        MovePivot(Vector3.zero);                                  // a zoom or turn can push the view off the map

        var kb = Keyboard.current;
        if (kb == null) return;

        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed) input.y += 1f;
        if (kb.sKey.isPressed) input.y -= 1f;
        if (kb.dKey.isPressed) input.x += 1f;
        if (kb.aKey.isPressed) input.x -= 1f;
        if (input == Vector2.zero) return;

        var yaw = Quaternion.Euler(0f, _camera.Yaw, 0f);
        MovePivot(yaw * new Vector3(input.x, 0f, input.y).normalized * (PanSpeed * Time.deltaTime));
    }

    void MovePivot(Vector3 delta) => _pivot.position = Framed(_pivot.position + new Vector3(delta.x, 0f, delta.z));

    // The pivot moved, if need be, so the whole view stays on the map: the ground under each screen corner, at the
    // rig's pitch, yaw and distance, is kept inside the map's bounds. A view wider than the map is centred on it.
    Vector3 Framed(Vector3 pivot)
    {
        var view = _camera != null ? _camera.GetComponent<Camera>() : null;
        if (_bounds.size == Vector3.zero || view == null) return pivot;

        var rot = Quaternion.Euler(_camera.Pitch, _camera.Yaw, 0f);
        Vector3 ground = new Vector3(pivot.x, 0f, pivot.z) + _camera.PivotOffset;
        Vector3 eye = rot * new Vector3(0f, 0f, -_camera.Distance) + (ground - pivot);
        float tanV = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad), tanH = tanV * view.aspect;
        float minX = 0f, maxX = 0f, minZ = 0f, maxZ = 0f;
        for (int c = 0; c < 4; c++)
        {
            var ray = rot * new Vector3((c & 1) == 0 ? -tanH : tanH, (c & 2) == 0 ? -tanV : tanV, 1f);
            if (ray.y > -0.01f) ray.y = -0.01f;                  // a corner above the horizon: clamp to far ground
            Vector3 hit = eye + ray * ((-pivot.y - eye.y) / ray.y);
            minX = Mathf.Min(minX, hit.x); maxX = Mathf.Max(maxX, hit.x);
            minZ = Mathf.Min(minZ, hit.z); maxZ = Mathf.Max(maxZ, hit.z);
        }
        pivot.x = Fit(pivot.x, _bounds.min.x - minX, _bounds.max.x - maxX);
        pivot.z = Fit(pivot.z, _bounds.min.z - minZ, _bounds.max.z - maxZ);
        return pivot;
    }

    static float Fit(float v, float lo, float hi) => lo <= hi ? Mathf.Clamp(v, lo, hi) : (lo + hi) * 0.5f;

    // A card is played two ways: tap it and then tap the ground, or drag it from the hand onto the ground.
    // Either way the selected card shows where it would land until it is placed or cancelled.
    public bool Dragging { get; private set; }

    public void BeginDrag(int slot)
    {
        if (State != MatchState.Playing || Hand.Get(slot) == null) return;
        if (Selected != slot) Select(slot);
        Dragging = true;
    }

    // Released over the field: place it there. Released over the hand: put it back.
    public void EndDrag()
    {
        if (!Dragging) return;
        Dragging = false;
        var pointer = Pointer.current;
        if (pointer == null || !TryPlace(pointer.position.ReadValue())) Select(-1);
    }

    void UpdatePlacement()
    {
        var card = Hand.Get(Selected);
        var pointer = Pointer.current;
        if (card == null || pointer == null)
        {
            ShowPreview(null, false, default, false);
            if (pointer != null && _fieldPress && !Panning && pointer.press.wasReleasedThisFrame
                && Ground(pointer.position.ReadValue(), out Vector3 tapped))
            {
                PickedPedestal = PedestalUnder(pointer.position.ReadValue());
                var node = PickedPedestal < 0 ? World.NodeAt(tapped) : null;
                int slot = node != null ? node.SlotAt(tapped) : -1;
                PickedNode = node != null && node.SlotFree(slot) ? node : null;
                _pickedSlot = slot;
            }
            return;
        }

        Vector2 screen = pointer.position.ReadValue();
        bool shown = Resolve(card, screen, out Vector3 at, out bool legal);
        ShowPreview(card, shown, at, legal && Hand.Ready(Selected) && Economy.CanAfford(card.cost));

        if (Dragging) return;
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) { Select(-1); return; }
        if (shown && _fieldPress && !Panning && pointer.press.wasReleasedThisFrame) TryPlace(screen);
    }

    // A troop card marks its drop point with a disc; a building card shows the finished building, see-through.
    void ShowPreview(CardDef card, bool shown, Vector3 at, bool ok)
    {
        GameObject active = null;
        if (card != null && shown)
            active = BattleWorld.Footprint(card.kind, out _, out _) ? Ghost(card.kind) : _preview;

        _preview.SetActive(active == _preview);
        foreach (var g in _ghosts.Values) g.SetActive(g == active);
        if (active == null) return;

        active.transform.position = at + (active == _preview ? Vector3.up * 0.03f : Vector3.zero);
        Color tint = ok ? BattleColors.Valid : BattleColors.Invalid;
        if (active == _preview) BattleVisual.Recolor(_preview, tint);
        else foreach (var part in active.GetComponentsInChildren<Renderer>()) BattleVisual.Recolor(part.gameObject, tint);
    }

    GameObject Ghost(CardKind kind)
    {
        if (_ghosts.TryGetValue(kind, out var ghost)) return ghost;
        ghost = new GameObject($"{kind}Ghost");
        ghost.transform.SetParent(_root, false);
        if (kind == CardKind.Wall)
        {
            foreach (var (offset, size) in World.WallPieces)
            {
                var piece = new GameObject("Piece").transform;
                piece.SetParent(ghost.transform, false);
                piece.localPosition = new Vector3(offset.x, 0f, offset.y);
                BattleVisual.Model(piece, PrimitiveType.Cube, BattleWorld.WallPieceSize(size), BattleColors.Valid);
            }
        }
        else
        {
            BattleWorld.Footprint(kind, out var shape, out var size);
            var model = BattleVisual.Model(ghost.transform, shape, size, BattleColors.Valid);
            if (kind == CardKind.Camp)
            {
                model.transform.localPosition += World.CampHutOffset;
                BattleVisual.Plate(ghost.transform, Vector2.one * World.CampFloorSide, BattleColors.Valid);
            }
        }
        _ghosts[kind] = ghost;
        return ghost;
    }

    bool TryPlace(Vector2 screen)
    {
        var card = Hand.Get(Selected);
        if (card == null || !Resolve(card, screen, out Vector3 at, out bool legal)) return false;
        if (!legal || !Hand.Ready(Selected) || !Economy.TrySpend(card.cost))
        {
            RejectMark.Show(at);
            return false;
        }

        switch (card.kind)
        {
            case CardKind.Wall: World.BuildWall(card, at); break;
            case CardKind.Camp: World.BuildCamp(card, at); break;
            default: World.DeployTroops(card, at); break;
        }

        Hand.Play(Selected);
        Select(-1);
        return true;
    }

    // Where the card would land under this screen point, and whether it may. False when the point is over the
    // HUD or off the ground.
    bool Resolve(CardDef card, Vector2 screen, out Vector3 at, out bool legal)
    {
        legal = false;
        if ((IsOverUi != null && IsOverUi(screen)) || !Ground(screen, out at)) { at = default; return false; }

        legal = card.kind == CardKind.Troop ? World.CanDeployTroop(at) : World.CanBuild(card.kind, at = World.SnapToCell(at));
        return true;
    }

    // The ground under a screen point as seen from where the camera is heading rather than where it is drawn
    // this frame, so a held drag does not chase the camera's easing.
    bool PanGround(Vector2 screen, out Vector3 point)
    {
        point = default;
        if (_view == null) _view = Camera.main;
        if (_view == null) return false;

        var (pos, rot) = BattleCameraMode.Target(_camera);
        var toTarget = Matrix4x4.TRS(pos, rot, Vector3.one) * _view.transform.worldToLocalMatrix;
        var ray = _view.ScreenPointToRay(screen);
        ray = new Ray(toTarget.MultiplyPoint3x4(ray.origin), toTarget.MultiplyVector(ray.direction));
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float t)) return false;
        point = ray.GetPoint(t);
        return true;
    }

    // The pedestal tapped: one whose column, from the plinth up past the top of a tower on it, passes within a
    // finger's width of the point. Picked on screen, not on the ground, since a tap on a tower's body lands on
    // the ground well behind it.
    const float PedestalPickPixels = 30f;
    const float PedestalPickHeight = 1.3f;

    int PedestalUnder(Vector2 screen)
    {
        if (_view == null) _view = Camera.main;
        if (_view == null) return -1;
        int best = -1;
        float bestDist = PedestalPickPixels;
        for (int i = 0; i < World.PedestalCount; i++)
        {
            Vector3 foot = World.PedestalPosition(i);
            Vector3 a = _view.WorldToScreenPoint(foot), b = _view.WorldToScreenPoint(foot + Vector3.up * PedestalPickHeight);
            if (a.z <= 0f) continue;
            Vector2 ab = (Vector2)(b - a), ap = screen - (Vector2)a;
            float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude) : 0f;
            float dist = (ap - ab * t).magnitude;
            if (dist < bestDist) { bestDist = dist; best = i; }
        }
        return best;
    }

    bool Ground(Vector2 screen, out Vector3 point)
    {
        point = default;
        if (_view == null) _view = Camera.main;
        if (_view == null) return false;

        var ray = _view.ScreenPointToRay(screen);
        var plane = new Plane(Vector3.up, Vector3.zero);
        if (!plane.Raycast(ray, out float t)) return false;
        point = ray.GetPoint(t);
        return true;
    }
}
