using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

// The prototype HUD, built in code on the scene's UIDocument: hand, cycle, resources, base health,
// barracks timer, result screen and a debug strip.
[RequireComponent(typeof(UIDocument))]
public class CardBattleHUD : MonoBehaviour
{
    CardBattleMatch _match;

    const float DragThreshold = 12f;   // panel pixels a press must travel before it counts as a drag

    VisualElement _root;
    readonly Label[] _cards = new Label[8];
    Button _cycle;
    Label _mana, _resources, _bases, _result, _bannerText, _ghost;
    VisualElement _manaFill, _endScreen, _banner;

    const float NodeLabelHeight = 1.2f;
    const float TagLift = 0.5f;     // above the top of the structure, clear of its health bar
    const float TagBarWidth = 64f;

    class StructureTag
    {
        public VisualElement box, fill;
        public Label text;
        public Barracks barracks;
    }
    readonly System.Collections.Generic.Dictionary<BattleStructure, StructureTag> _tags =
        new System.Collections.Generic.Dictionary<BattleStructure, StructureTag>();
    readonly System.Collections.Generic.List<BattleStructure> _gone = new System.Collections.Generic.List<BattleStructure>();
    readonly System.Collections.Generic.List<(ResourceNode node, Label label)> _nodeLabels =
        new System.Collections.Generic.List<(ResourceNode, Label)>();
    Camera _view;

    int _pressSlot = -1;
    Vector3 _pressAt;
    bool _dragging;

    [Inject]
    public void Construct(CardBattleMatch match) => _match = match;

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

        BuildTop();
        BuildHand();
        BuildDebug();
        BuildPlacementBanner();
        BuildEndScreen();

