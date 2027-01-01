using System;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The screen of a guide in battle: the world stands still, everything dims but one thing, an arrow points and a line
// says what to do. Disposing of it lets the world run on.
public sealed class GuideStage : IDisposable
{
    readonly CardBattleMatch _match;
    readonly VisualElement _root;
    readonly DimmerCutout _dim;
    readonly GuideSpeaker _hint;
    readonly GuideArrow _arrow;
    readonly float _timeScale;
    readonly bool _still;

    // still: the world stops meanwhile; not needed before a fight, when nothing moves of itself.
    public const float Dark = 0.87f;   // how dark all but the thing to tap is, in every lesson
    public GuideStage(CardBattleMatch match, VisualElement root, float dim = Dark, bool still = true)
    {
        _still = still;
        _match = match;
        _root = root;
        _dim = new DimmerCutout { pickingMode = PickingMode.Position };
        _dim.StretchToParentSize();
        _dim.SetAlpha(dim);
        // The hint stands at the top of the screen, clear of the hand bar and of the field's build ground.
        _hint = new GuideSpeaker();
        _hint.Place(top: true);
        _arrow = new GuideArrow { Shown = false };
        root.Add(_dim);
        root.Add(_hint);
        root.Add(_arrow);
        _timeScale = Time.timeScale;
        if (still) Time.timeScale = 0f;
    }

    public string Text { set => _hint.Text = value; }

    // Only what is under the face can be touched. Answers where it is on the screen. The arrow and the line come once
    // it is dark all round.
    public Rect Light(VisualElement face)
    {
        _dim.style.display = DisplayStyle.Flex;
        var at = _dim.CutAround(face);
        _hint.style.display = _dim.Dark ? DisplayStyle.Flex : DisplayStyle.None;
        _lit = _dim.Dark;
        return at;
    }

    bool _lit = true;   // the light is on what is pointed at, or nothing is dimmed

    // The field takes touches again, with nothing dimmed, and the arrow at a place on it, if anywhere. Told in one go: put
    // away and brought back every frame, the arrow would begin its drop anew each time and never be seen.
    public void Clear(Vector2? at = null)
    {
        _dim.ClearCutout();
        _dim.style.display = DisplayStyle.None;
        _hint.style.display = DisplayStyle.Flex;
        _lit = true;
        if (at is Vector2 tip) PointAt(tip);
        else _arrow.Shown = false;
    }

    // Over a spot of the field, hopping.
    public Vector2 Over(Vector3 world) => OnScreen(world) + Vector2.down * GuideArrow.Bob;

    public void PointAt(Vector2 at)
    {
        _arrow.Shown = _lit;
        _arrow.PointAt(at);
    }

    public Vector2 OnScreen(Vector3 world) =>
        _root.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, world, _match.View));

    public void Dispose()
    {
        _dim.RemoveFromHierarchy();
        _hint.RemoveFromHierarchy();
        _arrow.RemoveFromHierarchy();
        if (_still) Time.timeScale = _match.State == MatchState.Playing ? _timeScale : 1f;
    }
}
