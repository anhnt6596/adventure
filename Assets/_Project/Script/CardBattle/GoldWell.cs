using UnityEngine;

// Makes gold every so often, a fixed sum at a time, for as long as it stands and the match runs: each gold mine. The gold is handed to the world as made, at the well's top, from
// where it is shown flying to the purse.
public class GoldWell : MonoBehaviour
{
    BattleWorld _world;
    float _interval, _timer, _height;
    int _amount;
    float _doubleChance;

    public float Interval => _interval;
    public int Amount => _amount;
    public float Progress => Mathf.Clamp01(_timer / _interval);
    public event System.Action Made;   // a sum made, for a model to play its harvest on

    // doubleChance: how likely each making is to give twice the amount.
    public static GoldWell Attach(BattleStructure structure, BattleWorld world, float interval, int amount,
                                  float doubleChance = 0f)
    {
        var w = structure.gameObject.AddComponent<GoldWell>();
        w._world = world;
        w._interval = Mathf.Max(0.1f, interval);
        w._amount = Mathf.Max(1, amount);
        w._doubleChance = doubleChance;
        w._height = structure.Height;
        world.AddWell(w);
        return w;
    }

    void Update()
    {
        if (!_world.Playing) return;
        _timer += Time.deltaTime;
        if (_timer < _interval) return;
        _timer -= _interval;
        _world.MakeGold(transform.position + Vector3.up * _height, Random.value < _doubleChance ? _amount * 2 : _amount);
        Made?.Invoke();
    }

    void OnDestroy() => _world?.RemoveWell(this);
}
