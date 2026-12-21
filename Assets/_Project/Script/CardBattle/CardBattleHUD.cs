using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Core.UI;
using VContainer;

// The prototype HUD, built in code on the scene's UIDocument: hand, resources, base health,
// barracks timer, result screen and a debug strip.
[RequireComponent(typeof(UIDocument))]
public class CardBattleHUD : MonoBehaviour
{
    CardBattleMatch _match;
    CameraRig _cameraRig;

    const float DragThreshold = 12f;   // panel pixels a press must travel before it counts as a drag

    VisualElement _screen, _root, _header;
    bool _hudShown;
    const float HandZoom = 96f / CardFace.Width;
    readonly VisualElement[] _cards = new VisualElement[CardCollection.MaxDeck];
    readonly CooldownPie[] _cooldowns = new CooldownPie[CardCollection.MaxDeck];
    Label _rewards, _gold, _bases, _result, _bannerText;
    VisualElement _ghost;
    CardDef _ghostCard;
    StarRow _endStars;
    VisualElement _waveFill;
    float _waveEnd;
    readonly System.Collections.Generic.List<WaveFlag> _flags = new System.Collections.Generic.List<WaveFlag>();

    class WaveFlag
    {
        public VisualElement body;
        public float at, raised;
    }
    VisualElement _endScreen, _banner;

    const float TagLift = 0.3f;     // just above the top of the structure, over its health bar
    const float TagBarWidth = 64f;
    const float BaseBarWidth = 300f;
    const float BaseBarLag = 0.6f;     // the pale chunk a hit leaves behind drains away at this share a second

    // One side's base health at the top of the screen: the fill drains toward the middle, a pale chunk trailing it.
    class BaseBar
    {
        public VisualElement fill, lag;
        public float shown = 1f;
    }
    BaseBar _playerBar, _enemyBar;

    class StructureTag
    {
        public VisualElement box, fill;
        public Label text;
        public Barracks barracks;
    }
    readonly System.Collections.Generic.Dictionary<BattleStructure, StructureTag> _tags =
        new System.Collections.Generic.Dictionary<BattleStructure, StructureTag>();
    readonly System.Collections.Generic.List<BattleStructure> _gone = new System.Collections.Generic.List<BattleStructure>();
    Camera _view;

    int _pressSlot = -1;
    Vector3 _pressAt;
    bool _dragging;

    [Inject]
    public void Construct(CardBattleMatch match, CardBattleConfig config, IUISystem ui, CameraRig cameraRig)
    {
        _match = match;
        _config = config;
        _ui = ui;
        _cameraRig = cameraRig;
    }

    void Start()
    {
        if (_match == null)
        {
            Debug.LogError($"[{nameof(CardBattleHUD)}] match not injected — add this GameObject to the scope's Auto Inject list.", this);
            return;
        }

        var doc = GetComponent<UIDocument>();
        doc.visualTreeAsset = null;
        _screen = doc.rootVisualElement;
        _screen.Clear();
        _screen.pickingMode = PickingMode.Ignore;

        var cards = _match.Collection;
        if (!cards.TutorialDone(IntroScript.Id) && !cards.LevelOpen(1))
            StartIntro().Forget();
        else _ui.Show<HomeView>()?.Bind(_match.Collection, _config, _ui, _match.Begin, _match.BeginTraining);
    }

