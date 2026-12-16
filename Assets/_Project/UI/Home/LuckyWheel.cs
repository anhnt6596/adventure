using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// The lucky wheel, over the home screen: the config's slices round a wheel under a pointer at the top. A spin, free
// once a day and then for an ad a few more times, is settled by the collection first; the wheel then turns a few
// times and slows to a stop on the slice it gave, and says what that was.
public sealed class LuckyWheel : VisualElement
{
    const float Size = 360f;
    const float SpinTime = 3.2f;
    const int Turns = 5;

    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly VisualElement _wheel;
    readonly Label _result;
    readonly Button _free, _ad, _close;
    float _angle, _from, _to, _t = 1f;
    int _landing = -1;
    string _landingCard;
    bool _waiting;

    public LuckyWheel(CardCollection cards, CardBattleConfig config)
    {
        _cards = cards;
        _config = config;
        AddToClassList("wheel-dimmer");

        var panel = new VisualElement();
        panel.AddToClassList("wheel-panel");
        Add(panel);

        var title = new Label("Lucky Wheel");
        title.AddToClassList("wheel-title");
        panel.Add(title);

        var stage = new VisualElement();
        stage.AddToClassList("wheel-stage");
        panel.Add(stage);
        _wheel = new VisualElement { pickingMode = PickingMode.Ignore };
        _wheel.style.width = _wheel.style.height = Size;
        _wheel.generateVisualContent += DrawSlices;
        stage.Add(_wheel);
        AddPrizeLabels();
        var pointer = new VisualElement { pickingMode = PickingMode.Ignore };
        pointer.AddToClassList("wheel-pointer");
        pointer.generateVisualContent += DrawPointer;
        stage.Add(pointer);

        _result = new Label(" ");
        _result.AddToClassList("wheel-result");
        panel.Add(_result);

        _free = new Button(() => Spin(false));
        _free.AddToClassList("wheel-button");
        _free.AddToClassList("wheel-button--free");
        panel.Add(_free);
        _ad = new Button(() => SpinForAd().Forget());
        _ad.AddToClassList("wheel-button");
        _ad.AddToClassList("wheel-button--ad");
        panel.Add(_ad);
        _close = new Button(RemoveFromHierarchy) { text = "Close" };
        _close.AddToClassList("wheel-close");
        panel.Add(_close);

        Refresh();
        schedule.Execute(Turn).Every(16);
        // Whatever changes the collection meanwhile (a cheat) shows at once.
        RegisterCallback<AttachToPanelEvent>(_ => _cards.Changed += Refresh);
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Refresh);
    }

    float Slice => 360f / Mathf.Max(1, _config.wheel.Length);
    bool Turning => _t < 1f;

    void Refresh()
    {
        bool busy = Turning || _waiting;
        int free = _cards.WheelFreeLeft, ads = _cards.WheelAdsLeft;
        _free.text = "Spin (free)";
        _free.style.display = free > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _free.SetEnabled(!busy);
        _ad.text = ads > 0 ? $"Watch an ad to spin ({ads} left)" : "No spins left today";
        _ad.style.display = free > 0 ? DisplayStyle.None : DisplayStyle.Flex;
        _ad.SetEnabled(!busy && ads > 0);
        _close.SetEnabled(!busy);
    }

    async UniTaskVoid SpinForAd()
    {
        _waiting = true;
        Refresh();
        bool watched = await AdService.ShowRewarded();
        _waiting = false;
        if (watched) Spin(true);
        else Refresh();
    }

    void Spin(bool byAd)
    {
        var (slice, card) = _cards.SpinWheel(byAd);
        if (slice < 0) { Refresh(); return; }
        _landingCard = card;
        // Clockwise, a few whole turns and on to where the slice's middle sits under the pointer, give or take a
        // little inside the slice.
        float target = -(slice + 0.5f + Random.Range(-0.35f, 0.35f)) * Slice;
        float ahead = Mathf.Repeat(target - _angle, 360f);
        _from = _angle;
        _to = _angle + Turns * 360f + ahead;
        _t = 0f;
        _landing = slice;
        _result.text = " ";
        Refresh();
    }

    void Turn(TimerState timer)
    {
        if (!Turning) return;
        _t = Mathf.Min(1f, _t + timer.deltaTime / 1000f / SpinTime);
        float k = 1f - Mathf.Pow(1f - _t, 3f);
        _angle = Mathf.Lerp(_from, _to, k);
        _wheel.style.rotate = new Rotate(_angle);
        if (Turning) return;
        _angle = Mathf.Repeat(_angle, 360f);
        _result.text = $"You won {PrizeText.Full(_config.wheel[_landing].prize, _config, _landingCard)}!";
        Refresh();
    }

    // The slices, each a wedge in its colour, clockwise from the top.
    void DrawSlices(MeshGenerationContext ctx)
    {
        var p = ctx.painter2D;
        var c = new Vector2(Size * 0.5f, Size * 0.5f);
        float r = Size * 0.5f - 4f;
        for (int i = 0; i < _config.wheel.Length; i++)
        {
            float a0 = -90f + i * Slice, a1 = a0 + Slice;
            p.fillColor = _config.wheel[i].color;
            p.BeginPath();
            p.MoveTo(c);
            p.Arc(c, r, a0, a1);
            p.ClosePath();
            p.Fill();
        }
        p.strokeColor = new Color(0.15f, 0.1f, 0.05f);
        p.lineWidth = 6f;
        p.BeginPath();
        p.Arc(c, r, 0f, 360f);
        p.Stroke();
    }

    // Each slice's prize written along its middle, turning with the wheel.
    void AddPrizeLabels()
    {
        float r = Size * 0.32f;
        for (int i = 0; i < _config.wheel.Length; i++)
        {
            float a = (-90f + (i + 0.5f) * Slice) * Mathf.Deg2Rad;
            var label = new Label(PrizeText.Short(_config.wheel[i].prize, _config)) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("wheel-prize");
            label.style.left = Size * 0.5f + Mathf.Cos(a) * r;
            label.style.top = Size * 0.5f + Mathf.Sin(a) * r;
            label.style.rotate = new Rotate((i + 0.5f) * Slice);
            _wheel.Add(label);
        }
    }

    // A triangle pointing down onto the wheel's top.
    static void DrawPointer(MeshGenerationContext ctx)
    {
        var p = ctx.painter2D;
        var r = ctx.visualElement.contentRect;
        p.fillColor = new Color(0.95f, 0.2f, 0.2f);
        p.strokeColor = Color.white;
        p.lineWidth = 3f;
        p.BeginPath();
        p.MoveTo(new Vector2(r.xMin, r.yMin));
        p.LineTo(new Vector2(r.xMax, r.yMin));
        p.LineTo(new Vector2(r.center.x, r.yMax));
        p.ClosePath();
        p.Fill();
        p.Stroke();
    }
}
