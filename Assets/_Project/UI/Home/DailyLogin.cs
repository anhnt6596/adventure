using System;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The daily gifts, a full page: today's gift large with Claim under it and the round's featured card, beside a board
// of every day of the round, each its gift as a picture. Claimed days carry a tick, missed ones fade.
public sealed class DailyLogin : FullPage
{
    const int Columns = 6;
    const float PopTime = .45f;

    VisualElement _today, _featured, _board;
    DateTime _date;
    string _given;            // the card today's gift turned out to be
    Label _clock;

    readonly VisualElement _icon = Box(null, "icon--gift");

    public DailyLogin(VisualElement root) : base(root)
    {
        Page.styleSheets.Add(Kit.Style("DailyLogin"));
        _icon.AddToClassList("dl-gift");
        _icon.styleSheets.Add(Kit.Style("DailyLogin"));
    }

    protected override string Title => L.Text("lobby.daily");
    protected override VisualElement TitleIcon => _icon;

    public void Bind(CardCollection cards, CardBattleConfig config)
    {
        bool given = _given != null;
        _given = null;
        Open(cards, config, given);
        Kit.OpenPage(Page);
    }

    protected override void Make()
    {

        var body = Box(Page, "dl-body");
        var side = Box(body, "dl-side");
        _today = Box(side, "dl-today");
        _featured = Box(side, "dl-featured");
        _board = Box(body, "dl-board");
        Page.Add(Kit.CornerBack(Close));
    }

    protected override void Tick() => Countdown();

    static Label Caption(VisualElement parent, string text, string cls)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(cls);
        parent.Add(label);
        return label;
    }

    void Claim()
    {
        if (!Cards.LoginReady) return;
        _given = Cards.ClaimLogin();
        Redraw();
        Pop(_today.Q(className: "dl-prize"));
        Pop(_board[Cards.LoginDay].Q(className: "dl-tick"));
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

    protected override void Draw()
    {
        if (_date != DateTime.Today) _given = null;
        _date = DateTime.Today;
        _today.Clear();
        _featured.Clear();
        _board.Clear();
        if (Config.loginDays.Length == 0) return;
        int today = Cards.LoginDay;
        for (int i = 0; i < Config.loginDays.Length; i++) Day(i, today);

        bool ready = Cards.LoginReady;
        var prize = Cards.LoginPrize(today);
        var stand = Box(_today, "dl-stand");
        var glow = Box(stand, "dl-glow");
        glow.style.backgroundImage = Kit.Glow;
        var gift = RewardSlot.Of(prize, Config, _given, Cards);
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

        var card = Array.Find(Config.deck, c => c != null && c.id == Cards.LoginCard);
        _featured.style.display = card != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (card == null) return;
        Caption(_featured, L.Text("daily.featured"), "dl-caption");
        _featured.Add(CardFace.Slot(card, Cards, out _, .86f));
    }

    void Day(int day, int today)
    {
        bool claimed = Cards.LoginClaimed(day);
        var prize = Cards.LoginPrize(day);
        var cell = Box(_board, "dl-cell");
        cell.style.width = Length.Percent(100f / Columns);
        cell.style.height = Length.Percent(100f / Mathf.Ceil(Config.loginDays.Length / (float)Columns));
        var tile = RewardSlot.Of(prize, Config, day == today ? _given : null, Cards);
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
