using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

public static class DialogueService
{
    public static async UniTask Play(VisualElement root, CancellationToken ct,
        params (TroopFigure figure, string speakerKey, bool right, string textKey)[] lines)
    {
        await PlayWithCue(root, ct, null, lines);
    }

    public static async UniTask PlayWithCue(VisualElement root, CancellationToken ct,
        System.Func<string, UniTask> beforeLine,
        params (TroopFigure figure, string speakerKey, bool right, string textKey)[] lines)
    {
        ct.ThrowIfCancellationRequested();
        var overlay = new VisualElement();
        overlay.StretchToParentSize();
        overlay.styleSheets.Add(Resources.Load<StyleSheet>("Dialogue"));
        var speaker = new GuideSpeaker(story: true);
        overlay.Add(speaker);

        bool advance = false;
        bool automatic = false;
        bool skip = false;
        overlay.RegisterCallback<ClickEvent>(click =>
        {
            if (click.target == overlay) advance = true;
        });
        var actions = new VisualElement { pickingMode = PickingMode.Ignore };
        actions.AddToClassList("kit");
        actions.AddToClassList("dialogue-actions");
        var autoButton = new Button { text = L.Text("dialogue.auto") };
        autoButton.AddToClassList("dialogue-action");
        autoButton.clicked += () =>
        {
            automatic = !automatic;
            autoButton.EnableInClassList("enabled", automatic);
        };
        actions.Add(autoButton);
        var skipButton = new Button(() => skip = true) { text = L.Text("dialogue.skip") + " >>" };
        skipButton.AddToClassList("dialogue-action");
        actions.Add(skipButton);
        overlay.Add(actions);
        root.Add(overlay);
        try
        {
            foreach (var line in lines)
            {
                if (beforeLine != null)
                {
                    speaker.style.display = DisplayStyle.None;
                    await beforeLine(line.textKey);
                    if (skip) return;
                    advance = false;
                    speaker.style.display = DisplayStyle.Flex;
                }
                speaker.SetSpeaker(line.figure, line.speakerKey, line.right);
                string message = L.Text(line.textKey);
                speaker.ShowNext = false;
                speaker.Text = "";
                float started = Time.unscaledTime;
                int visible = 0;
                while (visible < message.Length)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                    if (skip) return;
                    int count = advance ? message.Length :
                        Mathf.Min(message.Length, 1 + (int)((Time.unscaledTime - started) * 38f));
                    if (count != visible) speaker.Text = message.Substring(0, count);
                    visible = count;
                    advance = false;
                }

                speaker.ShowNext = true;
                float deadline = Time.unscaledTime + Mathf.Max(2.4f, message.Length * 0.045f);
                while (!advance && !(automatic && Time.unscaledTime >= deadline))
                {
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                    if (skip) return;
                }
                advance = false;
            }
        }
        finally
        {
            overlay.RemoveFromHierarchy();
        }
    }
}
