using System;
using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// Who says a line: the face, the name, the side of the bubble. Card: the face is a card's art, not a portrait shot.
public readonly struct Speaker
{
    public readonly Texture2D Face;
    public readonly string NameKey;
    public readonly bool Right, Drawn;

    public Speaker(Texture2D face, string nameKey, bool right = false, bool card = false) =>
        (Face, NameKey, Right, Drawn) = (face, nameKey, right, card);

    public static Speaker Deckhand => new Speaker(CardPortrait.Of("Deckhand", s => BlockFigure.Create(Dog.BuildHelmsman, s, 1f, "Helmsman")), "speaker.deckhand", right: true);

    // Whoever a card shows, by its id, in its drawn art and under its name.
    public static Speaker Card(string cardId, bool right = false) => new Speaker(CardPortrait.Art(cardId), "card.name." + cardId, right, card: true);

    // An admiral, by his card's id.
    public static Speaker Admiral(string cardId) => new Speaker(CardPortrait.Art(cardId), AdmiralKey("opening", cardId) + ".name", card: true);

    // The text key of what an admiral says or is called in a scene: "<scene>.bang".
    public static string AdmiralKey(string scene, string cardId) => scene + "." + AdmiralFigure.NameOf(cardId).ToLowerInvariant();
}

// The speech bubble of a scene, with its Auto, kept up for as long as the scene lasts: lines are said one at a
// time and the bubble steps aside (Quiet) while something happens between them.
public sealed class DialogueBox : IDisposable
{
    const float LettersPerSecond = 38f;
    const int BalanceSteps = 8;

    readonly VisualElement _overlay, _actions;
    readonly GuideSpeaker _speaker;
    readonly CancellationTokenSource _skip = new();
    bool _advance, _automatic;

    // Cancelled when the scene is skipped, which only the Unity editor offers: whatever it is waiting for is given up.
    public CancellationToken Skipped => _skip.Token;

    public DialogueBox(VisualElement root)
    {
        _overlay = new VisualElement();
        _overlay.StretchToParentSize();
        _overlay.styleSheets.Add(Kit.Style("Dialogue"));
        _overlay.RegisterCallback<ClickEvent>(click => _advance |= click.target == _overlay);
        _speaker = new GuideSpeaker(story: true);
        _overlay.Add(_speaker);

        _actions = new VisualElement { pickingMode = PickingMode.Ignore };
        _actions.AddToClassList("kit");
        _actions.AddToClassList("dialogue-actions");
        var auto = new Button { text = L.Text("dialogue.auto") };
        auto.AddToClassList("dialogue-action");
        auto.clicked += () => auto.EnableInClassList("enabled", _automatic = !_automatic);
        _actions.Add(auto);
        _overlay.Add(_actions);
#if UNITY_EDITOR
        _skipStory = EditorUi.InCorner(EditorUi.Button("Skip story", _skip.Cancel));
        _overlay.Add(_skipStory);
#endif
        root.Add(_overlay);
        HideActions();
        Quiet();
    }

    // Typed out letter by letter; a tap finishes it, the next one goes on.
    public async UniTask Say(Speaker who, string textKey, CancellationToken token, bool actions = true)
    {
        string message = L.Text(textKey);
        _speaker.SetSpeaker(who);
        _speaker.ShowNext = false;
        Uncover(message, 0);
        Show(_speaker, true);
        ShowActions(actions);
        _overlay.pickingMode = PickingMode.Position;
        await UniTask.Yield(PlayerLoopTiming.Update, token);
        _speaker.Balance(message, BalanceSteps);

        _advance = false;
        float started = Time.unscaledTime;
        for (int visible = 0; visible < message.Length;)
        {
            await UniTask.Yield(PlayerLoopTiming.Update, token);
            int count = _advance ? message.Length : Mathf.Min(message.Length, 1 + (int)((Time.unscaledTime - started) * LettersPerSecond));
            if (count != visible) Uncover(message, count);
            visible = count;
            _advance = false;
        }

        _speaker.ShowNext = true;
        float deadline = Time.unscaledTime + Mathf.Max(2.4f, message.Length * 0.045f);
        while (!_advance && !(_automatic && Time.unscaledTime >= deadline)) await UniTask.Yield(PlayerLoopTiming.Update, token);
        _advance = false;
    }

    // The bubble steps aside and lets taps through; Auto stays as it was.
    public void Quiet()
    {
        Show(_speaker, false);
        _overlay.pickingMode = PickingMode.Ignore;
    }

    public void HideActions() => ShowActions(false);

#if UNITY_EDITOR
    readonly Button _skipStory;
#endif
    void ShowActions(bool on)
    {
        Show(_actions, on);
#if UNITY_EDITOR
        Show(_skipStory, on);
#endif
    }

    // The whole line is laid out at once, the rest of it unseen, so no word jumps to the next row as it is typed.
    void Uncover(string message, int count) =>
        _speaker.Text = count < message.Length ? message.Substring(0, count) + "<alpha=#00>" + message.Substring(count) : message;

    static void Show(VisualElement element, bool on) => element.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

    public void Dispose()
    {
        _overlay.RemoveFromHierarchy();
        _skip.Dispose();
    }
}
