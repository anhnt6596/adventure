using System;
using System.Collections.Generic;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The chests for sale: each for Dog Coin or gems, or free when it can be, opened there and then (ChestPopup), its cards turned
// over one by one; while it is not free it shows how long is left.
public sealed class ShopPage : FullPage
{
    readonly VisualElement _grid;
    Action _coins, _gems;

    public ShopPage(VisualElement root) : base(root) => _grid = root.Q<VisualElement>("shop-grid");

    // coins, gems: where the player short of them is sent.
    public void Bind(CardCollection cards, CardBattleConfig config, Action coins, Action gems)
    {
        _coins = coins;
        _gems = gems;
        Open(cards, config);
        Tick();
        Kit.OpenPage(Page);
    }

    protected override string Title => L.Text("lobby.chests");
    protected override void Make() => Page.Add(Kit.CornerBack(Close));

    // The chests: each with what is in it, opened free when it can be, else for its price.
    // Each shows once its Shop After Level levels have been won.
    readonly List<(ChestDef chest, Label timer, Button free, Button pay)> _offers = new List<(ChestDef, Label, Button, Button)>();

    protected override void Draw()
    {
        _grid.Clear();
        _offers.Clear();
        foreach (var chest in Config.chests)
        {
            if (chest == null || !chest.inShop || Cards.LevelsWon < chest.shopAfterLevel) continue;
            var c = chest;
            var offer = Offer(PrizeText.ChestName(chest), chest);
            Line(offer, "offer__inside", L.Text(chest.itemTier > 0 ? "shop.items" : "shop.shards", chest.cards));
            var timer = Line(offer, "offer__timer", "");
            var free = Kit.Button(L.Text("shop.free"), Kit.Role.Green, Kit.Size.Large, () => OpenChest(c));
            Kit.Invite(free);
            offer.Add(free);
            bool coins = chest.coinPrice > 0;
            var pay = Kit.Button("", coins ? Kit.Role.Green : Kit.Role.Blue, Kit.Size.Large,
                () => { if (Cards.CanOpenChest(c)) OpenChest(c); else if (coins) _coins(); else _gems(); });
            Kit.Price(pay, L.Text("shop.open"), coins ? "icon--coin" : "icon--gem", Cards.ChestPrice(chest), false);
            offer.Add(pay);
            _offers.Add((chest, timer, free, pay));
        }
        Tick();
    }

    VisualElement Offer(string name, ChestDef chest)
    {
        var offer = new VisualElement();
        offer.AddToClassList("offer");
        Line(offer, "offer__name", name);
        var show = Piece(offer, "offer__show");
        Piece(show, "offer__light").style.backgroundImage = Kit.Glow;
        var pile = Piece(show, "offer__pile");
        var picture = new ChestPicture(chest);
        picture.style.left = 40f;
        picture.style.top = 0f;
        picture.style.width = picture.style.height = 400f;
        pile.Add(picture);
        _grid.Add(offer);
        return offer;
    }

    static VisualElement Piece(VisualElement parent, string cls)
    {
        var piece = new VisualElement { pickingMode = PickingMode.Ignore };
        piece.AddToClassList(cls);
        parent.Add(piece);
        return piece;
    }

    static Label Line(VisualElement parent, string cls, string text)
    {
        var line = new Label(text) { pickingMode = PickingMode.Ignore };
        line.AddToClassList(cls);
        parent.Add(line);
        return line;
    }

    protected override void Tick()
    {
        foreach (var (chest, timer, free, pay) in _offers)
        {
            var wait = Cards.ChestWait(chest);
            bool ready = Cards.ChestReady(chest);
            int left = Cards.ChestBuysLeft(chest);
            timer.text = ready || chest.freeEveryHours <= 0f ? "" : L.Text("shop.wait", $"{(int)wait.TotalHours}:{wait.Minutes:00}:{wait.Seconds:00}");
            free.style.display = ready ? DisplayStyle.Flex : DisplayStyle.None;
            pay.style.display = ready ? DisplayStyle.None : DisplayStyle.Flex;
            pay.SetEnabled(left > 0);
            timer.style.display = timer.text == "" ? DisplayStyle.None : DisplayStyle.Flex;
            pay.EnableInClassList("offer__wait", left <= 0);
            pay.Q<Label>(className: "btn__label").text = chest.perDay > 0
                ? Kit.Turns(L.Text("shop.open"), left, Cards.ChestBuysDaily(chest)) : L.Text("shop.open");
            pay.Q(className: "btn__price").style.display = left > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            var amount = pay.Q<Label>(className: "btn__amount");
            amount.text = Cards.ChestPrice(chest).ToString();
            amount.EnableInClassList("btn__amount--short", !Cards.CanPayChest(chest));
        }
    }

    void OpenChest(ChestDef chest)
    {
        var drops = Cards.OpenChest(chest);
        if (drops != null) _uiSystem.Show<ChestPopup>().Bind(chest, drops, Cards, Config);
    }

    // For the guide: the button that opens this chest now.
    internal VisualElement OpenButtonOf(string chestId)
    {
        foreach (var (chest, _, free, pay) in _offers)
            if (chest.id == chestId) return Cards.ChestReady(chest) ? free : pay;
        return null;
    }
}
