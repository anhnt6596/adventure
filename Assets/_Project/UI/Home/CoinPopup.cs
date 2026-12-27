using Core.UI;
using UnityEngine.UIElements;

// Gems for Dog Coins: a few packs side by side, each dearer one the better deal. It stays open for the next one.
public sealed class CoinPopup : VisualElement
{
    // Each pack's pile, the first coin in front: where from the middle of its picture, and how large.
    static readonly (float x, float y, float size)[][] Piles =
    {
        new[] { (0f, 0f, 124f) },
        new[] { (0f, 16f, 112f), (-62f, -6f, 88f), (62f, -6f, 88f) },
        new[] { (0f, 24f, 108f), (-72f, 14f, 86f), (72f, 14f, 86f), (-36f, -32f, 80f), (36f, -32f, 80f) },
    };

    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly IUISystem _ui;
    readonly Label _coins, _gems;
    readonly VisualElement _purse;
    readonly Label[] _prices;

    public CoinPopup(CardCollection cards, CardBattleConfig config, IUISystem ui)
    {
        _cards = cards;
        _config = config;
        _ui = ui;
        styleSheets.Add(Kit.Style("CoinPopup"));
        AddToClassList("coin-popup");
        var body = new VisualElement();
        body.AddToClassList("coin-popup__body");
        var held = Part(body, "coin-popup__held");
        _purse = Part(held, "icon--coin");
        held.Add(_coins = Text("coin-popup__count"));
        Part(held, "icon--gem");
        held.Add(_gems = Text("coin-popup__count"));

        var row = Part(body, "coin-popup__packs");
        _prices = new Label[config.coinPacks.Length];
        for (int i = 0; i < _prices.Length; i++) _prices[i] = Pack(row, i);

        var overlay = Kit.Popup(L.Text("coins.title"), body, RemoveFromHierarchy);
        Add(overlay);
        overlay.RegisterCallback<ClickEvent>(e => { if (e.target == overlay) RemoveFromHierarchy(); });
        focusable = true;
        RegisterCallback<NavigationCancelEvent>(e => { RemoveFromHierarchy(); e.StopPropagation(); });
        RegisterCallback<AttachToPanelEvent>(_ => { _cards.Changed += Refresh; Refresh(); Focus(); });
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Refresh);
    }

    // Answers its price, for turning red when the player is short.
    Label Pack(VisualElement row, int index)
    {
        var pack = _config.coinPacks[index];
        var card = Part(row, "coin-popup__pack");
        var art = Part(card, "coin-popup__art");
        Pile(art, "icon--coin", System.Math.Min(index, Piles.Length - 1));
        card.Add(Text("coin-popup__amount", pack.coins.ToString("N0")));
        var buy = Kit.Button("", Kit.Role.Blue, Kit.Size.HalfAction, () => Buy(pack, art));
        Kit.Price(buy, L.Text("coins.swap"), "icon--gem", pack.gems, false);
        card.Add(buy);
        return buy.Q<Label>(className: "btn__amount");
    }

    // A few of one thing in a heap, on a soft light. size: from one to the most, as Piles has them.
    internal static void Pile(VisualElement art, string icon, int size)
    {
        Part(art, "coin-popup__glow").style.backgroundImage = Kit.Glow;
        var pile = Piles[size];
        for (int i = pile.Length - 1; i >= 0; i--)
        {
            var (x, y, wide) = pile[i];
            var piece = Part(art, icon);
            piece.style.position = Position.Absolute;
            piece.style.width = piece.style.height = wide;
            piece.style.translate = new Translate(x, y);
        }
    }

    // Short of gems: to where they are free.
    void Buy(CoinPack pack, VisualElement from)
    {
        if (!_cards.BuyCoins(pack))
        {
            _ui.ShowIn(this, new FreeGemsPopup(_cards, _config, _gems));
            return;
        }
        for (int i = 0; i < 4; i++)
        {
            var coin = new VisualElement();
            coin.AddToClassList("icon--coin");
            PrizeFlight.Go(this, coin, from.worldBound.center, _purse, i * .07f);
        }
    }

    void Refresh()
    {
        _coins.text = _cards.DogCoins.ToString("N0");
        _gems.text = _cards.Gems.ToString("N0");
        for (int i = 0; i < _prices.Length; i++)
            _prices[i].EnableInClassList("btn__amount--short", _cards.Gems < _config.coinPacks[i].gems);
    }

    static VisualElement Part(VisualElement parent, string cls)
    {
        var part = new VisualElement();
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
}
