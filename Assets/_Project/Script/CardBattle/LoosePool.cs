using System.Collections.Generic;
using UnityEngine;

// The shots and effects of one kind that stand loose in the world (BattleVisual.Loose), kept for the next time instead of
// destroyed. Those of different looks rest apart: a look is anything that names it and stays the same each time (a kept
// delegate, a type); a kind that always looks the same needs none.
public sealed class LoosePool<T> where T : MonoBehaviour
{
    static readonly object Plain = new object();

    readonly string _name;
    readonly Dictionary<object, Stack<T>> _resting = new Dictionary<object, Stack<T>>();

    public LoosePool(string name) => _name = name;

    // One to use, awake. fresh: newly made, with nothing on it yet; otherwise it is as it was when it went to rest.
    public T Take(out bool fresh, object look = null)
    {
        fresh = false;
        if (_resting.TryGetValue(look ?? Plain, out var resting))
            while (resting.Count > 0)
            {
                var item = resting.Pop();
                if (item == null) continue;   // it went with its scene
                item.gameObject.SetActive(true);
                return item;
            }
        fresh = true;
        return BattleVisual.Loose(_name).AddComponent<T>();
    }

    public void Rest(T item, object look = null)
    {
        item.gameObject.SetActive(false);
        look ??= Plain;
        if (!_resting.TryGetValue(look, out var resting)) _resting[look] = resting = new Stack<T>();
        resting.Push(item);
    }
}
