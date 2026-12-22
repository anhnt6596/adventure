using System;
using UnityEngine;

// A cartoon bone in body heights, lying along its parent's y and centred on the given point: a shaft with a pair
// of knobs at each end. Built through whichever box maker the caller owns, so the one a dog holds flashes with
// the dog and the one it throws stands on its own.
public static class BoneProp
{
    static readonly Color White = new Color(0.96f, 0.93f, 0.82f);
    const float HalfLength = 0.17f;

    public static void Build(Transform parent, Vector3 center, Action<Transform, Vector3, Vector3, Color> box,
                             float size = 1f, Color? color = null)
    {
        var bone = color ?? White;
        box(parent, center, new Vector3(0.045f, HalfLength * 2f, 0.045f) * size, bone);
        foreach (float y in new[] { HalfLength, -HalfLength })
            for (int side = -1; side <= 1; side += 2)
                box(parent, center + new Vector3(side * 0.03f, y, 0f) * size, new Vector3(0.055f, 0.055f, 0.055f) * size, bone);
    }
}
