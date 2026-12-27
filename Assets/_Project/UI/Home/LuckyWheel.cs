using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// The lucky wheel, a full page (Docs/design/UI_DESIGN.md, Lucky wheel; Docs/ui-mockups/wheel.html): a wheel that carries the prize tiles
// round, with the button at its heart. CardCollection settles and saves the prize the moment a turn is spent; the wheel only shows it,
// however hard it was thrown. All of it hangs on one element, the stand: where that stands, the wheel stands.
public sealed class LuckyWheel : FullPage
{
    const float Size = 912f, Unit = Size / 480f;   // the mockup draws it 480 across
    const float Face = 202f, Seat = 150f;          // the face's radius, and how far out the tiles hang
    static readonly Color Line = new Color32(41, 24, 49, 255);

    VisualElement _stand, _disc, _pointer, _won;
    readonly VisualElement[] _lights = new VisualElement[2];
    RewardSlot[] _tiles = new RewardSlot[0];
    Button _button;
    Label _main, _small;
    VisualElement _video;
    float _angle, _last, _knock, _swing, _tilt, _lean, _frame;
    bool _busy, _hurried;
    int _hung = -1;   // the color of its card the prizes hang for
    (float bearing, float from, float pull, float speed, float at)? _hold;

    int Places => Config.wheel.Length;
    float Slot => 360f / Mathf.Max(1, Places);
    int Bulbs => Places * 2;
    bool Free => Cards.WheelFreeLeft > 0;
    int Left => Cards.WheelFreeLeft + Cards.WheelAdsLeft;

    public LuckyWheel(VisualElement root) : base(root) => Page.styleSheets.Add(Kit.Style("LuckyWheel"));

    protected override string Title => L.Text("wheel.title");

    public void Bind(CardCollection cards, CardBattleConfig config)
    {
        Open(cards, config);
        Kit.OpenPage(Page);
    }

    public override void Close() { if (!_busy) base.Close(); }

    // ---- made once: after that only the disc turns, the tiles ride and the bone is knocked
    protected override void Make()
    {
        _stand = Part(Page, "lucky__stand", PickingMode.Position);
        Drawn(_stand, "lucky__beams", (p, r) =>
        {
            p.fillColor = new Color32(255, 237, 196, 255);
            for (int i = 0; i < 12; i++) Wedge(p, r.center, r.width * .5f, i * 30f, i * 30f + 15f);
        });
        Drawn(_stand, "lucky__whole", (p, r) =>
        {
            Disc(p, r.center + Vector2.up * 7f * Unit, 231f, Line);
            Disc(p, r.center, 229f, new Color32(63, 143, 240, 255), 5f);
            // The light along the rim's upper half.
            p.strokeColor = new Color(1f, 1f, 1f, .2f);
            p.lineWidth = 11f * Unit;
            p.BeginPath();
            p.Arc(r.center, 220f * Unit, 180f, 360f);
            p.Stroke();
        });
        _disc = Drawn(_stand, "lucky__whole", (p, r) =>
        {
            Disc(p, r.center, Face, new Color32(255, 243, 208, 255));
            p.fillColor = new Color32(255, 213, 135, 255);
            for (int i = 0; i < Places; i += 2) Wedge(p, r.center, Face * Unit, (i - .5f) * Slot, (i + .5f) * Slot);
            p.strokeColor = new Color32(217, 154, 76, 255);
            p.lineWidth = 3f * Unit;
            for (int i = 0; i < Places; i++)
            {
                p.BeginPath();
                p.MoveTo(r.center);
                p.LineTo(At(r.center, (i + .5f) * Slot, Face));
                p.Stroke();
            }
            for (int i = 0; i < Bulbs; i++) Disc(p, At(r.center, (i + .5f) * 360f / Bulbs, 215.5f), 6.5f, new Color32(255, 214, 90, 255), 3f);
        });
        _disc.usageHints = UsageHints.DynamicTransform;
        for (int lit = 0; lit < 2; lit++)
        {
            int own = lit;
            _lights[lit] = Drawn(_disc, "lucky__whole", (p, r) =>
            {
                for (int i = own; i < Bulbs; i += 2) Disc(p, At(r.center, (i + .5f) * 360f / Bulbs, 215.5f), 5f, new Color32(255, 251, 230, 255));
            });
        }
        Drawn(_stand, "lucky__whole", (p, r) => Ring(p, r.center, Face, 5f));

        _tiles = new RewardSlot[Places];
        for (int i = 0; i < Places; i++) Hang(i);

        Drawn(_stand, "lucky__heart", (p, r) =>
        {
            Disc(p, r.center + Vector2.up * 8f * Unit, 99f, new Color(Line.r, Line.g, Line.b, .33f));
            Disc(p, r.center, 99f, Line);
            Disc(p, r.center, 94f, new Color32(255, 243, 207, 255));
        });
        _button = Kit.Button("", Kit.Role.Green, Kit.Size.Large, () => Ask().Forget());
        _button.AddToClassList("lucky__button");
        _main = Words(_button, "lucky__main");
        var row = Part(_button, "lucky__row");
        _video = Part(row, "lucky__video");
        _small = Words(row, "lucky__small");
        _stand.Add(_button);
        _button.schedule.Execute(() =>
        {
            float breath = !_busy && Free ? 1f + .045f * Mathf.Sin(Time.unscaledTime * 3.7f) : 1f;
            _button.style.scale = new Scale(new Vector3(breath, breath, 1f));
        }).Every(Kit.EachFrame);

        Drawn(_stand, "lucky__whole", (p, r) => Disc(p, r.center, Face, new Color32(36, 22, 48, 255))).AddToClassList("lucky__dark");
        _pointer = Part(_stand, "lucky__pointer");
        _won = Part(_stand, "lucky__won");
        Page.Add(Kit.CornerBack(Close));

        _stand.RegisterCallback<PointerDownEvent>(Hold);
        _stand.RegisterCallback<PointerMoveEvent>(Pull);
        _stand.RegisterCallback<PointerUpEvent>(e => LetGo(e.pointerId));
        _stand.RegisterCallback<PointerCaptureOutEvent>(e => LetGo(e.pointerId));
        Page.RegisterCallback<PointerDownEvent>(_ => _hurried = true, TrickleDown.TrickleDown);
        _frame = Time.unscaledTime;
        Page.schedule.Execute(Ride).Every(Kit.EachFrame);
    }

