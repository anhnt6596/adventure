#if UNITY_EDITOR
using Cysharp.Threading.Tasks;
using UnityEngine;

// The game's stages, in the order a new player meets them.
public enum GameStage { Opening, FirstBattle, Homecoming, Lobby, GemChest, Level }

// For the editor's stage window: the scene again from any stage, whatever is saved.
public partial class CardBattleHUD
{
    static GameStage? _startStage;
    static bool _askLanguage;
    static string _startAdmiral;

    // Where the scene starts when it is next loaded. admiral: the card put in command, past the opening where he would
    // be chosen; none keeps the saved one.
    public static void StartAt(GameStage stage, int level = 0, bool askLanguage = false, string admiral = null)
    {
        _startStage = stage;
        _askLanguage = askLanguage;
        _startAdmiral = admiral;
        _replayLevel = stage == GameStage.Level ? level : (int?)null;
    }

    public void JumpTo(GameStage stage, int level = 0, bool askLanguage = false, string admiral = null)
    {
        StartAt(stage, level, askLanguage, admiral);
        Time.timeScale = 1f;
        _ui.Hide<HomeView>();
        _match.Restart();
    }

    // False when no stage was asked for, or it is a match _replayLevel starts.
    bool StartAtStage()
    {
        if (_startStage is not GameStage stage) return false;
        _startStage = null;
        var cards = _match.Collection;
        if (stage == GameStage.Opening)
        {
            if (_askLanguage) _settings.LanguageChosen = false;
            cards.DebugForgetOpening();
            StartIntro(replay: true).Forget();
            return true;
        }
        string admiral = _startAdmiral;
        if (string.IsNullOrEmpty(admiral) && cards.Admiral == null) admiral = AdmiralFigure.CardOf(OpeningSequence.Starters[0]);
        if (!string.IsNullOrEmpty(admiral))
        {
            cards.DebugForgetOpening();
            cards.ChooseFirstAdmiral(admiral);
        }
        switch (stage)
        {
            case GameStage.FirstBattle:
                _match.BeginIntro();
                return true;
            case GameStage.Homecoming:
                HomeView.RequestHomecoming();
                ShowHome();
                return true;
            case GameStage.GemChest:
                cards.DebugGemChestLesson();
                ShowHome();
                return true;
            case GameStage.Lobby:
                ShowHome();
                return true;
            default:
                return false;
        }
    }
}
#endif
