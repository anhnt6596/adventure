using System;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;

// A button that takes one of a hunt's ring's runs today (UI_DESIGN, Truy Quét): green while a run is left, blue with the ad's mark while an ad
// can buy one, which it plays first, grey with the time to midnight once neither is. counted: it says how many are left.
public sealed class HuntButton : Button
{
    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly HuntDef _hunt;
    readonly string _action;
    readonly bool _counted;
    readonly Action _go;
    readonly VisualElement _ad;
    readonly Label _label;
    bool _waiting;

    public HuntButton(CardCollection cards, CardBattleConfig config, HuntDef hunt, string action, bool counted, Kit.Size size, Action go)
    {
        (_cards, _config, _hunt, _action, _counted, _go) = (cards, config, hunt, action, counted, go);
        Kit.Dress(this, Kit.Role.Green, size);
        AddToClassList("hunt-button");
        _ad = new VisualElement { pickingMode = PickingMode.Ignore };
        _ad.AddToClassList("icon--ad");
        _ad.AddToClassList("hunt-button__ad");
        Add(_ad);
        _label = new Label { pickingMode = PickingMode.Ignore };
        _label.AddToClassList("btn__label");
        Add(_label);
        clicked += () => Take().Forget();
        RegisterCallback<AttachToPanelEvent>(_ => Refresh());
        schedule.Execute(Refresh).Every(1000);   // the runs come back at midnight
    }

    public void Refresh()
    {
        int left = _cards.HuntTurnsLeft(_hunt), ads = _cards.HuntAdsLeft(_hunt);
        bool ad = left == 0 && ads > 0;
        Kit.SetRole(this, left > 0 ? Kit.Role.Green : ad ? Kit.Role.Blue : Kit.Role.Grey);
        _ad.style.display = ad ? DisplayStyle.Flex : DisplayStyle.None;
        _label.text = left == 0 && ads == 0 ? Kit.ResetsIn()
            : !_counted ? _action
            : left > 0 ? Kit.Turns(_action, left, _config.huntTurnsPerDay) : Kit.Turns(_action, ads, _config.huntAdTurnsPerDay);
        SetEnabled((left > 0 || ad) && !_waiting);
    }

    async UniTaskVoid Take()
    {
        if (_waiting) return;
        if (_cards.HuntTurnsLeft(_hunt) > 0)
        {
            _go();
            return;
        }
        if (_cards.HuntAdsLeft(_hunt) <= 0) return;
        _waiting = true;
        Refresh();
        bool paid = false;
        try
        {
            paid = await AdService.ShowRewarded() && _cards.ClaimHuntAd(_hunt);
        }
        finally
        {
            _waiting = false;
            Refresh();
        }
        if (paid && panel != null) _go();
    }
}
