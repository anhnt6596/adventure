using UnityEngine;

// A fishing dog of the Fishing Dog card: lands a catch every so often, each worth so much meat, for as long as the
// base stands and the match runs. As the passive card (maps without the ship) he sits at the player's base from the
// start; on the ship each one played sits in his own slot of the fishing row (Slot). The meat is handed to the world
// as the fish lands, at the base's top or over his own bucket when he has one.
public class Fisher : MonoBehaviour
{
    BattleWorld _world;
    float _interval, _timer, _height;
    int _amount;
    float _doubleChance, _lands, _landsIn = -1f;
    System.Func<Vector3> _from;

    public float Interval => _interval;
    public int Amount => _amount;
    public float Progress => Mathf.Clamp01(_timer / _interval);
    // The slot of the ship's fishing row he sits in; -1 for the passive card's fisher at the base.
    public int Slot { get; private set; } = -1;
    public event System.Action Caught;   // a bite, for a model to play the catch on

    // doubleChance: how likely each catch is to give twice the amount. slot: his slot of the fishing row, if any;
    // from: where his catch's meat is shown coming from, if not the base's top; lands: seconds from a bite to its meat.
    public static Fisher Attach(BattleStructure playerBase, BattleWorld world, float interval, int amount,
                                float doubleChance = 0f, int slot = -1, System.Func<Vector3> from = null, float lands = 0f)
    {
        var f = playerBase.gameObject.AddComponent<Fisher>();
        f._world = world;
        f._interval = Mathf.Max(0.1f, interval);
        f._amount = Mathf.Max(1, amount);
        f._doubleChance = doubleChance;
        f._height = playerBase.Height;
        f.Slot = slot;
        f._from = from;
        f._lands = lands;
        world.AddFisher(f);
        return f;
    }

    // A new time between catches (more fishers on the ship, each slower). The catch under way keeps its time; the
    // new one starts with the next.
    public void SetInterval(float interval) => _nextInterval = Mathf.Max(0.1f, interval);
    float _nextInterval = -1f;

    void Update()
    {
        if (!_world.Playing) return;
        _timer += Time.deltaTime;
        if (_landsIn >= 0f && (_landsIn -= Time.deltaTime) <= 0f) Land();
        if (_timer >= _interval) Catch();
    }

    public void Catch()
    {
        if (_landsIn >= 0f) Land();   // the one before is still in the air
        _timer = 0f;
        if (_nextInterval > 0f) { _interval = _nextInterval; _nextInterval = -1f; }
        Caught?.Invoke();
        if (_lands > 0f) _landsIn = _lands;
        else Land();
    }

    void Land()
    {
        _landsIn = -1f;
        Vector3 at = _from != null ? _from() : transform.position + Vector3.up * _height;
        _world.MakeGold(at, Random.value < _doubleChance ? _amount * 2 : _amount);
    }

    void OnDestroy() => _world?.RemoveFisher(this);
}
