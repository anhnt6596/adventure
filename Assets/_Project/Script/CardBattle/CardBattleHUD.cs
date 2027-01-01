using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Core.UI;
using VContainer;

[RequireComponent(typeof(UIDocument))]
public partial class CardBattleHUD : MonoBehaviour
{
    CardBattleMatch _match;
    BattleCamera _camera;

    const float DragThreshold = 12f;   // panel pixels a press must travel before it counts as a drag

    VisualElement _screen, _root, _header;
    bool _hudShown;
    const float RowZoom = 144f / CardFace.Width, HeldZoom = 161f / CardFace.Width;   // a card in the row, and one carried
    VisualElement _skill;   // the admiral's, among the cards
    Button _fight;          // both sides charge
    bool _handAway;
    // One to each of the hand's bar slots.
    VisualElement[] _cards = new VisualElement[0];
    CooldownPie[] _cooldowns = new CooldownPie[0];
    ScrollView _row;             // the troops still to be put out, standing up out of the foot of the screen
    DragScrollManipulator _swipe;
    Label _gold;
    VisualElement _dock, _shade; // what the row and the purse are in, and the shade it stands on
    VisualElement _round;        // which round it is, let down from the top edge while drawing up
    Label _roundText;
    VisualElement[] _roundBars = new VisualElement[0];
    VisualElement _food, _meat;  // the purse, and its icon, where meat made on the field flies to
    VisualElement _ghost;
    CardDef _ghostCard;
    VisualElement _safe, _pauseCover;
    Button _speed;
    bool _fast;
    Label[] _seconds = new Label[0];
    VisualElement _waveFill;
    float _waveEnd;
    readonly System.Collections.Generic.List<WaveFlag> _flags = new System.Collections.Generic.List<WaveFlag>();

    class WaveFlag
    {
        public VisualElement body;
        public float at, raised;
    }
    VisualElement _endScreen;

    const float TagLift = 0.3f;     // just above the top of the structure, over its health bar
    const float TagBarWidth = 64f;
    const float BaseBarWidth = 394f;
    const float BaseBarLag = 0.6f;     // the pale chunk a hit leaves behind drains away at this share a second

    // One side's base health at the top of the screen: the fill drains toward the middle, a pale chunk trailing it.
    class BaseBar
    {
        public VisualElement fill, lag;
        public Label hp;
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
    Camera _view => _match.View;

    int _pressSlot = -1;
    Vector3 _pressAt;
    bool _dragging;
    int _rowPointer = -1;   // the pointer down on the row; -1 for none
    bool _rowMoves;         // it has begun to move the row

    SettingsService _settings;

    [Inject]
    public void Construct(CardBattleMatch match, CardBattleConfig config, IUISystem ui, BattleCamera camera,
        SettingsService settings)
    {
        _settings = settings;
        _match = match;
        _config = config;
        _ui = ui;
        _camera = camera;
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
        _pages = new Pages(_ui, cards, _config);
#if UNITY_EDITOR
        if (StartAtStage()) return;
#endif
        if (_replayLevel is int level)
        {
            _replayLevel = null;
            if (level >= 0 && level < _config.levels.Length && cards.CanAffordLevel(level)) _match.Begin(level);
            if (_match.Hand != null) return;
        }
        if (_replayHunt is int ring)
        {
            _replayHunt = null;
            _match.BeginHunt(ring);
            if (_match.Hand != null) return;
            HomeView.RequestHuntsOnReturn();   // no run left today
        }
        if (!cards.TutorialDone(IntroScript.Id) && cards.LevelsWon == 0)
            StartIntro().Forget();
        else ShowHome();
    }

    void ShowHome() => _ui.Show<HomeView>()?.Bind(_match.Collection, _config, _ui, _pages, _match.Begin, _match.BeginHunt);

    Pages _pages;   // the header and the shared pages, over the lobby and then over the battle

    async UniTask StartIntro(bool replay = false)
    {
        var cards = _match.Collection;
        var token = destroyCancellationToken;
        if (!replay && cards.TutorialDone(OpeningSequence.Id) && cards.Admiral != null)
        {
            _match.BeginIntro();
            return;
        }
        await OpeningSequence.Run(_screen, _camera, cards, _settings, _config.intro, token);
        token.ThrowIfCancellationRequested();
        var curtain = new VisualElement();
        curtain.StretchToParentSize();
        curtain.style.backgroundColor = Color.black;
        _screen.Add(curtain);
        try
        {
            _match.BeginIntro();
            await UniTask.WaitUntil(() => _match.World != null, cancellationToken: token);
            await Kit.Fade(curtain, 1f, 0f, 0.45f, token);
        }
        finally
        {
            curtain.RemoveFromHierarchy();
        }
    }

