using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// CardCollection settles and saves the spin once. The pointer and reveal only present that result.
public sealed class LuckyWheel : VisualElement
{
    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly VisualElement _wheel, _chief, _video, _pointer, _overlay, _loot;
    readonly VisualElement[] _arms;
    readonly Button _spin, _back, _claim;
    readonly Label _caption, _clock, _coins, _gems, _chests, _reward;
    readonly VisualElement[] _confetti = new VisualElement[36];
    float _revealTime;
    bool _waiting, _showing;
    System.DateTime _day;
    float _angle, _from, _to, _t = 1f;
    int _landing = -1;
    string _landingCard;
    float Slice => 360f / Mathf.Max(1, _config.wheel.Length);
    bool Turning => _t < 1f;
    bool Busy => Turning || _waiting || _showing;

    public LuckyWheel(CardCollection cards, CardBattleConfig config)
    {
        _cards = cards;
        _config = config;
        styleSheets.Add(Kit.Style("LuckyWheel"));
        AddToClassList("kit");
        AddToClassList("lucky");
        var canvas = Part(this, "lw-canvas");
        RegisterCallback<GeometryChangedEvent>(e =>
        {
            var size = e.newRect.size;
            float scale = Mathf.Min(size.x / 1920, size.y / 1080);
            canvas.style.left = (size.x - 1920) / 2;
            canvas.style.top = (size.y - 1080) / 2;
            canvas.style.scale = new Scale(new Vector3(scale, scale, 1));
        });

        _wheel = Part(canvas, "lw-wheel");
        _arms = new VisualElement[config.wheel.Length];
        for (int i = 0; i < config.wheel.Length; i++) AddPrize(i);
        _angle = -Slice / 2;
        _wheel.style.rotate = new Rotate(_angle);
        Part(canvas, "lw-hub");
        _pointer = Part(canvas, "lw-pointer");

        var wallet = Part(canvas, "lw-wallet");
        _coins = Balance(wallet, "coin");
        _gems = Balance(wallet, "gem");
        _chests = Balance(wallet, "menu-chest");
        _chief = Part(canvas, "lw-chief");
        TextPart(canvas, "lw-title", L.Text("wheel.title"));
        _spin = Kit.Button("", Kit.Role.Green, Kit.Size.Large, RequestSpin);
        _spin.AddToClassList("lw-spin");
        canvas.Add(_spin);
        _video = Part(_spin, "lw-video");
        _caption = TextPart(_spin, "lw-caption");
        _clock = TextPart(canvas, "lw-clock");
        _clock.AddToClassList("body-text--strong");
        _back = Kit.Button("", Kit.Role.Blue, Kit.Size.Icon, Close);
        _back.AddToClassList("lw-back");
        Part(_back, "icon--back").AddToClassList("lw-arrow");
        canvas.Add(_back);

        _overlay = Part(canvas, "lw-shade");
        _overlay.style.display = DisplayStyle.None;
        Color32[] colors = { new(255, 223, 67, 255), new(78, 254, 254, 255), new(255, 102, 154, 255), new(255, 255, 255, 255) };
        for (int i = 0; i < _confetti.Length; i++)
        {
            var chip = _confetti[i] = Part(_overlay, "lw-chip");
            chip.pickingMode = PickingMode.Ignore;
            chip.style.backgroundColor = (Color)colors[i % colors.Length];
        }
        var box = Part(_overlay, "lw-box");
        TextPart(box, "lw-heading", L.Text("wheel.won"));
        _loot = Part(box, "lw-loot");
        _loot.style.backgroundImage = Kit.Glow;
        _reward = TextPart(box, "lw-reward");
        _claim = Kit.Button(L.Text("goals.claim"), Kit.Role.Green, Kit.Size.Large, Dismiss);
        box.Add(_claim);
        RegisterCallback<KeyDownEvent>(e =>
        {
            if (e.keyCode == KeyCode.Escape) { if (_showing) Dismiss(); else Close(); }
            if (e.keyCode == KeyCode.Tab)
            {
                if (_showing) _claim.Focus();
                else if (e.target == _spin || !_spin.enabledSelf) _back.Focus();
                else _spin.Focus();
                e.PreventDefault();
            }
            e.StopPropagation();
        });
        RegisterCallback<AttachToPanelEvent>(_ =>
        {
            _cards.Changed += Refresh;
            Refresh();
            (_spin.enabledSelf ? _spin : _back).Focus();
        });
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Refresh);
        schedule.Execute(Turn).Every(16);
        schedule.Execute(() =>
        {
            if (_day != System.DateTime.Today) Refresh();
            else if (_clock.style.display.value == DisplayStyle.Flex) UpdateClock();
        }).Every(1000);
    }

    static VisualElement Part(VisualElement parent, string cls)
    {
        var part = new VisualElement();
        part.AddToClassList(cls);
        parent.Add(part);
        return part;
    }

    static Label TextPart(VisualElement parent, string cls, string value = "")
    {
        var label = new Label(value) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(cls);
        parent.Add(label);
        return label;
    }

    static Label Balance(VisualElement parent, string icon)
    {
        var pill = Part(parent, "lw-pill");
        Part(pill, "icon--" + icon).AddToClassList("lw-small");
        return TextPart(pill, "lw-value");
    }

    void Close() { if (!Busy) RemoveFromHierarchy(); }

    void Dismiss()
    {
        _showing = false;
        _overlay.style.display = DisplayStyle.None;
        Refresh();
        (_spin.enabledSelf ? _spin : _back).Focus();
    }

    void Refresh()
    {
        _day = System.DateTime.Today;
        _coins.text = _cards.DogCoins.ToString("N0");
        _gems.text = _cards.Gems.ToString("N0");
        _chests.text = _cards.StoredChests.ToString();
        bool free = _cards.WheelFreeLeft > 0;
        int left = _cards.WheelAdsLeft;
        _caption.text = Turning ? L.Text("wheel.spinning") : free ? L.Text("wheel.free")
            : L.Text("wheel.ad", left, _config.wheelAdsPerDay);
        _video.style.display = free || Turning ? DisplayStyle.None : DisplayStyle.Flex;
        _spin.SetEnabled(!Busy && (free || left > 0) && _config.wheel.Length > 0);
        _back.SetEnabled(!Busy);
        bool exhausted = !Busy && !free && left == 0;
        _clock.style.display = exhausted ? DisplayStyle.Flex : DisplayStyle.None;
        if (exhausted) UpdateClock();
    }

    void UpdateClock()
    {
        var now = System.DateTime.Now;
        _clock.text = L.Text("wheel.reset", (now.Date.AddDays(1) - now).ToString(@"hh\:mm\:ss"));
    }

    void RequestSpin()
    {
        if (Busy) return;
        if (_cards.WheelFreeLeft > 0) Spin(false);
        else if (_cards.WheelAdsLeft > 0) SpinForAd().Forget();
    }

    async UniTaskVoid SpinForAd()
    {
        _waiting = true;
        Refresh();
        try
        {
            if (await AdService.ShowRewarded()) Spin(true);
        }
        finally
        {
            _waiting = false;
            Refresh();
        }
    }

    void Spin(bool byAd)
    {
        var (slice, card) = _cards.SpinWheel(byAd);
        if (slice < 0) { Refresh(); return; }
        _landingCard = card;
        float target = -(slice + 0.5f + Random.Range(-0.35f, 0.35f)) * Slice;
        _from = _angle;
        _to = _angle + 5 * 360f + Mathf.Repeat(target - _angle, 360f);
        _t = 0f;
        _landing = slice;
        Light(-1);
        Refresh();
    }

    void Turn(TimerState timer)
    {
        if (_showing) { Celebrate(); return; }
        float bob = Mathf.Sin(Time.unscaledTime * 2.1f);
        _chief.style.translate = new Translate(0, 5f * bob);
        if (!Turning) return;
        _t = Mathf.Min(1f, _t + timer.deltaTime / 3200f);
        _angle = Mathf.Lerp(_from, _to, 1f - Mathf.Pow(1f - _t, 3f));
        _wheel.style.rotate = new Rotate(_angle);
        float edge = Mathf.Repeat(_angle, Slice) / Slice;
        _pointer.style.rotate = new Rotate(-14f * Mathf.Max(0, 1 - edge * 7));
        if (Turning) return;
        _pointer.style.rotate = new Rotate(0f);
        _angle = Mathf.Repeat(_angle, 360f);
        Light(_landing);
        Reveal();
    }

    // Keep decorative motion independent of the random stream used to award prizes.
    void Celebrate()
    {
        if (_revealTime < 0) return;
        float t = Time.unscaledTime - _revealTime;
        if (t >= 1.35f) _revealTime = -1;
        for (int i = 0; i < _confetti.Length; i++)
        {
            float p = Mathf.Clamp01(t / (.85f + .05f * (i % 11)));
            float x = (i % 2 == 0 ? -1 : 1) * (440 + i * 73 % 530) * (1 - (1 - p) * (1 - p));
            float y = 1450 * p * p - (730 + i * 113 % 920) * p;
            var style = _confetti[i].style;
            style.translate = new Translate(x, y);
            style.rotate = new Rotate(i * 37 + 720 * p);
            style.opacity = Mathf.Clamp01((1 - p) * 4);
        }
    }

    void Reveal()
    {
        _showing = true;
        var prize = _config.wheel[_landing].prize;
        _loot.Clear();
        _loot.Add(global::Reveal.Rays());
        var image = PrizeIcon.Of(prize, _config, _landingCard);
        image.AddToClassList("lw-large");
        _loot.Add(image);
        var card = string.IsNullOrEmpty(_landingCard) ? null :
            System.Array.Find(_config.deck, c => c != null && c.id == _landingCard);
        if (card != null)
            _reward.text = L.Text(prize.amount == 1 ? "cards.oneShard" : "cards.shards", CardFace.NameOf(card), prize.amount);
        else
        {
            _reward.text = $"{prize.amount} {PrizeText.Name(prize, _config)}";
        }
        _revealTime = Time.unscaledTime;
        Celebrate();
        _overlay.style.display = DisplayStyle.Flex;
        Refresh();
        _claim.Focus();
    }

    void AddPrize(int index)
    {
        var prize = _config.wheel[index].prize;
        var arm = _arms[index] = Part(_wheel, "lw-arm");
        arm.style.rotate = new Rotate((index + 0.5f) * Slice);
        // The slice is a white picture in the prize's colour, the light and the edge on it another.
        var slice = Part(arm, "lw-slice");
        slice.style.unityBackgroundImageTintColor = _config.wheel[index].color;
        Part(slice, "lw-slice-shade");
        var icon = PrizeIcon.Of(prize, _config);
        arm.Add(icon);
        icon.AddToClassList("lw-item");
        if (prize.kind == PrizeKind.Chest && prize.chest == "great") icon.AddToClassList("lw-great");
        if (prize.kind == PrizeKind.RandomCard)
        {
            var stars = Part(arm, "lw-stars");
            for (int i = 0; i < prize.stars; i++) Part(stars, "icon--prize-star").AddToClassList("lw-star");
        }
        TextPart(arm, "lw-amount", (prize.amount == 1 ? "×" : "") + prize.amount);
    }

    // The slice the wheel stopped on lights up, over its neighbours' edges.
    void Light(int slice)
    {
        for (int i = 0; i < _arms.Length; i++) _arms[i].EnableInClassList("lw-arm--won", i == slice);
        if (slice >= 0) _arms[slice].BringToFront();
    }
}
