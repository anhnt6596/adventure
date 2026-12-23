using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class EnergyPopup : VisualElement
{
    readonly CardCollection _cards;
    readonly Label _held, _gems, _note, _status, _adLabel, _cost;
    readonly Button _buy, _ad, _close;
    readonly Label[] _prices;
    bool _waiting;

    public EnergyPopup(CardCollection cards)
    {
        _cards = cards;
        styleSheets.Add(Kit.Style("EnergyPopup"));
        AddToClassList("kit");
        AddToClassList("refill-overlay");
        var box = Part(this, "refill-box");
        TextPart(box, "refill-heading", L.Text("refill.title"));
        var body = Part(box, "refill-content");
        var wallet = Part(body, "refill-wallet");
        Part(wallet, "icon--energy");
        _held = TextPart(wallet, "refill-value");
        Part(wallet, "refill-divider");
        Part(wallet, "icon--gem");
        _gems = TextPart(wallet, "refill-value");

        var options = Part(body, "refill-options");
        var left = Option(options, false, L.Text("refill.reward", cards.RefillAdReward));
        _note = TextPart(left, "refill-note");
        _ad = Kit.Button("", Kit.Role.Green, Kit.Size.Medium, () => RefillForAd().Forget());
        _ad.AddToClassList("refill-ad");
        Part(_ad, "refill-play");
        _adLabel = TextPart(_ad, "refill-label");
        left.Add(_ad);

        var right = Option(options, true, L.Text("refill.top"));
        var prices = Part(right, "refill-prices");
        _prices = new Label[cards.RefillPrices.Count];
        for (int i = 0; i < _prices.Length; i++)
        {
            if (i > 0) Part(prices, "refill-arrow");
            _prices[i] = TextPart(prices, "refill-price", cards.RefillPrices[i].ToString());
        }
        _buy = Kit.Button("", Kit.Role.Blue, Kit.Size.Medium, () => _cards.BuyRefill());
        _buy.AddToClassList("refill-buy");
        Part(_buy, "icon--gem");
        _cost = TextPart(_buy, "refill-label");
        right.Add(_buy);
        _status = TextPart(body, "refill-status");
        _status.AddToClassList("body-text");
        _close = Kit.Button("", Kit.Role.Red, Kit.Size.Icon, Close);
        _close.AddToClassList("refill-close");
        Part(_close, "refill-cross");
        Part(_close, "refill-cross").AddToClassList("refill-cross-other");
        box.Add(_close);

        RegisterCallback<ClickEvent>(e => { if (e.target == this) Close(); e.StopPropagation(); });
        RegisterCallback<KeyDownEvent>(e =>
        {
            if (e.keyCode == KeyCode.Escape) { Close(); e.StopPropagation(); }
            if (e.keyCode != KeyCode.Tab) return;
            e.StopPropagation();
            var buttons = new[] { _close, _ad, _buy };
            int index = System.Array.IndexOf(buttons, e.target as Button);
            for (int i = 0; i < buttons.Length; i++)
            {
                index = (index + (e.shiftKey ? 2 : 1)) % buttons.Length;
                if (!buttons[index].enabledInHierarchy) continue;
                buttons[index].Focus();
                break;
            }
        });
        RegisterCallback<AttachToPanelEvent>(_ =>
        {
            _cards.Changed += Refresh;
            Refresh();
            _close.Focus();
        });
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Refresh);
        schedule.Execute(Refresh).Every(1000);
        schedule.Execute(() => box.AddToClassList("refill-open")).StartingIn(16);
    }

    void Close()
    {
        if (_waiting) return;
        var host = parent;
        RemoveFromHierarchy();
        host?.Focus();
    }

    static VisualElement Option(VisualElement parent, bool full, string reward)
    {
        var option = Part(parent, "refill-option");
        var art = Part(option, "refill-art");
        var glow = Part(art, "refill-glow");
        glow.style.backgroundImage = Kit.Glow;
        art.Add(Reveal.Rays());
        if (full)
        {
            Part(art, "icon--energy").AddToClassList("refill-left");
            Part(art, "icon--energy").AddToClassList("refill-right");
        }
        Part(art, "icon--energy");
        TextPart(option, "refill-reward", reward);
        return option;
    }

    static VisualElement Part(VisualElement parent, string cls)
    {
        var part = new VisualElement();
        if (parent is Button) part.pickingMode = PickingMode.Ignore;
        part.AddToClassList(cls);
        parent.Add(part);
        return part;
    }

    static Label TextPart(VisualElement parent, string cls, string text = "")
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(cls);
        parent.Add(label);
        return label;
    }

    void Refresh()
    {
        int held = _cards.Energy;
        bool full = held >= _cards.EnergyMax;
        int price = _cards.RefillGems;
        int ads = _cards.RefillAdsLeft;
        _held.text = $"{held} / {_cards.EnergyMax}";
        _gems.text = _cards.Gems.ToString("N0");
        _note.text = L.Text("refill.left", ads, _cards.RefillAdsDaily);
        _adLabel.text = L.Text(ads > 0 ? "refill.watch" : "refill.empty");
        _cost.text = price.ToString();
        int tier = _cards.RefillTier;
        for (int i = 0; i < _prices.Length; i++)
            _prices[i].EnableInClassList("refill-current", tier == i);
        _buy.SetEnabled(!_waiting && !full && tier >= 0 && price >= 0 && _cards.Gems >= price);
        _ad.SetEnabled(!_waiting && !full && ads > 0);
        _status.text = full ? L.Text("refill.full") : price > _cards.Gems
            ? L.Text("refill.need", price - _cards.Gems) : L.Text("refill.reset");
    }

    async UniTaskVoid RefillForAd()
    {
        if (_waiting || _cards.RefillAdsLeft <= 0 || _cards.Energy >= _cards.EnergyMax) return;
        _waiting = true;
        Refresh();
        try
        {
            if (await AdService.ShowRewarded()) _cards.CompleteRefillAd();
        }
        finally
        {
            _waiting = false;
            Refresh();
        }
    }
}