    public CardBattleMatch Match => _match;   // for the editor's cheat windows
    public CardBattleConfig Config => _config;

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
        _root.styleSheets.Add(Kit.Style("BattleCards"));
        _root.AddToClassList("kit");
        _root.style.display = DisplayStyle.None;
        _screen.Insert(0, _root);
        _pages.Base(_root, null);
        _root.styleSheets.Add(Kit.Style("CombatHUD"));
        _safe = new VisualElement { pickingMode = PickingMode.Ignore };
        _root.Add(_safe);
        _header = new VisualElement { pickingMode = PickingMode.Ignore };
        _header.StretchToParentSize();
        _header.AddToClassList("hud-top");
        _safe.Add(_header);
        BuildTop();
        BuildHand();
        BuildGhost();
        BuildCountdown();
        BuildPause();
        _match.IsOverUi = OverUi;
        var level = new LevelContext(_match, _match.LevelIndex,
            !_match.Intro && _match.Collection.Won(_match.LevelIndex), FaceOf, _screen, RevealHud, RevealSkill, _fight);
        LevelScripts.Run(_match.Level.script, level, destroyCancellationToken).Forget();
        if (!_match.Intro) StoryTalk.Run(level, destroyCancellationToken).Forget();   // before the lessons: they wait for it
        if (!_match.Intro && !_match.Formation) HutLesson.Run(level, destroyCancellationToken).Forget();
        if (!_match.Intro && _match.Formation) FormationGuide.AddNew(level, destroyCancellationToken).Forget();
        if (_match.Rounds > 1) RoundBreak.Run(level, destroyCancellationToken).Forget();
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
            _header.style.opacity = progress;
            _dock.style.translate = new Translate(0, HandDrop * (1f - progress));
            for (int index = 0; index < count; index++)
            {
                if (_cards[index] == _skill) continue;
                float lift = Mathf.SmoothStep(0f, 1f, (elapsed - index * stagger) / 0.3f);
                _cards[index].style.translate = new Translate(0, HandDrop * (1f - lift));
            }
            if (elapsed >= 0.3f + Mathf.Max(0, count - 1) * stagger) return;
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
    }

