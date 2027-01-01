using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;

// After the lesson on quests, the first time in the lobby with the gems for it: the helmsman feels lucky, then the Chests, and the one
// sold for gems opened. What it gave seen, he told them so, and says to keep buying, and the player is let go there to buy more.
public sealed class GemChestTutorial : HomeGuide
{
    public const string Id = "gemChest";
    readonly ChestDef _chest;
    readonly int _left;   // how many could be bought today as it began
    bool _talking, _invited, _told;

    public GemChestTutorial(HomeView home, CardCollection cards, ChestDef chest) : base(home, cards, Id)
    {
        _chest = chest;
        _left = cards.ChestBuysLeft(chest);
        schedule.Execute(Speak).Every(Kit.EachFrame);
    }

    // The chest to open, or none yet. Asked after QuestsTutorial.Due, so that one comes first.
    public static ChestDef Due(CardCollection cards, CardBattleConfig config)
    {
        if (cards.TutorialDone(Id) || !QuestsTutorial.Reached(cards, config)) return null;
        var chest = config.chests.FirstOrDefault(c => cards.ChestSold(c) && c.gemPrice > 0);
        return chest != null && cards.CanOpenChest(chest) ? chest : null;
    }

    bool Bought => Cards.ChestBuysLeft(_chest) < _left;

    protected override bool Done => _told;
    protected override bool Moot => !Bought && !Cards.CanOpenChest(_chest);   // the gems went elsewhere: another time

    protected override (VisualElement, string) Next() =>
        Bought || !_invited ? default
        : Home.OnShopPage ? (Home.OpenButtonOf(_chest.id), "guide.gemChest.open")
        : Home.OnBattlePage ? (Home.ShopTab, "guide.gemChest.shop")
        : default;   // on some other page: out of the way until the player is back

    void Speak()
    {
        if (_talking || Home.PopupOver) return;
        if (Bought)
        {
            if (!_told) Talk(() => _told = true, "gemChest.told").Forget();
        }
        else if (!_invited && (Home.OnBattlePage || Home.OnShopPage)) Talk(() => _invited = true, "gemChest.lucky").Forget();
    }

    // Said over the page in front. Moved to another page meanwhile, it is said again there.
    async UniTaskVoid Talk(Action said, string line)
    {
        _talking = true;
        using var gone = new CancellationTokenSource();
        EventCallback<DetachFromPanelEvent> leave = _ => gone.Cancel();
        RegisterCallback(leave);
        try
        {
            await DialogueService.Play(this, gone.Token, (Speaker.Helmsman, line));
            await UniTask.Delay(DialogueBox.ShadeTime, ignoreTimeScale: true, cancellationToken: gone.Token);   // the dark lifts first
            said();
        }
        catch (OperationCanceledException) { }
        finally
        {
            UnregisterCallback(leave);
            _talking = false;
        }
    }
}
