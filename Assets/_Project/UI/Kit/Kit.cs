using Cysharp.Threading.Tasks;
using System.Threading;
using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// Shared V2 controls. Screen-owned text is already localized by the caller.
public static class Kit
{
    public enum Role { Green, Blue, Red, Purple, Grey }
    // Action: the one thing a page is for (promote, level up, unlock). HalfAction: the same, two side by side, and the button or two at a popup's foot. Large: one inside a panel.
    // Medium: in lists. Each is one fixed size, its words shrinking to fit.
    public enum Size { Large, Medium, Icon, SmallIcon, Action, HalfAction }

    static readonly string[] RoleClasses = { "btn--green", "btn--blue", "btn--red", "btn--purple", "btn--grey" };
    static readonly string[] SizeClasses = { "btn--large", "btn--medium", "btn--icon", "btn--small-icon", "btn--action", "btn--half-action" };

    // A screen's style sheet, by its name in Resources/Styles.
    public static StyleSheet Style(string name) => AssetService.Get<StyleSheet>("Styles/" + name);

    // For schedule.Every, whatever moves by itself: a step on each frame drawn. A frame's own length would now and then find
    // one a hair short, skip it, and the motion would stutter.
    public const long EachFrame = 1;
    public const float OpenTime = .25f;   // a page or the menu coming up

    // Every scrolling list: swiped with a finger or the mouse, with no bar.
    public static DragScrollManipulator Swipe(ScrollView view)
    {
        view.verticalScrollerVisibility = view.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        var swipe = new DragScrollManipulator();
        view.AddManipulator(swipe);
        return swipe;
    }

    public static Button Button(string text, Role role, Size size, Action onClick = null)
    {
        var b = new Button(onClick) { text = text };
        Dress(b, role, size);
        return b;
    }

    // A text of several lines in the body font (.body-text), its lines at a reading distance: the font's own is wide
    // apart, and a style sheet has no line height.
    public static string Lines(string text) => string.IsNullOrEmpty(text) ? text : "<line-height=76%>" + text;

    // Anything tapped that is no Button (a slot, a picture): it gives under the finger. Never a bare ClickEvent, which says nothing back.
    // press: false for what only raises a bubble over itself, which is its answer.
    public static void Tap(VisualElement v, Action act, bool press = true)
    {
        if (!press)
        {
            v.RegisterCallback<ClickEvent>(_ => act());
            return;
        }
        void Down(bool on) => v.EnableInClassList("tap--down", on);
        v.RegisterCallback<PointerDownEvent>(_ =>
        {
            Down(true);
            v.schedule.Execute(() => { if (!v.ClassListContains("tap--done")) Down(false); }).StartingIn(300);   // a swipe that began here
        });
        v.RegisterCallback<PointerLeaveEvent>(_ => Down(false));
        v.RegisterCallback<ClickEvent>(_ => After(v, act));
    }

    // Does it once the thing has been seen pressed, however short the tap: for what closes or redraws the thing itself.
    const long PressMs = 90;
    public static void After(VisualElement v, Action act)
    {
        if (v.ClassListContains("tap--done")) return;
        v.AddToClassList("tap--done");
        v.AddToClassList("tap--down");
        v.schedule.Execute(() =>
        {
            v.RemoveFromClassList("tap--done");
            v.RemoveFromClassList("tap--down");
            act();
        }).StartingIn(PressMs);
    }

    // The red dot over the thing's corner: something can be done there now. A button as wide as its text needs the text in
    // a Label of its own: with a child, a button no longer measures its own text.
    public static VisualElement Notice(VisualElement on)
    {
        var dot = new VisualElement { pickingMode = PickingMode.Ignore };
        dot.AddToClassList("notice");
        on.Add(dot);
        return dot;
    }

    // The "+" that leads to more of what it stands at the end of.
    public static Button Plus(Action onClick)
    {
        var b = new Button(onClick) { text = "+" };
        b.RemoveFromClassList(UnityEngine.UIElements.Button.ussClassName);
        b.AddToClassList("plus");
        b.AddToClassList("plus--large");
        return b;
    }

    // A button with no face: only its icon or text, light with a dark edge, straight on what is behind it.
    public static Button FlatButton(string text, Action onClick)
    {
        var b = new Button(onClick) { text = text };
        b.RemoveFromClassList(UnityEngine.UIElements.Button.ussClassName);
        b.AddToClassList("btn-flat");
        return b;
    }

