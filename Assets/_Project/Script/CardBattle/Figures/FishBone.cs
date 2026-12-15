using System;
using UnityEngine;

// A cartoon fish skeleton in body heights, lying along its parent's y and centred on the given point: a head at the
// top, a spine with three pairs of ribs, a forked tail at the bottom. Built through whichever box maker the caller
// owns, like BoneProp.
public static class FishBone
{
    static readonly Color White = new Color(0.96f, 0.93f, 0.82f);
    static readonly Color Eye = new Color(0.1f, 0.1f, 0.12f);

    public static void Build(Transform parent, Vector3 center, Action<Transform, Vector3, Vector3, Color> box)
    {
        box(parent, center + new Vector3(0f, 0.17f, 0f), new Vector3(0.1f, 0.1f, 0.04f), White);
        box(parent, center + new Vector3(0f, 0.18f, 0.022f), new Vector3(0.025f, 0.025f, 0.01f), Eye);
        box(parent, center + new Vector3(0f, 0.01f, 0f), new Vector3(0.025f, 0.24f, 0.025f), White);
        for (int i = 0; i < 3; i++)
        {
            float y = 0.08f - i * 0.06f;
            box(parent, center + new Vector3(0f, y, 0f), new Vector3(0.14f - i * 0.025f, 0.02f, 0.02f), White);
        }
        for (int side = -1; side <= 1; side += 2)
            box(parent, center + new Vector3(side * 0.035f, -0.14f, 0f), new Vector3(0.04f, 0.06f, 0.02f), White);
    }
}
