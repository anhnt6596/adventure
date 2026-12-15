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

    const float DragThreshold = 12f;   // panel pixels a press must travel before it counts as a drag

    VisualElement _root;
    readonly Label[] _cards = new Label[10];
    Label _rewards, _gold, _bases, _result, _bannerText, _ghost;
    VisualElement _top, _waveBar, _waveFill;
    bool _waveBarBuilt;
    VisualElement _endScreen, _banner;

    const float NodeLabelHeight = 1.2f;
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
        public GoldWell well;
    }
    readonly System.Collections.Generic.Dictionary<BattleStructure, StructureTag> _tags =
        new System.Collections.Generic.Dictionary<BattleStructure, StructureTag>();
    readonly System.Collections.Generic.List<BattleStructure> _gone = new System.Collections.Generic.List<BattleStructure>();
    readonly System.Collections.Generic.List<(Vector3 at, System.Collections.Generic.List<ResourceNode> nodes, Label label)> _nodeLabels =
        new System.Collections.Generic.List<(Vector3, System.Collections.Generic.List<ResourceNode>, Label)>();
    Camera _view;

    int _pressSlot = -1;
    Vector3 _pressAt;
    bool _dragging;

    [Inject]
    public void Construct(CardBattleMatch match, CardBattleConfig config, IUISystem ui)
    {
        _match = match;
        _config = config;
        _ui = ui;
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
        _root = doc.rootVisualElement;
        _root.Clear();
        _root.pickingMode = PickingMode.Ignore;

        // Until the first level is won, the game opens straight into it; after that, on the menu.
        if (!_match.Collection.LevelOpen(1)) _match.Begin(0);
        else _ui.Show<HomeView>()?.Bind(_match.Collection, _config, _ui, _match.Begin);
    }

    // Before the battle the menu (HomeView, on the UI system) is up; the battle HUD is built once the deck goes in.
    CardBattleConfig _config;
    IUISystem _ui;
    bool _battleBuilt;

    void BuildBattle()
    {
        _battleBuilt = true;
        _ui.Hide<HomeView>();
        // The level's own script, if it has one: the HUD only lends it the hand bar's faces and its panel.
        var level = new LevelContext(_match, _match.LevelIndex, _match.Collection.LevelOpen(_match.LevelIndex + 1), FaceOf, _root);
        LevelScripts.Run(_config.levels[_match.LevelIndex].script, level, destroyCancellationToken).Forget();
        BuildTop();
        BuildHand();
        BuildDebug();
        BuildPlacementBanner();
        BuildNodePanel();
        BuildPedestalPanel();
        BuildEndScreen();

        _match.IsOverUi = OverUi;
    }

    void BuildTop()
    {
        var top = Panel(_root, Position.Absolute);
        top.style.top = 8; top.style.left = 8;
        _bases = AddLabel(top, 16);
        _top = top;

        // A versus strip across the top middle: the player's base on the left, the enemy's on the right.
        var strip = new VisualElement { pickingMode = PickingMode.Ignore };
        strip.style.position = Position.Absolute;
        strip.style.top = 10; strip.style.left = 0; strip.style.right = 0;
        strip.style.flexDirection = FlexDirection.Row;
        strip.style.justifyContent = Justify.Center;
        strip.style.alignItems = Align.Center;
        _root.Add(strip);
        SideName(strip, "DOGS");
        _playerBar = MakeBaseBar(strip, BattleColors.PlayerStructure, anchorLeft: true);
        var vs = AddLabel(strip, 18);
        vs.text = "VS";
        vs.style.unityFontStyleAndWeight = FontStyle.Bold;
        vs.style.marginLeft = vs.style.marginRight = 10;
        _enemyBar = MakeBaseBar(strip, BattleColors.EnemyStructure, anchorLeft: false);
        SideName(strip, "CATS");
    }

    // How far the level's run of waves has come, with a flag at each big wave; only for a level with big waves.
    void BuildWaveBar(VisualElement parent, EnemyWaves waves)
    {
        if (waves.ListEnd <= 0f) return;
        bool any = false;
        foreach (var _ in waves.BigWavesAt) { any = true; break; }
        if (!any) return;

        _waveBar = new VisualElement { pickingMode = PickingMode.Ignore };
        _waveBar.style.width = 200; _waveBar.style.height = 10;
        _waveBar.style.marginTop = 16;
        _waveBar.style.backgroundColor = new Color(0.15f, 0.15f, 0.15f, 0.9f);
        parent.Add(_waveBar);
        _waveFill = new VisualElement { pickingMode = PickingMode.Ignore };
        _waveFill.style.position = Position.Absolute;
        _waveFill.style.left = 0; _waveFill.style.top = 0; _waveFill.style.bottom = 0;
        _waveFill.style.backgroundColor = new Color(0.85f, 0.3f, 0.25f);
        _waveBar.Add(_waveFill);
        foreach (float at in waves.BigWavesAt)
        {
            var flag = AddLabel(_waveBar, 14);
            flag.text = "⚑";
            flag.style.position = Position.Absolute;
            flag.style.left = Length.Percent(100f * at / waves.ListEnd);
            flag.style.bottom = 4;
            flag.style.translate = new Translate(Length.Percent(-50), 0);
            flag.style.color = new Color(1f, 0.85f, 0.3f);
        }
    }

    void ShowWaveBar(EnemyWaves waves)
    {
        // Built once the world is up: the HUD comes before the map has loaded.
        if (!_waveBarBuilt) { _waveBarBuilt = true; BuildWaveBar(_top, waves); }
        if (_waveFill != null)
            _waveFill.style.width = Length.Percent(100f * Mathf.Clamp01(waves.Clock / waves.ListEnd));
    }

    static void SideName(VisualElement parent, string text)
    {
        var l = AddLabel(parent, 16);
        l.text = text;
        l.style.unityFontStyleAndWeight = FontStyle.Bold;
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
        _gold.style.unityFontStyleAndWeight = FontStyle.Bold;
        _gold.style.color = BattleColors.Of(ResourceKind.Gold);
        bar.Add(_gold);

        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        bar.Add(row);

        var barSlots = _match.Hand.BarSlots;
        for (int i = 0; i < barSlots.Count && i < _cards.Length; i++)
        {
            var card = CardFace();
            card.style.marginLeft = 4; card.style.marginRight = 4;
            var portrait = CardPortrait.For(_match.Hand.Get(barSlots[i]));
            if (portrait != null)
            {
                // The picture fills the top of the card; the name and cost sit under it.
                var picture = new Image { image = portrait, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                picture.style.position = Position.Absolute;
                picture.style.left = picture.style.right = picture.style.top = 4;
                picture.style.height = 72;
                card.Insert(0, picture);
                card.style.unityTextAlign = TextAnchor.LowerCenter;
                card.style.paddingBottom = 6;
            }
            WireDrag(card, barSlots[i]);
            row.Add(card);
            _cards[i] = card;
        }
    }

    static Label CardFace()
    {
        var card = new Label();
        card.style.width = 96; card.style.height = 120;
        card.style.whiteSpace = WhiteSpace.Normal;
        card.style.fontSize = 14;
        card.style.color = Color.white;
        card.style.unityTextAlign = TextAnchor.MiddleCenter;
        card.style.backgroundColor = new Color(0.15f, 0.2f, 0.35f, 0.95f);
        card.style.borderTopLeftRadius = card.style.borderTopRightRadius =
            card.style.borderBottomLeftRadius = card.style.borderBottomRightRadius = 8;
        card.style.overflow = Overflow.Hidden;
        card.Add(new CooldownPie());
        return card;
    }

    static CooldownPie Pie(VisualElement face) => face.Q<CooldownPie>();

    // Tap a card to pick it, then tap the ground; or drag it straight onto the ground.
    void WireDrag(Label card, int slot)
    {
        card.RegisterCallback<PointerDownEvent>(e =>
        {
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
        _ghost.text = $"{card.displayName}\n\n{card.cost}";
        _ghost.style.left = panelPos.x - 48;
        _ghost.style.top = panelPos.y - 60;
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
        _bannerText.style.marginRight = 12;
        AddButton(_banner, "Cancel", () => _match.Select(-1));
        _banner.style.display = DisplayStyle.None;

        _ghost = CardFace();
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
        _rewards = AddLabel(_endScreen, 18);
        _rewards.style.whiteSpace = WhiteSpace.Normal;
        _rewards.style.unityTextAlign = TextAnchor.MiddleCenter;
        _rewards.style.marginBottom = 12;
        AddButton(_endScreen, "Home", _match.Restart);
        _root.Add(_endScreen);
    }

    void Update()
    {
        if (_match == null || _root == null) return;
        if (!_battleBuilt)
        {
            if (_match.Hand == null) return;
            BuildBattle();
        }
        var eco = _match.Economy;

        var world = _match.World;
        _gold.text = $"Gold {Mathf.FloorToInt(eco.Gold)}    +{(world != null ? world.GoldRate : 0f):0.#}/s";
        UpdateGoldPops(world);
        _bases.text = world == null ? "Loading…"
            : !world.Waves.Started ? "Play a card to begin"
            : world.Waves.Over ? "Last wave sent"
            : $"{(world.Waves.NextIsBig ? "BIG wave" : "Wave")} {world.Waves.Next} in {world.Waves.TimeToNext:0}s";
        if (world != null)
        {
            ShowWaveBar(world.Waves);
            ShowBase(_playerBar, world.PlayerBase);
            ShowBase(_enemyBar, world.EnemyBase);
        }

        var bar = _match.Hand.BarSlots;
        for (int b = 0; b < bar.Count && b < _cards.Length; b++)
        {
            int i = bar[b];
            var card = _match.Hand.Get(i);
            var button = _cards[b];
            button.text = card == null ? "—"
                : CardPortrait.For(card) != null ? $"{card.displayName}\n{card.cost}" : $"{card.displayName}\n\n{card.cost}";
            Pie(button).Fraction = _match.Hand.CooldownFraction(i);
            bool playable = card != null && _match.Hand.Ready(i) && eco.CanAfford(card.cost);
            button.style.opacity = playable ? 1f : 0.45f;
            button.style.borderTopColor = button.style.borderBottomColor = button.style.borderLeftColor =
                button.style.borderRightColor = i == _match.Selected ? Color.yellow : Color.clear;
            float w = i == _match.Selected ? 3f : 0f;
            button.style.borderTopWidth = button.style.borderBottomWidth = button.style.borderLeftWidth =
                button.style.borderRightWidth = w;
        }
        var picked = _match.Hand.Get(_match.Selected);
        _banner.style.display = picked != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (picked != null)
            _bannerText.text = picked.kind == CardKind.Troop ? $"Place {picked.displayName} outside the red area"
                : picked.kind == CardKind.Tower ? $"Place {picked.displayName} on a pedestal or the brick"
                : $"Place {picked.displayName} on the brick";

        UpdateNodeLabels(world);
        UpdateNodePanel();
        UpdatePedestalPanel();
        UpdateStructureTags(world);

        bool over = _match.State == MatchState.Won || _match.State == MatchState.Lost;
        _endScreen.style.display = over ? DisplayStyle.Flex : DisplayStyle.None;
        if (over)
        {
            bool won = _match.State == MatchState.Won;
            _result.text = won ? "Victory" : "Defeat";
            var text = new System.Text.StringBuilder();
            if (_match.UnlockedNext) text.Append($"Level {_match.LevelIndex + 2} unlocked!\n");
            if (_match.GrantedCard != null)
                text.Append(_config.deck.FirstOrDefault(c => c != null && c.id == _match.GrantedCard)?.kind == CardKind.Guard
                    ? $"New card: {NameOf(_match.GrantedCard)}! (put in a guard slot of your base)\n"
                    : $"New card: {NameOf(_match.GrantedCard)}! (added to your deck)\n");
            if (_match.DogCoinsWon > 0) text.Append($"+{_match.DogCoinsWon} Dog Coin");
            if (_match.Rewards != null)
                foreach (var (id, shards) in _match.Rewards) text.Append($"\n{NameOf(id)} +{shards}");
            _rewards.text = text.ToString();
        }
    }


    // Over a tapped deposit: the deck's extraction cards, drawn as the hand's cards are; tap one to build it there.
    const float NodePanelLift = 24f;
    VisualElement _nodePanel;
    readonly System.Collections.Generic.List<(int slot, Label face)> _nodeCards =
        new System.Collections.Generic.List<(int, Label)>();

    void BuildNodePanel()
    {
        _nodePanel = Panel(_root, Position.Absolute);
        _nodePanel.style.flexDirection = FlexDirection.Row;
        _nodePanel.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
        for (int i = 0; i < _match.Hand.Size; i++)
        {
            var card = _match.Hand.Get(i);
            if (card == null || card.kind != CardKind.Extractor) continue;
            int slot = i;
            var face = CardFace();
            face.style.marginLeft = 4; face.style.marginRight = 4;
            face.RegisterCallback<ClickEvent>(_ => _match.PlayOnPicked(slot));
            _nodePanel.Add(face);
            _nodeCards.Add((slot, face));
        }
        _nodePanel.style.display = DisplayStyle.None;
    }

    void UpdateNodePanel()
    {
        var node = _match.PickedNode;
        bool shown = node != null && _nodeCards.Count > 0 && _view != null
                     && _view.WorldToViewportPoint(_match.PickedAt).z > 0f;
        _nodePanel.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        if (!shown) return;

        Vector2 at = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, _match.PickedAt, _view);
        _nodePanel.style.left = at.x;
        _nodePanel.style.top = at.y - NodePanelLift;
        foreach (var (slot, face) in _nodeCards)
        {
            var card = _match.Hand.Get(slot);
            face.text = $"{card.displayName}\n\n{card.cost}";
            Pie(face).Fraction = _match.Hand.CooldownFraction(slot);
            face.style.opacity = _match.CanPlayOnPicked(slot) ? 1f : 0.45f;
        }
    }

    // Over a tapped pedestal: the tower cards brought to the match, to build or upgrade there.
    VisualElement _pedestalPanel;
    readonly System.Collections.Generic.List<(int slot, Label face)> _pedestalCards =
        new System.Collections.Generic.List<(int, Label)>();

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
            var face = CardFace();
            face.style.marginLeft = 4; face.style.marginRight = 4;
            face.RegisterCallback<ClickEvent>(_ => _match.PlayOnPedestal(slot));
            _pedestalPanel.Add(face);
            _pedestalCards.Add((slot, face));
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
        _pedestalPanel.style.top = at.y - NodePanelLift;
        foreach (var (slot, face) in _pedestalCards)
        {
            var card = _match.Hand.Get(slot);
            face.text = $"{card.displayName}\n\n{card.cost}";
            Pie(face).Fraction = _match.Hand.CooldownFraction(slot);
            face.style.opacity = _match.CanPlayOnPedestal(slot) ? 1f : 0.45f;
        }
    }

    // Every sum of gold made, by a well, a kill or broken ore, counts at once and pops up where it was made as a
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
        pop.style.fontSize = 16;
        pop.style.unityFontStyleAndWeight = FontStyle.Bold;
        pop.style.unityTextOutlineColor = new Color(0.2f, 0.12f, 0f);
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

    // A caption over each deposit cell: what it holds, how many extractors it has room for, what is left. Deposits
    // sharing a cell share one caption, a line each.
    void UpdateNodeLabels(BattleWorld world)
    {
        if (world == null) return;
        if (_nodeLabels.Count == 0)
        {
            // Deposits whose cells touch, side by side or corner to corner, share a caption.
            var groups = new System.Collections.Generic.List<System.Collections.Generic.List<ResourceNode>>();
            foreach (var node in world.Nodes)
            {
                if (node == null) continue;
                var home = groups.Find(g => g.Exists(other => Touch(other, node)));
                if (home != null) home.Add(node);
                else groups.Add(new System.Collections.Generic.List<ResourceNode> { node });
            }
            foreach (var group in groups)
            {
                Vector3 mid = Vector3.zero;
                foreach (var n in group) mid += n.transform.position;
                var pair = (Key: mid / group.Count, Value: group);
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.style.position = Position.Absolute;
                label.style.color = Color.white;
                label.style.fontSize = 13;
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                label.style.unityFontStyleAndWeight = FontStyle.Bold;
                label.style.backgroundColor = new Color(0f, 0f, 0f, 0.45f);
                label.style.paddingLeft = label.style.paddingRight = 6;
                label.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
                _root.Insert(0, label);
                _nodeLabels.Add((pair.Key, pair.Value, label));
            }
        }

        if (_view == null) _view = Camera.main;
        foreach (var (at, nodes, label) in _nodeLabels)
        {
            bool visible = _view != null && _view.WorldToViewportPoint(at).z > 0f;
            label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) continue;

            Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, at + Vector3.up * NodeLabelHeight, _view);
            label.style.left = p.x;
            label.style.top = p.y;
            var text = new System.Text.StringBuilder();
            foreach (var node in nodes)
            {
                if (node == null) continue;
                if (text.Length > 0) text.Append('\n');
                text.Append($"Gold mine  {node.Used}/{node.SlotCount}");
            }
            label.text = text.ToString();
        }
    }

    static bool Touch(ResourceNode a, ResourceNode b)
    {
        foreach (var p in a.Cells)
            foreach (var q in b.Cells)
                if (Mathf.Abs(p.x - q.x) < 2.5f && Mathf.Abs(p.z - q.z) < 2.5f) return true;
        return false;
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
            if (tag.well != null)
            {
                tag.fill.style.width = Length.Percent(100f * tag.well.Progress);
                tag.fill.style.backgroundColor = BattleColors.Of(ResourceKind.Gold);
                tag.text.text = $"{s.Caption}  +{tag.well.Amount} gold in {Mathf.CeilToInt(tag.well.SecondsLeft)}s".Trim();
            }
        }
        foreach (var s in _gone) _tags.Remove(s);
    }

    StructureTag MakeTag(BattleStructure s)
    {
        // A camp's timer is shown over it; the enemy base's waves are not (the wave line up top tells of them).
        var barracks = s.GetComponent<Barracks>();
        var tag = new StructureTag { barracks = barracks != null && !barracks.OnWaves ? barracks : null, well = s.GetComponent<GoldWell>() };
        tag.box = new VisualElement { pickingMode = PickingMode.Ignore };
        tag.box.style.position = Position.Absolute;
        tag.box.style.alignItems = Align.Center;
        tag.box.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));

        tag.text = new Label(s.Caption) { pickingMode = PickingMode.Ignore };
        if (string.IsNullOrEmpty(s.Caption) && tag.well == null) tag.text.style.display = DisplayStyle.None;
        tag.text.style.color = Color.white;
        tag.text.style.fontSize = 12;
        tag.text.style.unityFontStyleAndWeight = FontStyle.Bold;
        tag.text.style.backgroundColor = new Color(0f, 0f, 0f, 0.45f);
        tag.text.style.paddingLeft = tag.text.style.paddingRight = 5;
        tag.box.Add(tag.text);

        if (tag.barracks != null || tag.well != null)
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
