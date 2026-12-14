using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

// The prototype HUD, built in code on the scene's UIDocument: hand, resources, base health,
// barracks timer, result screen and a debug strip.
[RequireComponent(typeof(UIDocument))]
public class CardBattleHUD : MonoBehaviour
{
    CardBattleMatch _match;

    const float DragThreshold = 12f;   // panel pixels a press must travel before it counts as a drag

    VisualElement _root;
    readonly Label[] _cards = new Label[8];
    Label _gold, _resources, _bases, _result, _bannerText, _ghost;
    VisualElement _endScreen, _banner;

    const float NodeLabelHeight = 1.2f;
    const float TagLift = 0.3f;     // just above the top of the structure, over its health bar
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
    readonly System.Collections.Generic.List<(Vector3 at, System.Collections.Generic.List<ResourceNode> nodes, Label label)> _nodeLabels =
        new System.Collections.Generic.List<(Vector3, System.Collections.Generic.List<ResourceNode>, Label)>();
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
        BuildNodePanel();
        BuildTowerPanel();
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

        _gold = new Label();
        _gold.style.minWidth = 200;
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

        _gold.text = eco.GoldRate > 0f ? $"Gold {Mathf.FloorToInt(eco.Gold)}    +{eco.GoldRate:0.##}/s"
            : $"Gold {Mathf.FloorToInt(eco.Gold)}";
        _resources.text = $"Steel {eco.Steel:0}    Spirit {eco.Spirit:0}";

        var world = _match.World;
        _bases.text = world == null ? "Loading…"
            : $"Base {Hp(world.PlayerBase)}    Enemy base {Hp(world.EnemyBase)}    {(world.Waves.NextIsBig ? "BIG wave" : "Wave")} {world.Waves.Next} in {world.Waves.TimeToNext:0}s";

        var bar = _match.Hand.BarSlots;
        for (int b = 0; b < bar.Count && b < _cards.Length; b++)
        {
            int i = bar[b];
            var card = _match.Hand.Get(i);
            var button = _cards[b];
            button.text = card == null ? "—" : $"{card.displayName}\n\n{card.cost}";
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
                : $"Place {picked.displayName} on the brick";

        UpdateNodeLabels(world);
        UpdateWaveWarnings(world);
        UpdateNodePanel();
        UpdateTowerPanel();
        UpdateStructureTags(world);

        bool over = _match.State == MatchState.Won || _match.State == MatchState.Lost;
        _endScreen.style.display = over ? DisplayStyle.Flex : DisplayStyle.None;
        if (over) _result.text = _match.State == MatchState.Won ? "Victory" : "Defeat";
    }

    static string Hp(BattleStructure s) => s == null || s.Health == null ? "destroyed" : $"{s.Health.Hp:0}/{s.Health.MaxHp:0}";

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

    // Over a tapped pedestal: the towers to build on it; with a tower on it, that tower's next upgrade; with the ruin
    // of one, the price of rebuilding it.
    VisualElement _towerPanel;
    readonly System.Collections.Generic.List<(TowerDef def, Label face)> _towerFaces =
        new System.Collections.Generic.List<(TowerDef, Label)>();
    Label _upgradeFace;

    void BuildTowerPanel()
    {
        _towerPanel = Panel(_root, Position.Absolute);
        _towerPanel.style.flexDirection = FlexDirection.Row;
        _towerPanel.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
        foreach (var def in _match.Towers)
        {
            var face = CardFace();
            Pie(face).Fraction = 0f;
            face.style.marginLeft = 4; face.style.marginRight = 4;
            var d = def;
            face.RegisterCallback<ClickEvent>(_ => _match.BuildTower(d));
            _towerPanel.Add(face);
            _towerFaces.Add((def, face));
        }
        _upgradeFace = CardFace();
        Pie(_upgradeFace).Fraction = 0f;
        _upgradeFace.RegisterCallback<ClickEvent>(_ =>
        {
            if (_match.PickedTower != null) _match.UpgradeTower();
            else _match.RepairTower();
        });
        _towerPanel.Add(_upgradeFace);
        _towerPanel.style.display = DisplayStyle.None;
    }

    void UpdateTowerPanel()
    {
        bool shown = _match.PickedPedestal >= 0 && _view != null
                     && _view.WorldToViewportPoint(_match.PickedPedestalAt).z > 0f;
        _towerPanel.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        if (!shown) return;

        Vector2 at = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, _match.PickedPedestalAt, _view);
        _towerPanel.style.left = at.x;
        _towerPanel.style.top = at.y - NodePanelLift;

