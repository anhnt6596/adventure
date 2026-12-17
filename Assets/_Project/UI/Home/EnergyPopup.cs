using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;

// The energy popup, over the home screen: what is held of the top, when the next comes back, and the two refills
// to the top, one bought with gems (dearer each time in a day) and one for watching an ad.
public sealed class EnergyPopup : VisualElement
{
    readonly CardCollection _cards;
    readonly Label _held, _next;
    readonly Button _buy, _ad;
    bool _waiting;

    public EnergyPopup(CardCollection cards)
    {
        _cards = cards;
        AddToClassList("wheel-dimmer");
        var panel = new VisualElement();
        panel.AddToClassList("wheel-panel");
        Add(panel);

        var title = new Label("Energy");
        title.AddToClassList("wheel-title");
        panel.Add(title);
        _held = new Label();
        _held.AddToClassList("levelup-level");
        panel.Add(_held);
        _next = new Label();
        _next.AddToClassList("levelup-line");
        panel.Add(_next);

        _buy = new Button(() => _cards.BuyRefill());
        _buy.AddToClassList("wheel-button");
        _buy.AddToClassList("wheel-button--free");
        panel.Add(_buy);
        _ad = new Button(() => RefillForAd().Forget());
        _ad.AddToClassList("wheel-button");
        _ad.AddToClassList("wheel-button--ad");
        panel.Add(_ad);
        var close = new Button(RemoveFromHierarchy) { text = "Close" };
        close.AddToClassList("wheel-close");
        panel.Add(close);

        Refresh();
        schedule.Execute(Refresh).Every(1000);
        RegisterCallback<AttachToPanelEvent>(_ => _cards.Changed += Refresh);
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Refresh);
    }

    void Refresh()
    {
        _held.text = $"{_cards.Energy} / {_cards.EnergyMax}";
        float next = _cards.NextEnergyIn;
        _next.text = next > 0f ? $"+1 in {(int)next / 60}:{(int)next % 60:00}" : "Full";
        int price = _cards.RefillGems;
        _buy.text = $"Refill for {price} Gems";
        _buy.SetEnabled(!_waiting && _cards.Gems >= price);
        int ads = _cards.RefillAdsLeft;
        _ad.text = ads > 0 ? $"Watch an ad to refill ({ads} left)" : "No ad refills left today";
        _ad.SetEnabled(!_waiting && ads > 0);
    }

    async UniTaskVoid RefillForAd()
    {
        _waiting = true;
        Refresh();
        bool watched = await AdService.ShowRewarded();
        _waiting = false;
        if (!watched || !_cards.AdRefill()) Refresh();
    }
}
