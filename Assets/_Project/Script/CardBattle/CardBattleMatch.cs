using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

public enum MatchState { Lobby, Preparing, Playing, Won, Lost }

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

    public MatchEconomy Economy { get; private set; }
    public Hand Hand { get; private set; }
    public CardCollection Collection { get; }
    public System.Collections.Generic.List<(string id, int shards)> Rewards { get; private set; }
    public BattleWorld World { get; private set; }
    public MatchState State { get; private set; } = MatchState.Lobby;
    public int Selected { get; private set; } = -1;

    // Set by the HUD so a click on a card is not also read as a click on the ground.
    public Func<Vector2, bool> IsOverUi { get; set; }

    [Inject]
    public CardBattleMatch(CardBattleConfig config, IObjectResolver resolver, CameraRig camera, CardCollection collection)
    {
        _config = config;
        _resolver = resolver;
        _camera = camera;
        Collection = collection;
        Economy = new MatchEconomy(config.startGold);
    }

    // The match waits in the lobby (the home screen) until the player takes the chosen deck into battle.
    public void Start() { }

    // The level being played, by index into the config's levels; and whether winning it opened the next.
    public int LevelIndex { get; private set; } = -1;
    public bool UnlockedNext { get; private set; }
    public string GrantedCard { get; private set; }   // the card the win just gave, if any
    public int DogCoinsWon { get; private set; }

    // A level's own cards when it names them, else the deck from the collection.
    public void Begin(int level)
    {
        if (State != MatchState.Lobby || level < 0 || level >= _config.levels.Length || !Collection.LevelOpen(level)) return;
        var def = _config.levels[level];
        var deck = new System.Collections.Generic.List<CardDef>();
        foreach (var c in _config.deck)
            if (c != null && Collection.InDeck(c.id)) deck.Add(c);
        if (deck.Count == 0) return;
        LevelIndex = level;
        Economy = new MatchEconomy(_config.startGold);
        Hand = new Hand(deck.ToArray());
        State = MatchState.Preparing;
        Load().Forget();
    }

    // The level's own map, or the config's.
    string MapId => LevelIndex >= 0 && !string.IsNullOrEmpty(_config.levels[LevelIndex].mapId)
        ? _config.levels[LevelIndex].mapId : _config.mapId;

    async UniTaskVoid Load()
    {
        var req = Resources.LoadAsync<GameObject>($"Maps/{MapId}");
        await req;
        if (req.asset is not GameObject prefab)
        {
            Debug.LogError($"[CardBattle] no map prefab at Resources/Maps/{MapId}.");
            return;
        }

        var map = UnityEngine.Object.Instantiate(prefab);
        _resolver.InjectGameObject(map);

        var descriptor = map.GetComponent<Map>();
        DayNightLighting.MapPalette = descriptor != null ? descriptor.Lighting : null;
        var terrain = map.GetComponentInChildren<TerrainGrid>(true);
        MapBorderFog.Terrain = terrain;
        if (terrain != null) CollisionSystem.Instance?.SetTerrain(terrain);
        else Debug.LogWarning($"[CardBattle] map '{MapId}' has no TerrainGrid — no tile collision.", map);

        _root = new GameObject("Battle").transform;
        World = new BattleWorld(_config, Economy, _root);
        Hand.Played += _ => World?.Waves?.Start();
        World.Level = _config.levels[LevelIndex];
        var guards = new System.Collections.Generic.List<CardDef>();
        foreach (var id in Collection.Guards)
            foreach (var c in _config.deck)
                if (c != null && c.id == id) guards.Add(c);
        World.PlayerBaseGuards = guards;
        World.LevelOf = card => Mathf.Max(1, Collection.Level(card.id));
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

        Hand.Tick(Time.deltaTime);
        World.Tick();
        if (_focusRing != null && (Focused == null || !Focused.Health.IsAlive)) Focus(null);   // it fell

        if (World.EnemyBase == null) End(MatchState.Won);
        else if (World.PlayerBase == null) End(MatchState.Lost);
        if (State != MatchState.Playing) return;

        ReadKeys();
        Pan();
        UpdatePlacement();
    }

    // Only a card that can be paid for and is off cooldown can be picked up; tapping the selected card again, or
    // any unplayable one, drops the selection.
    public bool Playable(int slot)
    {
        var card = Hand?.Get(slot);
        return card != null && Hand.Ready(slot) && Economy.CanAfford(card.cost);
    }

    // The troops a troop card just put out, for whatever wants to watch them (a level's script).
    public event Action<CardDef, System.Collections.Generic.IReadOnlyList<Troop>> TroopsDeployed;

    // A troop or spike wheel card is played the moment it is tapped: troops march out of the base, a wheel rolls
    // out of it. Every other card is picked up and then placed on the map.
    static bool PlayedOnTap(CardDef card) => card.kind == CardKind.Troop || card.kind == CardKind.Roller;

    public void Select(int slot)
    {
        Dragging = false;
        var tapped = Hand?.Get(slot);
        if (tapped != null && PlayedOnTap(tapped))
        {
            Selected = -1;
            World?.ShowForbidden(false);
            World?.ShowBuildGrid(false);
            if (State == MatchState.Playing && Playable(slot) && Economy.TrySpend(tapped.cost))
            {
                if (tapped.kind == CardKind.Roller) World.RollWheel(tapped);
                else
                {
                    var troops = World.DeployFromBase(tapped);
                    TroopsDeployed?.Invoke(tapped, troops);
                }
                Hand.Play(slot);
            }
            return;
        }
        Selected = Selected == slot || !Playable(slot) ? -1 : slot;
        if (Selected >= 0) Focus(null);
        var card = Hand?.Get(Selected);
        if (card != null) { PickedNode = null; PickedPedestal = -1; }
        World?.ShowForbidden(card != null && card.kind == CardKind.Troop);
        World?.ShowBuildGrid(card != null && (card.kind == CardKind.Tower || card.kind == CardKind.Camp));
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

    // A tapped pedestal opens a panel of the tower cards brought to the match: one played there puts its tower up,
    // or upgrades the same tower standing on it.
    public int PickedPedestal { get; private set; } = -1;
    public Vector3 PickedPedestalAt => World.PedestalPosition(PickedPedestal)
        + Vector3.up * (World.TowerOn(PickedPedestal) != null ? PedestalPickHeight : 0.2f);

    public bool CanPlayOnPedestal(int slot)
    {
        var card = Hand.Get(slot);
        return State == MatchState.Playing && card != null && card.kind == CardKind.Tower && Hand.Ready(slot)
               && PickedPedestal >= 0 && World.CanPlayTower(card, PickedPedestal) && Economy.CanAfford(card.cost);
    }

    public void PlayOnPedestal(int slot)
    {
        if (!CanPlayOnPedestal(slot) || !Economy.TrySpend(Hand.Get(slot).cost)) return;
        World.PlayTower(Hand.Get(slot), PickedPedestal);
        Hand.Play(slot);
        PickedPedestal = -1;
    }

    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    public void DebugAddGold(float amount) => Economy.Add(ResourceKind.Gold, amount);
    // A bomber out of one of the enemy's barracks, picked at random.
    public void DebugSpawn(Barracks.Kind kind)
    {
        if (State != MatchState.Playing) return;
        var all = UnityEngine.Object.FindObjectsOfType<Barracks>();
        int start = UnityEngine.Random.Range(0, Mathf.Max(1, all.Length));
        for (int i = 0; i < all.Length; i++)
            if (all[(start + i) % all.Length].DebugSpawn(kind)) return;
    }
    public void DebugEnd(bool won) { if (State == MatchState.Playing) End(won ? MatchState.Won : MatchState.Lost); }

    void End(MatchState result)
    {
        State = result;
        bool won = result == MatchState.Won;
        bool firstWin = won && !Collection.LevelOpen(LevelIndex + 1);
        Rewards = Collection.Reward(won, firstWin, out int dogCoins);
        DogCoinsWon = dogCoins;
        UnlockedNext = won && Collection.CompleteLevel(LevelIndex, _config.stageSize);
        // The first win of a level that gives a card hands it over, into the deck.
        string gift = _config.levels[LevelIndex].unlockCard;
        GrantedCard = UnlockedNext && !string.IsNullOrEmpty(gift) ? gift : null;
        if (GrantedCard != null && !Collection.Grant(GrantedCard)) GrantedCard = null;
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
    // The camera can be handed over: put on a spot at a distance at once, or set to follow a point at a distance
    // until let go. Let go, it stays just where it is and the player has it again. A level's script uses this to
    // show what it wants seen.
    Func<Vector3?> _follow;
    float _followDistance;
    const float FollowEase = 4f;

    public void FocusCamera(Vector3 at, float distance)
    {
        if (_camera == null || _pivot == null) return;
        _glide = Vector3.zero;
        _pivot.position = Framed(new Vector3(at.x, 0f, at.z));
        _camera.Distance = distance;
        _camera.SnapToTarget();
    }

    public void FollowWithCamera(Func<Vector3?> target, float distance)
    {
        if (_camera == null) return;
        _follow = target;
        _followDistance = distance;
        _glide = Vector3.zero;
    }

    public void ReleaseCamera() => _follow = null;

    // True while the camera is held by a follow.
    bool CameraHeld()
    {
        if (_follow == null) return false;
        float k = 1f - Mathf.Exp(-FollowEase * Time.unscaledDeltaTime);
        var at = _follow();
        if (at.HasValue) _pivot.position = Framed(Vector3.Lerp(_pivot.position, new Vector3(at.Value.x, 0f, at.Value.z), k));
        _camera.Distance = Mathf.Lerp(_camera.Distance, _followDistance, k);
        return true;
    }

    void Pan()
    {
        if (_pivot == null || _camera == null) return;
        if (CameraHeld()) return;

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

    public bool BeginDrag(int slot)
    {
        if (State != MatchState.Playing || !Playable(slot)) return false;
        if (PlayedOnTap(Hand.Get(slot))) return false;   // played by the tap itself, see Select
        if (Selected != slot) Select(slot);
        Dragging = true;
        return true;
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
                Focus(StructureUnder(pointer.position.ReadValue(), tapped));
                if (Focused != null) { PickedPedestal = -1; PickedNode = null; return; }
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
        if (_rangeRing != null) _rangeRing.SetActive(active != null && card.kind == CardKind.Tower);
        if (active == null) return;

        active.transform.position = at + (active == _preview ? Vector3.up * 0.03f : Vector3.zero);
        if (card.kind == CardKind.Tower) ShowRange(card, at);
        Color tint = ok ? BattleColors.Valid : BattleColors.Invalid;
        if (active == _preview) BattleVisual.Recolor(_preview, tint);
        else foreach (var part in active.GetComponentsInChildren<Renderer>()) BattleVisual.Recolor(part.gameObject, tint);
    }

    // A tower's reach shows only while it is being placed: a ring round the ghost, wider on a pedestal.
    GameObject _rangeRing;
    float _rangeShown = -1f;

    void ShowRange(CardDef card, Vector3 at)
    {
        bool raised = at.y > 0.01f;   // a pedestal spot comes back lifted onto its plinth
        float reach = World.Tower(card.tower).stats.range * BattleWorld.Tile * (raised ? BattleWorld.PedestalRangeBonus : 1f);
        if (_rangeRing == null || !Mathf.Approximately(reach, _rangeShown))
        {
            if (_rangeRing != null) UnityEngine.Object.Destroy(_rangeRing);
            _rangeRing = BattleVisual.Ring(_root, reach, new Color(0.3f, 0.6f, 1f, 0.8f)).gameObject;
            _rangeShown = reach;
        }
        _rangeRing.SetActive(true);
        _rangeRing.transform.position = new Vector3(at.x, 0.04f, at.z);
    }

    GameObject Ghost(CardKind kind)
    {
        if (_ghosts.TryGetValue(kind, out var ghost)) return ghost;
        ghost = new GameObject($"{kind}Ghost");
        ghost.transform.SetParent(_root, false);
        BattleWorld.Footprint(kind, out var shape, out var size);
        var model = BattleVisual.Model(ghost.transform, shape, size, BattleColors.Valid);
        if (kind == CardKind.Camp)
        {
            model.transform.localPosition += World.CampHutOffset;
            BattleVisual.Plate(ghost.transform, Vector2.one * World.CampFloorSide, BattleColors.Valid);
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
            case CardKind.Tower:
                int pedestal = PedestalUnder(screen);
                if (pedestal >= 0) World.PlayTower(card, pedestal);
                else World.PlayTowerOnCell(card, at);
                break;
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

        if (card.kind == CardKind.Tower)
        {
            // A tower card goes on a pedestal or on the brick: on an empty spot, or on the same tower to upgrade it.
            int pedestal = PedestalUnder(screen);
            if (pedestal >= 0)
            {
                legal = World.CanPlayTower(card, pedestal);
                at = World.PedestalPosition(pedestal) + Vector3.up * BattleWorld.PedestalHeight;
            }
            else legal = World.CanPlayTowerOnCell(card, at = World.SnapTower(at));
            return true;
        }
        legal = card.kind == CardKind.Troop ? World.CanDeployTroop(at)
            : World.CanBuild(card.kind, at = World.SnapToCell(at));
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

    // The pedestal pointed at: one whose column, from the plinth up past the top of a tower on it, passes within a
    // finger's width of the point. Picked on screen, not on the ground, since a tap on a tower's body lands on
    // the ground well behind it.
    const float PedestalPickPixels = 30f;
    const float PedestalPickHeight = 1.3f;

    // A tower or a base tapped on the field is in focus: its reach shows as a ring round it until something else
    // is tapped or a card picked. A base's reach is its guards'; one with none shows no ring.
    public BattleStructure Focused { get; private set; }
    GameObject _focusRing;
    static readonly Color FocusRingColor = new Color(1f, 0.85f, 0.3f, 0.85f);

    void Focus(BattleStructure s)
    {
        Focused = s;
        if (_focusRing != null) UnityEngine.Object.Destroy(_focusRing);
        _focusRing = null;
        if (s == null) return;
        float reach = 0f;
        foreach (var w in s.GetComponents<Watchtower>()) reach = Mathf.Max(reach, w.Reach);
        if (reach <= 0f) return;
        _focusRing = BattleVisual.Ring(_root, reach, FocusRingColor).gameObject;
        Vector3 at = s.transform.position;
        _focusRing.transform.position = new Vector3(at.x, 0.04f, at.z);
    }

    // The tower or base under a tap: on its footprint on the ground, or on its body up the screen.
    BattleStructure StructureUnder(Vector2 screen, Vector3 ground)
    {
        if (_view == null) _view = Camera.main;
        BattleStructure best = null;
        float bestDist = PedestalPickPixels;
        foreach (var s in World.Structures)
        {
            if (s == null || !s.Health.IsAlive) continue;
            bool isBase = s == World.PlayerBase || s == World.EnemyBase;
            if (!isBase && s.GetComponent<Watchtower>() == null) continue;
            Vector3 foot = s.transform.position;
            Vector3 flat = ground - foot;
            flat.y = 0f;
            if (flat.magnitude <= s.Health.HitRadius) return s;
            if (_view == null) continue;
            Vector3 a = _view.WorldToScreenPoint(foot), b = _view.WorldToScreenPoint(foot + Vector3.up * Mathf.Max(0.5f, s.Height));
            if (a.z <= 0f) continue;
            Vector2 ab = (Vector2)(b - a), ap = screen - (Vector2)a;
            float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude) : 0f;
            float dist = (ap - ab * t).magnitude;
            if (dist < bestDist) { bestDist = dist; best = s; }
        }
        return best;
    }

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
