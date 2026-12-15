using UnityEngine;
using UnityEngine.UIElements;

// For a level's script: a bobbing arrow with a word over a card on the hand bar, pointing the player at it. It only
// points; the card stays playable as ever. Shown and hidden by whoever owns it; Tick keeps it on the card.
public sealed class CardPointer
{
    readonly VisualElement _root, _face;
    readonly Label _arrow, _word;
    bool _shown;

    public CardPointer(VisualElement root, VisualElement face, string word)
    {
        _root = root;
        _face = face;
        _arrow = new Label("▼") { pickingMode = PickingMode.Ignore };
        _arrow.style.position = Position.Absolute;
        _arrow.style.fontSize = 36;
        _arrow.style.color = new Color(1f, 0.85f, 0.2f);
        _arrow.style.unityTextOutlineWidth = 1.5f;
        _arrow.style.unityTextOutlineColor = new Color(0.4f, 0.25f, 0f);
        _arrow.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
        _word = new Label(word) { pickingMode = PickingMode.Ignore };
        _word.style.position = Position.Absolute;
        _word.style.fontSize = 20;
        _word.style.unityFontStyleAndWeight = FontStyle.Bold;
        _word.style.color = Color.white;
        _word.style.unityTextOutlineWidth = 1.5f;
        _word.style.unityTextOutlineColor = Color.black;
        _word.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
    }

    public void Show(bool shown)
    {
        if (shown == _shown) return;
        _shown = shown;
        if (shown) { _root.Add(_word); _root.Add(_arrow); }
        else { _word.RemoveFromHierarchy(); _arrow.RemoveFromHierarchy(); }
    }

    public void Tick()
    {
        if (!_shown || _face == null) return;
        Rect r = _face.worldBound;
        Vector2 top = _root.WorldToLocal(new Vector2(r.center.x, r.yMin));
        float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 10f;
        _arrow.style.left = top.x;
        _arrow.style.top = top.y - 4f - bob;
        _word.style.left = top.x;
        _word.style.top = top.y - 44f - bob;
    }
}
