using System;
using UnityEngine;

// Clouds of blocks, drawn on Look/Cloud: the opening's banks and horizon, the home island's when a scene flies over it, the
// battle's far behind its island.
public static class BlockClouds
{
    public static Material Look => AssetService.Get<Material>("Look/Cloud");

    // A heap of blocks, high in the middle and flat underneath. roll: a number between two, by the caller's own dice.
    public static void Heap(BlockMesh into, Vector3 at, float size, Func<float, float, float> roll)
    {
        for (int i = 0; i < 17; i++)
        {
            float a = i * 2.4f, wide = Mathf.Sqrt(i / 17f), block = (1.15f - .55f * wide) * roll(.85f, 1.15f) * size;
            into.Add(at + new Vector3(Mathf.Sin(a) * wide * 2.1f * size, (1f - wide * wide) * .95f * size * roll(.5f, 1f) + block * .3f,
                -Mathf.Cos(a) * wide * 1.35f * size), new Vector3(block * 1.25f, block * .9f, block), Quaternion.identity, Color.white);
        }
    }
}
