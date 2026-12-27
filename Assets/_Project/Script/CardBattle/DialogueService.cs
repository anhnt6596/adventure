using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;

public static class DialogueService
{
    // A run of lines, one after the other; done when they are read or skipped.
    public static UniTask Play(VisualElement root, CancellationToken ct, params (Speaker who, string textKey)[] lines) => Play(root, ct, lines, null);

    // saying: told which line comes, just before it is said.
    public static async UniTask Play(VisualElement root, CancellationToken ct, (Speaker who, string textKey)[] lines, Action<int> saying)
    {
        ct.ThrowIfCancellationRequested();
        using var box = new DialogueBox(root);
        using var both = CancellationTokenSource.CreateLinkedTokenSource(ct, box.Skipped);
        try
        {
            for (int i = 0; i < lines.Length; i++)
            {
                saying?.Invoke(i);
                await box.Say(lines[i].who, lines[i].textKey, both.Token);
            }
        }
        catch (OperationCanceledException) when (box.Skipped.IsCancellationRequested && !ct.IsCancellationRequested) { }
    }
}
