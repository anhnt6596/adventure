using System.Collections.Generic;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// A chest opened, over the whole screen: it rocks until tapped, its lid flies off, and everything it gave lands in a row,
// each card with the shards it got and NEW on one the player does not have yet: its shards go toward unlocking it; each
// item with its name.
// Then OK closes, or opens the next of the stored chests.
//
// UXML/USS live next to this file and MUST be named ChestPopup.* (the registry matches by file name). Fed with Bind
// after Show: the chest and what it gave, already counted into the collection.
public class ChestPopup : BasePopup
{
    protected override EffectType AppearFx => EffectType.Fade;
    protected override bool CloseWhenClickBackground => false;
    public override bool CloseOnEscape => false;

    readonly Reveal.SparkBurst _sparks = new Reveal.SparkBurst();
    bool _launched;
    const float CardGap = 0.09f;   // seconds between one card landing and the next
    const int FewCards = 5;        // up to so many stand in one big row, more of them smaller

    readonly Label _caption;
    readonly VisualElement _stage, _summary;
    readonly Button _ok;

    bool _fromStore;
    List<CardCollection.ChestDrop> _drops;
    CardCollection _cards;
    CardBattleConfig _config;
    VisualElement _ribbon;
    string _chestTheme;
    ChestPicture _chest;
    float _clock, _opened;   // _opened: when it was tapped, -1 while it is shut
    IVisualElementScheduledItem _tick;

    public ChestPopup(VisualElement root) : base(root)
    {
        _caption = root.Q<Label>("caption");
        _stage = root.Q<VisualElement>("popup");
        _summary = root.Q<VisualElement>("summary");
        var glow = root.Q<VisualElement>("glow");
        glow.style.backgroundImage = Kit.Glow;
        _dimmer.Insert(1, Reveal.Rays());
        _dimmer.Insert(2, Reveal.Weather(false));
        _dimmer.Insert(3, _sparks);
        _ok = root.Q<Button>("ok-button");
        Kit.Dress(_ok, Kit.Role.Green, Kit.Size.HalfAction);
        _ok.clicked += Ok;
        _ok.RegisterCallback<ClickEvent>(evt => evt.StopPropagation());
        _dimmer.RegisterCallback<ClickEvent>(_ => Open());
    }

    // fromStore: the chest came out of the stored ones, and OK opens the next of them while there are more.
    public void Bind(ChestDef chest, List<CardCollection.ChestDrop> drops, CardCollection cards, CardBattleConfig config,
                     bool fromStore = false)
    {
        _fromStore = fromStore;
        if (_chestTheme != null) _dimmer.RemoveFromClassList(_chestTheme);
        _chestTheme = "chest-scene--" + chest.id;
        _dimmer.AddToClassList(_chestTheme);
        _nextReward = 0;
        _drops = drops;
        _cards = cards;
        _config = config;
        _opened = -1f;
        _launched = false;
        _sparks.Stop();
        _ribbon?.RemoveFromHierarchy();
        _ribbon = Reveal.Ribbon(PrizeText.ChestName(chest));
        _dimmer.Insert(3, _ribbon);
        Reveal.Land(_ribbon, 0f);
        _summary.Clear();
        _ok.style.display = DisplayStyle.None;
        _stage.Clear();
        _stage.Add(_chest = new ChestPicture(chest));
        _caption.text = L.Text("cards.openChest");
        _tick?.Pause();
        _tick = Root.schedule.Execute(Animate).Every(Kit.EachFrame);
    }

    public override void OnHide()
    {
        _sparks.Stop();
        _dimmer.Q("card-reveal")?.RemoveFromHierarchy();
        _tick?.Pause();
        base.OnHide();
    }

    void Animate(TimerState t)
    {
        _clock += Mathf.Min(t.deltaTime / 1000f, .05f);
        if (_opened < 0f) { _chest.Wait(_clock); return; }
        bool finished = _chest.Open(_clock - _opened, out bool launched);
        if (launched && !_launched)
        {
            _launched = true;
            _sparks.Play(_chest.Sparks, _chest.SparkColor, _chest.layout.width * .62f);
        }
        if (!finished) return;
        _tick.Pause();
        ShowAll();
    }

    void Open()
    {
        if (_drops == null || _opened >= 0f) return;
        _opened = _clock;
        _caption.text = "";
    }

    void ShowAll()
    {
        _stage.Clear();
        // Nothing but cards given outright: no shards to list, straight to the new card.
        if (_drops.TrueForAll(d => d.shards == 0)) { Ok(); return; }
        float delay = 0f;
        _summary.EnableInClassList("chest-scene__cards--many", _drops.Count > FewCards);
        foreach (var drop in _drops)
        {
            var card = drop.item ? null : Def(drop.id);
            var item = drop.item ? _cards.Item(drop.id) : null;
            if (card == null && item == null || drop.shards == 0) continue;
            var slot = new VisualElement();
            slot.AddToClassList("chest-drop");
            var tile = item != null ? RewardSlot.Of(item, drop.shards) : RewardSlot.Shards(card, drop.shards, _cards);
            slot.Add(tile);
            if (item == null) slot.Add(CardFace.ShardBar(card, _cards));
            else
            {
                var name = new Label(tile.Title) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("chest-drop__name");
                slot.Add(name);
            }
            if (drop.fresh)
            {
                var badge = new Label(L.Text("cards.new")) { pickingMode = PickingMode.Ignore };
                badge.AddToClassList("chest-new");
                tile.Add(badge);
            }
            _summary.Add(slot);
            Reveal.Land(slot, delay);
            delay += CardGap;
        }
        _ok.text = _fromStore && _cards.StoredChests > 0 ? L.Text("cards.nextChest", _cards.StoredChests) : L.Text("cards.ok");
        _ok.style.display = DisplayStyle.Flex;
        Reveal.Land(_ok, delay + .2f);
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
    int _nextReward;

    bool Celebrate()
    {
        while (_nextReward < _drops.Count)
        {
            var drop = _drops[_nextReward++];
            if (!drop.fresh || !_cards.Owns(drop.id)) continue;
            var card = Def(drop.id);
            if (card == null) continue;
            CardFace.Celebrate(_dimmer, card, _cards, CardFace.Reward.Unlock, Ok);
            return true;
        }
        return false;
    }

    CardDef Def(string id)
    {
        foreach (var c in _config.deck) if (c != null && c.id == id) return c;
        return null;
    }
}
