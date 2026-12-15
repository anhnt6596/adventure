using System.Threading;
using Cysharp.Threading.Tasks;

namespace Core.Tutorial
{
    // One step of a tutorial: it knows how to run itself, showing whatever it shows and waiting on the player, and
    // finishes when its task does. Cancelled, it cleans up after itself and lets the cancellation through.
    public interface ITutorialStep
    {
        string Id { get; }

        // Skip it when a tutorial left half done is picked up again, for a step whose moment has passed.
        bool SkipOnResume { get; }

        UniTask Execute(TutorialContext context, CancellationToken cancellationToken);
    }
}
