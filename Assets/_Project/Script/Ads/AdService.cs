using Cysharp.Threading.Tasks;

// Rewarded ads. No ad network is wired in yet: every ad counts as watched to the end at once, so whatever it pays
// for is given straight away. A real network replaces the body of ShowRewarded and nothing else.
public static class AdService
{
    // Shows a rewarded ad; true when it was watched through and its reward is due.
    public static UniTask<bool> ShowRewarded() => UniTask.FromResult(true);
}