    void Hang(int i)
    {
        var prize = Cards.WheelPrize(i);
        int stars = prize.kind == PrizeKind.RandomCard ? prize.stars : 0, many = prize.amount;
        if (stars > 0) prize.amount = 0;   // its stars stand where the number would, the number before them
        var tile = RewardSlot.Of(prize, Config, null, Cards);
        tile.AddToClassList("lucky__tile");
        tile.pickingMode = PickingMode.Ignore;
        tile.usageHints = UsageHints.DynamicTransform;
        if (stars > 0)
        {
            var row = Part(tile, "lucky__stars");
            if (many > 1) Words(row, "lucky__many").text = many + "×";
            for (int s = 0; s < stars; s++) Part(row, "icon--prize-star").AddToClassList("lucky__star");
        }
        if (_tiles[i] == null) _stand.Add(tile);
        else
        {
            _stand.Insert(_stand.IndexOf(_tiles[i]), tile);
            _tiles[i].RemoveFromHierarchy();
        }
        _tiles[i] = tile;
    }

    // A new color of its card changes every prize; a tier of items opened since is told by its tile's colour.
    protected override void Draw()
    {
        if (!_busy)
        {
            bool all = _hung != Cards.WheelColor;
            _hung = Cards.WheelColor;
            for (int i = 0; i < Places; i++)
                if (all || Cards.WheelPrize(i).kind == PrizeKind.Item) Hang(i);
        }
        Settle();
        Dress();
    }

    protected override void Tick() { if (!_busy && Left == 0) Dress(); }

    // ---- the button: free first, then the turns for an ad, then when they come back
    void Dress()
    {
        bool none = !_busy && Left == 0;
        _button.SetEnabled(!_busy && Left > 0);
        Kit.SetRole(_button, none ? Kit.Role.Grey : Kit.Role.Green);
        _button.EnableInClassList("lucky__button--down", _busy);
        _button.EnableInClassList("lucky__button--none", none);
        if (_busy) return;
        _main.text = none ? "" : L.Text("wheel.spin");
        _video.style.display = none || Free ? DisplayStyle.None : DisplayStyle.Flex;
        _small.text = none ? Kit.ResetsIn() : Free ? L.Text("wheel.free") + (Cards.WheelFreeDaily > 1 ? $" {Cards.WheelFreeLeft}/{Cards.WheelFreeDaily}" : "") : $"{Cards.WheelAdsLeft}/{Config.wheelAdsPerDay}";
    }

