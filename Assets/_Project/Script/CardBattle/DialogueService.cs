using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;

public static class DialogueService
{
    // A run of lines, one after the other; done when they are read or skipped.
    public static UniTask Play(VisualElement root, CancellationToken ct,
        params (TroopFigure figure, string speakerKey, bool right, string textKey)[] lines) =>
        Play(root, ct, Array.ConvertAll(lines, l => (new Speaker(CardPortrait.Of(l.figure), l.speakerKey, l.right), l.textKey)));

    public static async UniTask Play(VisualElement root, CancellationToken ct, params (Speaker who, string textKey)[] lines)
    {
        ct.ThrowIfCancellationRequested();
        using var box = new DialogueBox(root);
        using var both = CancellationTokenSource.CreateLinkedTokenSource(ct, box.Skipped);
        try
        {
            foreach (var line in lines)
                await box.Say(line.who, line.textKey, both.Token);
        }
        catch (OperationCanceledException) when (box.Skipped.IsCancellationRequested && !ct.IsCancellationRequested) { }
    }
}