    // A Button made elsewhere (UXML) dressed as a kit button: the theme's own look taken off, the strip added.
    public static void Dress(Button b, Role role, Size size)
    {
        b.RemoveFromClassList(UnityEngine.UIElements.Button.ussClassName);
        b.AddToClassList("btn");
        foreach (var cls in SizeClasses) b.RemoveFromClassList(cls);
        b.AddToClassList(SizeClasses[(int)size]);
        SetRole(b, role);
        if (b.Q(className: "btn__strip") != null) return;
        var strip = new VisualElement { pickingMode = PickingMode.Ignore };
        strip.AddToClassList("btn__strip");
        b.Add(strip);
    }

    public static void SetRole(VisualElement b, Role role)
    {
        foreach (var cls in RoleClasses) b.RemoveFromClassList(cls);
        b.AddToClassList(RoleClasses[(int)role]);
    }

    // What a button says that works so many times a day: its action and the turns left; with none left, when they return.
    public static string Turns(string action, int left, int most) => left > 0 ? $"{action} {left}/{most}" : ResetsIn();

    // The time to midnight, when every daily count starts again.
    public static string ResetsIn()
    {
        var now = System.DateTime.Now;
        return L.Text("goals.reset", (now.Date.AddDays(1) - now).ToString(@"hh\:mm\:ss"));
    }

    // The label, then the darker price box with the currency icon and the amount, red when the player is short.
    // With no label (null) the price is all it says, in the middle and with no box.
    public static void Price(Button b, string label, string iconClass, int amount, bool shortOf)
    {
        b.text = "";
        b.AddToClassList("btn--price");
        b.EnableInClassList("btn--price-only", label == null);
        if (label != null)
        {
            var text = new Label(label) { pickingMode = PickingMode.Ignore };
            text.AddToClassList("btn__label");
            b.Add(text);
        }
        var box = new VisualElement { pickingMode = PickingMode.Ignore };
        box.AddToClassList("btn__price");
        var icon = new VisualElement { pickingMode = PickingMode.Ignore };
        icon.AddToClassList("btn__icon");
        icon.AddToClassList(iconClass);
        box.Add(icon);
        var value = new Label(amount.ToString()) { pickingMode = PickingMode.Ignore };
        value.AddToClassList("btn__amount");
        value.EnableInClassList("btn__amount--short", shortOf);
        box.Add(value);
        b.Add(box);
    }

    // Invite (free special actions): a white light sweeps across the face every 1.76 s, the face flushing brighter
    // while it passes.
    public static void Invite(VisualElement b)
    {
        if (b.ClassListContains("btn--price") || b.ClassListContains("btn--invite")) return;
        new InviteSweep(b);
    }

    // Both are parts laid over the face, moved and faded only: the button itself is never drawn anew for them, and one made
    // or pressed in the middle of a flush keeps its own colour.
    sealed class InviteSweep
    {
        const float Period = 1.76f;

        readonly VisualElement _button, _flush, _shine;

        public InviteSweep(VisualElement button)
        {
            _button = button;
            button.AddToClassList("btn--invite");
            _shine = Part("btn__shine");
            _shine.style.backgroundImage = new StyleBackground(Shine);
            _flush = Part("btn__flush");
            Tick();
            button.schedule.Execute(Tick).Every(EachFrame);
        }

        VisualElement Part(string cls)
        {
            var part = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
            part.AddToClassList(cls);
            _button.Insert(0, part);
            return part;
        }

