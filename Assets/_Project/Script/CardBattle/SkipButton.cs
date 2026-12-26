using System;
using Core.UI;
using UnityEngine.UIElements;

// The player's way out of a scene, in the screen's upper right corner. It comes in softly a few seconds after it is put up,
// so that the scene has the eye first, and takes no taps before.
public sealed class SkipButton : VisualElement
{
    const long Wait = 2500;   // ms

    public SkipButton(Action skip)
    {
        pickingMode = PickingMode.Ignore;
        styleSheets.Add(Kit.Style("Dialogue"));
        AddToClassList("kit");
        AddToClassList("dialogue-actions");
        AddToClassList("dialogue-actions--away");
        var button = new Button(skip) { text = L.Text("dialogue.skip"), pickingMode = PickingMode.Ignore };
        button.AddToClassList("dialogue-action");
        Add(button);
        schedule.Execute(() =>
        {
            RemoveFromClassList("dialogue-actions--away");
            button.pickingMode = PickingMode.Position;
        }).StartingIn(Wait);
    }
}
