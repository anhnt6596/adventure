using System.Collections.Generic;
using UnityEngine;

// The cut a blade leaves hanging in the air for a moment: an arc, thick in its middle, that shrinks away. It then rests
// for the next one made.
public class SlashArc : MonoBehaviour
{
    const int Parts = 7;
    static readonly Stack<SlashArc> Resting = new Stack<SlashArc>();

    readonly Renderer[] _parts = new Renderer[Parts];
    float _life, _age;

    // turn degrees of a circle of this radius round at, its middle straight ahead of facing.
    public static void Show(Vector3 at, Quaternion facing, float radius, float turn, Color color, float width = 0.05f, float life = 0.16f)
    {
        SlashArc arc = null;
        while (arc == null && Resting.Count > 0) arc = Resting.Pop();   // one resting in a scene since unloaded is gone
        if (arc == null)
        {
            arc = new GameObject("SlashArc") { layer = BattleVisual.Layer }.AddComponent<SlashArc>();
            for (int i = 0; i < Parts; i++)
                arc._parts[i] = BlockFigure.Cube(arc.transform, Vector3.zero, Vector3.one, color, shadow: false, solo: true);
        }
        arc.gameObject.SetActive(true);
        arc.transform.SetPositionAndRotation(at, facing);
        arc.transform.localScale = Vector3.one;
        arc._life = life;
        arc._age = 0f;
        for (int i = 0; i < Parts; i++)
        {
            float u = (i + 0.5f) / Parts, angle = (u - 0.5f) * turn;
            var part = arc._parts[i].transform;
            part.localRotation = Quaternion.Euler(0f, angle, 0f);
            part.localPosition = part.localRotation * Vector3.forward * radius;
            part.localScale = new Vector3(radius * turn * Mathf.Deg2Rad / Parts * 1.15f, 0.012f, width * Mathf.Sin(u * Mathf.PI) + 0.008f);
            arc._parts[i].sharedMaterial = BlockFigure.Material(color, false);
        }
    }

    void Update()
    {
        _age += Time.deltaTime;
        float k = _age / _life;
        if (k >= 1f)
        {
            gameObject.SetActive(false);
            Resting.Push(this);
            return;
        }
        transform.localScale = Vector3.one * (1f - k * k);
    }
}
