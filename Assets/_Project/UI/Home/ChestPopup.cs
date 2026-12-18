using System.Collections.Generic;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// A chest bought in the shop, opened: it sits shaking until tapped, the lid flies off, and its cards come out one
// by one, each with the shards it got, NEW on one the player did not have; a tap turns over the next. After the
// last, every card it gave in a row, and OK to close, or to open the next of the stored chests. A card not had yet shows NEW: its shards go toward unlocking it.
//
// UXML/USS live next to this file and MUST be named ChestPopup.* (the registry matches by file name). Fed with Bind
// after Show: the chest and what it gave, already counted into the collection.
public class ChestPopup : BasePopup
{
    protected override bool CloseWhenClickBackground => false;
    public override bool CloseOnEscape => false;

    // Off: once the lid is off, everything the chest gave shows at once instead of a card at a time.
    const bool RevealOneByOne = false;
    const float ShakeDegrees = 5f;
    const float LidFlyTime = 0.35f;
    const float RevealZoom = 210f / CardFace.Width;
    const float CelebrateZoom = 240f / CardFace.Width;
    const float SummaryZoom = 150f / CardFace.Width;

    readonly Label _name, _caption;
    readonly VisualElement _stage, _summary;
    readonly Button _ok;

    ChestDef _chest;
    bool _fromStore;
    List<CardCollection.ChestDrop> _drops;
    CardCollection _cards;
    CardBattleConfig _config;
    VisualElement _box, _lid;
    int _shown;            // cards turned over so far; -1 while the chest is still shut
    float _clock, _opened = -1f;
    IVisualElementScheduledItem _tick;

    public ChestPopup(VisualElement root) : base(root)
    {
        _name = root.Q<Label>("chest-name");
        _caption = root.Q<Label>("caption");
        _stage = root.Q<VisualElement>("stage");
        _summary = root.Q<VisualElement>("summary");
        _ok = root.Q<Button>("ok-button");
        _ok.clicked += Ok;
        _dimmer.RegisterCallback<ClickEvent>(_ => Next());
    }

    // fromStore: the chest came out of the stored ones, and OK opens the next of them while there are more.
    // title: in place of the chest's name (a shop bundle's).
    public void Bind(ChestDef chest, List<CardCollection.ChestDrop> drops, CardCollection cards, CardBattleConfig config,
                     bool fromStore = false, string title = null)
    {
        _fromStore = fromStore;
        _celebrated = false;
        _chest = chest;
        _drops = drops;
        _cards = cards;
        _config = config;
        _shown = -1;
        _opened = -1f;
        _name.text = title ?? chest.displayName;
        _summary.Clear();
        _summary.style.display = DisplayStyle.None;
        _ok.style.display = DisplayStyle.None;
        _stage.Clear();
        _stage.style.height = StyleKeyword.Null;
        _box = Chest(chest.color, 2f);
        _lid = _box.Q<VisualElement>("lid");
        _stage.Add(_box);
        _caption.text = "Tap to open";
        _tick?.Pause();
        _tick = Root.schedule.Execute(Animate).Every(16);

    }

    public override void OnHide()
    {
        _tick?.Pause();
        base.OnHide();
    }

