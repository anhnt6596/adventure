using UnityEngine;
using UnityEngine.UIElements;

// The fishing boat by the island: a tap on the boat or its label shows what the bucket holds, the next one takes it all.
public partial class HomeView
{
    const int CoinsFlown = 5;
    BucketTag _bucket;

    void RaiseFisher()
    {
        var page = _pages[Page.Battle].page;
        if (_bucket == null)
        {
            page.Add(_bucket = new BucketTag(_config, TapBucket));
            // A press anywhere else puts the bubble away.
            page.RegisterCallback<PointerDownEvent>(e =>
            {
                if (!_bucket.IsOpen || e.target is VisualElement on && (on == _bucket || _bucket.Contains(on))) return;
                if (_dogIsland && e.target == page && _dogIsland.BuildingAt(e.localPosition) == DogIsland.Building.Fishing) return;
                CloseBucket();
            }, TrickleDown.TrickleDown);
            _root.schedule.Execute(ShowBucket).Every(1000);   // it fills with the clock
        }
        _dogIsland.Hang(DogIsland.Building.Fishing, _bucket);
        ShowBucket();
    }

    // The island, the camera going to where the card is at work there.
    internal void Visit(CardDef card)
    {
        Show(Page.Battle);
        if (_dogIsland) _dogIsland.Focus(card.kind == CardKind.Haggler ? DogIsland.Building.Chests : DogIsland.Building.Fishing);
    }

    void ShowBucket()
    {
        if (_bucket == null || _cards == null || !_dogIsland || _page != Page.Battle) return;
        var fisher = _cards.Fisher;
        if (fisher == null)
        {
            _bucket.Close();
            _bucket.style.display = DisplayStyle.None;
            _dogIsland.ShowFisher(null);
            return;
        }
        var held = _cards.BucketHeld(fisher);
        int catches = _cards.BucketCatches(fisher), size = _cards.BucketSize(fisher);
        _dogIsland.ShowFisher(held, catches / (float)size);
        _bucket.Show(held, catches, size, _cards.NextCatchIn(fisher), _cards);
    }

    void CloseBucket()
    {
        if (_bucket == null || !_bucket.IsOpen) return;
        _bucket.Close();
        ShowBucket();
    }

    void TapBucket()
    {
        var fisher = _cards?.Fisher;
        if (fisher == null) return;
        if (!_bucket.IsOpen)
        {
            _bucket.Open();
            ShowBucket();
            return;
        }
        if (_cards.BucketCatches(fisher) == 0) { CloseBucket(); return; }

        var held = _cards.BucketHeld(fisher);
        int at = 0;
        foreach (var place in _bucket.Places)
        {
            if (at >= held.Count) break;
            var prize = held[at];
            var store = prize.kind switch
            {
                PrizeKind.DogCoin => (VisualElement)_coins,
                PrizeKind.Gems => _gems,
                _ => MenuButtonHere
            };
            for (int i = 0; i < (prize.kind == PrizeKind.DogCoin ? CoinsFlown : 1); i++)
                PrizeFlight.Go(_root, PrizeIcon.Of(prize, _config), place, store, .07f * at + .06f * i);
            at++;
        }
        _bucket.Close();
        _cards.EmptyBucket(fisher);
    }
}
