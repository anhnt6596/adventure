using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// A level's own behaviour, beyond its waves and cards: a guided opening, a camera moment, anything that belongs to
// that one level. It is named in the level's config (LevelDef.script) and run when the level starts; the match and
// HUD only offer it what it may use (LevelContext) and know nothing of what it does.
public interface ILevelScript
{
    UniTask Run(LevelContext level, CancellationToken cancellationToken);
}

// What a level's script may use.
public sealed class LevelContext
{
    public CardBattleMatch Match { get; }
    public int Index { get; }
    // Won before: the level has been played through at least once.
    public bool Cleared { get; }
    // The hand bar's face of a card, by id; null when the card is not on the bar.
    public Func<string, VisualElement> CardFace { get; }
    // The HUD's panel, to put a level's overlays on.
    public VisualElement Overlay { get; }
    // The HUD slides in, all but the admiral's skill; in a level that does not show them at once by itself (the intro).
    public Func<CancellationToken, UniTask> RevealHud { get; }
    // The hand bar slides down and stays away; the admiral's skill is not part of it.
    public Func<CancellationToken, UniTask> HideHand { get; }
    // The admiral's skill slides in.
    public Func<CancellationToken, UniTask> RevealSkill { get; }

    public LevelContext(CardBattleMatch match, int index, bool cleared, Func<string, VisualElement> cardFace,
        VisualElement overlay, Func<CancellationToken, UniTask> revealHud,
        Func<CancellationToken, UniTask> hideHand,
        Func<CancellationToken, UniTask> revealSkill)
    {
        Match = match;
        Index = index;
        Cleared = cleared;
        CardFace = cardFace;
        Overlay = overlay;
        RevealHud = revealHud;
        HideHand = hideHand;
        RevealSkill = revealSkill;
    }
}

public static class LevelScripts
{
    // The script a level names, run; nothing when it names none or one that cannot be found.
    public static UniTask Run(string name, LevelContext level, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(name)) return UniTask.CompletedTask;
        var type = Type.GetType(name);
        if (type == null || !typeof(ILevelScript).IsAssignableFrom(type))
        {
            Debug.LogError($"[CardBattle] level script '{name}' is not an ILevelScript.");
            return UniTask.CompletedTask;
        }
        return ((ILevelScript)Activator.CreateInstance(type)).Run(level, cancellationToken);
    }
}
