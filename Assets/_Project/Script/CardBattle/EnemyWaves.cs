using System.Collections.Generic;
using UnityEngine;

// The enemy's attack clock, in rounds, one wave every interval. A round opens light right after the last big wave,
// a stretch for the player to recover and rebuild, then builds up wave by wave to its own big wave, so pressure
// comes and goes. Each round is one step bigger than the last. The attack opens down one bridge only (the
// right-hand one); from a later round the other bridges join with a token troop or so per wave, and later still
// every wave is shared evenly between them. A fallen barracks takes its share with it. From some round on, a
// brute leads each big wave down the main bridge. A level may set its waves out one by one instead: those, and
// then the attack is over, or a loop of beats comes round and round for as long as the match lasts. Between the
// listed waves small groups may trickle in, falling quiet a while before each big one.
public class EnemyWaves
{
    readonly WaveSettings _config;
    readonly List<Barracks> _barracks = new List<Barracks>();
    float _clock, _nextAt, _lastAt, _trickleAt;
    int _built;

    public int Next { get; private set; } = 1;   // the number of the wave still to come
    // The enemy's clock stands still until the match's countdown is over.
    public bool Started { get; private set; }
    public void Start() => Started = true;
    bool Listed => _config.list != null && _config.list.Length > 0;
    bool Looped => _config.loop != null && _config.loop.Length > 0;
    public bool Over => Listed && Next > _config.list.Length && !Looped;
    // Over, and every group of its waves let out.
    public bool Spent => Over && _due.Count == 0;
    public bool NextIsBig => Listed ? Next <= _config.list.Length && _config.list[Next - 1].big : IsBig(Next);
    public float Clock => _clock;
    // The list's big waves, by the time they come, for the progress bar's flags; the bar runs to the last of the list.
    public IEnumerable<float> BigWavesAt
    {
        get
        {
            if (!Listed) yield break;
            foreach (var w in _config.list) if (w.big) yield return w.at;
        }
    }
    // The share of the listed waves that have come, 0 to 1: how far into the level's challenge the player got.
    public float ShareCome => Listed ? Mathf.Clamp01((Next - 1) / (float)_config.list.Length) : 0f;
    public float ListEnd => Listed ? _config.list[_config.list.Length - 1].at : 0f;
    public float TimeToNext => System.Math.Max(0f, _nextAt - _clock);
    public float Progress => _nextAt > _lastAt ? (_clock - _lastAt) / (_nextAt - _lastAt) : 0f;

    public EnemyWaves(WaveSettings config)
    {
        _config = config;
        _nextAt = Listed ? config.list[0].at : config.firstWaveAt;
        _trickleAt = config.trickleFrom;
    }

    // The main bridge, the one the attack opens on, is the right-hand one (largest x): kept first in the list.
    public void Add(Barracks barracks)
    {
        _barracks.Add(barracks);
        _barracks.Sort((a, b) => b.transform.position.x.CompareTo(a.transform.position.x));
        _built++;
    }

    int Round(int wave) => (wave - 1) / _config.wavesPerRound;
    bool IsBig(int wave) => (wave - 1) % _config.wavesPerRound == _config.wavesPerRound - 1;

    // The round's first wave is its base; each wave after adds one; the big wave is twice the base plus what the
    // build-up added.
    int Size(int wave)
    {
        int roundBase = _config.waveStartSize + _config.waveGrowth * Round(wave);
        int step = (wave - 1) % _config.wavesPerRound;
        int size = IsBig(wave) ? roundBase * 2 + step - 1 : roundBase + step;
        return System.Math.Min(size, _config.waveMaxSize);
    }

    // One barracks' part of a wave.
    public struct Share
    {
        public Barracks From;
        public int Count;
        public bool Brute;
    }

