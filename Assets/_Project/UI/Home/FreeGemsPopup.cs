using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// The balloon's gems: each ad watched to the end pays some, so many times a day. It stays open for the next one.
public sealed class FreeGemsPopup : VisualElement
{
    readonly CardCollection _cards;
    readonly VisualElement _prize, _purse, _play;
    readonly VisualElement[] _turns;
    readonly Label _label;
    readonly Button _watch;
    bool _waiting;

    // purse: the lobby's gem count, where the gems fly to.
    public FreeGemsPopup(CardCollection cards, CardBattleConfig config, VisualElement purse)
    {
        _cards = cards;
        _purse = purse;
        AddToClassList("free-gems");
        var body = new VisualElement();
        body.AddToClassList("free-gems__body");
        var prize = Part(body, "free-gems__prize");
        _prize = Part(prize, "icon--gem");
        prize.Add(Text("free-gems__amount", $"+{config.adGems}"));
        var turns = Part(body, "free-gems__turns");
        _turns = new VisualElement[config.adGemsPerDay];
        for (int i = 0; i < _turns.Length; i++) _turns[i] = Part(turns, "free-gems__turn");
        _watch = Kit.Button("", Kit.Role.Purple, Kit.Size.Large, () => Watch().Forget());
        _watch.AddToClassList("free-gems__watch");
        _play = Part(_watch, "free-gems__play");
        _watch.Add(_label = Text("free-gems__label"));
        body.Add(_watch);

        var overlay = Kit.Popup(L.Text("lobby.freeGems"), body, Close);
        Add(overlay);
        overlay.RegisterCallback<ClickEvent>(e => { if (e.target == overlay) Close(); });
        focusable = true;
        RegisterCallback<NavigationCancelEvent>(e => { Close(); e.StopPropagation(); });
        RegisterCallback<AttachToPanelEvent>(_ => { _cards.Changed += Refresh; Refresh(); Focus(); });
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Refresh);
        schedule.Execute(Refresh).Every(1000);   // the turns come back at midnight
    }

    static VisualElement Part(VisualElement parent, string cls)
    {
        var part = new VisualElement { pickingMode = PickingMode.Ignore };
        part.AddToClassList(cls);
        parent.Add(part);
        return part;
    }

    static Label Text(string cls, string text = "")
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(cls);
        return label;
    }

    void Close()
    {
        if (!_waiting) RemoveFromHierarchy();
    }

    void Refresh()
    {
        int left = _cards.AdGemsLeft;
        for (int i = 0; i < _turns.Length; i++) _turns[i].EnableInClassList("free-gems__turn--used", i >= left);
        _label.text = left > 0 ? L.Text("refill.watch") : Kit.ResetsIn();   // the marks above count the turns
        _play.style.display = left > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _watch.SetEnabled(left > 0 && !_waiting);
    }

    async UniTaskVoid Watch()
    {
        if (_waiting || _cards.AdGemsLeft <= 0) return;
        _waiting = true;
        Refresh();
        bool paid = false;
        try
        {
            paid = await AdService.ShowRewarded() && _cards.ClaimAdGems() > 0;
        }
        finally
        {
            _waiting = false;
            Refresh();
        }
        if (paid && panel != null) Fly();
    }

    void Fly()
    {
        var gem = new VisualElement();
        gem.AddToClassList("icon--gem");
        PrizeFlight.Go(this, gem, _prize.worldBound.center, _purse);
    }
}
