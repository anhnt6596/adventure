using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Core.Save;
using Cysharp.Threading.Tasks;

namespace Core.Tutorial
{
    // Runs tutorials one at a time and remembers how far each got, so a finished one never shows again and one left
    // half done picks up at the step it was on (skipping steps marked SkipOnResume). Ported from the npu framework's
    // tutorial service, without its static-data and condition machinery: whoever owns the moment a tutorial belongs
    // to asks for it to run.
    public sealed class TutorialService : ISavable
    {
        readonly IEventBus _events;
        readonly SaveService _save;
        readonly Dictionary<string, (TutorialStatus status, int step, int version)> _progress =
            new Dictionary<string, (TutorialStatus, int, int)>();

        public string SaveKey => "tutorial";
        public Tutorial Active { get; private set; }

        public TutorialService(IEventBus events, SaveService save)
        {
            _events = events;
            _save = save;
            save.Register(this);
        }

        public TutorialStatus StatusOf(string id) => _progress.TryGetValue(id, out var p) ? p.status : TutorialStatus.NotStarted;
        public bool IsCompleted(string id) => StatusOf(id) == TutorialStatus.Completed;

        // Runs it from where it was left, unless it is done already or another tutorial is running. Cancelling stops
        // it where it is, kept as in progress.
        public async UniTask Run(Tutorial tutorial, CancellationToken cancellationToken = default)
        {
            if (Active != null || IsCompleted(tutorial.Id)) return;

            int step = 0;
            bool resuming = false;
            if (_progress.TryGetValue(tutorial.Id, out var p) && p.version == tutorial.Version && p.status == TutorialStatus.InProgress)
            {
                step = p.step;
                resuming = true;
            }

            Active = tutorial;
            Set(tutorial, TutorialStatus.InProgress, step);
            _events.Publish(new TutorialStartedEvent(tutorial));
            var context = new TutorialContext(tutorial, this, _events);
            try
            {
                for (; step < tutorial.Steps.Count; step++)
                {
                    var s = tutorial.Steps[step];
                    Set(tutorial, TutorialStatus.InProgress, step);
                    _events.Publish(new TutorialStepChangedEvent(tutorial, step));
                    if (resuming && s.SkipOnResume) continue;
                    resuming = false;
                    await s.Execute(context, cancellationToken);
                }
                Set(tutorial, TutorialStatus.Completed, tutorial.Steps.Count);
                _events.Publish(new TutorialCompletedEvent(tutorial));
            }
            finally
            {
                Active = null;
            }
        }

        // Back to not started, for testing.
        public void Reset(string id)
        {
            _progress.Remove(id);
            _save.Save(SaveKey);
        }

        void Set(Tutorial tutorial, TutorialStatus status, int step)
        {
            _progress[tutorial.Id] = (status, step, tutorial.Version);
            _save.Save(SaveKey);
        }

        // Plain text, so it reads back the same whatever the serializer does with nested objects:
        // "id:status:step:version" joined by ';'.
        public void Save(SaveBag bag) =>
            bag.Set("progress", string.Join(";", _progress.Select(p => $"{p.Key}:{(int)p.Value.status}:{p.Value.step}:{p.Value.version}")));

        public void Load(SaveBag bag)
        {
            _progress.Clear();
            foreach (var entry in bag.Get("progress", "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var f = entry.Split(':');
                if (f.Length == 4 && int.TryParse(f[1], out int status) && int.TryParse(f[2], out int step) && int.TryParse(f[3], out int version))
                    _progress[f[0]] = ((TutorialStatus)status, step, version);
            }
        }
    }
}