        _match.IsOverUi = OverUi;
    }

    void BuildTop()
    {
        var top = Panel(_root, Position.Absolute);
        top.style.top = 8; top.style.left = 8;
        _bases = AddLabel(top, 16);
        _resources = AddLabel(top, 14);
    }

    void BuildHand()
    {
        var bar = new VisualElement { pickingMode = PickingMode.Ignore };
        bar.style.position = Position.Absolute;
        bar.style.bottom = 12; bar.style.left = 0; bar.style.right = 0;
        bar.style.alignItems = Align.Center;
        _root.Add(bar);

        var manaRow = new VisualElement();
        manaRow.style.width = 420; manaRow.style.height = 18;
        manaRow.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
        manaRow.style.marginBottom = 6;
        _manaFill = new VisualElement();
        _manaFill.style.height = Length.Percent(100);
        _manaFill.style.backgroundColor = BattleColors.Of(ResourceKind.Mana);
        manaRow.Add(_manaFill);
        _mana = new Label();
        _mana.style.position = Position.Absolute;
        _mana.style.left = 0; _mana.style.right = 0;
        _mana.style.unityTextAlign = TextAnchor.MiddleCenter;
        _mana.style.color = Color.white;
        manaRow.Add(_mana);
        bar.Add(manaRow);

        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        bar.Add(row);

        for (int i = 0; i < _match.Hand.Size && i < _cards.Length; i++)
        {
            var card = CardFace();
            card.style.marginLeft = 4; card.style.marginRight = 4;
            WireDrag(card, i);
            row.Add(card);
            _cards[i] = card;
        }

        _cycle = new Button(_match.Cycle);
        _cycle.style.width = 80; _cycle.style.height = 120; _cycle.style.marginLeft = 16;
        _cycle.style.whiteSpace = WhiteSpace.Normal;
        row.Add(_cycle);
        _cycle.style.display = _match.CycleEnabled ? DisplayStyle.Flex : DisplayStyle.None;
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
        return card;
    }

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
            {
                _dragging = true;
                _match.BeginDrag(slot);
            }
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
        _ghost.text = $"{card.displayName}\n\n{card.manaCost}";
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
        AddButton(strip, "+5 mana", () => _match.DebugAddMana(5f));
        AddButton(strip, "+50 steel/spirit", () => _match.DebugAddResources(50f));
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
        AddButton(_endScreen, "Restart", _match.Restart);
        _root.Add(_endScreen);
    }

    void Update()
    {
        if (_match == null || _root == null) return;
        var eco = _match.Economy;

        _mana.text = $"Mana {Mathf.FloorToInt(eco.Mana)} / {eco.ManaCap:0}" +
                     (eco.ManaBonusRate > 0f ? $"   (+{eco.ManaBonusRate:0.##}/s)" : "");
        _manaFill.style.width = Length.Percent(100f * eco.Mana / Mathf.Max(1f, eco.ManaCap));
        _resources.text = $"Steel {eco.Steel:0}    Spirit {eco.Spirit:0}";

        var world = _match.World;
        _bases.text = world == null ? "Loading…" : $"Base {Hp(world.PlayerBase)}    Enemy base {Hp(world.EnemyBase)}";

        for (int i = 0; i < _match.Hand.Size && i < _cards.Length; i++)
        {
            var card = _match.Hand.Get(i);
            var button = _cards[i];
            button.text = card == null ? "—" : $"{card.displayName}\n\n{card.manaCost}";
            bool affordable = card != null && eco.CanAfford(card.manaCost);
            button.style.opacity = affordable ? 1f : 0.45f;
            button.style.borderTopColor = button.style.borderBottomColor = button.style.borderLeftColor =
                button.style.borderRightColor = i == _match.Selected ? Color.yellow : Color.clear;
            float w = i == _match.Selected ? 3f : 0f;
            button.style.borderTopWidth = button.style.borderBottomWidth = button.style.borderLeftWidth =
                button.style.borderRightWidth = w;
        }
        var picked = _match.Hand.Get(_match.Selected);
        _banner.style.display = picked != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (picked != null)
            _bannerText.text = picked.kind == CardKind.Extractor
                ? $"Place {picked.displayName} on a mine"
                : $"Place {picked.displayName} outside the red area";

        _cycle.text = $"Cycle\n\n{_match.CycleCost}";
        _cycle.style.opacity = eco.CanAfford(_match.CycleCost) ? 1f : 0.45f;

        UpdateNodeLabels(world);
        UpdateStructureTags(world);

        bool over = _match.State == MatchState.Won || _match.State == MatchState.Lost;
        _endScreen.style.display = over ? DisplayStyle.Flex : DisplayStyle.None;
        if (over) _result.text = _match.State == MatchState.Won ? "Victory" : "Defeat";
    }

    static string Hp(BattleStructure s) => s == null || s.Health == null ? "destroyed" : $"{s.Health.Hp:0}/{s.Health.MaxHp:0}";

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

    // A caption over each deposit: what it holds, how many extractors it has room for, what is left.
    void UpdateNodeLabels(BattleWorld world)
    {
        if (world == null) return;
        if (_nodeLabels.Count == 0)
            foreach (var node in world.Nodes)
            {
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
                _nodeLabels.Add((node, label));
            }

        if (_view == null) _view = Camera.main;
        foreach (var (node, label) in _nodeLabels)
        {
            bool visible = node != null && _view != null &&
                           _view.WorldToViewportPoint(node.transform.position).z > 0f;
            label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) continue;

            Vector2 at = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel,
                node.transform.position + Vector3.up * NodeLabelHeight, _view);
            label.style.left = at.x;
            label.style.top = at.y;
            label.text = $"{KindName(node.Kind)}\n{node.Used}/{node.SlotCount} extractors · {node.Stock:0} left";
        }
    }

    // The name over every structure, and for a barracks how close the next troop is.
    void UpdateStructureTags(BattleWorld world)
    {
        if (world == null || _view == null) return;
        foreach (var s in world.Structures)
            if (s != null && !_tags.ContainsKey(s)) _tags.Add(s, MakeTag(s));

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
                bool full = tag.barracks.AliveCount >= tag.barracks.Cap;
                tag.text.text = $"{s.Caption}  {tag.barracks.AliveCount}/{tag.barracks.Cap}";
                tag.fill.style.width = Length.Percent(full ? 100f : 100f * tag.barracks.Progress);
                tag.fill.style.backgroundColor = full ? new Color(0.6f, 0.6f, 0.6f) : new Color(1f, 0.75f, 0.2f);
            }
        }
        foreach (var s in _gone) _tags.Remove(s);
    }

    StructureTag MakeTag(BattleStructure s)
    {
        var tag = new StructureTag { barracks = s.GetComponent<Barracks>() };
        tag.box = new VisualElement { pickingMode = PickingMode.Ignore };
        tag.box.style.position = Position.Absolute;
        tag.box.style.alignItems = Align.Center;
        tag.box.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));

        tag.text = new Label(s.Caption) { pickingMode = PickingMode.Ignore };
        tag.text.style.color = Color.white;
        tag.text.style.fontSize = 12;
        tag.text.style.unityFontStyleAndWeight = FontStyle.Bold;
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

    static string KindName(ResourceKind kind) => kind switch
    {
        ResourceKind.Mana => "Mana mine",
        ResourceKind.Steel => "Steel mine",
        _ => "Spirit stone mine",
    };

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