    async UniTaskVoid Ask()
    {
        if (_busy || Left == 0) return;
        bool byAd = !Free;
        _busy = true;
        Dress();
        try
        {
            if (byAd && !await AdService.ShowRewarded()) return;
            // Pressed, it draws back a little before it goes.
            float from = _angle;
            await During(.3f, t => TurnTo(from - 9f * Mathf.Sin(t * Mathf.PI * .5f)));
            await Spin(byAd, 1);
        }
        finally
        {
            _busy = false;
            Dress();
        }
    }

    async UniTaskVoid Throw(int way)
    {
        _busy = true;
        Dress();
        try { await Spin(false, way); }
        finally
        {
            _busy = false;
            Dress();
        }
    }

    // It runs down a little off the tile's middle, then settles there: which one it is, is never in doubt.
    async UniTask Spin(bool byAd, int way)
    {
        Header.Held = true;
        var (place, given) = Cards.SpinWheel(byAd);
        if (place >= 0)
        {
            float off = Random.Range(-.22f, .22f) * Slot, from = _angle;
            float far = way * (4f * 360f + Mathf.Repeat(way * (-place * Slot + off - from), 360f));
            await During(4.8f, t => TurnTo(from + far * (1f - Mathf.Pow(1f - t, 3.1f))));
            await During(.32f, t => TurnTo(from + far - off * (1f - (1f - t) * (1f - t))));
            _angle = _last = Mathf.Repeat(_angle, 360f);
            await During(.12f, _ => { });
            await Show(place, given);
        }
        Header.Held = false;
    }

