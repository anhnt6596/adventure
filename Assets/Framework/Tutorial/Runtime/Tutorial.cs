using System.Collections.Generic;

namespace Core.Tutorial
{
    public enum TutorialStatus { NotStarted, InProgress, Completed }

    // A tutorial: an id the save knows it by, a version (raise it to make players who had not finished start over),
    // and its steps, run in order.
    public sealed class Tutorial
    {
        public string Id { get; }
        public int Version { get; }
        public IReadOnlyList<ITutorialStep> Steps { get; }

        public Tutorial(string id, IReadOnlyList<ITutorialStep> steps, int version = 1)
        {
            Id = id;
            Steps = steps;
            Version = version;
        }
    }

    // What a step is handed while it runs.
    public sealed class TutorialContext
    {
        public Tutorial Tutorial { get; }
        public TutorialService Service { get; }
        public IEventBus Events { get; }

        public TutorialContext(Tutorial tutorial, TutorialService service, IEventBus events)
        {
            Tutorial = tutorial;
            Service = service;
            Events = events;
        }
    }

    public readonly struct TutorialStartedEvent
    {
        public readonly Tutorial Tutorial;
        public TutorialStartedEvent(Tutorial tutorial) => Tutorial = tutorial;
    }

    public readonly struct TutorialStepChangedEvent
    {
        public readonly Tutorial Tutorial;
        public readonly int Step;
        public TutorialStepChangedEvent(Tutorial tutorial, int step) { Tutorial = tutorial; Step = step; }
    }

    public readonly struct TutorialCompletedEvent
    {
        public readonly Tutorial Tutorial;
        public TutorialCompletedEvent(Tutorial tutorial) => Tutorial = tutorial;
    }
}