        void Tick()
        {
            float width = _button.resolvedStyle.width;
            bool active = width > 0f && _button.enabledInHierarchy && !_button.ClassListContains("btn--price");
            float p = active ? Mathf.Repeat(Time.unscaledTime, Period) / Period : 0f;
            float across = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3125f, 0.8125f, p));
            _shine.style.translate = new Translate(active ? Mathf.Lerp(-160f, width + 160f, across) : -160f, 0f);
            _flush.style.opacity = p < 0.5625f
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.5625f, p))
                : Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.5625f, 1f, p));
        }
    }

    // The menu button's face: a blue button with the bone that stands in the middle of the ring it opens. The same on the
    // lobby and in every page's header.
    public static void DressMenu(Button b)
    {
        Dress(b, Role.Blue, Size.Icon);
        b.AddToClassList("menu-button");
        b.tooltip = L.Text("kit.menu");
        var bone = new VisualElement { pickingMode = PickingMode.Ignore };
        bone.AddToClassList("menu-button__bone");
        b.Add(bone);
    }

    // Something opening: step(0) at once, step(1) at the end. The first pictures of a new screen are slow to make, so the clock starts
    // only after them, and a slow one later on counts as a short one: the motion is seen from its very start and never jumps ahead.
    public static IVisualElementScheduledItem Play(VisualElement on, float seconds, Action<float> step, Action done = null)
    {
        const int Held = 2;
        const float Longest = 1f / 30f;
        int pictures = 0;
        float last = 0f, passed = 0f;
        IVisualElementScheduledItem motion = null;
        step(0f);
        motion = on.schedule.Execute(() =>
        {
            float now = Time.unscaledTime;
            if (pictures++ >= Held) passed += Mathf.Min(now - last, Longest);
            last = now;
            float t = Mathf.Clamp01(passed / seconds);
            step(t);
            if (t < 1f) return;
            motion.Pause();
            done?.Invoke();
        }).Every(EachFrame);
        return motion;
    }

    static readonly Color Gained = new Color32(0x2f, 0xa8, 0x3a, 255);
    static readonly System.Text.RegularExpressions.Regex Number = new(@"\d+([.,]\d+)?");

    // A number that has just gone up: it runs from the old words to the new, green and jumping, then is as before. Only the letters
    // move, the frame round them never. Words with no number in them only jump.
    public static IVisualElementScheduledItem CountUp(Label label, string from, string to)
    {
        const float Seconds = .5f, Run = .6f, Jump = .3f;
        var (before, after) = (Number.Match(from), Number.Match(to));
        float low = 0f, high = 0f;
        bool runs = before.Success && after.Success && float.TryParse(before.Value, out low) && float.TryParse(after.Value, out high);
        string format = after.Groups[1].Success ? "0." + new string('0', after.Groups[1].Length - 1) : "0";
        return Play(label, Seconds, t =>
        {
            float run = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / Run), 3f);
            label.text = !runs || run >= 1f ? to
                : to.Substring(0, after.Index) + Mathf.Lerp(low, high, run).ToString(format) + to.Substring(after.Index + after.Length);
            label.style.scale = new Scale(Vector2.one * (1f + Jump * Mathf.Sin(Mathf.PI * Mathf.Sqrt(t))));
            label.style.color = t < Run ? Gained : StyleKeyword.Null;   // its style eases it back
        }, () =>
        {
            label.style.scale = StyleKeyword.Null;
            label.style.color = StyleKeyword.Null;
        });
    }

    // A full-screen page coming up: what is in it, a little too large, settles to its size. The header, the back button and the menu
    // button belong to the screen, not to the page: they stand still and the page passes under them. Closing has no motion.
    public static void OpenPage(VisualElement page, Action settled = null)
    {
        const float From = 1.1f;
        if (Opening.TryGetValue(page, out var stop)) stop();   // closed before it had settled
        static bool Still(VisualElement part) => part is PageHeader or GuideArrow || part.ClassListContains("corner-back");
        var all = page.Children().ToList();
        var parts = all.Where(part => !Still(part)).ToList();
        foreach (var part in all) if (part is PageHeader) part.BringToFront();
        foreach (var part in all) if (part is GuideArrow) part.BringToFront();   // over the header too
        // About the middle of the page, set as soon as a part has its place, so that it is right in the first picture already.
        void Center(VisualElement part)
        {
            var middle = page.contentRect.size * .5f;
            if (float.IsNaN(part.layout.x) || float.IsNaN(middle.x)) return;
            part.style.transformOrigin = new TransformOrigin(middle.x - part.layout.x, middle.y - part.layout.y);
        }
        void Placed(GeometryChangedEvent e) => Center((VisualElement)e.currentTarget);
        foreach (var part in parts)
        {
            Center(part);
            part.RegisterCallback<GeometryChangedEvent>(Placed);
        }
        void Rest()
        {
            Opening.Remove(page);
            foreach (var part in parts)
            {
                part.UnregisterCallback<GeometryChangedEvent>(Placed);
                part.style.scale = StyleKeyword.Null;
                part.style.transformOrigin = StyleKeyword.Null;
            }
        }
        var motion = Play(page, OpenTime, t =>
        {
            float left = 1f - t, scale = Mathf.Lerp(From, 1f, 1f - left * left * left * left);
            foreach (var part in parts) part.style.scale = new Scale(new Vector3(scale, scale, 1f));
        }, () =>
        {
            Rest();
            settled?.Invoke();
        });
        Opening[page] = () => { motion.Pause(); Rest(); };
    }

    static readonly Dictionary<VisualElement, Action> Opening = new Dictionary<VisualElement, Action>();   // the pages coming up now

    // The full-screen page's back button, glued to the bottom-right corner of the screen.
    // To the one before (-1) or after (1), at the side of what is shown; where it stands is the screen's own.
    public static Button SideArrow(int direction, Action onClick)
    {
        var b = FlatButton("", onClick);
        b.AddToClassList("side-arrow");
        b.EnableInClassList("side-arrow--previous", direction < 0);
        var chevron = new VisualElement { pickingMode = PickingMode.Ignore };
        chevron.AddToClassList("side-arrow__chevron");
        b.Add(chevron);
        return b;
    }

    public static Button CornerBack(Action onClick)
    {
        var b = new Button(onClick);
        b.RemoveFromClassList(UnityEngine.UIElements.Button.ussClassName);
        b.AddToClassList("corner-back");
        b.tooltip = L.Text("kit.back");
        return b;
    }

    // A window coming up: a little too small and clear, it grows to its size, a touch past it and back. Every popup window opens so,
    // each time it comes on the screen; one that is only shown again calls Zoom itself.
    public static void ZoomIn(VisualElement window) => window.RegisterCallback<AttachToPanelEvent>(_ => Zoom(window));

    public static void Zoom(VisualElement window)
    {
        const float From = .92f, Past = 2.2f;
        Play(window, OpenTime, t =>
        {
            float p = t - 1f;
            float size = Mathf.LerpUnclamped(From, 1f, 1f + (Past + 1f) * p * p * p + Past * p * p);
            window.style.scale = t < 1f ? new Scale(new Vector3(size, size, 1f)) : StyleKeyword.Null;
            window.style.opacity = t < 1f ? Mathf.Min(1f, 2f * t) : StyleKeyword.Null;
        });
    }

    // Returns the overlay. The caller owns dismissal and supplies the body, including any action row.
    public static VisualElement Popup(string title, VisualElement content, Action close = null)
    {
        var overlay = new VisualElement();
        overlay.AddToClassList("kit");
        overlay.AddToClassList("kit-dimmer");
        var frame = new VisualElement();
        frame.AddToClassList("kit-popup");
        overlay.Add(frame);
        ZoomIn(frame);
        var heading = new Label(title);
        heading.AddToClassList("kit-popup__title");
        frame.Add(heading);
        content.AddToClassList("kit-popup__body");
        frame.Add(content);
        if (close != null)
        {
            heading.AddToClassList("kit-popup__title--closable");
            Button x = null;
            x = Button("", Role.Red, Size.Icon, () => After(x, close));
            x.tooltip = L.Text("kit.close");
            x.AddToClassList("kit-popup__close");
            for (int i = 0; i < 2; i++)
            {
                var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                bar.AddToClassList("kit-popup__cross");
                x.Add(bar);
            }
            frame.Add(x);
        }
        return overlay;
    }

    // A soft round light, white in the middle fading to nothing at the edge; tinted where it is used.
    public static Texture2D Glow
    {
        get
        {
            if (_glow != null) return _glow;
            const int size = 128;
            _glow = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = "KitGlow", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / (size * 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, r));
            }
            _glow.SetPixels32(pixels);
            _glow.Apply();
            return _glow;
        }
    }

    // White at the bottom, fading to nothing at the top; tinted where it is used.
    public static Texture2D Rise
    {
        get
        {
            if (_rise != null) return _rise;
            const int size = 64;
            _rise = new Texture2D(1, size, TextureFormat.RGBA32, false)
                { name = "KitRise", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                _rise.SetPixel(0, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, y / (size - 1f))));
            _rise.Apply();
            return _rise;
        }
    }

    // The Invite light: clear at both sides, bright in the middle.
    static Texture2D Shine
    {
        get
        {
            if (_shineTexture != null) return _shineTexture;
            const int size = 32;
            _shineTexture = new Texture2D(size, 1, TextureFormat.RGBA32, false)
                { name = "KitShine", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < size; x++)
                _shineTexture.SetPixel(x, 0, new Color(1f, 1f, 1f, 0.75f * (1f - Mathf.Abs(x + 0.5f - size * 0.5f) / (size * 0.5f))));
            _shineTexture.Apply();
            return _shineTexture;
        }
    }

    static Texture2D _glow, _rise, _shineTexture;

    // A setting's row: its icon, its name, then what sets it.
    static VisualElement Setting(string label, string icon, VisualElement control)
    {
        var row = new VisualElement();
        row.AddToClassList("choice");
        if (icon != null)
        {
            var picture = new VisualElement { pickingMode = PickingMode.Ignore };
            picture.AddToClassList("choice__icon");
            picture.AddToClassList(icon);
            row.Add(picture);
        }
        var name = new Label(label) { pickingMode = PickingMode.Ignore };
        name.AddToClassList("body-text--strong");
        name.AddToClassList("choice__name");
        row.Add(name);
        row.Add(control);
        return row;
    }

    // A setting with two values, both in sight in one frame, the one that holds lit.
    public static VisualElement Choice(string label, string first, string second, Func<bool> get, Action<bool> set, string icon = null)
    {
        var pick = new VisualElement();
        pick.AddToClassList("pick");
        var sides = new Button[2];
        void Show()
        {
            for (int i = 0; i < 2; i++) sides[i].EnableInClassList("pick__side--on", get() == (i == 0));
        }
        for (int i = 0; i < 2; i++)
        {
            bool value = i == 0;
            var side = sides[i] = FlatButton(value ? first : second, () => { set(value); Show(); });
            side.AddToClassList("pick__side");
            pick.Add(side);
        }
        Show();
        return Setting(label, icon, pick);
    }

    // A setting that is on or off: a block that slides across, green when on.
    public static VisualElement Switch(string label, string on, string off, Func<bool> get, Action<bool> set, string icon = null)
    {
        Button slide = null;
        var word = new Label { pickingMode = PickingMode.Ignore };
        void Show()
        {
            slide.EnableInClassList("switch--on", get());
            word.text = get() ? on : off;
        }
        slide = FlatButton("", () => { set(!get()); Show(); });
        slide.AddToClassList("switch");
        word.AddToClassList("switch__word");
        slide.Add(word);
        var knob = new VisualElement { pickingMode = PickingMode.Ignore };
        knob.AddToClassList("switch__knob");
        slide.Add(knob);
        Show();
        return Setting(label, icon, slide);
    }

    // An element's opacity over so many seconds, whatever the game's speed.
    public static async UniTask Fade(VisualElement element, float from, float to, float seconds, CancellationToken token)
    {
        for (float t = 0f; t < seconds; t += Mathf.Min(Time.unscaledDeltaTime, .06f))
        {
            element.style.opacity = Mathf.SmoothStep(from, to, t / seconds);
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
        element.style.opacity = to;
    }
}

