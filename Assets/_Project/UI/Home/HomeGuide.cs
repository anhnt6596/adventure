using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// A home-screen tutorial: everything dims but the one thing to tap next, with an arrow on it and the guide dog
// saying what to do. What that is
// comes from the screen as it stands each frame (Next), so a menu closed or a page changed just points back. Once
// Done, it is marked played in the collection and goes.
public abstract class HomeGuide : VisualElement
{
    protected readonly HomeView Home;
    protected readonly CardCollection Cards;
    readonly string _id;
    readonly DimmerCutout _dim;
    readonly GuideSpeaker _speaker;
    readonly Label _arrow;
    string _hintKey;
    VisualElement _shown;   // the target last pointed at: scrolled to once, when it changes

    protected HomeGuide(HomeView home, CardCollection cards, string id)
    {
        Home = home;
        Cards = cards;
        _id = id;
        pickingMode = PickingMode.Ignore;
        style.position = Position.Absolute;
        style.left = style.right = style.top = style.bottom = 0;

        _dim = new DimmerCutout { pickingMode = PickingMode.Position };
        _dim.style.position = Position.Absolute;
        _dim.style.left = _dim.style.right = _dim.style.top = _dim.style.bottom = 0;
        _dim.SetAlpha(0.6f);
        Add(_dim);
        _speaker = new GuideSpeaker();
        Add(_speaker);
        _arrow = new Label("▼") { pickingMode = PickingMode.Ignore };
        _arrow.AddToClassList("tutorial-arrow");
        Add(_arrow);

        schedule.Execute(Step).Every(16);
    }

    protected abstract bool Done { get; }

    // Played through: what comes after it, if anything.
    protected virtual void Finished() { }

    // What to tap now, and what to say over it.
    protected abstract (VisualElement target, string hintKey) Next();

    void Step()
    {
        if (Done)
        {
            // Off the screen before it is marked: marking redraws the home screen, which may start the next guide.
            RemoveFromHierarchy();
            Cards.MarkTutorial(_id);
            Finished();
            return;
        }

        var (target, hintKey) = Next();
        if (target == null || target.panel == null || float.IsNaN(target.worldBound.width))
        {
            // Nothing to point at this frame (a page still laying out): out of the way, never a wall.
            _dim.style.display = _speaker.style.display = _arrow.style.display = DisplayStyle.None;
            return;
        }
        if (target != _shown)
        {
            _shown = target;
            Home.Reveal(target);
        }

        Rect r = target.worldBound;
        Rect local = new Rect(this.WorldToLocal(r.position), r.size);
        _dim.SetCutout(new Rect(local.x - 6f, local.y - 6f, local.width + 12f, local.height + 12f), 12f);
        float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 10f;
        _dim.style.display = _speaker.style.display = _arrow.style.display = DisplayStyle.Flex;
        if (_hintKey != hintKey)
        {
            _speaker.Text = L.Text(hintKey);
            _hintKey = hintKey;
        }
        // The dog speaks from the half of the screen the target is not in.
        _speaker.Place(top: local.center.y > layout.height * 0.5f);
        // The arrow above the target, or below it when it sits too near the top.
        bool below = local.y < 110f;
        _arrow.text = below ? "▲" : "▼";
        _arrow.style.left = local.center.x;
        _arrow.style.top = below ? local.yMax + 8f + bob : local.y - 48f - bob;
    }
}
