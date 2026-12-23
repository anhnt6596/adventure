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
    public GuideStage(CardBattleMatch match, VisualElement root, float dim = 0.6f, bool still = true)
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
        _arrow = new GuideArrow();
        root.Add(_dim);
        root.Add(_hint);
        root.Add(_arrow);
        _timeScale = Time.timeScale;
        if (still) Time.timeScale = 0f;
    }

    public string Text { set => _hint.Text = value; }

    // Only what is under the face can be touched. Answers where it is on the screen.
    public Rect Light(VisualElement face)
    {
        _dim.style.display = DisplayStyle.Flex;
        return _dim.CutAround(face);
    }

    // The field takes touches again, with nothing dimmed.
    public void Clear() => _dim.style.display = _arrow.style.display = DisplayStyle.None;

    public void PointAt(Vector2 at)
    {
        _arrow.style.display = DisplayStyle.Flex;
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