    const float HandDrop = 320f;   // how far down a card is off the screen
    async UniTask SlideHand(bool away, System.Threading.CancellationToken token)
    {
        _dock.style.display = DisplayStyle.Flex;
        for (float start = Time.unscaledTime, k = 0f; k < 1f;)
        {
            k = Mathf.Clamp01((Time.unscaledTime - start) / 0.3f);
            _dock.style.translate = new Translate(0, HandDrop * (away ? k * k : (1f - k) * (1f - k)));
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
        if (away) _dock.style.display = DisplayStyle.None;
    }

    // The admiral's skill comes in from off the right edge.
    const float SkillSlide = 340f, SkillSlideTime = 0.45f;
    async UniTask RevealSkill(System.Threading.CancellationToken token)
    {
        if (_skill == null || _match.SkillShown) return;
        _match.SkillShown = true;
        _skill.style.display = DisplayStyle.Flex;
        for (float start = Time.unscaledTime, k = 0f; k < 1f;)
        {
            k = Mathf.Clamp01((Time.unscaledTime - start) / SkillSlideTime);
            _skill.style.translate = new Translate(SkillSlide * Mathf.Pow(1f - k, 3f), 0);
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
    }

    // Keep world-space labels in panel coordinates. Only the controls use the safe, scaled canvas.
    Rect _lastSafe, _lastPanel;
    void FitControls()
    {
        Rect area = Screen.safeArea;
        if (_lastSafe == area && _lastPanel == _root.worldBound) return;
        _lastSafe = area;
        _lastPanel = _root.worldBound;
        var panel = _root.panel;
        var min = _root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(area.xMin, Screen.height - area.yMax)));
        var max = _root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(area.xMax, Screen.height - area.yMin)));
        float scale = Mathf.Min((max.x - min.x) / 1920f, (max.y - min.y) / 1080f);
        if (!(scale > 0f)) return;
        _safe.style.position = Position.Absolute;
        _safe.style.left = min.x;
        _safe.style.top = min.y;
        _safe.style.width = (max.x - min.x) / scale;
        _safe.style.height = (max.y - min.y) / scale;
        _safe.style.transformOrigin = new TransformOrigin(0, 0);
        _safe.style.scale = new Scale(new Vector3(scale, scale, 1));
        // The row and its shade come up from the screen's own edges, wherever the safe area ends.
        float left = min.x / scale, right = (_root.contentRect.width - max.x) / scale, foot = (_root.contentRect.height - max.y) / scale;
        _dock.style.left = _shade.style.left = -left;
        _shade.style.right = -right;
        _dock.style.bottom = -RowSunk - foot;
        _shade.style.bottom = -foot;
        _row.contentContainer.style.paddingLeft = RowStart + left;
    }

    bool CanControl => _match.TakesCards && !_match.DialogueActive
        && !_match.Paused && Time.timeScale > 0 && _pressSlot < 0;

    const float RowSunk = 8f, RowStart = 28f;   // how far the row's foot is past the edge, and where its first card stands

    // The pause popup: the settings, then leave or fight it over from the first round; its X plays on. Leaving asks once more.
    // The first battle can be neither left nor begun again.
    void BuildPause()
    {
        var body = new VisualElement();
        body.Add(Kit.Switch(L.Text("hud.skillCamera"), L.Text("hud.on"), L.Text("hud.off"),
            () => _settings.FollowSkills, on => _settings.FollowSkills = on, "icon--camera"));
        body.Add(Kit.Choice(L.Text("hud.graphics"), L.Text("hud.high"), L.Text("hud.low"),
            () => _settings.HighGraphics, on => _settings.HighGraphics = on, "icon--graphics"));
        if (!_match.Intro)
        {
            var actions = Part(body, "kit-popup__actions");
            actions.Add(Kit.Button(L.Text("hud.leave"), Kit.Role.Blue, Kit.Size.HalfAction, AskToLeave));
            actions.Add(Kit.Button(L.Text("hud.restart"), Kit.Role.Green, Kit.Size.HalfAction, () => Leave(Destination.Replay)));
        }
        _pauseCover = Kit.Popup(Where(), body, () => SetPaused(false));
        _pauseCover.AddToClassList("pause-popup");
        _pauseCover.style.display = DisplayStyle.None;
        _root.Add(_pauseCover);
    }

    // The chapter and the stage being fought; the first battle is in none.
    string Where()
    {
        int level = _match.LevelIndex, chapter = _match.Intro ? -1 : _config.ChapterOf(level);
        if (_match.Hunt != null) return $"{L.Text("hunt.title")} · {L.Text("chapter." + _config.chapters[_match.Hunt.Chapter(_config)].id)}";
        return chapter < 0 ? L.Text("hud.paused") : $"{L.Text("chapter." + _config.chapters[chapter].id)} · {L.Text("map.stage", 1 + _config.PlaceOf(level))}";
    }

    void AskToLeave()
    {
        var body = new VisualElement();
        string side = _match.Hunt != null ? "hunt" : "hud";   // a hunt spends a run, not energy
        Caption(body, L.Text(side + (_match.EnergySpent ? ".leaveSpent" : ".leaveNote")), "leave-note");
        var actions = Part(body, "kit-popup__actions");
        var ask = Kit.Popup(L.Text("hud.leaveTitle"), body);
        actions.Add(Kit.Button(L.Text("hud.leave"), Kit.Role.Blue, Kit.Size.HalfAction, () => Leave(Destination.Home)));
        actions.Add(Kit.Button(L.Text("hud.stay"), Kit.Role.Green, Kit.Size.HalfAction, ask.RemoveFromHierarchy));
        _root.Add(ask);
    }

    void SetPaused(bool paused)
    {
        if (paused && !CanControl) return;
        _match.Paused = paused;
        Time.timeScale = paused ? 0 : _fast ? 2 : 1;
        _pauseCover.style.display = paused ? DisplayStyle.Flex : DisplayStyle.None;
        if (paused)
        {
            _pauseCover.BringToFront();
            Kit.Zoom(_pauseCover.Q(className: "kit-popup"));
        }
    }

    void OnDestroy()
    {
        _pages?.Dispose();
        if (_listening != null) _listening.GoldMade -= PopGold;
        if (_fast || _match?.Paused == true) Time.timeScale = 1f;
    }

    void BuildTop()
    {
        var pause = Kit.FlatButton("", () => SetPaused(true));
        pause.AddToClassList("hud-pause");
        for (int i = 0; i < 2; i++)
        {
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.AddToClassList("pause-line");
            pause.Add(line);
        }
        _header.Add(pause);
        _speed = Kit.FlatButton("×1", () =>
        {
            if (!CanControl) return;
            _fast = !_fast;
            Time.timeScale = _fast ? 2 : 1;
            _speed.text = _fast ? "×2" : "×1";
            _speed.EnableInClassList("fast", _fast);
        });
        _speed.AddToClassList("hud-speed");
        _header.Add(_speed);
        if (_match.Rounds > 1) BuildRound(_match.Rounds);

        var level = _match.Level;
        if (level.mode == LevelMode.Defend)
        {
            BuildWaveTrack(level.waves);
            return;
        }

        if (_match.Intro || _match.Formation) return;   // the first match keeps the screen to what it teaches; no base to win or lose

        // A versus strip across the top middle: the player's base on the left, the enemy's on the right.
        var strip = new VisualElement { pickingMode = PickingMode.Ignore };
        strip.style.position = Position.Absolute;
        strip.style.top = 22; strip.style.left = 0; strip.style.right = 0;
        strip.style.flexDirection = FlexDirection.Row;
        strip.style.justifyContent = Justify.Center;
        strip.style.alignItems = Align.Center;
        _header.Add(strip);
        _playerBar = MakeBaseBar(strip, new Color32(81, 199, 67, 255), true);
        var vs = AddLabel(strip, 46);
        vs.text = "VS";
        vs.style.color = (Color)new Color32(255, 223, 103, 255);
        vs.AddToClassList("combat-number");
        vs.style.width = 88;
        _enemyBar = MakeBaseBar(strip, new Color32(237, 72, 55, 255), false);
    }

    // A small tab of dark glass on the top edge: the round, and a bar for each.
    void BuildRound(int rounds)
    {
        _round = Part(_header, "hud-round");
        var tab = Part(_round, "hud-round__tab");
        _roundText = Caption(tab, "", "hud-round__text");
        var bars = Part(tab, "hud-round__bars");
        _roundBars = Enumerable.Range(0, rounds).Select(_ => Part(bars, "hud-round__bar")).ToArray();
    }

    // Won ones solid gold, the one being fought blinking between empty and gold.
    static readonly Color Empty = new Color32(223, 232, 255, 64), Blink = new Color32(255, 213, 102, 217);
    const float BlinkTime = 0.8f;
    void ShowRound()
    {
        if (_round == null) return;
        _round.EnableInClassList("hud-round--away", _match.State != MatchState.Forming);
        _roundText.text = L.Text("hud.round", _match.Round + 1, _match.Rounds);
        for (int i = 0; i < _roundBars.Length; i++)
        {
            bool now = i == _match.Round;
            _roundBars[i].EnableInClassList("hud-round__bar--won", i < _match.Round);
            _roundBars[i].EnableInClassList("hud-round__bar--now", now);
            _roundBars[i].style.backgroundColor = now
                ? Color.Lerp(Empty, Blink, Mathf.SmoothStep(0f, 1f, Mathf.PingPong(Time.unscaledTime / BlinkTime, 1f)))
                : StyleKeyword.Null;
        }
    }

    const float WaveTrackWidth = 740f, FlagRaise = 12f, FlagRaiseTime = 0.35f;

    // A defend level's track across the top middle, in place of the bases' health: how far its waves have come, with
    // a flag at each huge wave that is raised as the wave comes.
    void BuildWaveTrack(WaveSettings waves)
    {
        if (waves.list == null || waves.list.Length == 0) return;
        _waveEnd = Mathf.Max(1f, waves.list[waves.list.Length - 1].at);

        var holder = new VisualElement { pickingMode = PickingMode.Ignore };
        holder.style.position = Position.Absolute;
        holder.style.top = 44; holder.style.left = 0; holder.style.right = 0;
        holder.style.alignItems = Align.Center;
        _header.Add(holder);

        var track = new VisualElement { pickingMode = PickingMode.Ignore };
        track.style.width = WaveTrackWidth;
        track.AddToClassList("combat-bar");
        track.style.height = 34;
        holder.Add(track);

        _waveFill = new VisualElement { pickingMode = PickingMode.Ignore };
        _waveFill.style.position = Position.Absolute;
        _waveFill.style.left = 0; _waveFill.style.top = 0; _waveFill.style.bottom = 0;
        _waveFill.style.width = 0;
        _waveFill.style.backgroundColor = (Color)new Color32(107, 218, 70, 255);
        _waveFill.AddToClassList("combat-fill");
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

    static VisualElement Flag()
    {
        var flag = new VisualElement { pickingMode = PickingMode.Ignore };
        flag.AddToClassList("wave-flag");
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

    // The fill hangs from the bar's outer end (anchorLeft for the left-hand bar) and drains toward the middle.
    static BaseBar MakeBaseBar(VisualElement parent, Color color, bool anchorLeft)
    {
        var frame = new VisualElement { pickingMode = PickingMode.Ignore };
        frame.style.width = BaseBarWidth;
        frame.AddToClassList("combat-bar");
        parent.Add(frame);

        var bar = new BaseBar();
        foreach (var part in new[] { bar.lag = new VisualElement(), bar.fill = new VisualElement() })
        {
            part.pickingMode = PickingMode.Ignore;
            part.style.position = Position.Absolute;
            part.style.top = 0; part.style.bottom = 0;
            if (anchorLeft) part.style.left = 0; else part.style.right = 0;
            part.style.width = Length.Percent(100);
            part.AddToClassList("combat-fill");
            frame.Add(part);
        }
        bar.lag.style.backgroundColor = new Color(1f, 0.95f, 0.8f);
        bar.fill.style.backgroundColor = color;
        var shine = new VisualElement { pickingMode = PickingMode.Ignore };
        shine.AddToClassList("combat-shine");
        bar.fill.Add(shine);
        bar.hp = AddLabel(frame, 32);
        bar.hp.AddToClassList("combat-number");
        bar.hp.StretchToParentSize();
        return bar;
    }

    static void ShowBase(BaseBar bar, BattleStructure s)
    {
        float k = s == null || s.Health == null || s.Health.MaxHp <= 0f ? 0f : Mathf.Clamp01(s.Health.Hp / s.Health.MaxHp);
        bar.hp.text = (k > 0 ? Mathf.CeilToInt(s.Health.Hp) : 0).ToString("N0").Replace(",", " ");
        bar.shown = k >= bar.shown ? k : Mathf.Max(k, bar.shown - BaseBarLag * Time.deltaTime);
        bar.fill.style.width = Length.Percent(100f * k);
        bar.lag.style.width = Length.Percent(100f * bar.shown);
    }

    void BuildHand()
    {
        _shade = Part(_safe, "hud-shade");
        _shade.style.backgroundImage = Kit.Rise;
        _dock = Part(_safe, "hud-dock");
        _food = Part(_dock, "hud-food");
        _meat = MeatIcon();
        _food.Add(_meat);
        _gold = AddLabel(_food, 54);
        _gold.AddToClassList("combat-number");
        _gold.AddToClassList("hud-food__count");
        if (_match.Formation)
        {
            _food.style.display = DisplayStyle.None;   // nothing is paid for in one
            _fight = Kit.FlatButton("", _match.Fight);
            _fight.AddToClassList("hud-fight");
            Part(_fight, "hud-fight__face");
            Caption(_fight, L.Text("lobby.battle"), "hud-fight__text");
            _safe.Add(_fight);
        }

        _row = new ScrollView(ScrollViewMode.Horizontal);
        _row.AddToClassList("hud-hand");
        _dock.Add(_row);
        WireRow();
        _swipe = Kit.Swipe(_row);   // after WireRow: which has the finger, a card or the row, is settled first
        FillHand();
        _match.Hand.Dealt += () => { ResetDrag(); FillHand(); };
    }

    void FillHand()
    {
        _row.Clear();
        _skill?.RemoveFromHierarchy();
        _skill = null;
        var slots = _match.Hand.BarSlots;
        _cards = new VisualElement[slots.Count];
        _cooldowns = new CooldownPie[slots.Count];
        _seconds = new Label[slots.Count];
        string commander = _match.Collection.Admiral;
        for (int i = 0; i < slots.Count; i++)
        {
            var def = _match.Hand.Get(slots[i]);
            bool skill = def.id == commander;
            var card = BattleCard(def, out _cooldowns[i], skill);
            if (skill)
            {
                _skill = card;
                if (!_match.SkillShown) card.style.display = DisplayStyle.None;   // until RevealSkill
                WireDrag(card, slots[i]);
                _safe.Add(card);
            }
            else _row.Add(card);
            _seconds[i] = AddLabel(_cooldowns[i].parent, 42);
            _seconds[i].AddToClassList("combat-number");
            _seconds[i].StretchToParentSize();
            _cards[i] = card;
        }
    }

    // A row too long for the screen fades out before the Fight button.
    const float FadeOver = 100f;
    float InSight(VisualElement card)
    {
        float width = _row.contentViewport.layout.width, middle = card.layout.center.x - _row.scrollOffset.x;
        return float.IsNaN(width) || float.IsNaN(middle) ? 1f : Mathf.Clamp01((width - middle) / FadeOver);
    }

    VisualElement BattleCard(CardDef card, out CooldownPie cooldown, bool skill)
    {
        var face = skill ? new VisualElement() : CardFace.Card(card, _match.Collection, RowZoom, priced: !_match.Formation);
        if (skill)
        {
            face.AddToClassList("hud-skill");
            face.Add(new Image { image = CardPortrait.For(card), scaleMode = ScaleMode.ScaleToFit,
                pickingMode = PickingMode.Ignore });
            Part(face, "hud-skill__rim");
            if (_match.CostOf(card) > 0)
            {
                var price = AddLabel(face, 32);
                price.AddToClassList("skill-cost");
                price.text = _match.CostOf(card).ToString();
            }
        }
        var overlay = new VisualElement { pickingMode = PickingMode.Ignore };
        overlay.StretchToParentSize();
        overlay.style.overflow = Overflow.Hidden;
        overlay.AddToClassList(skill ? "skill-mask" : "hand-mask");
        cooldown = new CooldownPie();
        overlay.Add(cooldown);
        face.Add(overlay);
        var selection = new VisualElement { pickingMode = PickingMode.Ignore };
        selection.AddToClassList("battle-card-selection");
        face.Add(selection);
        return face;
    }

    bool MayPress(int slot)
    {
        if (!_match.TakesCards || _match.DialogueActive || _match.Paused || _pressSlot >= 0) return false;
        bool forming = _match.State == MatchState.Forming;
        if (!Refused(_match.Hand.Get(slot)) || forming && _match.Moving) return true;   // a troop picked up goes back to the cards
        if (!forming) Toast.Show(_safe, L.Text("hud.poor"));
        return false;
    }

    // The slot of the card of the row at a place on the panel; -1 for none.
    int RowSlotAt(Vector2 at)
    {
        for (int b = 0; b < _cards.Length; b++)
            if (_cards[b] != _skill && _cards[b].resolvedStyle.display != DisplayStyle.None && _cards[b].worldBound.Contains(at)) return _match.Hand.BarSlots[b];
        return -1;
    }

    // A finger on the row either takes a troop or moves the row, and which is known once it has moved. Setting off upward, within
    // LiftAngle of straight up, it takes the card it came down on and the row stays put; any other way it moves the row,
    // until it goes out over the row's top: then it takes along the card it was last on. Let go on the same card, the row where it was, it is a tap.
    const float LiftAngle = 60f;
    void WireRow()
    {
        _row.RegisterCallback<PointerDownEvent>(e =>
        {
            if (_rowPointer >= 0 || !_match.TakesCards || _match.DialogueActive || _match.Paused || _pressSlot >= 0) return;
            _rowPointer = e.pointerId;
            _pressAt = e.position;
            _rowMoves = _dragging = false;
            int slot = RowSlotAt(e.position);
            if (slot >= 0 && MayPress(slot)) _pressSlot = slot;
            _row.CapturePointer(e.pointerId);
        }, TrickleDown.TrickleDown);
        _row.RegisterCallback<PointerMoveEvent>(e =>
        {
            if (e.pointerId != _rowPointer) return;
            if (!_dragging)
            {
                Vector2 way = e.position - _pressAt;
                if (!_rowMoves)
                {
                    if (way.sqrMagnitude < DragThreshold * DragThreshold) return;
                    if (_pressSlot < 0 || Vector2.Angle(Vector2.down, way) > LiftAngle || !Lift()) _rowMoves = true;   // down: up the panel
                }
                else
                {
                    int slot = RowSlotAt(e.position);
                    if (slot >= 0) _pressSlot = slot;
                    if (_pressSlot >= 0 && e.position.y < _dock.worldBound.yMin && Lift()) _rowMoves = false;
                }
            }
            if (!_dragging) return;
            MoveGhost(_match.Hand.Get(_match.Selected), e.position);
            e.StopImmediatePropagation();
        }, TrickleDown.TrickleDown);
        _row.RegisterCallback<PointerUpEvent>(e =>
        {
            if (e.pointerId != _rowPointer) return;
            // Let go on the card it came down on, with the row not moved, it is a tap, however much the finger slipped on it.
            int pressed = RowSlotAt(_pressAt);
            bool tapped = !_swipe.IsDragging && pressed >= 0 && pressed == RowSlotAt(e.position)
                && (_dragging ? _match.State == MatchState.Forming : _pressSlot >= 0);
            if (_dragging) _match.EndDrag();
            if (tapped) _match.Select(pressed);
            LeaveRow();
        }, TrickleDown.TrickleDown);
        _row.RegisterCallback<PointerCancelEvent>(e => { if (e.pointerId == _rowPointer) DropRow(); });
        _row.RegisterCallback<PointerCaptureOutEvent>(e =>
        {
            if (e.target == _row && e.pointerId == _rowPointer && !_row.HasPointerCapture(e.pointerId)) DropRow();
        });

        // The row lets go of the finger, and the card has it.
        bool Lift()
        {
            _dragging = _match.BeginDrag(_pressSlot);
            if (!_dragging) return false;
            _swipe.LetGo();
            _row.CapturePointer(_rowPointer);
            return true;
        }
        void DropRow()
        {
            if (_dragging) _match.Select(-1);
            LeaveRow();
        }
        void LeaveRow()
        {
            int pointer = _rowPointer;
            _rowPointer = -1;
            ResetDrag();
            if (!_swipe.IsDragging && _row.HasPointerCapture(pointer)) _row.ReleasePointer(pointer);   // one still moving the row is let go by it
        }
    }

    // The admiral's skill: tapped to pick it, then the ground tapped; or dragged straight onto the ground.
    void WireDrag(VisualElement card, int slot)
    {
        card.RegisterCallback<PointerDownEvent>(e =>
        {
            if (!MayPress(slot)) return;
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
            if (_dragging) MoveGhost(_match.Hand.Get(_match.Selected), e.position);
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
            if (_pressSlot != slot) return;
            if (_dragging) _match.Select(-1);
            ResetDrag();
        });
    }

    // No meat for it, or, drawing up, not one to go on the deck.
    bool Refused(CardDef card) => _match.State == MatchState.Forming ? !_match.CanStand(card) : !_match.Economy.CanAfford(_match.CostOf(card));

    void ResetDrag()
    {
        _pressSlot = -1;
        _dragging = false;
        _ghost.style.display = DisplayStyle.None;
    }

    // The card follows the finger while it is over the HUD; over the field the ground preview takes over.
    void MoveGhost(CardDef card, Vector3 panelPos)
    {
        var pointer = UnityEngine.InputSystem.Pointer.current;
        bool overField = pointer != null && !OverUi(pointer.position.ReadValue());
        _ghost.style.display = card != null && !overField ? DisplayStyle.Flex : DisplayStyle.None;
        if (card == null) return;
        if (_ghostCard != card)
        {
            _ghostCard = card;
            _ghost.Clear();
            var face = CardFace.Card(card, _match.Collection, HeldZoom, priced: !_match.Formation);
            face.pickingMode = PickingMode.Ignore;
            _ghost.Add(face);
        }
        Vector2 at = _safe.WorldToLocal(panelPos);
        _ghost.style.left = at.x - CardFace.Width * HeldZoom * 0.5f;
        _ghost.style.top = at.y - CardFace.Height * HeldZoom * 0.5f;
    }

    // A troop dragged off the deck is a card again over the HUD, and goes back to the cards when let go there.
    bool _troopDragged;
    void DragTroop()
    {
        var card = _match.State == MatchState.Forming ? _match.DraggedOff : null;
        var pointer = UnityEngine.InputSystem.Pointer.current;
        if (card != null && pointer != null) MoveGhost(card, OnPanel(pointer.position.ReadValue()));
        else if (_troopDragged) _ghost.style.display = DisplayStyle.None;
        _troopDragged = card != null;
    }

    void BuildGhost()
    {
        _ghost = new VisualElement();
        _ghost.pickingMode = PickingMode.Ignore;
        _ghost.style.position = Position.Absolute;
        _ghost.style.display = DisplayStyle.None;
        _safe.Add(_ghost);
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
        // No Go where the player starts the fight by hand, nor in the tutorial match.
        bool called = !_match.Intro && !_match.Formation;
        if (called && _match.State == MatchState.Playing && _startedAt < 0f)
        {
            _startedAt = Time.unscaledTime;
            _countdown.text = L.Text("battle.go");
        }
        bool start = called && _match.State == MatchState.Playing && Time.unscaledTime - _startedAt < StartShown;
        float since = Time.unscaledTime - _startedAt;
        _countdown.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(since * 5f)));
        _countdown.style.display = start ? DisplayStyle.Flex : DisplayStyle.None;
    }

    const float ControlsFade = 0.3f, ResultsFade = 0.4f;
    float _fadeFrom = -1f;

    // The match is over and its last moment plays: the controls fade off the field.
    void LeaveField()
    {
        if (_fadeFrom < 0f)
        {
            _fadeFrom = Time.unscaledTime;
            _fast = false;
            Time.timeScale = 1f;
            _root.AddToClassList("hud--covered");
        }
        _root.style.opacity = 1f - Mathf.Clamp01((Time.unscaledTime - _fadeFrom) / ControlsFade);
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
            if (!_match.Formation) RevealSkill(destroyCancellationToken).Forget();
        }
        // The fight is on: the cards have done their part, the admiral's skill comes in for them.
        if (_match.Formation && !_handAway && _match.State == MatchState.Playing)
        {
            _handAway = true;
            SlideHand(away: true, destroyCancellationToken).Forget();
            if (!_match.Intro && !_match.Hand.Spent(_match.Hand.SlotOf(_match.Collection.Admiral))) RevealSkill(destroyCancellationToken).Forget();
        }
        // A round is over: the skill goes, and the cards come back for the next one.
        if (_match.State == MatchState.Resting && _match.SkillShown)
        {
            _match.SkillShown = false;
            _skill.style.display = DisplayStyle.None;
        }
        if (_handAway && _match.State == MatchState.Forming)
        {
            _handAway = false;
            SlideHand(away: false, destroyCancellationToken).Forget();
        }
        FitControls();
        if (_endScreen != null)
        {
            _root.style.opacity = Mathf.Clamp01((Time.unscaledTime - _fadeFrom) / ResultsFade);
            return;
        }
        if (_match.State == MatchState.Won || _match.State == MatchState.Lost)
        {
            if (!_match.FinaleOver) { LeaveField(); return; }
            if (!_lastWordSaid && (_match.DialogueActive || _match.Intro || _match.Retreats || StoryTalk.AfterWin(_match) != null))
            {
                LeaveField();
                if (!_match.DialogueActive) SayLastWord(destroyCancellationToken).Forget();
                return;
            }
            if (_match.Intro) { Leave(Destination.Home); return; }   // it gives nothing: straight home
            ShowResults();
            _root.RemoveFromClassList("hud--covered");
            _root.style.opacity = 0f;
            _fadeFrom = Time.unscaledTime;
            return;
        }
        if (_match.Paused) return;
        var eco = _match.Economy;

        var world = _match.World;
        UpdateGoldPops(world);
        _gold.text = Mathf.FloorToInt(Mathf.Max(0f, eco.Gold - _meatInAir)).ToString();
        bool forming = _match.State == MatchState.Forming;
        if (_fight != null)
        {
            _fight.EnableInClassList("hud-fight--away", !forming);
            _fight.SetEnabled(_match.CanFight);
        }
        _speed.style.display = _match.State == MatchState.Playing ? DisplayStyle.Flex : DisplayStyle.None;
        _shade.EnableInClassList("hud-shade--away", _match.Formation && !forming);
        ShowRound();
        _gold.style.fontSize = _gold.text.Length > 3 ? 36 : 54;
        ShowCountdown();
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
            int left = Mathf.CeilToInt(_match.Hand.CooldownLeft(i));
            _seconds[b].text = left > 0 ? left.ToString() : "";
            if (_match.Formation && button != _skill)
                button.style.display = _match.Standing(card) || _match.Fallen(card) ? DisplayStyle.None : DisplayStyle.Flex;
            button.EnableInClassList("hud-poor", Refused(card));
            bool carried = i == _match.Selected && _match.Dragging;
            button.EnableInClassList("battle-card-selected", i == _match.Selected && !carried);
            if (button != _skill) button.style.opacity = carried ? 0.35f : InSight(button);
        }
        DragTroop();
        UpdateStructureTags(world);
        UpdateCatchCountdown(world);

    }

    // Every sum of meat made, by a catch or a chest, is the player's at once. Where it was made a "+N" hops up and fades
    // out, and pieces of meat pop up there and fly to the purse, whose number goes up as each one gets there. On the
    // real clock: a guide may have the world stand still meanwhile.
    const float PopTime = 0.9f, PopRise = 40f;
    const int MeatApiece = 5, MostPieces = 5;   // a bigger sum is more pieces
    const float PieceApart = 0.08f, PieceRise = 0.3f, PieceFlight = 0.5f, PieceSize = 84f, PieceArc = 90f, PurseBump = 0.32f;

    sealed class MeatPiece
    {
        public VisualElement Icon;
        public Vector3 At;
        public Vector2 Aside;
        public float Age, Worth;
    }

    BattleWorld _listening;
    float _meatInAir, _bump;
    readonly System.Collections.Generic.List<(Label pop, Vector3 at, float t)> _pops =
        new System.Collections.Generic.List<(Label, Vector3, float)>();
    readonly System.Collections.Generic.List<MeatPiece> _pieces = new System.Collections.Generic.List<MeatPiece>();
    readonly System.Collections.Generic.Stack<Label> _sparePops = new System.Collections.Generic.Stack<Label>();
    readonly System.Collections.Generic.Stack<MeatPiece> _sparePieces = new System.Collections.Generic.Stack<MeatPiece>();

    static VisualElement MeatIcon()
    {
        var icon = new VisualElement { pickingMode = PickingMode.Ignore };
        icon.AddToClassList("icon--meat");
        return icon;
    }

    void UpdateGoldPops(BattleWorld world)
    {
        if (world != _listening)
        {
            if (_listening != null) _listening.GoldMade -= PopGold;
            _listening = world;
            if (world != null) world.GoldMade += PopGold;
        }

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        for (int i = _pops.Count - 1; i >= 0; i--)
        {
            var (pop, at, t) = _pops[i];
            t += dt / PopTime;
            if (t >= 1f || _view.WorldToViewportPoint(at).z <= 0f)
            {
                pop.style.display = DisplayStyle.None;
                _sparePops.Push(pop);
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

        if (_pieces.Count > 0) FlyMeat(dt);
        if (_bump <= 0f) return;
        _bump = Mathf.Max(0f, _bump - dt / PurseBump);
        float bob = Mathf.Sin((1f - _bump) * Mathf.PI * 2f) * _bump * 0.22f;   // squashed by the blow, then up past its height
        _food.style.scale = new Scale(new Vector3(1f + bob * 0.6f, 1f - bob, 1f));
    }

    // Up out of the spot, then in a bow to the purse, faster and faster.
    void FlyMeat(float dt)
    {
        Rect purse = _root.WorldToLocal(_meat.worldBound);
        for (int i = _pieces.Count - 1; i >= 0; i--)
        {
            var piece = _pieces[i];
            piece.Age += dt;
            float up = Mathf.Clamp01(piece.Age / PieceRise), way = Mathf.Clamp01((piece.Age - PieceRise) / PieceFlight);
            if (way >= 1f)
            {
                _meatInAir = _pieces.Count > 1 ? _meatInAir - piece.Worth : 0f;
                _bump = 1f;
                piece.Icon.style.display = DisplayStyle.None;
                _sparePieces.Push(piece);
                _pieces.RemoveAt(i);
                continue;
            }
            piece.Icon.style.display = piece.Age > 0f ? DisplayStyle.Flex : DisplayStyle.None;
            float rise = 1f - (1f - up) * (1f - up), k = way * way;
            Vector2 from = (Vector2)RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, piece.At, _view)
                + (piece.Aside + Vector2.down * PopRise) * rise;
            Vector2 at = Vector2.Lerp(from, purse.center, k) + Vector2.down * (PieceArc * Mathf.Sin(k * Mathf.PI));
            piece.Icon.style.left = at.x - PieceSize / 2f;
            piece.Icon.style.top = at.y - PieceSize / 2f;
            float pop = up < 1f ? Mathf.Sin(up * Mathf.PI * 0.7f) * 1.24f : 1f;   // a little too big, then right
            piece.Icon.style.scale = new Scale(Vector3.one * (pop * Mathf.Lerp(1f, 0.75f, k)));
        }
    }

    void PopGold(Vector3 at, int amount)
    {
        _match.Economy.Add(ResourceKind.Gold, amount);
        if (!_sparePops.TryPop(out var pop))
        {
            pop = new Label { pickingMode = PickingMode.Ignore };
            pop.AddToClassList("combat-number");
            pop.style.position = Position.Absolute;
            pop.style.translate = new Translate(Length.Percent(-50), Length.Percent(-160));
            pop.style.fontSize = 34;
            _root.Insert(0, pop);
        }
        pop.text = $"+{amount}";
        pop.style.display = DisplayStyle.Flex;
        _pops.Add((pop, at, 0f));

        int count = Mathf.Clamp(Mathf.CeilToInt(amount / (float)MeatApiece), 1, MostPieces);
        for (int i = 0; i < count; i++)
        {
            if (!_sparePieces.TryPop(out var piece))
            {
                piece = new MeatPiece { Icon = MeatIcon() };
                piece.Icon.style.position = Position.Absolute;
                piece.Icon.style.width = piece.Icon.style.height = PieceSize;
                _root.Add(piece.Icon);
            }
            piece.Icon.style.display = DisplayStyle.None;
            (piece.At, piece.Age, piece.Worth) = (at, -i * PieceApart, amount / (float)count);
            piece.Aside = Vector2.right * ((i - (count - 1) / 2f) * PieceSize * 0.6f);
            _pieces.Add(piece);
        }
        _meatInAir += amount;
    }

    bool OverUi(Vector2 screen)
    {
        var panel = _root?.panel;
        if (panel == null) return false;
        return panel.Pick(OnPanel(screen)) != null;
    }

    Vector2 OnPanel(Vector2 screen) =>
        RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.x, Screen.height - screen.y));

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
        if (world == null) return;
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
        var ship = world != null ? world.Ship : null;
        int shown = 0;
        // Only once the match is on (after the Go): before it a fisher sits there but nothing counts down.
        if (ship != null && world.Playing)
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

    static Label AddLabel(VisualElement parent, int size)
    {
        var l = new Label { pickingMode = PickingMode.Ignore };
        l.style.fontSize = size;
        l.style.color = Color.white;
        parent.Add(l);
        return l;
    }
}