// A full-screen page's header (UI_DESIGN Menu, Cards page): the page title with room after it, the currencies with
// their "+", and the menu button. The same header over every page, which only gives it a title and says which currencies it shows.
// Keeps its numbers fresh every second while it is up.
public sealed class PageHeader : VisualElement
{
    [Flags] public enum Currency { Energy = 1, Coins = 2, Gems = 4, All = 7 }

    // A popup that spends something: while it is on top that stands out over its dark, in its usual place (Pages).
    public interface ISpends { Currency Spends { get; } }

    readonly Label _title, _energy, _next, _coins, _gems;
    readonly VisualElement _menuNotice;
    readonly Button _menu;
    CardCollection _cards;

    public VisualElement TitleExtra { get; }

    // The gem count, where gems just won fly to.
    public VisualElement Purse => _gems;

    // Where a prize just won is kept: its count, or the menu for what has none here.
    public VisualElement StoreOf(PrizeKind kind) => kind switch
    {
        PrizeKind.DogCoin => _coins,
        PrizeKind.Gems => _gems,
        PrizeKind.Energy => _energy,
        PrizeKind.Xp => null,   // counted on the island, not here
        _ => _menu
    };

    // energy, coins, gems: what those pills open.
    public PageHeader(string title, Action energy, Action coins, Action gems)
    {
        AddToClassList("kit");
        AddToClassList("page-header");
        var strip = new VisualElement { pickingMode = PickingMode.Ignore };
        strip.AddToClassList("page-header__strip");
        Add(strip);

        var left = new VisualElement();
        left.AddToClassList("page-header__title-row");
        _title = new Label(title);
        _title.AddToClassList("page-header__title");
        left.Add(_title);
        TitleExtra = new VisualElement();
        TitleExtra.AddToClassList("page-header__extra");
        left.Add(TitleExtra);
        Add(left);

        var right = new VisualElement();
        right.AddToClassList("page-header__currencies");
        _energy = Pill(right, "icon--energy", energy);
        _next = new Label { pickingMode = PickingMode.Ignore };
        _next.AddToClassList("pill__next");
        _energy.parent.Add(_next);
        _coins = Pill(right, "icon--coin", coins);
        _gems = Pill(right, "icon--gem", gems);
        _menu = new Button();
        Kit.DressMenu(_menu);
        _menuNotice = Kit.Notice(_menu);
        _menuNotice.style.display = DisplayStyle.None;
        right.Add(_menu);
        Add(right);

        schedule.Execute(Refresh).Every(1000);
    }