    // The tile comes down to the middle, stays to be seen (a tap hurries it), and goes to where it is kept.
    async UniTask Show(int place, string given)
    {
        var prize = Cards.WheelPrize(place);
        _tiles[place].visible = false;
        Page.AddToClassList("lucky--showing");
        _won.Add(Reveal.Rays());
        var slot = RewardSlot.Of(prize, Config, given, Cards);
        slot.AddToClassList("lucky__prize");
        _won.Add(slot);
        var name = Words(_won, "lucky__name");
        name.text = slot.Title;
        await During(.56f, t =>
        {
            float up = Mathf.Clamp01(t / .3f), down = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - .3f) / .5f)), rest = Mathf.Clamp01((t - .8f) / .2f);
            float size = t < .3f ? Mathf.Lerp(.53f, .62f, up) : Mathf.Lerp(.62f, 1.1f, down) - .1f * rest;
            slot.style.translate = new Translate(0f, Mathf.Lerp(Mathf.Lerp(17f - Seat, -12f - Seat, up), 0f, down) * Unit);
            slot.style.scale = new Scale(new Vector3(size, size, 1f));
            name.style.opacity = Mathf.Clamp01((t - .7f) / .3f);
        });
        _hurried = false;
        for (float t = 0f; t < 1.9f && !_hurried; t += Time.unscaledDeltaTime) await UniTask.Yield();
        PrizeFlight.Go(Page, Config, prize, given, slot.worldBound.center, Header.StoreOf(prize.kind));
        _won.Clear();
        _tiles[place].visible = true;
        Page.RemoveFromClassList("lucky--showing");
        await During(.55f, _ => { });
    }

    static async UniTask During(float seconds, System.Action<float> step)
    {
        for (float t = 0f; t < seconds; t += Mathf.Min(Time.unscaledDeltaTime, .05f))
        {
            step(t / seconds);
            await UniTask.Yield();
        }
        step(1f);
    }

    // ---- every frame: the tiles hang from their seats, so they lag behind as the wheel gathers speed and swing on as it stops
    void TurnTo(float next)
    {
        float step = 360f / Bulbs;
        int passed = Mathf.FloorToInt(next / step + .5f) - Mathf.FloorToInt(_angle / step + .5f);
        if (passed != 0) _knock = -Mathf.Sign(passed) * Mathf.Min(24f, 10f + Mathf.Abs(next - _angle) * 2f);
        _angle = next;
    }

    void Ride()
    {
        float dt = Mathf.Clamp(Time.unscaledTime - _frame, .001f, .05f);
        _frame = Time.unscaledTime;
        int beat = Mathf.FloorToInt(Time.unscaledTime / (_won.childCount > 0 ? .14f : .9f)) % 2;
        _lights[0].visible = beat == 0;
        _lights[1].visible = beat == 1;

        float want = Mathf.Clamp((_angle - _last) / dt * .03f, -16f, 16f);
        bool still = _angle == _last && Mathf.Abs(_tilt) < .02f && Mathf.Abs(_lean) < .2f && _swing == 0f && _knock == 0f;
        _last = _angle;
        if (still) return;
        _lean += ((want - _tilt) * 120f - _lean * 9f) * dt;
        _tilt += _lean * dt;
        _swing = _knock != 0f ? _knock : Mathf.Abs(_swing) < .05f ? 0f : _swing * Mathf.Pow(.8f, dt * 60f);
        _knock = 0f;
        Settle();
    }

    void Settle()
    {
        _disc.style.rotate = new Rotate(_angle);
        _pointer.style.rotate = new Rotate(_swing);
        for (int i = 0; i < _tiles.Length; i++)
        {
            var at = At(Vector2.zero, i * Slot + _angle, Seat);
            _tiles[i].style.translate = new Translate(at.x, at.y);
            _tiles[i].style.rotate = new Rotate(_tilt);
        }
    }

    // ---- thrown by hand: with the free turn it follows the finger and a throw spins it; without one it only gives a little and comes back
    float Bearing(Vector2 at)
    {
        var from = at - _stand.worldBound.center;
        return Mathf.Atan2(from.x, -from.y) * Mathf.Rad2Deg;
    }

    void Hold(PointerDownEvent e)
    {
        if (_busy || e.target is VisualElement at && (at == _button || _button.Contains(at))) return;
        _stand.CapturePointer(e.pointerId);
        _hold = (Bearing(e.position), _angle, 0f, 0f, Time.unscaledTime);
    }

    void Pull(PointerMoveEvent e)
    {
        if (_hold is not var (bearing, from, pull, speed, at)) return;
        float now = Bearing(e.position), step = Mathf.DeltaAngle(bearing, now), dt = Mathf.Max(.001f, Time.unscaledTime - at);
        pull += step;
        _hold = (now, from, pull, speed * .6f + step / dt * .4f, Time.unscaledTime);
        TurnTo(from + (Free ? pull : 11f * (float)System.Math.Tanh(pull / 50f)));
    }

    void LetGo(int pointer)
    {
        if (_hold is not var (_, from, _, speed, at)) return;
        _hold = null;
        if (_stand.HasPointerCapture(pointer)) _stand.ReleasePointer(pointer);
        if (Free && Time.unscaledTime - at < .09f && Mathf.Abs(speed) > 140f)
        {
            Throw((int)Mathf.Sign(speed)).Forget();
            return;
        }
        // Let go gently it comes to rest with a tile at the top.
        float now = _angle, rest = Free ? Mathf.Round(now / Slot) * Slot : from;
        During(.26f, t => { if (_hold == null && !_busy) TurnTo(Mathf.Lerp(now, rest, 1f - (1f - t) * (1f - t))); }).Forget();
    }

    // ---- drawing; angles in degrees from the top, clockwise, and radii in the mockup's units
    static Vector2 At(Vector2 middle, float degrees, float radius)
    {
        float a = degrees * Mathf.Deg2Rad;
        return middle + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * (radius * Unit);
    }

    static void Disc(Painter2D p, Vector2 at, float radius, Color fill, float line = 0f)
    {
        p.fillColor = fill;
        p.BeginPath();
        p.Arc(at, radius * Unit, 0f, 360f);
        p.ClosePath();
        p.Fill();
        if (line > 0f) Ring(p, at, radius, line);
    }

    static void Ring(Painter2D p, Vector2 at, float radius, float line)
    {
        p.strokeColor = Line;
        p.lineWidth = line * Unit;
        p.BeginPath();
        p.Arc(at, radius * Unit, 0f, 360f);
        p.ClosePath();
        p.Stroke();
    }

    // radius: in the panel's own units.
    static void Wedge(Painter2D p, Vector2 at, float radius, float from, float to)
    {
        p.BeginPath();
        p.MoveTo(at);
        p.Arc(at, radius, from - 90f, to - 90f);
        p.ClosePath();
        p.Fill();
    }

    static VisualElement Drawn(VisualElement parent, string cls, System.Action<Painter2D, Rect> draw)
    {
        var part = Part(parent, cls);
        part.generateVisualContent += context => draw(context.painter2D, part.contentRect);
        return part;
    }

    static VisualElement Part(VisualElement parent, string cls, PickingMode picking = PickingMode.Ignore)
    {
        var part = new VisualElement { pickingMode = picking };
        part.AddToClassList(cls);
        parent.Add(part);
        return part;
    }

    static Label Words(VisualElement parent, string cls)
    {
        var words = new Label { pickingMode = PickingMode.Ignore };
        words.AddToClassList(cls);
        parent.Add(words);
        return words;
    }
}
