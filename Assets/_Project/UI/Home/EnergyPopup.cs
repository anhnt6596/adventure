using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;

// Energy for an ad, or as much as the capacity for gems: the same window as gems for coins (CoinPopup), its two offers side by side.
public sealed class EnergyPopup : VisualElement, PageHeader.ISpends
{
    readonly CardCollection _cards;
    readonly Label _held, _next, _status, _cost;
    public PageHeader.Currency Spends => PageHeader.Currency.Gems;
    readonly Button _buy, _ad;
    readonly Label[] _prices;
    bool _waiting;

    public EnergyPopup(CardCollection cards)
    {
        _cards = cards;
        styleSheets.Add(Kit.Style("CoinPopup"));
        styleSheets.Add(Kit.Style("EnergyPopup"));
        AddToClassList("coin-popup");
        AddToClassList("energy-popup");
        var body = new VisualElement();
        body.AddToClassList("coin-popup__body");
        var wallet = Part(body, "coin-popup__held");
        Part(wallet, "icon--energy");
        _held = Text(wallet, "coin-popup__count");
        _next = Text(wallet, "energy-popup__next");
        _next.AddToClassList("body-text--strong");

        var row = Part(body, "coin-popup__packs");
        var free = Offer(row, 0, L.Text("refill.reward", cards.RefillAdReward));
        _ad = Kit.Button("", Kit.Role.Green, Kit.Size.HalfAction, () => RefillForAd().Forget());
        free.Add(_ad);

        var full = Offer(row, 2, L.Text("refill.reward", cards.EnergyMax));
        // What it costs each time today, the price now in blue.
        var prices = Part(full, "energy-popup__prices");
        _prices = new Label[cards.RefillPrices.Count];
        for (int i = 0; i < _prices.Length; i++)
        {
            if (i > 0) Part(prices, "energy-popup__arrow");
            _prices[i] = Text(prices, "energy-popup__price", cards.RefillPrices[i].ToString());
        }
        _buy = Kit.Button("", Kit.Role.Blue, Kit.Size.HalfAction, () => _cards.BuyRefill());
        Kit.Price(_buy, L.Text("refill.buy"), "icon--gem", 0, false);
        _cost = _buy.Q<Label>(className: "btn__amount");
        full.Add(_buy);
        _status = Text(body, "energy-popup__status");
        _status.AddToClassList("body-text");

        var overlay = Kit.Popup(L.Text("refill.title"), body, Close);
        Add(overlay);
        if (HomeView.Current == null)   // after a battle, with no lobby's header to lift
        {
            var header = new PageHeader("", null, null, null);
            header.Q<Button>(className: "menu-button").style.display = DisplayStyle.None;
            header.Show(cards);
            header.Lift(Spends);
            Add(header);
        }
        overlay.RegisterCallback<ClickEvent>(e => { if (e.target == overlay) Close(); });
        focusable = true;
        RegisterCallback<NavigationCancelEvent>(e => { Close(); e.StopPropagation(); });
        RegisterCallback<AttachToPanelEvent>(_ => { _cards.Changed += Refresh; Refresh(); Focus(); });
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Refresh);
        schedule.Execute(Refresh).Every(1000);
    }

    void Close()
    {
        if (!_waiting) RemoveFromHierarchy();
    }

    static VisualElement Offer(VisualElement row, int pile, string gives)
    {
        var offer = Part(row, "coin-popup__pack");
        CoinPopup.Pile(Part(offer, "coin-popup__art"), "icon--energy", pile);
        Text(offer, "coin-popup__amount", gives);
        return offer;
    }

    static VisualElement Part(VisualElement parent, string cls)
    {
        var part = new VisualElement();
        part.AddToClassList(cls);
        parent.Add(part);
        return part;
    }

    static Label Text(VisualElement parent, string cls, string text = "")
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
        _held.text = $"{held}/{_cards.EnergyMax}";
        float next = _cards.NextEnergyIn;
        _next.text = next > 0f ? L.Text("refill.next", $"{(int)next / 60}:{(int)next % 60:00}") : "";
        _next.style.display = full ? DisplayStyle.None : DisplayStyle.Flex;   // the count alone is in the middle then
        _ad.text = $"{L.Text("refill.watch")} {ads}/{_cards.RefillAdsDaily}";
        _cost.text = price.ToString();
        _cost.EnableInClassList("btn__amount--short", _cards.Gems < price);
        int tier = _cards.RefillTier;
        for (int i = 0; i < _prices.Length; i++)
            _prices[i].EnableInClassList("energy-popup__price--now", tier == i);
        _buy.SetEnabled(!_waiting && tier >= 0 && price >= 0 && _cards.Gems >= price);
        _ad.SetEnabled(!_waiting && !full && ads > 0);
        _status.text = full ? L.Text("refill.full") : price > _cards.Gems
            ? L.Text("refill.need", price - _cards.Gems) : Kit.ResetsIn();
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