    async UniTask StartIntro()
    {
        var cards = _match.Collection;
        var token = destroyCancellationToken;
        if (cards.TutorialDone(OpeningSequence.Id) && cards.Admiral != null)
        {
            _match.BeginIntro();
            return;
        }
        await OpeningSequence.Run(_screen, _cameraRig, cards, token);
        token.ThrowIfCancellationRequested();
        var curtain = new VisualElement();
        curtain.StretchToParentSize();
        curtain.style.backgroundColor = Color.white;
        _screen.Add(curtain);
        try
        {
            _match.BeginIntro();
            await UniTask.WaitUntil(() => _match.World != null, cancellationToken: token);
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < 0.45f)
            {
                curtain.style.opacity = 1f - (Time.unscaledTime - start) / 0.45f;
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }
        }
        finally
        {
            curtain.RemoveFromHierarchy();
        }
    }

    // Before the battle the menu (HomeView, on the UI system) is up; the battle HUD is built once the deck goes in.
    CardBattleConfig _config;
    IUISystem _ui;
    bool _battleBuilt;

    void BuildBattle()
    {
        _battleBuilt = true;
        _ui.Hide<HomeView>();
        _root = new VisualElement { pickingMode = PickingMode.Ignore };
        _root.StretchToParentSize();
        _root.styleSheets.Add(Resources.Load<StyleSheet>("BattleCards"));
        _root.AddToClassList("kit");
        _root.style.display = DisplayStyle.None;
        _screen.Insert(0, _root);
        _header = new VisualElement { pickingMode = PickingMode.Ignore };
        _header.StretchToParentSize();
        _root.Add(_header);
        BuildTop();
        BuildHand();
        BuildDebug();
        BuildPlacementBanner();
        BuildCountdown();
        BuildPedestalPanel();
        BuildEndScreen();
        _match.IsOverUi = OverUi;
        var level = new LevelContext(_match, _match.LevelIndex,
            !_match.Training && _match.Collection.LevelOpen(_match.LevelIndex + 1), FaceOf, _screen, RevealHud);
        LevelScripts.Run(_match.Level.script, level, destroyCancellationToken).Forget();
    }

    async UniTask RevealHud(System.Threading.CancellationToken token)
    {
        if (_hudShown) return;
        _hudShown = true;
        _root.style.display = DisplayStyle.Flex;
        int count = Mathf.Min(_match.Hand.BarSlots.Count, _cards.Length);
        float start = Time.unscaledTime;
        float stagger = Mathf.Min(0.03f, 0.2f / Mathf.Max(1, count - 1));
        while (true)
        {
            float elapsed = Time.unscaledTime - start;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / 0.3f);
            _header.style.translate = new Translate(0, -90f * (1f - progress));
            _header.style.opacity = _gold.style.opacity = progress;
            for (int index = 0; index < count; index++)
            {
                float lift = Mathf.SmoothStep(0f, 1f, (elapsed - index * stagger) / 0.3f);
                _cards[index].style.translate = new Translate(0, 320f * (1f - lift));
            }
            if (elapsed >= 0.3f + Mathf.Max(0, count - 1) * stagger) return;
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
    }

    void BuildTop()
    {
        var top = Panel(_header, Position.Absolute);
        top.style.top = 8; top.style.left = 8;
        _bases = AddLabel(top, 16);

        var level = _match.Level;
        if (level.mode == LevelMode.Defend)
        {
            BuildWaveTrack(level.waves);
            return;
        }

        // A versus strip across the top middle: the player's base on the left, the enemy's on the right.
        var strip = new VisualElement { pickingMode = PickingMode.Ignore };
        strip.style.position = Position.Absolute;
        strip.style.top = 10; strip.style.left = 0; strip.style.right = 0;
        strip.style.flexDirection = FlexDirection.Row;
        strip.style.justifyContent = Justify.Center;
        strip.style.alignItems = Align.Center;
        _header.Add(strip);
        SideName(strip, "DOGS");
        _playerBar = MakeBaseBar(strip, BattleColors.PlayerStructure, anchorLeft: true);
        var vs = AddLabel(strip, 18);
        vs.text = "VS";
        vs.style.marginLeft = vs.style.marginRight = 10;
        _enemyBar = MakeBaseBar(strip, BattleColors.EnemyStructure, anchorLeft: false);
        SideName(strip, "CATS");
    }

    const float WaveTrackWidth = 420f, FlagRaise = 12f, FlagRaiseTime = 0.35f;

    // A defend level's track across the top middle, in place of the bases' health: how far its waves have come, with
    // a flag at each huge wave that is raised as the wave comes.
    void BuildWaveTrack(WaveSettings waves)
    {
        if (waves.list == null || waves.list.Length == 0) return;
        _waveEnd = Mathf.Max(1f, waves.list[waves.list.Length - 1].at);

        var holder = new VisualElement { pickingMode = PickingMode.Ignore };
        holder.style.position = Position.Absolute;
        holder.style.top = 30; holder.style.left = 0; holder.style.right = 0;
        holder.style.alignItems = Align.Center;
        _header.Add(holder);

        var track = new VisualElement { pickingMode = PickingMode.Ignore };
        track.style.width = WaveTrackWidth;
        track.style.height = 16;
        track.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
        track.style.borderTopWidth = track.style.borderBottomWidth = track.style.borderLeftWidth =
            track.style.borderRightWidth = 2;
        track.style.borderTopColor = track.style.borderBottomColor = track.style.borderLeftColor =
            track.style.borderRightColor = Color.white;
        holder.Add(track);

        _waveFill = new VisualElement { pickingMode = PickingMode.Ignore };
        _waveFill.style.position = Position.Absolute;
        _waveFill.style.left = 0; _waveFill.style.top = 0; _waveFill.style.bottom = 0;
        _waveFill.style.width = 0;
        _waveFill.style.backgroundColor = BattleColors.EnemyStructure;
        track.Add(_waveFill);

        foreach (var w in waves.list)
        {
            if (!w.big) continue;
            var flag = new WaveFlag { at = w.at, body = Flag() };
            flag.body.style.left = Length.Percent(100f * w.at / _waveEnd);
            track.Add(flag.body);
            _flags.Add(flag);
        }
    }

    // A pole standing on the track with a red cloth at its top.
    static VisualElement Flag()
    {
        var flag = new VisualElement { pickingMode = PickingMode.Ignore };
        flag.style.position = Position.Absolute;
        flag.style.bottom = 2;
        flag.style.width = 16; flag.style.height = 30;
        flag.style.translate = new Translate(-1, 0);
        var pole = new VisualElement { pickingMode = PickingMode.Ignore };
        pole.style.position = Position.Absolute;
        pole.style.left = 0; pole.style.bottom = 0;
        pole.style.width = 3; pole.style.height = 30;
        pole.style.backgroundColor = new Color(0.35f, 0.24f, 0.12f);
        flag.Add(pole);
        var cloth = new VisualElement { pickingMode = PickingMode.Ignore };
        cloth.style.position = Position.Absolute;
        cloth.style.left = 3; cloth.style.top = 0;
        cloth.style.width = 14; cloth.style.height = 10;
        cloth.style.backgroundColor = new Color(0.85f, 0.15f, 0.15f);
        cloth.style.borderTopRightRadius = cloth.style.borderBottomRightRadius = 3;
        flag.Add(cloth);
        return flag;
    }

    void ShowWaveTrack(EnemyWaves waves)
    {
        if (_waveFill == null) return;
        _waveFill.style.width = Length.Percent(100f * Mathf.Clamp01(waves.Clock / _waveEnd));
        foreach (var flag in _flags)
        {
            if (waves.Clock < flag.at || flag.raised >= 1f) continue;
            flag.raised = Mathf.Min(1f, flag.raised + Time.deltaTime / FlagRaiseTime);
            float k = 1f - (1f - flag.raised) * (1f - flag.raised);
            flag.body.style.translate = new Translate(-1, -FlagRaise * k);
        }
    }

    static void SideName(VisualElement parent, string text)
    {
        var l = AddLabel(parent, 16);
        l.text = text;
        l.style.marginLeft = l.style.marginRight = 8;
    }

    // The fill hangs from the bar's outer end (anchorLeft for the left-hand bar) and drains toward the middle.
    static BaseBar MakeBaseBar(VisualElement parent, Color color, bool anchorLeft)
    {
        var frame = new VisualElement { pickingMode = PickingMode.Ignore };
        frame.style.width = BaseBarWidth;
        frame.style.height = 18;
        frame.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
        frame.style.borderTopWidth = frame.style.borderBottomWidth = frame.style.borderLeftWidth =
            frame.style.borderRightWidth = 2;
        frame.style.borderTopColor = frame.style.borderBottomColor = frame.style.borderLeftColor =
            frame.style.borderRightColor = Color.white;
        parent.Add(frame);

        var bar = new BaseBar();
        foreach (var part in new[] { bar.lag = new VisualElement(), bar.fill = new VisualElement() })
        {
            part.pickingMode = PickingMode.Ignore;
            part.style.position = Position.Absolute;
            part.style.top = 0; part.style.bottom = 0;
            if (anchorLeft) part.style.left = 0; else part.style.right = 0;
            part.style.width = Length.Percent(100);
            frame.Add(part);
        }
        bar.lag.style.backgroundColor = new Color(1f, 0.95f, 0.8f);
        bar.fill.style.backgroundColor = color;
        return bar;
    }

    static void ShowBase(BaseBar bar, BattleStructure s)
    {
        float k = s == null || s.Health == null || s.Health.MaxHp <= 0f ? 0f : Mathf.Clamp01(s.Health.Hp / s.Health.MaxHp);
        bar.shown = k >= bar.shown ? k : Mathf.Max(k, bar.shown - BaseBarLag * Time.deltaTime);
        bar.fill.style.width = Length.Percent(100f * k);
        bar.lag.style.width = Length.Percent(100f * bar.shown);
    }

    void BuildHand()
    {
        var bar = new VisualElement { pickingMode = PickingMode.Ignore };
        bar.style.position = Position.Absolute;
        bar.style.bottom = 12; bar.style.left = 0; bar.style.right = 0;
        bar.style.alignItems = Align.Center;
        _root.Add(bar);

        _gold = new Label();
        _gold.style.minWidth = 220;
        _gold.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
        _gold.style.marginBottom = 6;
        _gold.style.paddingLeft = _gold.style.paddingRight = 10;
        _gold.style.unityTextAlign = TextAnchor.MiddleCenter;
        _gold.style.fontSize = 16;
        _gold.style.color = BattleColors.Of(ResourceKind.Gold);
        bar.Add(_gold);

        // A big deck wraps onto a second row of eight.
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.flexWrap = Wrap.Wrap;
        row.style.justifyContent = Justify.Center;
        row.style.maxWidth = 8 * (CardFace.Width * HandZoom + 8);
        bar.Add(row);

        var barSlots = _match.Hand.BarSlots;
        for (int i = 0; i < barSlots.Count && i < _cards.Length; i++)
        {
            var card = BattleCard(_match.Hand.Get(barSlots[i]), out _cooldowns[i]);
            WireDrag(card, barSlots[i]);
            row.Add(card);
            _cards[i] = card;
        }
    }

    VisualElement SharedFace(CardDef card)
    {
        var face = CardFace.Card(card, _match.Collection, HandZoom);
        return face;
    }

    VisualElement BattleCard(CardDef card, out CooldownPie cooldown)
    {
        var face = SharedFace(card);
        face.style.marginLeft = face.style.marginRight = 4;
        face.style.marginTop = 12;
        var overlay = new VisualElement { pickingMode = PickingMode.Ignore };
        overlay.StretchToParentSize();
        overlay.style.overflow = Overflow.Hidden;
        cooldown = new CooldownPie();
        overlay.Add(cooldown);
        face.Add(overlay);
        var selection = new VisualElement { pickingMode = PickingMode.Ignore };
        selection.AddToClassList("battle-card-selection");
        face.Add(selection);
        return face;
    }

    // Tap a card to pick it, then tap the ground; or drag it straight onto the ground.
    void WireDrag(VisualElement card, int slot)
    {
        card.RegisterCallback<PointerDownEvent>(e =>
        {
            if (_match.State != MatchState.Playing || _match.DialogueActive) return;
            _pressSlot = slot;
            _pressAt = e.position;
            _dragging = false;
            card.CapturePointer(e.pointerId);
        });
        card.RegisterCallback<PointerMoveEvent>(e =>
        {
            if (_pressSlot != slot || !card.HasPointerCapture(e.pointerId)) return;
            if (!_dragging && ((Vector2)(e.position - _pressAt)).sqrMagnitude > DragThreshold * DragThreshold)
                _dragging = _match.BeginDrag(slot);
            if (_dragging) MoveGhost(e.position);
        });
        card.RegisterCallback<PointerUpEvent>(e =>
        {
            if (_pressSlot != slot) return;
            card.ReleasePointer(e.pointerId);
            if (_dragging) _match.EndDrag();
            else _match.Select(slot);
            ResetDrag();
        });
        card.RegisterCallback<PointerCaptureOutEvent>(_ =>
        {
            if (_pressSlot != slot || !_dragging) return;
            _match.EndDrag();
            ResetDrag();
        });
    }

    void ResetDrag()
    {
        _pressSlot = -1;
        _dragging = false;
        _ghost.style.display = DisplayStyle.None;
    }

    // The card follows the finger while it is over the HUD; over the field the ground preview takes over.
    void MoveGhost(Vector3 panelPos)
    {
        var card = _match.Hand.Get(_match.Selected);
        var pointer = UnityEngine.InputSystem.Pointer.current;
        bool overField = pointer != null && !OverUi(pointer.position.ReadValue());
        _ghost.style.display = card != null && !overField ? DisplayStyle.Flex : DisplayStyle.None;
        if (card == null) return;
        if (_ghostCard != card)
        {
            _ghostCard = card;
            _ghost.Clear();
            var face = SharedFace(card);
            face.pickingMode = PickingMode.Ignore;
            _ghost.Add(face);
        }
        _ghost.style.left = panelPos.x - CardFace.Width * HandZoom * 0.5f;
        _ghost.style.top = panelPos.y - CardFace.Height * HandZoom * 0.5f;
    }

    void BuildPlacementBanner()
    {
        _banner = Panel(_root, Position.Absolute);
        _banner.style.top = 8;
        _banner.style.left = Length.Percent(50);
        _banner.style.translate = new Translate(Length.Percent(-50), 0);
        _banner.style.flexDirection = FlexDirection.Row;
        _banner.style.alignItems = Align.Center;
        _bannerText = AddLabel(_banner, 16);
        _bannerText.AddToClassList("body-text");
        _bannerText.style.marginRight = 12;
        AddButton(_banner, "Cancel", () => _match.Select(-1));
        _banner.style.display = DisplayStyle.None;

        _ghost = new VisualElement();
        _ghost.pickingMode = PickingMode.Ignore;
        _ghost.style.position = Position.Absolute;
        _ghost.style.opacity = 0.85f;
        _ghost.style.display = DisplayStyle.None;
        _root.Add(_ghost);
    }

    void BuildDebug()
    {
        var strip = Panel(_root, Position.Absolute);
        strip.style.top = 8; strip.style.right = 8;
        AddLabel(strip, 12).text = "DEBUG";
        AddButton(strip, "+50 gold", () => _match.DebugAddGold(50f));
        foreach (Barracks.Kind kind in System.Enum.GetValues(typeof(Barracks.Kind)))
        {
            var k = kind;
            AddButton(strip, $"Enemy {k.ToString().ToLower()}", () => _match.DebugSpawn(k));
        }
        AddButton(strip, "Win", () => _match.DebugEnd(true));
        AddButton(strip, "Lose", () => _match.DebugEnd(false));
        AddButton(strip, "Restart", _match.Restart);
    }

    // Big in the middle before the fight: Ready while it waits, then Go! for a moment once it is on.
    const float StartShown = CardBattleMatch.GoShown;
    Label _countdown;

    void BuildCountdown()
    {
        _countdown = new Label { pickingMode = PickingMode.Ignore };
        _countdown.style.position = Position.Absolute;
        _countdown.style.left = _countdown.style.right = 0;
        _countdown.style.top = Length.Percent(35);
        _countdown.style.unityTextAlign = TextAnchor.MiddleCenter;
        _countdown.style.fontSize = 110;
        _countdown.style.color = Color.white;
        _countdown.style.unityTextOutlineWidth = 4f;
        _countdown.style.unityTextOutlineColor = new Color(0.1f, 0.12f, 0.2f);
        _root.Add(_countdown);
    }

    float _startedAt = -1f, _readyAt = -1f;

    void ShowCountdown()
    {
        if (_countdown == null) return;
        if (_match.State == MatchState.Starting)
        {
            if (_readyAt < 0f)
            {
                _readyAt = Time.unscaledTime;
                _countdown.text = L.Text("battle.ready");
            }
            _countdown.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.4f, 1f, Mathf.Clamp01((Time.unscaledTime - _readyAt) * 4f)));
            _countdown.style.display = DisplayStyle.Flex;
            _startedAt = -1f;
            return;
        }
        if (!_match.Intro && _match.State == MatchState.Playing && _startedAt < 0f)
        {
            _startedAt = Time.unscaledTime;
            _countdown.text = L.Text("battle.go");
        }
        // The tutorial match starts with no Ready or Go.
        bool start = !_match.Intro && _match.State == MatchState.Playing && Time.unscaledTime - _startedAt < StartShown;
        float since = Time.unscaledTime - _startedAt;
        _countdown.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(since * 5f)));
        _countdown.style.display = start ? DisplayStyle.Flex : DisplayStyle.None;
    }

    void BuildEndScreen()
    {
        _endScreen = new VisualElement();
        _endScreen.style.position = Position.Absolute;
        _endScreen.style.left = 0; _endScreen.style.right = 0; _endScreen.style.top = 0; _endScreen.style.bottom = 0;
        _endScreen.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
        _endScreen.style.alignItems = Align.Center;
        _endScreen.style.justifyContent = Justify.Center;
        _endScreen.style.display = DisplayStyle.None;
        _result = AddLabel(_endScreen, 48);
        _endStars = new StarRow(40f);
        _endStars.style.marginBottom = 8;
        _endScreen.Add(_endStars);
        _rewards = AddLabel(_endScreen, 18);
        _rewards.AddToClassList("body-text");
        _rewards.style.whiteSpace = WhiteSpace.Normal;
        _rewards.style.unityTextAlign = TextAnchor.MiddleCenter;
        _rewards.style.marginBottom = 12;
        AddButton(_endScreen, "Home", _match.Restart);
        _root.Add(_endScreen);
    }

    void Update()
    {
        if (_match == null || _screen == null) return;
        if (!_battleBuilt)
        {
            if (_match.Hand == null) return;
            BuildBattle();
        }
        if (!_hudShown)
        {
            if (_match.Intro || _match.State == MatchState.Preparing) return;
            RevealHud(destroyCancellationToken).Forget();
        }
        var eco = _match.Economy;

        var world = _match.World;
        _gold.text = $"Gold {Mathf.FloorToInt(eco.Gold)}    +{(world != null ? world.GoldRate : 0f):0.#}/s";
        UpdateGoldPops(world);
        ShowCountdown();
        _bases.text = world == null ? "Loading…"
            : !world.Waves.Started ? "Get ready"
            : world.Waves.Over ? "Last wave sent"
            : $"{(world.Waves.NextIsBig ? "BIG wave" : "Wave")} {world.Waves.Next} in {world.Waves.TimeToNext:0}s";
        if (world != null)
        {
            ShowWaveTrack(world.Waves);
            if (_playerBar != null) ShowBase(_playerBar, world.PlayerBase);
            if (_enemyBar != null) ShowBase(_enemyBar, world.EnemyBase);
        }

        var bar = _match.Hand.BarSlots;
        for (int b = 0; b < bar.Count && b < _cards.Length; b++)
        {
            int i = bar[b];
            var card = _match.Hand.Get(i);
            var button = _cards[b];
            _cooldowns[b].Fraction = _match.Hand.CooldownFraction(i);
            bool playable = card != null && _match.Hand.Ready(i) && eco.CanAfford(_match.CostOf(card));
            button.style.opacity = playable ? 1f : 0.45f;
            button.EnableInClassList("battle-card-selected", i == _match.Selected);
        }
        var picked = _match.Hand.Get(_match.Selected);
        _banner.style.display = picked != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (picked != null)
            _bannerText.text = picked.kind == CardKind.Troop ? $"Place {picked.displayName} outside the red area"
                : picked.kind == CardKind.Tower ? $"Place {picked.displayName} on a pedestal or the brick"
                : picked.kind == CardKind.Artillery ? $"Drop {picked.displayName} anywhere on the field"
                : picked.kind == CardKind.Fishing ? $"Put {picked.displayName} in a free fishing spot on the ship"
                : picked.kind == CardKind.Shooter || picked.kind == CardKind.Barrier
                    ? $"Place {picked.displayName} on the road or your half of a bridge"
                : $"Place {picked.displayName} on the brick";

        UpdatePedestalPanel();
        UpdateStructureTags(world);
        UpdateCatchCountdown(world);

        bool over = _match.State == MatchState.Won || _match.State == MatchState.Lost;
        _endScreen.style.display = over ? DisplayStyle.Flex : DisplayStyle.None;
        if (over)
        {
            bool won = _match.State == MatchState.Won;
            _result.text = won ? "Victory" : "Defeat";
            _endStars.Show(_match.StarsWon);
            _endStars.style.display = won && !_match.Training ? DisplayStyle.Flex : DisplayStyle.None;
            var text = new System.Text.StringBuilder();
            if (_match.UnlockedNext) text.Append($"Level {_match.LevelIndex + 2} unlocked!\n");
            if (_match.GrantedCard != null)
                text.Append($"New card: {NameOf(_match.GrantedCard)}! (added to your deck)\n");
            foreach (var (prize, card) in _match.FirstWinPrizes) text.Append($"+ {PrizeText.Full(prize, _config, card)}\n");
            if (_match.GrantedChest != null) text.Append($"+1 {_match.GrantedChest.displayName}! (open it on the home screen)\n");
            if (_match.PlayerLevelsGained > 0) text.Append($"Player level {_match.Collection.PlayerLevel}!\n");
            foreach (var (prize, card) in _match.LevelRewards) text.Append($"+ {PrizeText.Full(prize, _config, card)}\n");
            if (_match.XpWon > 0) text.Append($"+{_match.XpWon} XP\n");
            if (_match.GemsWon > 0) text.Append($"+{_match.GemsWon} Gems\n");
            foreach (var id in _match.ItemsWon) text.Append($"+1 {_match.Collection.Item(id)?.displayName ?? id}\n");
            if (_match.DogCoinsWon > 0) text.Append($"+{_match.DogCoinsWon} Dog Coin");
            if (!won && !_match.Training) text.Append($"\n\nTip: {DefeatTip.For(_match.Collection, _config)}");
            _rewards.text = text.ToString();
        }
    }


    const float PanelLift = 24f;   // a world panel sits this far above the point it is opened on

    // Over a tapped pedestal: the tower cards brought to the match, to build or upgrade there.
    VisualElement _pedestalPanel;
    readonly System.Collections.Generic.List<(int slot, VisualElement face, CooldownPie cooldown)> _pedestalCards =
        new System.Collections.Generic.List<(int, VisualElement, CooldownPie)>();

    void BuildPedestalPanel()
    {
        _pedestalPanel = Panel(_root, Position.Absolute);
        _pedestalPanel.style.flexDirection = FlexDirection.Row;
        _pedestalPanel.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
        for (int i = 0; i < _match.Hand.Size; i++)
        {
            var card = _match.Hand.Get(i);
            if (card == null || card.kind != CardKind.Tower) continue;
            int slot = i;
            var face = BattleCard(card, out var cooldown);
            face.RegisterCallback<ClickEvent>(_ => _match.PlayOnPedestal(slot));
            _pedestalPanel.Add(face);
            _pedestalCards.Add((slot, face, cooldown));
        }
        _pedestalPanel.style.display = DisplayStyle.None;
    }

    void UpdatePedestalPanel()
    {
        bool shown = _match.PickedPedestal >= 0 && _pedestalCards.Count > 0 && _view != null
                     && _view.WorldToViewportPoint(_match.PickedPedestalAt).z > 0f;
        _pedestalPanel.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        if (!shown) return;

        Vector2 at = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, _match.PickedPedestalAt, _view);
        _pedestalPanel.style.left = at.x;
        _pedestalPanel.style.top = at.y - PanelLift;
        foreach (var (slot, face, cooldown) in _pedestalCards)
        {
            cooldown.Fraction = _match.Hand.CooldownFraction(slot);
            face.style.opacity = _match.CanPlayOnPedestal(slot) ? 1f : 0.45f;
        }
    }

    // Every sum of gold made, by a mine or a chest, counts at once and pops up where it was made as a
    // "+N" that hops up and fades out on the spot.
    const float PopTime = 0.9f, PopRise = 40f;
    BattleWorld _listening;
    readonly System.Collections.Generic.List<(Label pop, Vector3 at, float t)> _pops =
        new System.Collections.Generic.List<(Label, Vector3, float)>();

    void UpdateGoldPops(BattleWorld world)
    {
        if (world != _listening)
        {
            if (_listening != null) _listening.GoldMade -= PopGold;
            _listening = world;
            if (world != null) world.GoldMade += PopGold;
        }

        for (int i = _pops.Count - 1; i >= 0; i--)
        {
            var (pop, at, t) = _pops[i];
            t += Time.deltaTime / PopTime;
            if (t >= 1f || _view == null || _view.WorldToViewportPoint(at).z <= 0f)
            {
                pop.RemoveFromHierarchy();
                _pops.RemoveAt(i);
                continue;
            }
            Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, at, _view);
            float hop = Mathf.Sin(Mathf.Min(t / 0.4f, 1f) * Mathf.PI * 0.5f) * PopRise;   // up fast, then hang
            pop.style.left = p.x;
            pop.style.top = p.y - hop;
            pop.style.opacity = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            _pops[i] = (pop, at, t);
        }
    }

    void PopGold(Vector3 at, int amount)
    {
        _match.Economy.Add(ResourceKind.Gold, amount);
        if (_view == null) _view = Camera.main;
        if (_view == null) return;
        var pop = new Label($"+{amount}") { pickingMode = PickingMode.Ignore };
        pop.style.position = Position.Absolute;
        pop.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
        pop.style.color = BattleColors.Of(ResourceKind.Gold);
        pop.style.fontSize = 22;
        pop.style.unityTextOutlineColor = new Color(0.25f, 0.18f, 0f);
        pop.style.unityTextOutlineWidth = 1f;
        _root.Add(pop);
        _pops.Add((pop, at, 0f));
    }

    bool OverUi(Vector2 screen)
    {
        var panel = _root?.panel;
        if (panel == null) return false;
        var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
        return panel.Pick(p) != null;
    }

    static VisualElement Panel(VisualElement parent, Position position)
    {
        var p = new VisualElement();
        p.style.position = position;
        p.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
        p.style.paddingLeft = p.style.paddingRight = 8;
        p.style.paddingTop = p.style.paddingBottom = 6;
        parent.Add(p);
        return p;
    }

    // The name over every structure, and for a barracks how close the next troop is.
    void UpdateStructureTags(BattleWorld world)
    {
        if (world == null || _view == null) return;
        // Loot goes unnamed: it reads as what it is.
        foreach (var s in world.Structures)
            if (s != null && !s.Loot && !_tags.ContainsKey(s)) _tags.Add(s, MakeTag(s));

        _gone.Clear();
        foreach (var pair in _tags)
        {
            var s = pair.Key;
            var tag = pair.Value;
            if (s == null) { tag.box.RemoveFromHierarchy(); _gone.Add(s); continue; }

            Vector3 top = s.transform.position + Vector3.up * (s.Height + TagLift);
            bool visible = _view.WorldToViewportPoint(top).z > 0f;
            tag.box.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) continue;

            Vector2 at = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, top, _view);
            tag.box.style.left = at.x;
            tag.box.style.top = at.y;
            if (tag.barracks != null)
            {
                tag.fill.style.width = Length.Percent(100f * tag.barracks.Progress);
                tag.fill.style.backgroundColor = new Color(1f, 0.75f, 0.2f);
            }
        }
        foreach (var s in _gone) _tags.Remove(s);
    }

    // Over each fishing dog's head on the ship: the time to his next catch, a bar that runs down to empty as the catch
    // comes, in the camp timer's look. One bar to each fisher, made as more fishers come.
    readonly System.Collections.Generic.List<(VisualElement bar, VisualElement fill)> _catchBars =
        new System.Collections.Generic.List<(VisualElement, VisualElement)>();

    void UpdateCatchCountdown(BattleWorld world)
    {
        if (_view == null) _view = Camera.main;   // set lazily elsewhere only on the first gold pop
        var ship = world != null ? world.Ship : null;
        int shown = 0;
        // Only once the match is on (after the Go): before it a fisher sits there but nothing counts down.
        if (ship != null && world.Playing && _view != null)
            foreach (var fisher in world.Fishers)
            {
                if (fisher == null) continue;
                // The passive card's fisher, should one be on the ship, sits in the first slot (DogShip.WatchFisher).
                Vector3? top = ship.FisherTopAt(Mathf.Max(0, fisher.Slot));
                if (!top.HasValue || _view.WorldToViewportPoint(top.Value).z <= 0f) continue;
                if (shown == _catchBars.Count) _catchBars.Add(CatchBar());
                var (bar, fill) = _catchBars[shown++];
                bar.style.display = DisplayStyle.Flex;
                Vector2 at = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, top.Value, _view);
                bar.style.left = at.x;
                bar.style.top = at.y;
                fill.style.width = Length.Percent(100f * (1f - fisher.Progress));
            }
        for (int i = shown; i < _catchBars.Count; i++) _catchBars[i].bar.style.display = DisplayStyle.None;
    }

    (VisualElement bar, VisualElement fill) CatchBar()
    {
        var bar = new VisualElement { pickingMode = PickingMode.Ignore };
        bar.style.position = Position.Absolute;
        bar.style.width = TagBarWidth;
        bar.style.height = 5;
        bar.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
        bar.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
        var fill = new VisualElement { pickingMode = PickingMode.Ignore };
        fill.style.height = Length.Percent(100);
        fill.style.backgroundColor = new Color(1f, 0.75f, 0.2f);
        bar.Add(fill);
        _root.Insert(0, bar);
        return (bar, fill);
    }

    StructureTag MakeTag(BattleStructure s)
    {
        // A camp's timer is shown over it; the enemy base's waves are not (the wave line up top tells of them).
        var barracks = s.GetComponent<Barracks>();
        var tag = new StructureTag { barracks = barracks != null && !barracks.OnWaves ? barracks : null };
        tag.box = new VisualElement { pickingMode = PickingMode.Ignore };
        tag.box.style.position = Position.Absolute;
        tag.box.style.alignItems = Align.Center;
        tag.box.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));

        tag.text = new Label(s.Caption) { pickingMode = PickingMode.Ignore };
        if (string.IsNullOrEmpty(s.Caption)) tag.text.style.display = DisplayStyle.None;
        tag.text.style.color = Color.white;
        tag.text.style.fontSize = 12;
        tag.text.style.backgroundColor = new Color(0f, 0f, 0f, 0.45f);
        tag.text.style.paddingLeft = tag.text.style.paddingRight = 5;
        tag.box.Add(tag.text);

        if (tag.barracks != null)
        {
            var back = new VisualElement { pickingMode = PickingMode.Ignore };
            back.style.width = TagBarWidth;
            back.style.height = 5;
            back.style.marginTop = 2;
            back.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
            tag.fill = new VisualElement { pickingMode = PickingMode.Ignore };
            tag.fill.style.height = Length.Percent(100);
            back.Add(tag.fill);
            tag.box.Add(back);
        }
        _root.Insert(0, tag.box);
        return tag;
    }

    // The hand bar's face of a card, by id.
    VisualElement FaceOf(string id)
    {
        var bar = _match.Hand.BarSlots;
        for (int b = 0; b < bar.Count && b < _cards.Length; b++)
            if (_match.Hand.Get(bar[b])?.id == id) return _cards[b];
        return null;
    }

    string NameOf(string id)
    {
        foreach (var c in _config.deck) if (c != null && c.id == id) return c.displayName;
        return id;
    }

    static Label AddLabel(VisualElement parent, int size)
    {
        var l = new Label { pickingMode = PickingMode.Ignore };
        l.style.fontSize = size;
        l.style.color = Color.white;
        parent.Add(l);
        return l;
    }

    static void AddButton(VisualElement parent, string text, System.Action onClick)
    {
        var b = new Button(onClick) { text = text };
        parent.Add(b);
    }
}
