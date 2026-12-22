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
    CameraRig _cameraRig;

    const float DragThreshold = 12f;   // panel pixels a press must travel before it counts as a drag

    VisualElement _screen, _root, _header;
    bool _hudShown;
    const float HandZoom = 96f / CardFace.Width;
    VisualElement _skill;   // the admiral's, among the cards
    readonly VisualElement[] _cards = new VisualElement[CardCollection.MaxDeck + 1];
    readonly CooldownPie[] _cooldowns = new CooldownPie[CardCollection.MaxDeck + 1];
    Label _gold, _bannerText, _toast;
    float _toastUntil;
    VisualElement _ghost;
    CardDef _ghostCard;
    VisualElement _safe, _pauseCover;
    Button _speed;
    bool _fast;
    readonly Label[] _seconds = new Label[CardCollection.MaxDeck + 1];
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
    Camera _view;

    int _pressSlot = -1;
    Vector3 _pressAt;
    bool _dragging;

    SettingsService _settings;

    [Inject]
    public void Construct(CardBattleMatch match, CardBattleConfig config, IUISystem ui, CameraRig cameraRig,
        SettingsService settings)
    {
        _settings = settings;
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
        if (_replayOpening)
        {
            _replayOpening = false;
            StartIntro(replay: true).Forget();
            return;
        }
        if (_replayLevel is int level)
        {
            _replayLevel = null;
            if (level == -1) _match.BeginTraining();
            else if (level >= 0 && level < _config.levels.Length && cards.CanAffordLevel(level)) _match.Begin(level);
            if (_match.Hand != null) return;
        }
        if (!cards.TutorialDone(IntroScript.Id) && !cards.LevelOpen(1))
            StartIntro().Forget();
        else _ui.Show<HomeView>()?.Bind(_match.Collection, _config, _ui, _match.Begin, _match.BeginTraining);
    }

    async UniTask StartIntro(bool replay = false)
    {
        var cards = _match.Collection;
        var token = destroyCancellationToken;
        if (!replay && cards.TutorialDone(OpeningSequence.Id) && cards.Admiral != null)
        {
            _match.BeginIntro();
            return;
        }
        await OpeningSequence.Run(_screen, _cameraRig, cards, _settings, token);
        token.ThrowIfCancellationRequested();
        var curtain = new VisualElement();
        curtain.StretchToParentSize();
        curtain.style.backgroundColor = Color.black;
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

    static bool _replayOpening;

    public CardBattleMatch Match => _match;   // for the editor's cheat windows

    // For the cheat window: the scene again from the opening, whatever is saved; the saved admiral stays.
    public void DebugReplayOpening(bool askLanguage)
    {
        if (askLanguage) _settings.LanguageChosen = false;
        _match.Collection.DebugForgetCasts();
        _replayOpening = true;
        _match.Restart();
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
        _root.styleSheets.Add(Kit.Style("BattleCards"));
        _root.AddToClassList("kit");
        _root.style.display = DisplayStyle.None;
        _screen.Insert(0, _root);
        _root.styleSheets.Add(Kit.Style("CombatHUD"));
        _safe = new VisualElement { pickingMode = PickingMode.Ignore };
        _root.Add(_safe);
        _header = new VisualElement { pickingMode = PickingMode.Ignore };
        _header.StretchToParentSize();
        _safe.Add(_header);
        BuildTop();
        BuildHand();
        BuildPlacementBanner();
        BuildCountdown();
        BuildPedestalPanel();
        BuildPause();
        _match.IsOverUi = OverUi;
        var level = new LevelContext(_match, _match.LevelIndex,
            !_match.Training && _match.Collection.LevelOpen(_match.LevelIndex + 1), FaceOf, _screen, RevealHud, HideHand, RevealSkill);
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
                if (_cards[index] == _skill) continue;
                float lift = Mathf.SmoothStep(0f, 1f, (elapsed - index * stagger) / 0.3f);
                _cards[index].style.translate = new Translate(0, HandDrop * (1f - lift));
            }
            if (elapsed >= 0.3f + Mathf.Max(0, count - 1) * stagger) return;
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
    }

    const float HandDrop = 320f;   // how far down a card is off the screen
    async UniTask HideHand(System.Threading.CancellationToken token)
    {
        int count = Mathf.Min(_match.Hand.BarSlots.Count, _cards.Length);
        for (float start = Time.unscaledTime, k = 0f; k < 1f;)
        {
            k = Mathf.Clamp01((Time.unscaledTime - start) / 0.3f);
            for (int i = 0; i < count; i++)
                if (_cards[i] != _skill) _cards[i].style.translate = new Translate(0, HandDrop * k * k);
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
        for (int i = 0; i < count; i++)
            if (_cards[i] != _skill) _cards[i].style.display = DisplayStyle.None;
    }

    // The admiral's skill comes in from off the right edge.
    const float SkillSlide = 260f, SkillSlideTime = 0.45f;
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
    }

    bool CanControl => _match.State == MatchState.Playing && !_match.DialogueActive
        && !_match.Paused && Time.timeScale > 0 && _pressSlot < 0;

    void BuildPause()
    {
        _pauseCover = new VisualElement();
        _pauseCover.StretchToParentSize();
        _pauseCover.AddToClassList("pause-cover");
        _pauseCover.style.display = DisplayStyle.None;
        var resume = Kit.Button(L.Text("hud.resume"), Kit.Role.Green, Kit.Size.Large, () => SetPaused(false));
        resume.AddToClassList("resume");
        _pauseCover.Add(resume);
        Button camera = null;
        void ShowCamera()
        {
            camera.text = L.Text(_settings.FollowSkills ? "hud.skillCamera.on" : "hud.skillCamera.off");
            Kit.SetRole(camera, _settings.FollowSkills ? Kit.Role.Blue : Kit.Role.Grey);
        }
        camera = Kit.Button("", Kit.Role.Grey, Kit.Size.Large, () =>
        {
            _settings.FollowSkills = !_settings.FollowSkills;
            ShowCamera();
        });
        camera.AddToClassList("pause-setting");
        ShowCamera();
        _pauseCover.Add(camera);
        _root.Add(_pauseCover);
    }

    void SetPaused(bool paused)
    {
        if (paused && !CanControl) return;
        _match.Paused = paused;
        Time.timeScale = paused ? 0 : _fast ? 2 : 1;
        _pauseCover.style.display = paused ? DisplayStyle.Flex : DisplayStyle.None;
        if (paused) _pauseCover.BringToFront();
    }

    void OnDestroy()
    {
        if (_listening != null) _listening.GoldMade -= PopGold;
        if (_fast || _match?.Paused == true) Time.timeScale = 1f;
    }

    void BuildTop()
    {
        var pause = Kit.Button("", Kit.Role.Blue, Kit.Size.Icon, () => SetPaused(true));
        pause.AddToClassList("hud-pause");
        for (int i = 0; i < 2; i++)
        {
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.AddToClassList("pause-line");
            pause.Add(line);
        }
        _header.Add(pause);
        _speed = Kit.Button("×1", Kit.Role.Blue, Kit.Size.Icon, () =>
        {
            if (!CanControl) return;
            _fast = !_fast;
            Time.timeScale = _fast ? 2 : 1;
            _speed.text = _fast ? "×2" : "×1";
            _speed.EnableInClassList("fast", _fast);
        });
        _speed.AddToClassList("hud-speed");
        _header.Add(_speed);

        var level = _match.Level;
        if (level.mode == LevelMode.Defend)
        {
            BuildWaveTrack(level.waves);
            return;
        }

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
        var food = new VisualElement { pickingMode = PickingMode.Ignore };
        food.AddToClassList("hud-food");
        _safe.Add(food);
        var meat = new VisualElement { pickingMode = PickingMode.Ignore };
        meat.AddToClassList("icon--meat");
        food.Add(meat);
        _gold = AddLabel(food, 48);
        _gold.AddToClassList("combat-number");

        var row = new VisualElement { pickingMode = PickingMode.Ignore };
        row.AddToClassList("hud-hand");
        _safe.Add(row);
        _toast = Caption(_safe, "", "combat-toast");
        _toast.style.display = DisplayStyle.None;
        var slots = _match.Hand.BarSlots;
        string commander = _match.Collection.Admiral;
        int count = slots.Count(i => _match.Hand.Get(i).id != commander);
        int columns = Mathf.Max(1, count > 10 ? (count + 1) / 2 : count);
        float gap = columns >= 10 ? 16 : 22;
        float width = Mathf.Min(count > 10 ? 124 : 181, (1408 - gap * (columns - 1)) / columns);
        row.style.width = columns * (width + gap) + 1;
        for (int i = 0; i < slots.Count && i < _cards.Length; i++)
        {
            var def = _match.Hand.Get(slots[i]);
            bool skill = def.id == commander;
            var card = BattleCard(def, out _cooldowns[i], width / CardFace.Width, skill);
            if (skill)
            {
                _skill = card;
                card.style.display = DisplayStyle.None;   // until RevealSkill
                _safe.Add(card);
            }
            else
            {
                card.style.marginLeft = card.style.marginRight = gap / 2;
                row.Add(card);
            }
            _seconds[i] = AddLabel(_cooldowns[i].parent, 42);
            _seconds[i].AddToClassList("combat-number");
            _seconds[i].StretchToParentSize();
            WireDrag(card, slots[i]);
            _cards[i] = card;
        }
    }

    VisualElement SharedFace(CardDef card)
    {
        var face = CardFace.Card(card, _match.Collection, HandZoom);
        return face;
    }

    VisualElement BattleCard(CardDef card, out CooldownPie cooldown, float zoom = HandZoom, bool skill = false)
    {
        var face = skill ? new VisualElement() : CardFace.Card(card, _match.Collection, zoom);
        if (skill)
        {
            face.AddToClassList("hud-skill");
            face.Add(new Image { image = CardPortrait.For(card), scaleMode = ScaleMode.ScaleToFit,
                pickingMode = PickingMode.Ignore, style = { width = 148, height = 148 } });
            if (_match.CostOf(card) > 0)
            {
                var price = AddLabel(face, 32);
                price.AddToClassList("skill-cost");
                price.text = _match.CostOf(card).ToString();
            }
        }
        else
        {
            face.style.marginLeft = face.style.marginRight = 4;
            face.style.marginTop = 12;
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

    // Tap a card to pick it, then tap the ground; or drag it straight onto the ground.
    void WireDrag(VisualElement card, int slot)
    {
        card.RegisterCallback<PointerDownEvent>(e =>
        {
            if (_match.State != MatchState.Playing || _match.DialogueActive || _match.Paused || _pressSlot >= 0) return;
            if (!_match.Economy.CanAfford(_match.CostOf(_match.Hand.Get(slot))))
            {
                _toast.text = L.Text("hud.poor");
                _toastUntil = Time.unscaledTime + 1.2f;
                _toast.style.display = DisplayStyle.Flex;
                return;
            }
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
            if (_pressSlot != slot) return;
            if (_dragging) _match.Select(-1);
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
        _banner = Panel(_safe, Position.Absolute);
        _banner.style.bottom = _match.Hand.BarSlots.Count > 10 ? 380 : 300;
        _banner.style.left = Length.Percent(50);
        _banner.style.translate = new Translate(Length.Percent(-50), 0);
        _banner.style.flexDirection = FlexDirection.Row;
        _banner.style.alignItems = Align.Center;
        _bannerText = AddLabel(_banner, 34);
        _bannerText.AddToClassList("body-text");
        _bannerText.style.marginRight = 12;
        _banner.Add(Kit.Button(L.Text("hud.cancel"), Kit.Role.Blue, Kit.Size.Medium, () => _match.Select(-1)));
        _banner.style.display = DisplayStyle.None;

        _ghost = new VisualElement();
        _ghost.pickingMode = PickingMode.Ignore;
        _ghost.style.position = Position.Absolute;
        _ghost.style.opacity = 0.85f;
        _ghost.style.display = DisplayStyle.None;
        _root.Add(_ghost);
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
            RevealSkill(destroyCancellationToken).Forget();
        }
        FitControls();
        if (_endScreen != null) return;
        if (_match.State == MatchState.Won || _match.State == MatchState.Lost)
        {
            ShowResults();
            return;
        }
        if (_match.Paused) return;
        if (Time.unscaledTime >= _toastUntil) _toast.style.display = DisplayStyle.None;
        var eco = _match.Economy;

        var world = _match.World;
        _gold.text = Mathf.FloorToInt(eco.Gold).ToString();
        _gold.style.fontSize = _gold.text.Length > 3 ? 34 : 48;
        UpdateGoldPops(world);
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
            button.EnableInClassList("hud-poor", !eco.CanAfford(_match.CostOf(card)));
            button.EnableInClassList("battle-card-selected", i == _match.Selected);
        }
        var picked = _match.Hand.Get(_match.Selected);
        _banner.style.display = picked != null && Time.unscaledTime >= _toastUntil ? DisplayStyle.Flex : DisplayStyle.None;
        if (picked != null)
            _bannerText.text = picked.kind == CardKind.Troop ? L.Text("cards.outside", CardFace.NameOf(picked))
                : picked.kind == CardKind.Tower ? L.Text("cards.pedestal", CardFace.NameOf(picked))
                : picked.Strikes ? L.Text("cards.anywhere", CardFace.NameOf(picked))
                : picked.kind == CardKind.Fishing ? L.Text("cards.fishingSpot", CardFace.NameOf(picked))
                : picked.kind == CardKind.Shooter || picked.kind == CardKind.Barrier
                    ? L.Text("cards.road", CardFace.NameOf(picked))
                : L.Text("cards.brick", CardFace.NameOf(picked));

        UpdatePedestalPanel();
        UpdateStructureTags(world);
        UpdateCatchCountdown(world);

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
        _root.Insert(0, pop);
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

    static Label AddLabel(VisualElement parent, int size)
    {
        var l = new Label { pickingMode = PickingMode.Ignore };
        l.style.fontSize = size;
        l.style.color = Color.white;
        parent.Add(l);
        return l;
    }
}
