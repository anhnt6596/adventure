using UnityEngine;

// A fish that now and then leaps out of the sea onto the fore deck, flops about there for a while, and leaps back unless
// it is taken: one like those on the lines, or a big one. One model, used again each time.
public partial class DogShip
{
    enum Leap { None, In, Lying, Out }

    const float LeapTime = 1.1f, LeapHeight = 0.6f, LeapSea = -1.3f;   // LeapSea: where it leaves the water, on the fishing row's side
    const float StraySize = 1.7f, BigSize = 3.4f;                      // against one on a line: it has to be seen, and tapped
    const float FlopEvery = 0.8f, FlopHeight = 0.07f, Restless = 1.6f; // Restless: this long before it leaves it flops twice as fast

    Leap _leap;
    float _leapAge, _aboardFor, _flop, _hookedSize;
    Vector3 _leapFrom, _leapTo;
    Transform _stray;

    public bool FishAboard => _leap == Leap.Lying;
    public bool FishLeaping => _leap != Leap.None;
    public bool BigFish { get; private set; }
    public Vector3 FishAboardAt => _stray.position;

    public void FishLeapsIn(float stays, bool big)
    {
        if (_fishSlots.Count == 0 || FishLeaping) return;
        if (_stray == null)
        {
            var hooked = _fishSlots[0].Fish;
            _hookedSize = hooked.lossyScale.x / _root.lossyScale.x;
            _stray = Instantiate(hooked.gameObject, _root).transform;
            _stray.name = "StrayFish";
        }
        BigFish = big;
        float size = _hookedSize * (big ? BigSize : StraySize);
        _stray.localScale = Vector3.one * size;
        const float Inside = 0.1f;
        _leapTo = new Vector3(Random.Range(-1f, 1f) * (ForeDeckHalf - Inside), Deck + 0.06f * size,
            Random.Range(Bow + ForeDeckBowGap + Inside, KeepFront - Inside));
        _aboardFor = stays;
        Go(Leap.In, new Vector3(LeapSea, Waterline, _leapTo.z + Random.Range(-0.1f, 0.2f)));
        PlaceStray();
        _stray.gameObject.SetActive(true);
    }

    public void TakeFish()
    {
        _leap = Leap.None;
        _stray.gameObject.SetActive(false);
    }

    // sea: the other end of its leap.
    void Go(Leap leap, Vector3 sea)
    {
        (_leap, _leapAge, _leapFrom) = (leap, 0f, sea);
        Splash(sea);
    }

    void Stray(float dt)
    {
        if (_leap == Leap.None) return;
        _leapAge += dt;
        if (_leap == Leap.Lying)
        {
            _flop += dt / FlopEvery * (_leapAge > _aboardFor - Restless ? 2f : 1f);
            if (_leapAge >= _aboardFor) (_leap, _leapAge) = (Leap.Out, 0f);
        }
        else if (_leapAge >= LeapTime)
        {
            if (_leap == Leap.Out) { Splash(_leapFrom); TakeFish(); return; }
            (_leap, _leapAge, _flop) = (Leap.Lying, 0f, 0f);
        }
        PlaceStray();
    }

    void PlaceStray()
    {
        if (_leap == Leap.Lying)
        {
            // On its side: a hop, turning as it goes, then a beat still; the tail never quite rests.
            float beat = Mathf.Repeat(_flop, 1f), hop = Mathf.Clamp01(beat / 0.45f);
            _stray.localPosition = _leapTo + Vector3.up * (Mathf.Sin(hop * Mathf.PI) * FlopHeight);
            _stray.localRotation = Quaternion.Euler(0f, (Mathf.Floor(_flop) + Ease(hop)) * 110f + Mathf.Sin(_flop * 25f) * 8f, 0f)
                * Quaternion.Euler(Mathf.Sin(hop * Mathf.PI) * 30f, 0f, 90f);
            return;
        }
        float u = Mathf.Clamp01(_leapAge / LeapTime);
        Vector3 from = _leap == Leap.In ? _leapFrom : _leapTo, to = _leap == Leap.In ? _leapTo : _leapFrom;
        _stray.localPosition = Vector3.Lerp(from, to, u) + Vector3.up * (4f * u * (1f - u) * LeapHeight);
        Vector3 way = to - from + Vector3.up * (4f * (1f - 2f * u) * LeapHeight);
        _stray.localRotation = Quaternion.LookRotation(-way) * Quaternion.Euler(0f, Mathf.Sin(u * 30f) * 15f, 0f);   // its nose is at -z
    }
}
