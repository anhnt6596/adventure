using System;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The daily gifts, a full page: today's gift large with Claim under it and the round's featured card, beside a board
// of every day of the round, each its gift as a picture. Claimed days carry a tick, missed ones fade.
public sealed class DailyLogin : VisualElement
{
    const int Columns = 6;
    const float PopTime = .45f;

    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly PageHeader _header;
    readonly VisualElement _today, _featured, _board;
    DateTime _date;
    string _given;            // the card today's gift turned out to be
    Label _clock;

    // menu: what the header's menu button opens, once the page is gone.
    public DailyLogin(CardCollection cards, CardBattleConfig config, IUISystem ui, Action menu)
    {
        _cards = cards;
        _config = config;
        styleSheets.Add(Kit.Style("DailyLogin"));
        AddToClassList("kit");
        AddToClassList("full-page");

        _header = new PageHeader(L.Text("lobby.daily"), () => ui.ShowIn(this, new EnergyPopup(cards)),
            () => ui.ShowIn(this, new FreeGemsPopup(cards, config, _header.Purse)));
        var gift = Box(null, "icon--gift");
        gift.AddToClassList("dl-gift");
        _header.Q(className: "page-header__title-row").Insert(0, gift);
        _header.Q<Button>(className: "menu-button").clicked += () => { RemoveFromHierarchy(); menu(); };
        _header.Show(cards);
        Add(_header);

        var body = Box(this, "dl-body");
        var side = Box(body, "dl-side");
        _today = Box(side, "dl-today");
        _featured = Box(side, "dl-featured");
        _board = Box(body, "dl-board");
        Add(Kit.CornerBack(RemoveFromHierarchy));

        RegisterCallback<KeyDownEvent>(e =>
        {
            if (e.keyCode == KeyCode.Escape) { e.StopPropagation(); RemoveFromHierarchy(); }
        });
        focusable = true;
        schedule.Execute(Focus);
        RegisterCallback<AttachToPanelEvent>(_ => { _cards.Changed += Build; Build(); });
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Build);
        schedule.Execute(() => { if (_date != DateTime.Today) { _given = null; Build(); } else Countdown(); }).Every(1000);
    }

    static VisualElement Box(VisualElement parent, string cls)
    {
        var box = new VisualElement();
        box.AddToClassList(cls);
        parent?.Add(box);
        return box;
    }

    static Label Caption(VisualElement parent, string text, string cls)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(cls);
        parent.Add(label);
        return label;
    }

    void Claim()
    {
        if (!_cards.LoginReady) return;
        _given = _cards.ClaimLogin();
        Build();
        Pop(_today.Q(className: "dl-prize"));
        Pop(_board[_cards.LoginDay].Q(className: "dl-tick"));
    }

    // Lands past its size and settles.
    static void Pop(VisualElement element)
    {
        float start = Time.unscaledTime;
        element.style.scale = Vector2.zero;
        element.schedule.Execute(() =>
        {
            float u = Mathf.Clamp01((Time.unscaledTime - start) / PopTime) - 1f;
            element.style.scale = Vector2.one * (1f + u * u * (2.6f * u + 1.6f));
        }).Every(Kit.EachFrame).ForDuration((long)(PopTime * 1000f) + 60);
    }

    void Build()
    {
        _date = DateTime.Today;
        _header.Refresh();
        _today.Clear();
        _featured.Clear();
        _board.Clear();
        if (_config.loginDays.Length == 0) return;
        int today = _cards.LoginDay;
        for (int i = 0; i < _config.loginDays.Length; i++) Day(i, today);

        bool ready = _cards.LoginReady;
        var prize = _cards.LoginPrize(today);
        var stand = Box(_today, "dl-stand");
        var glow = Box(stand, "dl-glow");
        glow.style.backgroundImage = Kit.Glow;
        var gift = RewardSlot.Of(prize, _config, _given, _cards);
        gift.AddToClassList("dl-prize");
        stand.Add(gift);
        _clock = null;
        if (ready)
        {
            var claim = Kit.Button(L.Text("goals.claim"), Kit.Role.Green, Kit.Size.Large, Claim);
            claim.AddToClassList("dl-claim");
            Kit.Invite(claim);
            _today.Add(claim);
        }
        else
        {
            var row = Box(_today, "dl-done");
            Tick(row);
            _clock = Caption(row, "", "dl-clock");
            Countdown();
        }

        var card = Array.Find(_config.deck, c => c != null && c.id == _cards.LoginCard);
        _featured.style.display = card != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (card == null) return;
        Caption(_featured, L.Text("daily.featured"), "dl-caption");
        _featured.Add(CardFace.Slot(card, _cards, out _, .86f));
    }

    void Day(int day, int today)
    {
        bool claimed = _cards.LoginClaimed(day);
        var prize = _cards.LoginPrize(day);
        var cell = Box(_board, "dl-cell");
        cell.style.width = Length.Percent(100f / Columns);
        cell.style.height = Length.Percent(100f / Mathf.Ceil(_config.loginDays.Length / (float)Columns));
        var tile = RewardSlot.Of(prize, _config, day == today ? _given : null, _cards);
        cell.Add(tile);
        tile.EnableInClassList("dl-claimed", claimed);
        tile.EnableInClassList("dl-missed", day < today && !claimed);
        tile.EnableInClassList("dl-now", day == today && !claimed);
        tile.EnableInClassList("dl-great", prize.kind == PrizeKind.Chest && prize.amount > 1);
        Caption(cell, (day + 1).ToString(), "dl-day").EnableInClassList("dl-day--now", day == today);
        if (claimed) Tick(cell).AddToClassList("dl-stamp");
    }

    static VisualElement Tick(VisualElement parent)
    {
        var disc = Box(parent, "dl-tick");
        Box(disc, "dl-tick__mark");
        return disc;
    }

    void Countdown()
    {
        if (_clock != null) _clock.text = (_date.AddDays(1) - DateTime.Now).ToString(@"hh\:mm\:ss");
    }
}
