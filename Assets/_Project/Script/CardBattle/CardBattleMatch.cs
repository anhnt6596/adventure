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
    public int CycleCost => _config.cycleCost;
    public bool CycleEnabled => _config.cycleEnabled;

    // Set by the HUD so a click on a card is not also read as a click on the ground.
    public Func<Vector2, bool> IsOverUi { get; set; }

    [Inject]
    public CardBattleMatch(CardBattleConfig config, IObjectResolver resolver, CameraRig camera)
    {
        _config = config;
        _resolver = resolver;
        _camera = camera;
        Economy = new MatchEconomy(config.manaCap, config.manaPerSecond, config.startMana);
        Hand = new Hand(config.deck, config.handSize);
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
        World?.ShowForbidden(card != null && card.kind != CardKind.Extractor);
    }

    public void Cycle()
    {
        if (State != MatchState.Playing || !Economy.TrySpend(_config.cycleCost)) return;
        Hand.Redraw();
        Select(-1);
    }

    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    public void DebugAddMana(float amount) => Economy.Add(ResourceKind.Mana, amount);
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
        if (_preview != null) _preview.SetActive(false);
        foreach (var g in _ghosts.Values) g.SetActive(false);
    }

    void ReadKeys()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.digit1Key.wasPressedThisFrame) Select(0);
        if (kb.digit2Key.wasPressedThisFrame) Select(1);
        if (kb.digit3Key.wasPressedThisFrame) Select(2);
        if (kb.digit4Key.wasPressedThisFrame) Select(3);
        if (CycleEnabled && kb.spaceKey.wasPressedThisFrame) Cycle();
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

    // The camera centre never leaves the map.
    void MovePivot(Vector3 delta)
    {
        var p = _pivot.position + new Vector3(delta.x, 0f, delta.z);
        if (_bounds.size != Vector3.zero)
        {
            p.x = Mathf.Clamp(p.x, _bounds.min.x, _bounds.max.x);
            p.z = Mathf.Clamp(p.z, _bounds.min.z, _bounds.max.z);
        }
        _pivot.position = p;
    }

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
        if (card == null || pointer == null) { ShowPreview(null, false, default, false); return; }

        Vector2 screen = pointer.position.ReadValue();
        bool shown = Resolve(card, screen, out Vector3 at, out _, out bool legal);
        ShowPreview(card, shown, at, legal && Economy.CanAfford(card.manaCost));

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
            BattleVisual.Model(ghost.transform, shape, size, BattleColors.Valid);
        }
        _ghosts[kind] = ghost;
        return ghost;
    }

    bool TryPlace(Vector2 screen)
    {
        var card = Hand.Get(Selected);
        if (card == null || !Resolve(card, screen, out Vector3 at, out ResourceNode node, out bool legal)) return false;
        if (!legal || !Economy.TrySpend(card.manaCost))
        {
            RejectMark.Show(at);
            return false;
        }

        switch (card.kind)
        {
            case CardKind.Extractor: World.BuildExtractor(node); break;
            case CardKind.Tower: World.BuildTower(card, at); break;
            case CardKind.Wall: World.BuildWall(card, at); break;
            default: World.DeployTroops(card, at); break;
        }

        Hand.Play(Selected);
        Select(-1);
        return true;
    }

    // Where the card would land under this screen point, and whether it may. False when the point is over the
    // HUD or off the ground.
    bool Resolve(CardDef card, Vector2 screen, out Vector3 at, out ResourceNode node, out bool legal)
    {
        node = null;
        legal = false;
        if ((IsOverUi != null && IsOverUi(screen)) || !Ground(screen, out at)) { at = default; return false; }

        if (card.kind == CardKind.Extractor)
        {
            node = World.FreeNodeAt(at);
            legal = node != null;
            if (node != null) at = node.SlotPosition(node.FirstFreeSlot());
        }
        else legal = card.kind == CardKind.Troop ? World.CanDeployTroop(at) : World.CanBuild(card.kind, at = World.SnapToCell(at));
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
