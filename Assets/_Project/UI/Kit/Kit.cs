using Cysharp.Threading.Tasks;
using System.Threading;
using System;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// Shared V2 controls. Screen-owned text is already localized by the caller.
public static class Kit
{
    public enum Role { Green, Blue, Red, Purple, Grey }
    public enum Size { Large, Medium, Icon, SmallIcon }

    static readonly string[] RoleClasses = { "btn--green", "btn--blue", "btn--red", "btn--purple", "btn--grey" };
    static readonly string[] SizeClasses = { "btn--large", "btn--medium", "btn--icon", "btn--small-icon" };

    // A screen's style sheet, by its name in Resources/Styles.
    public static StyleSheet Style(string name) => AssetService.Get<StyleSheet>("Styles/" + name);

    // For schedule.Every, whatever moves by itself: a step on each frame drawn. A frame's own length would now and then find
    // one a hair short, skip it, and the motion would stutter.
    public const long EachFrame = 1;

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

    // The red dot over the thing's corner: something can be done there now. A button as wide as its text needs the text in
    // a Label of its own: with a child, a button no longer measures its own text.
    public static VisualElement Notice(VisualElement on)
    {
        var dot = new VisualElement { pickingMode = PickingMode.Ignore };
        dot.AddToClassList("notice");
        on.Add(dot);
        return dot;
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
    public static void Price(Button b, string label, string iconClass, int amount, bool shortOf)
    {
        b.text = "";
        b.AddToClassList("btn--price");
        var text = new Label(label) { pickingMode = PickingMode.Ignore };
        text.AddToClassList("btn__label");
        b.Add(text);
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

    // The full-screen page's back button, glued to the bottom-right corner of the screen.
    public static Button CornerBack(Action onClick)
    {
        var b = new Button(onClick);
        b.RemoveFromClassList(UnityEngine.UIElements.Button.ussClassName);
        b.AddToClassList("corner-back");
        b.tooltip = L.Text("kit.back");
        var strip = new VisualElement { pickingMode = PickingMode.Ignore };
        strip.AddToClassList("btn__strip");
        b.Add(strip);
        return b;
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
        var heading = new Label(title);
        heading.AddToClassList("kit-popup__title");
        frame.Add(heading);
        content.AddToClassList("kit-popup__body");
        frame.Add(content);
        if (close != null)
        {
            heading.AddToClassList("kit-popup__title--closable");
            var x = Button("X", Role.Red, Size.Icon, close);
            x.tooltip = L.Text("kit.close");
            x.AddToClassList("kit-popup__close");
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

    // A setting with two values: its name, then the two side by side with the one that holds lit.
    public static VisualElement Choice(string label, string on, string off, Func<bool> get, Action<bool> set)
    {
        var row = new VisualElement();
        row.AddToClassList("choice");
        var name = new Label(label) { pickingMode = PickingMode.Ignore };
        name.AddToClassList("body-text");
        name.AddToClassList("choice__name");
        row.Add(name);
        Button first = null, second = null;
        void Show()
        {
            SetRole(first, get() ? Role.Green : Role.Grey);
            SetRole(second, get() ? Role.Grey : Role.Green);
        }
        first = Button(on, Role.Grey, Size.Medium, () => { set(true); Show(); });
        second = Button(off, Role.Grey, Size.Medium, () => { set(false); Show(); });
        row.Add(first);
        row.Add(second);
        Show();
        return row;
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
// their "+", and the menu button. Keeps its numbers fresh every second while it is up.
public sealed class PageHeader : VisualElement
{
    readonly Label _title, _energy, _coins, _gems;
    readonly VisualElement _menuNotice;
    CardCollection _cards;

    public VisualElement TitleExtra { get; }

    // The gem count, where gems just won fly to.
    public VisualElement Purse => _gems;

    // energy, gems: what those pills' "+" open.
    public PageHeader(string title, Action energy, Action gems)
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
        _coins = Pill(right, "icon--coin", null);
        _gems = Pill(right, "icon--gem", gems);
        var menu = Kit.Button("", Kit.Role.Blue, Kit.Size.Icon);
        menu.AddToClassList("menu-button");
        menu.tooltip = L.Text("kit.menu");
        for (int i = 0; i < 3; i++)
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.AddToClassList("menu-button__bar");
            menu.Add(bar);
        }
        _menuNotice = Kit.Notice(menu);
        _menuNotice.style.display = DisplayStyle.None;
        right.Add(menu);
        Add(right);

        schedule.Execute(Refresh).Every(1000);
    }

    public string Title { set => _title.text = value; }

    public void Show(CardCollection cards)
    {
        _cards = cards;
        Refresh();
    }

    public void Refresh()
    {
        if (_cards == null) return;
        _energy.text = $"{_cards.Energy}/{_cards.EnergyMax}";
        _coins.text = _cards.DogCoins.ToString();
        _gems.text = _cards.Gems.ToString();
        bool hasNotice = _cards.AnyQuestReady || _cards.AnyAchievementReady || _cards.AnyCardReady;
        _menuNotice.style.display = hasNotice ? DisplayStyle.Flex : DisplayStyle.None;
    }

    // plus: what its "+" opens; none, no "+". Answers the label its number goes in.
    public static Label Pill(VisualElement row, string icon, Action plus)
    {
        var pill = new VisualElement();
        pill.AddToClassList("pill");
        var strip = new VisualElement { pickingMode = PickingMode.Ignore };
        strip.AddToClassList("pill__strip");
        pill.Add(strip);
        var image = new VisualElement { pickingMode = PickingMode.Ignore };
        image.AddToClassList("pill__icon");
        image.AddToClassList(icon);
        pill.Add(image);
        var value = new Label();
        value.AddToClassList("pill__value");
        pill.Add(value);
        if (plus != null)
        {
            var add = Kit.Button("+", Kit.Role.Green, Kit.Size.SmallIcon, plus);
            add.AddToClassList("pill__plus");
            add.tooltip = L.Text("kit.refill");
            pill.Add(add);
        }
        row.Add(pill);
        return value;
    }
}