    // Shut, the chest rocks; just opened, its lid flies up and off.
    void Animate(TimerState t)
    {
        _clock += t.deltaTime / 1000f;
        if (_box == null || _box.parent == null) return;
        if (_opened < 0f)
        {
            _box.style.rotate = new Rotate(Mathf.Sin(_clock * 18f) * ShakeDegrees * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(_clock * 2f))));
            return;
        }
        float k = Mathf.Clamp01((_clock - _opened) / LidFlyTime);
        _box.style.rotate = new Rotate(0f);
        _lid.style.translate = new Translate(0, -120f * k);
        _lid.style.rotate = new Rotate(-25f * k);
        _lid.style.opacity = 1f - k;
    }

    // A tap: open the chest, then turn over the next card, then show them all.
    void Next()
    {
        if (_drops == null || _ok.style.display == DisplayStyle.Flex) return;
        if (_shown < 0)
        {
            _opened = _clock;
            _shown = 0;
            Root.schedule.Execute(() => { if (RevealOneByOne) Reveal(0); else ShowAll(); })
                .StartingIn((long)(LidFlyTime * 1000f));
            _caption.text = "";
            return;
        }
        if (_stage.childCount == 0 || _stage[0] == _box) return;   // still opening
        if (_shown < _drops.Count - 1) Reveal(_shown + 1);
        else ShowAll();
    }

    void Reveal(int i)
    {
        _shown = i;
        var drop = _drops[i];
        var card = Def(drop.id);
        _stage.Clear();
        if (card == null) return;
        var holder = new VisualElement();
        holder.Add(CardFace.Card(card, _cards, RevealZoom));
        if (drop.fresh)
        {
            var badge = new Label("NEW!");
            badge.AddToClassList("reveal-new");
            holder.Add(badge);
        }
        _stage.Add(holder);
        int left = _drops.Count - i - 1;
        _caption.text = $"{card.displayName}  +{drop.shards} shard{(drop.shards == 1 ? "" : "s")}" +
                        (left > 0 ? $"\n\nTap for the next ({left} left)" : "\n\nTap to see all");
    }

    void ShowAll()
    {
        _stage.Clear();
        _stage.style.height = 0;
        _caption.text = "";
        _summary.Clear();
        foreach (var drop in _drops)
        {
            var card = Def(drop.id);
            if (card == null) continue;
            var slot = CardFace.Slot(card, _cards, out _, SummaryZoom);
            var got = new Label($"+{drop.shards}{(drop.fresh ? "  NEW" : "")}");
            got.AddToClassList("section-note");
            slot.Add(got);
            _summary.Add(slot);
        }
        _summary.style.display = DisplayStyle.Flex;
        _ok.text = _fromStore && _cards.StoredChests > 0 ? $"Next chest ({_cards.StoredChests})" : "OK";
        _ok.style.display = DisplayStyle.Flex;
    }

    void Ok()
    {
        if (Celebrate()) return;
        var next = _fromStore ? _cards.OpenStored() : null;
        if (next == null) { Close(); return; }
        Bind(next.Value.chest, next.Value.drops, _cards, _config, fromStore: true);
    }

    // A card the chest unlocked outright, not shards toward it: shown on its own, with what it means, before OK
    // closes. True while there was one to show.
    bool _celebrated;

    bool Celebrate()
    {
        if (_celebrated) return false;
        _celebrated = true;
        var drop = _drops.Find(d => d.fresh && _cards.Owns(d.id));
        var card = drop.id != null ? Def(drop.id) : null;
        if (card == null) return false;
        _summary.Clear();
        _summary.style.display = DisplayStyle.None;
        _stage.Clear();
        _stage.style.height = StyleKeyword.Null;
        var holder = new VisualElement();
        holder.Add(CardFace.Card(card, _cards, CelebrateZoom));
        _stage.Add(holder);
        _name.text = "New card!";
        _caption.text = _cards.InDeck(card.id) ? $"{card.displayName} joins your deck!" : $"{card.displayName} is yours!";
        _ok.text = "OK";
        return true;
    }

    CardDef Def(string id)
    {
        foreach (var c in _config.deck) if (c != null && c.id == id) return c;
        return null;
    }

    // A chest drawn in boxes: a body with a band and a lock, a lid on top (named "lid"), in the chest's colour.
    public static VisualElement Chest(Color color, float scale)
    {
        float w = 90f * scale, h = 56f * scale, lidH = 28f * scale;
        var root = new VisualElement { pickingMode = PickingMode.Ignore };
        root.style.width = w;
        root.style.height = h + lidH;

        var body = Box(root, w, h, color * 0.85f);
        body.style.position = Position.Absolute;
        body.style.bottom = 0;
        var band = Box(body, w, 10f * scale, new Color(0.25f, 0.18f, 0.1f));
        band.style.position = Position.Absolute;
        band.style.top = h * 0.25f;

        var lid = Box(root, w + 6f * scale, lidH, color);
        lid.name = "lid";
        lid.style.position = Position.Absolute;
        lid.style.top = 0;
        lid.style.left = -3f * scale;
        lid.style.borderTopLeftRadius = lid.style.borderTopRightRadius = 14f * scale;

        var lockPlate = Box(root, 16f * scale, 20f * scale, new Color(0.95f, 0.85f, 0.4f));
        lockPlate.style.position = Position.Absolute;
        lockPlate.style.left = w * 0.5f - 8f * scale;
        lockPlate.style.top = lidH - 8f * scale;
        return root;
    }

    static VisualElement Box(VisualElement parent, float w, float h, Color color)
    {
        var e = new VisualElement { pickingMode = PickingMode.Ignore };
        e.style.width = w;
        e.style.height = h;
        e.style.backgroundColor = new Color(color.r, color.g, color.b, 1f);
        e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius =
            e.style.borderBottomRightRadius = 4f;
        e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = 2f;
        e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor =
            new Color(0.15f, 0.1f, 0.05f, 0.8f);
        parent.Add(e);
        return e;
    }
}
