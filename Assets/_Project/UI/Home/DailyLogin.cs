using UnityEngine.UIElements;

// The daily login board, over the home screen: a tile for each day of the cycle with its prize, the days claimed
// and the days missed marked, and today lit up while it is still to claim. The cycle's featured card heads it.
public sealed class DailyLogin : VisualElement
{
    const int Columns = 6;

    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly VisualElement _grid;
    readonly Label _result, _featured;
    readonly Button _claim;

    public DailyLogin(CardCollection cards, CardBattleConfig config)
    {
        _cards = cards;
        _config = config;
        AddToClassList("wheel-dimmer");

        var panel = new VisualElement();
        panel.AddToClassList("wheel-panel");
        panel.AddToClassList("login-panel");
        Add(panel);

        var title = new Label("Daily Login");
        title.AddToClassList("wheel-title");
        panel.Add(title);
        _featured = new Label();
        _featured.AddToClassList("login-featured");
        panel.Add(_featured);

        _grid = new VisualElement();
        _grid.AddToClassList("login-grid");
        panel.Add(_grid);

        _result = new Label(" ");
        _result.AddToClassList("wheel-result");
        panel.Add(_result);

        _claim = new Button(Claim) { text = "Claim" };
        _claim.AddToClassList("wheel-button");
        _claim.AddToClassList("wheel-button--free");
        panel.Add(_claim);
        var close = new Button(RemoveFromHierarchy) { text = "Close" };
        close.AddToClassList("wheel-close");
        panel.Add(close);

        Build();
        // Whatever changes the collection meanwhile (a cheat) shows at once.
        RegisterCallback<AttachToPanelEvent>(_ => _cards.Changed += Build);
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Build);
    }

    void Claim()
    {
        if (!_cards.LoginReady) return;
        int day = _cards.LoginDay;
        var prize = _cards.LoginPrize(day);
        string card = _cards.ClaimLogin();
        _result.text = $"Day {day + 1}: {PrizeText.Full(prize, _config, card)}!";
        Build();
    }

    void Build()
    {
        _featured.text = $"This month: {PrizeText.CardName(_config, _cards.LoginCard)}";
        _grid.Clear();
        int today = _cards.LoginDay;
        for (int i = 0; i < _config.loginDays.Length; i++)
        {
            bool claimed = _cards.LoginClaimed(i);
            var tile = new VisualElement();
            tile.AddToClassList("login-day");
            tile.style.width = new Length(100f / Columns, LengthUnit.Percent);
            tile.EnableInClassList("login-day--claimed", claimed);
            tile.EnableInClassList("login-day--missed", i < today && !claimed);
            tile.EnableInClassList("login-day--today", i == today && !claimed);
            var day = new Label($"Day {i + 1}");
            day.AddToClassList("login-day__number");
            tile.Add(day);
            var prize = new Label(PrizeText.Short(_cards.LoginPrize(i), _config));
            prize.AddToClassList("login-day__prize");
            tile.Add(prize);
            if (claimed || i < today)
            {
                var mark = new Label(claimed ? "✓" : "✗");
                mark.AddToClassList("login-day__tick");
                mark.EnableInClassList("login-day__tick--missed", !claimed);
                tile.Add(mark);
            }
            _grid.Add(tile);
        }
        bool ready = _cards.LoginReady;
        _claim.text = ready ? $"Claim day {today + 1}" : "Come back tomorrow";
        _claim.SetEnabled(ready);
    }
}
