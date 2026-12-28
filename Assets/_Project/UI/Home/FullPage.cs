using System;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// A full-screen view that stands under the lobby's one header.
public interface IUnderHeader : ICoversScreen
{
    bool HasHeader { get; }
    void Take(PageHeader header);   // it is in front now: the header is put on it and says what it reads there
}

// A full-screen page (UI_DESIGN, full-screen pages), shown by UISystem.Show<T>() and fed with Bind like any view of it: built once,
// kept when closed, and drawn again only when what it shows has changed since. Its UXML holds the page itself, named "popup". The header
// is not its own: one serves every page, in the lobby and after a battle alike, handed to the page in front (Pages).
public abstract class FullPage : BasePopup, IUnderHeader
{
    protected override EffectType AppearFx => EffectType.None;   // it opens by Kit.OpenPage
    protected override bool CloseWhenClickBackground => false;
    public override bool CloseOnEscape => false;                 // the page hears the key itself: a popup over it comes first

    protected readonly VisualElement Page;
    protected CardCollection Cards;
    protected CardBattleConfig Config;
    protected PageHeader Header;
    readonly int _own;        // what stands in the root besides the page is a popup opened over it
    bool _made;
    (int version, DateTime day) _drawn;

    protected FullPage(VisualElement root) : base(root)
    {
        Page = _popup;
        _own = root.childCount;
        Page.focusable = true;
        Page.RegisterCallback<KeyDownEvent>(e =>
        {
            if (e.keyCode != KeyCode.Escape) return;
            e.StopPropagation();
            Escape();
        });
        Page.schedule.Execute(() =>
        {
            if (Cards == null) return;
            if (_drawn.day != DateTime.Today) Redraw();
            else Tick();
        }).Every(1000);
    }

    // What stands on the page whatever the player has; once, before the first Draw.
    protected abstract void Make();
    // What the player has, as it stands now.
    protected abstract void Draw();
    protected virtual void Tick() { }
    protected virtual void Escape() => Close();
    protected virtual void Focus() => Page.Focus();

    // What the shared header reads over this page.
    public virtual bool HasHeader => true;
    protected virtual string Title => "";
    protected virtual VisualElement TitleIcon => null;
    protected virtual VisualElement TitleExtra => null;
    protected virtual PageHeader.Currency Shown => PageHeader.Currency.All;

    public void Take(PageHeader header)
    {
        Header = header;
        header.Fill(Title, TitleIcon, TitleExtra, Shown);
        Page.Add(header);
        Page.Query<GuideArrow>().ForEach(arrow => arrow.BringToFront());
        if (_made) Page.schedule.Execute(Focus);   // in front again: the keys are its own
    }

    // Answers whether it had to be drawn again. again: it must be, changed or not.
    protected bool Open(CardCollection cards, CardBattleConfig config, bool again = false)
    {
        again |= cards != Cards || _drawn != (cards.Version, DateTime.Today);
        if (Cards != null) Cards.Changed -= Redraw;
        Cards = cards;
        Config = config;
        if (!_made)
        {
            _made = true;
            Make();
        }
        Cards.Changed += Redraw;
        if (again) Redraw();
        Page.schedule.Execute(Focus);
        return again;
    }

    protected void Redraw()
    {
        _drawn = (Cards.Version, DateTime.Today);
        Draw();
    }

    // A popup over the page, gone with it.
    protected void Over(VisualElement popup) => _uiSystem.ShowIn(Root, popup);

    public override void Close() => _uiSystem.Hide(this);

    public override void OnHide()
    {
        if (Cards != null) Cards.Changed -= Redraw;
        while (Root.childCount > _own) Root.RemoveAt(Root.childCount - 1);
        base.OnHide();
    }

    protected static VisualElement Box(VisualElement parent, string cls)
    {
        var box = new VisualElement();
        box.AddToClassList(cls);
        parent?.Add(box);
        return box;
    }
}
