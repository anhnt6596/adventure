using System.Collections.Generic;

// The enemy's attack clock, in rounds, one wave every interval. A round opens light right after the last big wave,
// a stretch for the player to recover and rebuild, then builds up wave by wave to its own big wave, so pressure
// comes and goes. Each round is one step bigger than the last. The attack opens down one bridge only (the
// right-hand one); from a later round the other bridges join with a token troop or so per wave, and later still
// every wave is shared evenly between them. A fallen barracks takes its share with it. From some round on, a
// brute leads each big wave down the main bridge.
public class EnemyWaves
{
    readonly CardBattleConfig _config;
    readonly List<Barracks> _barracks = new List<Barracks>();
    float _clock, _nextAt, _lastAt;
    int _built;

    public int Next { get; private set; } = 1;   // the number of the wave still to come
    public bool NextIsBig => IsBig(Next);
    public float TimeToNext => System.Math.Max(0f, _nextAt - _clock);
    public float Progress => _nextAt > _lastAt ? (_clock - _lastAt) / (_nextAt - _lastAt) : 0f;

    public EnemyWaves(CardBattleConfig config)
    {
        _config = config;
        _nextAt = config.firstWaveAt;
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
        bool brute = IsBig(Next) && Round(Next) + 1 >= _config.bruteFromRound;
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

    public void Tick(float dt)
    {
        _clock += dt;
        if (_clock < _nextAt) return;

        PlanNext(_plan);
        foreach (var share in _plan) share.From.Release(share.Count, share.Brute);

        _lastAt = _nextAt;
        _nextAt += _config.waveInterval;
        Next++;
    }
}
