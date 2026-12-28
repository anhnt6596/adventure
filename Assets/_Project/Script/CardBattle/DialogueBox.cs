using System;
using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// Drawn faces use the same portrait crop as card illustrations. Model shots have a square frame.
public readonly struct Speaker
{
    public readonly Texture2D Face;
    public readonly string NameKey;
    public readonly bool Right, Drawn;

    public Speaker(Texture2D face, string nameKey, bool right = false, bool card = false) =>
        (Face, NameKey, Right, Drawn) = (face, nameKey, right, card);

    static Texture2D Illustration(string id) => AssetService.Get<Texture2D>("SpeakerArt/" + id);

    // Story characters use their speaker key. A card uses the same illustration in the deck and in a conversation.
    public static Speaker Character(string id, bool right = false)
    {
        var face = Illustration(id);
        return face != null ? new Speaker(face, "speaker." + id.ToLowerInvariant(), right, card: true) : Card(id, right);
    }

    public static Speaker Navigator => Character("navigator");
    public static Speaker Helmsman => Character("helmsman", right: true);
    public static Speaker Gunner => Enemy(TroopFigure.RecklessCat, "speaker.gunner");

    // The same one on the other side of the bubble.
    public Speaker On(bool right) => new Speaker(Face, NameKey, right, Drawn);

    // Whoever a card shows, by its id, in its drawn art and under its name.
    public static Speaker Card(string cardId, bool right = false) => new Speaker(CardPortrait.Art(cardId), "card.name." + cardId, right, card: true);

    // One of the cats' troops.
    public static Speaker Cat(TroopDef cat) => Enemy(cat.stats.enemyFigure, "speaker." + cat.id.ToLowerInvariant());

    static Speaker Enemy(TroopFigure figure, string nameKey)
    {
        var face = Illustration(figure.ToString());
        return new Speaker(face ?? CardPortrait.Of(figure), nameKey, right: true, card: face != null);
    }

    // The boss of a cats' base, off its throne.
    public static Speaker Boss(CatFort.Style fort) =>
        new Speaker(CardPortrait.Of($"Boss{fort.Number}", s => CatFort.BossAlone(s, fort), -24f, 2.3f), "speaker.boss", right: true);

    // An admiral, by his card's id.
    public static Speaker Admiral(string cardId) => new Speaker(CardPortrait.Art(cardId), AdmiralKey("opening", cardId) + ".name", card: true);

    // The text key of what an admiral says or is called in a scene: "<scene>.bang".
    public static string AdmiralKey(string scene, string cardId) => scene + "." + AdmiralFigure.NameOf(cardId).ToLowerInvariant();
}

// The speech bubble of a scene, the foot of the screen dark under it while someone speaks, kept up for as long as the scene lasts:
// lines are said one at a time and the bubble steps aside (Quiet) while something happens between them.
public sealed class DialogueBox : IDisposable
{
    const float LettersPerSecond = 38f;
    const int BalanceSteps = 8;

    public const int ShadeTime = 150;   // ms, as .dialogue-shade goes

    readonly VisualElement _overlay, _shade;
    readonly GuideSpeaker _speaker;
    readonly CancellationTokenSource _skip = new();
    bool _advance;

    // Cancelled when the scene is skipped: whatever it is waiting for is given up.
    public CancellationToken Skipped => _skip.Token;

    // skippable: the player may skip the scene, from a little after its first line (SkipButton). Any other only the Unity editor can.
    public DialogueBox(VisualElement root, bool skippable = false)
    {
        _playerSkips = skippable;
        _overlay = new VisualElement();
        _overlay.StretchToParentSize();
        _overlay.styleSheets.Add(Kit.Style("Dialogue"));
        _overlay.RegisterCallback<ClickEvent>(click => _advance |= click.target == _overlay);
        _shade = new VisualElement { pickingMode = PickingMode.Ignore };
        _shade.AddToClassList("dialogue-shade");
        _shade.style.backgroundImage = Kit.Rise;
        _overlay.Add(_shade);
        _speaker = new GuideSpeaker(story: true);
        _overlay.Add(_speaker);

#if UNITY_EDITOR
        _skipStory = EditorUi.InCorner(EditorUi.Button("Skip story", _skip.Cancel));
        _overlay.Add(_skipStory);
#endif
        root.Add(_overlay);
        OfferSkip(false);
        Quiet();
    }

    // Typed out letter by letter; a tap finishes it, the next one goes on.
    public async UniTask Say(Speaker who, string textKey, CancellationToken token, bool skippable = true)
    {
        string message = L.Text(textKey);
        _speaker.SetSpeaker(who);
        _speaker.ShowNext = false;
        Uncover(message, 0);
        Show(_speaker, true);
        OfferSkip(skippable);
        _overlay.pickingMode = PickingMode.Position;
        await UniTask.Yield(PlayerLoopTiming.Update, token);
        _speaker.Balance(message, BalanceSteps);
        _shade.AddToClassList("dialogue-shade--on");

        _advance = false;
        float started = Time.unscaledTime;
        for (int visible = 0; visible < message.Length;)
        {
            await UniTask.Yield(PlayerLoopTiming.Update, token);
            int count = _advance ? message.Length : Mathf.Clamp(1 + (int)((Time.unscaledTime - started) * LettersPerSecond), 0, message.Length);
            if (count != visible) Uncover(message, count);
            visible = count;
            _advance = false;
        }

        _speaker.ShowNext = true;
        while (!_advance) await UniTask.Yield(PlayerLoopTiming.Update, token);
        _advance = false;
    }

    // The bubble steps aside and lets taps through.
    public void Quiet()
    {
        Show(_speaker, false);
        _shade.RemoveFromClassList("dialogue-shade--on");
        _overlay.pickingMode = PickingMode.Ignore;
    }

#if UNITY_EDITOR
    readonly Button _skipStory;
#endif
    readonly bool _playerSkips;
    SkipButton _playerSkip;   // once put up it stays through the silences, until the skip is no longer offered
    public void OfferSkip(bool on)
    {
        if (!on)
        {
            _playerSkip?.RemoveFromHierarchy();
            _playerSkip = null;
        }
        else if (_playerSkips && _playerSkip == null) _overlay.Add(_playerSkip = new SkipButton(_skip.Cancel));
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
        Quiet();
        OfferSkip(false);
        _overlay.schedule.Execute(_overlay.RemoveFromHierarchy).StartingIn(ShadeTime);   // the dark lifts first
        _skip.Dispose();
    }
}