    public string Title { set => _title.text = value; }

    // The numbers stay as they are while a prize already counted in is still to be shown. The next page to fill it lets go.
    public bool Held
    {
        set
        {
            _held = value;
            Refresh();
        }
    }

    bool _held;
    VisualElement _icon;

    // The one header stands still while the pages change under it: each only says what it reads there. shown: the currencies the page
    // shows, the others hidden. bare: over the lobby, the pills and the menu button alone, in the same places.
    public void Fill(string title, VisualElement icon = null, VisualElement extra = null, Currency shown = Currency.All, bool bare = false)
    {
        Lifted = false;
        _shown = shown;
        _title.parent.style.visibility = StyleKeyword.Null;
        _menu.style.visibility = StyleKeyword.Null;
        Held = false;
        Title = title;
        _icon?.RemoveFromHierarchy();
        _icon = icon;
        if (icon != null) _title.parent.Insert(0, icon);
        TitleExtra.Clear();
        if (extra != null) TitleExtra.Add(extra);
        Pills(shown, shown);
        Bare(bare);
    }

    // Over a popup: these alone to be seen, each where it is on the page underneath. Fill ends it.
    public void Lift(Currency seen)
    {
        Lifted = true;
        Pills(_shown | seen, seen);
        Bare(true);
        _title.parent.style.visibility = Visibility.Hidden;
        _menu.style.visibility = Visibility.Hidden;
        Refresh();
    }