        var tower = _match.PickedTower;
        bool ruin = _match.PickedRuin(out var ruinDef, out int ruinLevel, out int repairCost);
        foreach (var (def, face) in _towerFaces)
        {
            face.style.display = tower == null && !ruin ? DisplayStyle.Flex : DisplayStyle.None;
            face.text = $"{def.displayName}\n\n{def.cost}";
            face.style.opacity = _match.CanBuildTower(def) ? 1f : 0.45f;
        }
        _upgradeFace.style.display = tower != null || ruin ? DisplayStyle.Flex : DisplayStyle.None;
        if (ruin)
        {
            _upgradeFace.text = $"{ruinDef.displayName}\nLv {ruinLevel + 1}\n\nRepair {repairCost}";
            _upgradeFace.style.opacity = _match.CanRepairTower() ? 1f : 0.45f;
            return;
        }
        if (tower == null) return;
        var next = tower.NextUpgrade;
        _upgradeFace.text = next == null ? $"{tower.Def.displayName}\nLv {tower.Level + 1}\n\nMax"
            : $"{tower.Def.displayName}\nLv {tower.Level + 1} → {tower.Level + 2}\n\nUpgrade {next.cost}";
        _upgradeFace.style.opacity = _match.CanUpgradeTower() ? 1f : 0.45f;
    }

    // In the last seconds before a wave, a marker for each bridge it will come down: over the bridge's landing when
    // that is on screen, else an arrow pinned to the screen edge pointing at it. It reads how many are coming and
    // when; a big wave's markers are red.
    const float WaveWarnTime = 6f;
    const float EdgeMargin = 48f;
    readonly System.Collections.Generic.List<EnemyWaves.Share> _plan = new System.Collections.Generic.List<EnemyWaves.Share>();
    readonly System.Collections.Generic.List<(VisualElement box, WaveArrow arrow, Label text)> _warnings =
        new System.Collections.Generic.List<(VisualElement, WaveArrow, Label)>();

    void UpdateWaveWarnings(BattleWorld world)
    {
        int shown = 0;
        if (world != null && _view != null && world.Waves.TimeToNext <= WaveWarnTime && _match.State == MatchState.Playing)
        {
            world.Waves.PlanNext(_plan);
            bool big = world.Waves.NextIsBig;
            Vector2 size = _root.layout.size;
            foreach (var share in _plan)
            {
                if (share.Count <= 0 && !share.Brute) continue;
                if (shown == _warnings.Count) _warnings.Add(MakeWarning());
                var (box, arrow, text) = _warnings[shown++];
                box.style.display = DisplayStyle.Flex;
                text.text = $"{share.Count + (share.Brute ? 1 : 0)}  ·  {world.Waves.TimeToNext:0}s";
                Color tint = big ? new Color(1f, 0.3f, 0.25f) : new Color(1f, 0.85f, 0.3f);
                arrow.Tint = tint;
                text.style.color = tint;

                Vector3 v = _view.WorldToViewportPoint(share.From.Gate);
                Vector2 p = new Vector2(v.x * size.x, (1f - v.y) * size.y);
                if (v.z < 0f) p = size - p;                      // behind the camera: mirror so the arrow points round
                Vector2 c = size * 0.5f, d = p - c;
                Vector2 half = c - Vector2.one * EdgeMargin;
                float k = Mathf.Max(Mathf.Abs(d.x) / Mathf.Max(1f, half.x), Mathf.Abs(d.y) / Mathf.Max(1f, half.y));
                bool onScreen = v.z > 0f && k <= 1f;
                if (onScreen)
                {
                    box.style.left = p.x; box.style.top = p.y - 30f;
                    arrow.style.rotate = new Rotate(90f);           // pointing down at the landing
                }
                else
                {
                    Vector2 e = c + d / k;
                    box.style.left = e.x; box.style.top = e.y;
                    arrow.style.rotate = new Rotate(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                }
            }
        }
        for (int i = shown; i < _warnings.Count; i++) _warnings[i].box.style.display = DisplayStyle.None;
    }

    (VisualElement, WaveArrow, Label) MakeWarning()
    {
        var box = new VisualElement { pickingMode = PickingMode.Ignore };
        box.style.position = Position.Absolute;
        box.style.alignItems = Align.Center;
        box.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
        var arrow = new WaveArrow();
        box.Add(arrow);
        var text = new Label { pickingMode = PickingMode.Ignore };
        text.style.fontSize = 14;
        text.style.unityFontStyleAndWeight = FontStyle.Bold;
        text.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
        text.style.paddingLeft = text.style.paddingRight = 5;
        box.Add(text);
        _root.Add(box);
        return (box, arrow, text);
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
                text.Append(node.Depletes ? $"{KindName(node.Kind)}  {node.Used}/{node.SlotCount} · {node.Stock:0} left"
                    : $"{KindName(node.Kind)}  {node.Used}/{node.SlotCount}");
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
        foreach (var s in world.Structures)   // walls go unnamed: there are many and they read as what they are
            if (s != null && !_tags.ContainsKey(s) && s.GetComponent<Wall>() == null) _tags.Add(s, MakeTag(s));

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
        ResourceKind.Gold => "Gold mine",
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
