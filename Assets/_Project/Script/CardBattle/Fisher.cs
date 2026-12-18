using UnityEngine;

// The fishing dog of the passive Fishing Dog card: sits at the player's base and lands a catch every so often, each
// worth so much meat, for as long as the base stands and the match runs. The meat is handed to the world at the
// base's top, from where it is shown flying to the purse.
public class Fisher : MonoBehaviour
{
    BattleWorld _world;
    float _interval, _timer, _height;
    int _amount;
    float _doubleChance;

    public float Interval => _interval;
    public int Amount => _amount;
    public float Progress => Mathf.Clamp01(_timer / _interval);
    public event System.Action Caught;   // a catch landed, for a model to play its pull on

    // doubleChance: how likely each catch is to give twice the amount.
    public static Fisher Attach(BattleStructure playerBase, BattleWorld world, float interval, int amount,
                                float doubleChance = 0f)
    {
        var f = playerBase.gameObject.AddComponent<Fisher>();
        f._world = world;
        f._interval = Mathf.Max(0.1f, interval);
        f._amount = Mathf.Max(1, amount);
        f._doubleChance = doubleChance;
        f._height = playerBase.Height;
        world.AddFisher(f);
        return f;
    }

    void Update()
    {
        if (!_world.Playing) return;
        _timer += Time.deltaTime;
        if (_timer >= _interval) Catch();
    }

    public void Catch()
    {
        _timer = 0f;
        _world.MakeGold(transform.position + Vector3.up * _height, Random.value < _doubleChance ? _amount * 2 : _amount);
        Caught?.Invoke();
    }

    void OnDestroy() => _world?.RemoveFisher(this);
}
