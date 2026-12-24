using System;
using System.Collections.Generic;
using UnityEngine;

// A bite of food tossed through the air to a spot on the ground (the chef's skill). Down there, it is asked whether anyone
// got it: then it is gone at once, else it lies a moment and shrinks away. It then rests for the next one thrown.
public class ThrownFood : MonoBehaviour
{
    public const float Flight = 0.55f;
    const float High = 0.9f, Spin = 540f, Lies = 0.6f, Shrinks = 0.25f;

    static readonly Color Rice = new Color(0.97f, 0.96f, 0.92f), Seaweed = new Color(0.04f, 0.1f, 0.05f);
    static readonly Color Crust = new Color(0.8f, 0.42f, 0.12f), Crumb = new Color(1f, 0.8f, 0.45f), Sausage = new Color(0.72f, 0.14f, 0.06f);

    // A rice ball, a loaf, a sausage in a bun: about a unit across.
    static readonly Action<Transform>[] Dishes =
    {
        t =>
        {
            Box(t, new Vector3(0f, -0.15f, 0f), new Vector3(0.9f, 0.4f, 0.45f), Rice);
            Box(t, new Vector3(0f, 0.2f, 0f), new Vector3(0.55f, 0.35f, 0.45f), Rice);
            Box(t, new Vector3(0f, -0.2f, 0f), new Vector3(0.36f, 0.34f, 0.49f), Seaweed);
        },
        t =>
        {
            Box(t, Vector3.zero, new Vector3(1f, 0.42f, 0.5f), Crust);
            for (int i = -1; i <= 1; i++) Box(t, new Vector3(i * 0.28f, 0.2f, 0f), new Vector3(0.09f, 0.08f, 0.4f), Crumb);
        },
        t =>
        {
            Box(t, new Vector3(0f, 0f, 0.17f), new Vector3(0.85f, 0.32f, 0.2f), Crumb);
            Box(t, new Vector3(0f, 0f, -0.17f), new Vector3(0.85f, 0.32f, 0.2f), Crumb);
            Box(t, new Vector3(0f, 0.08f, 0f), new Vector3(1.1f, 0.24f, 0.2f), Sausage);
        },
    };
    static readonly Stack<ThrownFood>[] Resting = { new Stack<ThrownFood>(), new Stack<ThrownFood>(), new Stack<ThrownFood>() };

    int _dish;
    Vector3 _from, _to;
    float _age, _size;
    bool _down;
    Func<Vector3, bool> _landed;

    static void Box(Transform on, Vector3 at, Vector3 size, Color color) => BlockFigure.Cube(on, at, size, color, solo: true);

    public static void Toss(Vector3 from, Vector3 to, float size, Func<Vector3, bool> landed)
    {
        int dish = UnityEngine.Random.Range(0, Dishes.Length);
        ThrownFood food = null;
        while (food == null && Resting[dish].Count > 0) food = Resting[dish].Pop();   // one resting in a scene since unloaded is gone
        if (food == null)
        {
            food = new GameObject("ThrownFood") { layer = BattleVisual.Layer }.AddComponent<ThrownFood>();
            food._dish = dish;
            Dishes[dish](food.transform);
        }
        food.gameObject.SetActive(true);
        food._from = from;
        food._to = new Vector3(to.x, size * 0.3f, to.z);
        food._size = size;
        food._landed = landed;
        food._age = 0f;
        food._down = false;
        food.transform.SetPositionAndRotation(from, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
        food.transform.localScale = Vector3.one * size;
    }

    void Update()
    {
        _age += Time.deltaTime;
        if (!_down)
        {
            float k = Mathf.Clamp01(_age / Flight);
            transform.position = Vector3.Lerp(_from, _to, k) + Vector3.up * (4f * k * (1f - k) * High);
            transform.Rotate(Spin * Time.deltaTime, 0f, 0f, Space.Self);
            if (k < 1f) return;
            _down = true;
            _age = 0f;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (_landed(_to)) Rest();
            return;
        }
        float gone = (_age - Lies) / Shrinks;
        if (gone >= 1f) Rest();
        else if (gone > 0f) transform.localScale = Vector3.one * (_size * (1f - gone));
    }

    void Rest()
    {
        _landed = null;
        gameObject.SetActive(false);
        Resting[_dish].Push(this);
    }
}
