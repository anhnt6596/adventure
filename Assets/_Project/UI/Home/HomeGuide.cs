using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// A home-screen tutorial: everything dims but the one thing to tap next, with an arrow on it and a box of text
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
    readonly GuideArrow _arrow;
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
        _arrow = new GuideArrow();
        Add(_arrow);

        schedule.Execute(Step).Every(Kit.EachFrame);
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
        if (target == null || target.panel == null || !(target.worldBound.width > 0f))
        {
            // Nothing to point at this frame (a page still laying out, or the target hidden): out of the way, never a wall.
            _dim.style.display = _speaker.style.display = _arrow.style.display = DisplayStyle.None;
            return;
        }
        if (target != _shown)
        {
            _shown = target;
            Home.Reveal(target);
        }

        Rect local = _dim.CutAround(target);
        _dim.style.display = _speaker.style.display = _arrow.style.display = DisplayStyle.Flex;
        if (_hintKey != hintKey)
        {
            _speaker.Text = L.Text(hintKey);
            _hintKey = hintKey;
        }
        // The hint stands in the half of the screen the target is not in.
        _speaker.Place(top: local.center.y > layout.height * 0.5f);
        // The arrow above the target, or below it when it sits too near the top.
        bool below = local.y < 110f;
        float gap = 8f + GuideArrow.Bob;
        _arrow.PointAt(new Vector2(local.center.x, below ? local.yMax + gap : local.y - gap), up: below);
    }
}
