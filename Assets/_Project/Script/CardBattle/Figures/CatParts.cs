using UnityEngine;
using static DogParts;

// What the cats are put together from: a head with its ears and muzzle, an eye, a long tail in links.
static class CatParts
{
    static readonly Color Pink = new Color(1f, 0.45f, 0.5f);

    internal static Transform CatHead(BlockFigure f, Color fur, Color ear, Color muzzle, float width = 0.48f, float apart = 0.155f, float earSize = 1f)
    {
        var head = f.Head = f.Pivot("Head", f.Torso, new Vector3(0f, f.Neck, 0f));
        B(f, head, 0f, 0.18f, 0.01f, width, 0.36f, 0.4f, fur);
        foreach (int s in Sides)
        {
            var e = f.Pivot("Ear", head, new Vector3(s * apart, 0.35f, -0.02f));
            e.localScale = Vector3.one * earSize;
            B(f, e, 0f, 0.045f, 0f, 0.14f, 0.1f, 0.09f, ear);
            B(f, e, 0f, 0.12f, 0f, 0.07f, 0.07f, 0.065f, ear);
        }
        B(f, head, 0f, 0.09f, 0.23f, 0.21f, 0.11f, 0.06f, muzzle);
        B(f, head, 0f, 0.135f, 0.26f, 0.07f, 0.04f, 0.025f, Pink);
        return head;
    }

    internal static void CatEye(BlockFigure f, Transform on, int s, Color eye, float apart = 0.12f)
    {
        B(f, on, s * apart, 0.215f, 0.215f, 0.11f, 0.11f, 0.02f, eye);
        B(f, on, s * apart * 0.95f, 0.215f, 0.224f, 0.038f, 0.095f, 0.018f, Black);
    }

    internal static Transform[] LongTail(BlockFigure f, float back, float thick, Color fur, Color end)
    {
        var links = new Transform[5];
        Transform on = f.Torso;
        for (int i = 0; i < links.Length; i++)
        {
            on = links[i] = f.Pivot("Tail" + i, on, i == 0 ? new Vector3(0f, 0.05f, back) : new Vector3(0f, 0f, -0.125f));
            B(f, on, 0f, 0f, -0.065f, thick - i * 0.004f, thick - i * 0.004f, 0.145f, i < 3 ? fur : end);
        }
        return links;
    }

    // Swaying, each link bent on from the last by curl.
    internal static void Sway(Transform[] links, float curl)
    {
        for (int i = 0; i < links.Length; i++)
            links[i].localRotation = Quaternion.Euler((i == 0 ? 18f : curl) + Mathf.Sin(Time.time * 3f - i) * 5f, Mathf.Sin(Time.time * 2f - i * 0.8f) * 9f, 0f);
    }
}
