using System;
using UnityEngine;

// The haggler at the chest shop: there only once the player has her card.
public sealed partial class DogIsland
{
    StallHaggler _haggler;
    bool _hagglerIn;

    public void ShowHaggler(bool there)
    {
        if (there && !_haggler) _haggler = StallHaggler.Bring(this, _spots[(int)Building.Chests].node);
        _hagglerIn = there;
        if (_haggler) _haggler.gameObject.SetActive(there && !_folkAway);
    }

    // The camera has come close to this building.
    internal bool CloseTo(Building building) => !_directed && _gone >= 1f && _focus == _spots[(int)building];

    // Words over a head on the island; top as HeadBubble's.
    internal HeadBubble Speak(Func<Vector3?> top, string words) => new(_page, _eye, top, words, words: true, place: OnPage);

    Vector2 OnPage(Vector3 at)
    {
        var seen = _eye.WorldToViewportPoint(at);
        return new Vector2(seen.x * _page.layout.width, (1f - seen.y) * _page.layout.height);
    }
}