    public bool Lifted { get; private set; }
    Currency _shown = Currency.All;

    // placed: those that take their room; seen: those of them that show.
    void Pills(Currency placed, Currency seen)
    {
        foreach (var (value, currency) in new[] { (_energy, Currency.Energy), (_coins, Currency.Coins), (_gems, Currency.Gems) })
        {
            value.parent.style.display = (placed & currency) != 0 ? DisplayStyle.Flex : DisplayStyle.None;
            value.parent.style.visibility = (seen & currency) != 0 ? StyleKeyword.Null : Visibility.Hidden;
        }
    }

    void Bare(bool bare)
    {
        EnableInClassList("page-header--bare", bare);
        foreach (var part in new[] { this, _title.parent, TitleExtra, _title, _menu.parent })
            part.pickingMode = bare ? PickingMode.Ignore : PickingMode.Position;
    }

    public void Show(CardCollection cards)
    {
        _cards = cards;
        Refresh();
    }

    public void Refresh()
    {
        if (_cards == null || _held) return;
        _energy.text = $"{_cards.Energy}/{_cards.EnergyMax}";
        float next = _cards.NextEnergyIn;
        _next.text = next > 0f ? $"{(int)next / 60}:{(int)next % 60:00}" : "";
        _coins.text = _cards.DogCoins.ToString("N0");
        _gems.text = _cards.Gems.ToString("N0");
        bool hasNotice = _cards.AnyQuestReady || _cards.AnyAchievementReady || _cards.AnyCardReady;
        _menuNotice.style.display = hasNotice ? DisplayStyle.Flex : DisplayStyle.None;
    }

    // plus: what a tap on it opens; none, no "+". Answers the label its number goes in.
    public static Label Pill(VisualElement row, string icon, Action plus)
    {
        var pill = plus != null ? new Button(plus) : new VisualElement();
        pill.RemoveFromClassList(Button.ussClassName);
        pill.AddToClassList("pill");
        var strip = new VisualElement { pickingMode = PickingMode.Ignore };
        strip.AddToClassList("pill__strip");
        pill.Add(strip);
        var image = new VisualElement { pickingMode = PickingMode.Ignore };
        image.AddToClassList("pill__icon");
        image.AddToClassList(icon);
        pill.Add(image);
        var value = new Label { pickingMode = PickingMode.Ignore };
        value.AddToClassList("pill__value");
        pill.Add(value);
        if (plus != null)
        {
            var add = new Label("+") { pickingMode = PickingMode.Ignore };
            add.AddToClassList("plus");
            pill.tooltip = L.Text("kit.refill");
            pill.Add(add);
        }
        row.Add(pill);
        return value;
    }
}
