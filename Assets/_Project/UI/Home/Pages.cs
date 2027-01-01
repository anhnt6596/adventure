using System;
using Core.UI;
using UnityEngine.UIElements;

// What every base under the UI system's stack shares, the lobby and a battle's screen alike: the one header and the pages and
// popups anyone may open over it. The page in front takes the header (IUnderHeader.Take); a popup that spends has it lifted just
// above it; over the bare base it stands where the base puts it, or nowhere. One a scene, made by the battle HUD.
public sealed class Pages : IDisposable
{
    readonly IUISystem _ui;
    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly Button _menuButton;
    VisualElement _base;
    Action<PageHeader> _rest;
    Action _menu;

    public PageHeader Header { get; }

    public Pages(IUISystem ui, CardCollection cards, CardBattleConfig config)
    {
        _ui = ui;
        _cards = cards;
        _config = config;
        Header = new PageHeader("", OpenEnergy, OpenCoins, OpenFreeGems);
        _menuButton = Header.Q<Button>(className: "menu-button");
        _menuButton.clicked += () => _menu?.Invoke();
        Menu(null);
        Header.Show(cards);
        _cards.Changed += Header.Refresh;
        _ui.PopupsChanged += Place;
    }

    public void Dispose()
    {
        _ui.PopupsChanged -= Place;
        _cards.Changed -= Header.Refresh;
        Header.RemoveFromHierarchy();
    }

    // The base everything lies over now. rest: puts the header on it while no page is in front; null for none there.
    public void Base(VisualElement root, Action<PageHeader> rest)
    {
        _base = root;
        _rest = rest;
        Place();
    }

    // What the header's menu button opens; null hides it.
    public void Menu(Action open)
    {
        _menu = open;
        _menuButton.style.display = open != null ? DisplayStyle.Flex : DisplayStyle.None;
    }

    // The full page in front; null over the bare base.
    public IUnderHeader FrontPage => _ui.GetTopPopup<IUnderHeader>();
    // Over whatever is up: that page, or the base.
    public VisualElement Front => FrontPage?.Root ?? _base;

    void Place()
    {
        if (_base == null) return;
        // Just above a popup that spends, never in it: closing, that would take the header along.
        if (_ui.TopBuilt is PageHeader.ISpends spender && spender is VisualElement { parent: { } host } popup && Front.Contains(popup))
        {
            if (Header.parent != host || host.IndexOf(Header) < host.IndexOf(popup))
            {
                Header.RemoveFromHierarchy();
                host.Insert(host.IndexOf(popup) + 1, Header);
            }
            Header.Lift(spender.Spends);
        }
        else if (Header.Lifted) _base.schedule.Execute(() => { if (Header.Lifted) Settle(); });   // that popup is only now being taken out
        else Settle();
    }

    void Settle()
    {
        if (_ui.TopBuilt is PageHeader.ISpends top && Front.Contains((VisualElement)top)) return;   // another has it by now
        if (FrontPage is { HasHeader: true } page)
        {
            if (Header.Lifted || !page.Root.Contains(Header)) page.Take(Header);
            Sink();
            return;
        }
        if (_rest != null)
        {
            _rest(Header);
            Sink();
        }
        else
        {
            Header.Fill("", bare: true);
            Header.RemoveFromHierarchy();
        }
    }

    // Given back to what is in front while popups are still open over it (one that spends has closed above them): under those,
    // as it was when they opened.
    void Sink()
    {
        foreach (var popup in _ui.Built)
            if (popup.parent != null && popup.parent == Header.parent && popup.parent.IndexOf(popup) < popup.parent.IndexOf(Header))
                Header.PlaceBehind(popup);
    }

    public void Open(VisualElement popup) => _ui.ShowIn(Front, popup);
    public void OpenEnergy() { if (_ui.TopBuilt is not EnergyPopup) Open(new EnergyPopup(_cards)); }
    public void OpenCoins() => Open(new CoinPopup(_cards, _config, _ui));
    public void OpenFreeGems() => Open(new FreeGemsPopup(_cards, _config, Header.Purse));

    public void OpenShop()
    {
        if (FrontPage is not ShopPage) _ui.Show<ShopPage>().Bind(_cards, _config, OpenCoins, OpenFreeGems);
    }

    public void OpenCards(bool editDeck = false)
    {
        if (FrontPage is not CardsPage) _ui.Show<CardsPage>().Bind(_cards, _config, OpenCoins, editDeck);
    }

    // The oldest chest won and not opened yet; the popup's OK goes on to the next while there are more.
    public void OpenStored()
    {
        var opened = _cards.OpenStored();
        if (opened == null) return;
        _ui.Show<ChestPopup>()?.Bind(opened.Value.chest, opened.Value.drops, _cards, _config, fromStore: true);
    }
}
