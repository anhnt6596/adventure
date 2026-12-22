#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.UIElements;

// Controls on the game's screen that exist in the Unity editor only, crude on purpose: flat grey, square, a plain
// font and an [EDITOR] mark, so nobody takes one for the game's own. Never dressed by the Kit, never localized.
public static class EditorUi
{
    public static Button Button(string text, Action onClick)
    {
        var b = new Button(onClick);
        Dress(b, text);
        return b;
    }

    // A button made elsewhere (UXML) dressed as one.
    public static void Dress(Button b, string text)
    {
        b.ClearClassList();
        b.text = "[EDITOR] " + text;
        var s = b.style;
        s.unityFontDefinition = FontDefinition.FromFont(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        s.fontSize = 20;
        s.color = Color.black;
        s.backgroundColor = new Color(.75f, .75f, .75f);
        s.unityTextAlign = TextAnchor.MiddleCenter;
        s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 1f;
        s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = Color.black;
        s.paddingTop = s.paddingBottom = 4f;
        s.paddingLeft = s.paddingRight = 10f;
        s.marginRight = 4f;
    }

    // Puts one in the screen's lower left corner.
    public static Button InCorner(Button b)
    {
        b.style.position = Position.Absolute;
        b.style.left = b.style.bottom = 8f;
        return b;
    }
}
#endif