    // Who sends how many in the coming wave, as it stands now.
    public void PlanNext(List<Share> into)
    {
        into.Clear();
        _barracks.RemoveAll(b => b == null);
        if (_barracks.Count == 0) return;

        int size = Size(Next) * _barracks.Count / System.Math.Max(1, _built);   // a fallen barracks takes its share
        bool brute = _config.bruteFromRound > 0 && IsBig(Next) && Round(Next) + 1 >= _config.bruteFromRound;
        int round = Round(Next) + 1;
        if (round < _config.secondBridgeFromRound || _barracks.Count == 1)
            into.Add(new Share { From = _barracks[0], Count = size, Brute = brute });
        else if (round < _config.bothBridgesFromRound)
        {
            into.Add(new Share { From = _barracks[0], Count = System.Math.Max(0, size - (_barracks.Count - 1)), Brute = brute });
            for (int i = 1; i < _barracks.Count; i++) into.Add(new Share { From = _barracks[i], Count = 1 });
        }
        else
        {
            int each = size / _barracks.Count, odd = size % _barracks.Count;
            for (int i = 0; i < _barracks.Count; i++)
                into.Add(new Share { From = _barracks[i], Count = each + (i < odd ? 1 : 0), Brute = brute && i == 0 });
        }
    }

    readonly List<Share> _plan = new List<Share>();
    readonly List<(float at, SpawnGroup group)> _due = new List<(float, SpawnGroup)>();   // a listed wave's groups to come

    // The next wave comes now rather than at its time; the ones after it keep theirs.
    public void CallNext()
    {
        if (Started && !Over) _nextAt = System.Math.Min(_nextAt, _clock);
    }

    public void Tick(float dt)
    {
        if (!Started) return;
        _clock += dt;
        // The trickle first: it must see the big wave still ahead to keep quiet for it, not the one after.
        Trickle();
        if (!Over && _clock >= _nextAt) Begin();
        SendDue();
    }

    void Begin()
    {
        if (Listed && Next <= _config.list.Length)
        {
            var groups = _config.list[Next - 1].groups;
            if (groups != null)
                foreach (var g in groups) _due.Add((_nextAt + g.after, g));
        }
        else if (Listed)
            _due.Add((_nextAt, Beat(Next)));
        else
        {
            PlanNext(_plan);
            foreach (var share in _plan) share.From.Release(share.Count, share.Brute);
        }

        _lastAt = _nextAt;
        _nextAt = !Listed ? _nextAt + _config.waveInterval
            : Next < _config.list.Length ? _config.list[Next].at
            : _nextAt + (Looped ? Beat(Next + 1).after : 0f);
        Next++;
    }

    // The loop's beat that a wave past the list's end brings.
    SpawnGroup Beat(int wave) => _config.loop[(wave - _config.list.Length - 1) % _config.loop.Length];

    // Between the list's waves, small groups keep coming, except in the lull before a big one.
    void Trickle()
    {
        if (!Listed || Next > _config.list.Length || _config.trickle == null || _config.trickle.Length == 0) return;
        if (_clock < _trickleAt) return;
        _trickleAt += _config.trickleEvery;
        if (_config.list[Next - 1].big && _nextAt - _clock < _config.quietBeforeBig) return;
        foreach (var g in _config.trickle) _due.Add((_clock + g.after, g));
    }

    // A listed wave's groups go out of the main barracks each at its own moment.
    void SendDue()
    {
        if (_due.Count == 0) return;
        _barracks.RemoveAll(b => b == null);
        for (int i = 0; i < _due.Count; i++)
        {
            if (_clock < _due[i].at) continue;
            if (_barracks.Count > 0) _barracks[0].SendGroup(_due[i].group.raiders, _due[i].group.brutes, _due[i].group.flyers,
                _due[i].group.armoredRaiders, _due[i].group.armoredBrutes, _due[i].group.wizards, _due[i].group.flyingWizards,
                _due[i].group.troops);
            _due.RemoveAt(i--);
        }
    }
}
