using System;
using UnityEngine;
using static DogParts;

namespace Mockup;

// Navigators the player is to be able to change to later, on show in Docs/ui-mockups/troops.html and not in the game
// yet. One that goes in goes into the game's own figure files and leaves here.
static class Drafts
{
    // 1. The oldest hand aboard: eyebrows over his eyes, spectacles on the end of his nose, reading a chart.
    public static void OldHand(BlockFigure f)
    {
        Color fur = new Color(0.17f, 0.18f, 0.21f), dark = new Color(0.07f, 0.075f, 0.09f), hair = new Color(0.82f, 0.82f, 0.8f);
        Color wool = new Color(0.02f, 0.2f, 0.24f), woolDark = new Color(0.01f, 0.12f, 0.15f), sea = new Color(0.16f, 0.5f, 0.55f);
        f.Frame(legs: dark, feet: Leather, torso: Navy, sleeves: Navy, paws: hair, girth: 1.12f, stature: 0.92f);
        float front = 0.13f * 1.12f;
        B(f, f.Torso, 0f, 0.02f, 0f, 0.43f, 0.08f, 0.32f, Navy);
        foreach (int s in Sides)
            for (int i = 0; i < 3; i++) B(f, f.Torso, s * 0.07f, 0.06f + i * 0.075f, front + 0.022f, 0.03f, 0.03f, 0.012f, Brass);
        B(f, f.Torso, 0f, f.Neck - 0.02f, 0f, 0.36f, 0.09f, 0.31f, White);
        Tail(f, fur, hair);

        var head = Head(f, fur);
        // The beard, hanging in steps to his chest, a moustache over it.
        B(f, head, 0f, 0.07f, 0.24f, 0.36f, 0.17f, 0.12f, hair);
        B(f, head, 0f, -0.06f, 0.23f, 0.28f, 0.11f, 0.1f, hair);
        B(f, head, 0f, -0.145f, 0.225f, 0.17f, 0.09f, 0.08f, White);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.12f, 0.115f, 0.3f, 0.2f, 0.065f, 0.06f, White, rz: s * -14f);
            B(f, head, s * 0.12f, 0.265f, 0.235f, 0.19f, 0.08f, 0.1f, hair, rz: s * -10f);
            B(f, head, s * 0.115f, 0.205f, 0.203f, 0.07f, 0.05f, 0.014f, Black);
            var ear = f.Pivot("Ear", head, new Vector3(s * 0.23f, 0.31f, 0.02f), new Vector3(0f, 0f, s * 20f));
            B(f, ear, s * 0.02f, 0.03f, 0f, 0.09f, 0.08f, 0.13f, dark);
            B(f, ear, s * 0.045f, -0.04f, 0.01f, 0.05f, 0.11f, 0.12f, dark);
            // Spectacles, far down the nose.
            foreach (int k in Sides)
            {
                B(f, head, s * 0.085f, 0.185f + k * 0.045f, 0.35f, 0.12f, 0.014f, 0.014f, Brass);
                B(f, head, s * 0.085f + k * 0.053f, 0.185f, 0.35f, 0.014f, 0.09f, 0.013f, Brass);
            }
            B(f, head, s * 0.085f, 0.185f, 0.346f, 0.092f, 0.076f, 0.006f, Glass);
        }
        B(f, head, 0f, 0.165f, 0.32f, 0.1f, 0.07f, 0.05f, Black);
        // A knitted cap, its brim rolled up.
        B(f, head, 0f, 0.36f, 0f, 0.5f, 0.09f, 0.42f, woolDark);
        B(f, head, 0f, 0.44f, -0.01f, 0.44f, 0.09f, 0.36f, wool);
        B(f, head, 0f, 0.5f, -0.03f, 0.32f, 0.06f, 0.26f, wool);
        B(f, head, 0f, 0.55f, -0.04f, 0.1f, 0.08f, 0.1f, Brass);

        var chart = f.Pivot("Chart", f.Torso, new Vector3(0f, 0.09f, 0.33f), new Vector3(-38f, 0f, 0f));
        B(f, chart, 0f, 0f, 0f, 0.6f, 0.36f, 0.016f, Paper);
        // Drawn on both sides: he sees one, we see the other.
        foreach (int k in Sides)
        {
            float z = k * 0.011f;
            B(f, chart, 0f, 0f, z, 0.54f, 0.3f, 0.006f, sea);
            B(f, chart, -0.15f, 0.06f, z * 1.4f, 0.13f, 0.09f, 0.006f, Paper);
            B(f, chart, 0.16f, -0.05f, z * 1.4f, 0.12f, 0.11f, 0.006f, PaperDark);
            for (int i = 0; i < 4; i++) B(f, chart, -0.06f + i * 0.045f, 0.035f - i * 0.02f, z * 1.4f, 0.025f, 0.012f, 0.006f, White, rz: -24f);
            foreach (int s in Sides) B(f, chart, 0.16f, -0.05f, z * 1.9f, 0.08f, 0.018f, 0.006f, Red, rz: s * 45f);
        }
        foreach (int s in Sides) B(f, chart, s * 0.305f, 0f, 0f, 0.045f, 0.38f, 0.045f, PaperDark);
        f.Posing = fig =>
        {
            BothPaws(fig, -52f, 0f);
            fig.Torso.localRotation = Quaternion.Euler(5f, 0f, 0f);
            fig.Head.localRotation = fig.Head.localRotation * Quaternion.Euler(4f, 0f, 0f);
        };
    }

    // 2. The ship's pup, louder than anyone: a cooking pot for a helmet, a life ring, a loudhailer as long as himself.
    public static void Hailer(BlockFigure f)
    {
        Color fur = new Color(0.92f, 0.88f, 0.8f), patch = new Color(0.45f, 0.17f, 0.05f), ring = new Color(1f, 0.25f, 0.02f);
        Color tin = new Color(0.36f, 0.42f, 0.5f), tinDark = new Color(0.17f, 0.2f, 0.26f), shirt = new Color(0.04f, 0.32f, 0.6f);
        f.Frame(legs: fur, feet: fur, torso: shirt, sleeves: shirt, paws: fur, girth: 0.9f, stature: 0.72f, paw: 1.32f);
        for (int i = 0; i < 8; i++)
        {
            var turn = f.Pivot("Ring", f.Torso, new Vector3(0f, 0.05f, 0f), new Vector3(8f, i * 45f, 0f));
            B(f, turn, 0f, 0f, 0.25f, 0.21f, 0.115f, 0.11f, i % 2 == 0 ? ring : White);
        }
        Tail(f, fur, patch);

        var head = Head(f, fur);
        head.localScale = Vector3.one * 1.16f;
        B(f, head, 0.125f, 0.2f, 0.2f, 0.17f, 0.18f, 0.012f, patch);
        // Eyes screwed up with the effort.
        foreach (int s in Sides)
            foreach (int k in Sides)
                B(f, head, s * 0.115f, 0.2f + k * 0.018f, 0.212f, 0.09f, 0.022f, 0.016f, Black, rz: s * k * 24f);
        B(f, head, 0f, 0.09f, 0.24f, 0.22f, 0.13f, 0.1f, White);
        B(f, head, 0f, 0.155f, 0.29f, 0.08f, 0.05f, 0.04f, Black);
        Floppy(f, head, -1, fur, 0.2f);
        Floppy(f, head, 1, patch, 0.2f);
        var pot = f.Pivot("Pot", head, new Vector3(0f, 0.35f, 0f), new Vector3(-6f, 0f, 7f));
        B(f, pot, 0f, 0f, 0f, 0.53f, 0.04f, 0.45f, tinDark);
        B(f, pot, 0f, 0.1f, 0f, 0.48f, 0.17f, 0.4f, tin);
        B(f, pot, 0f, 0.2f, 0f, 0.4f, 0.03f, 0.33f, tinDark);
        B(f, pot, -0.36f, 0.09f, 0f, 0.26f, 0.04f, 0.06f, Leather);
        B(f, pot, 0.13f, 0.11f, 0.202f, 0.1f, 0.06f, 0.008f, tinDark);

        var horn = f.Pivot("Horn", head, new Vector3(0f, 0.06f, 0.29f), new Vector3(-12f, 0f, 0f));
        float[] wide = { 0.09f, 0.14f, 0.2f, 0.27f, 0.35f };
        for (int i = 0; i < wide.Length; i++)
            B(f, horn, 0f, 0f, 0.04f + i * 0.085f, wide[i], wide[i], 0.087f, i % 2 == 0 ? Red : White);
        B(f, horn, 0f, 0f, 0.43f, 0.38f, 0.38f, 0.03f, Brass);
        B(f, horn, 0f, 0f, 0.447f, 0.3f, 0.3f, 0.006f, Mouth);
        f.Posing = fig =>
        {
            BothPaws(fig, -112f, 12f);
            float shout = Mathf.Max(0f, Mathf.Sin(Time.time * 4f));
            horn.localScale = Vector3.one * (1f + shout * 0.05f);
            fig.Torso.localRotation = Quaternion.Euler(-5f - shout * 3f, 0f, 0f);
        };
    }

    // 3. The weather prophet: a wind gauge and a vane turning on his hat, a great compass on his chest, a paw up to
    // feel the wind.
    public static void Prophet(BlockFigure f)
    {
        Color fur = new Color(0.92f, 0.38f, 0.06f), cape = new Color(0.02f, 0.3f, 0.25f), hem = new Color(0.95f, 0.6f, 0.12f);
        Color felt = new Color(0.012f, 0.2f, 0.17f), blush = new Color(0.95f, 0.3f, 0.25f);
        f.Frame(legs: fur, feet: Cream, torso: cape, sleeves: fur, paws: Cream);
        B(f, f.Torso, 0f, 0.24f, 0f, 0.41f, 0.18f, 0.32f, cape);
        B(f, f.Torso, 0f, 0.1f, 0f, 0.46f, 0.15f, 0.37f, cape);
        B(f, f.Torso, 0f, 0.01f, 0f, 0.475f, 0.035f, 0.385f, hem);
        B(f, f.Torso, 0f, f.Neck - 0.015f, 0f, 0.43f, 0.05f, 0.335f, hem);
        // A curled tail, as a Shiba's.
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.08f, -0.18f), new Vector3(20f, 0f, 0f));
        B(f, f.Tail, 0f, 0.05f, -0.05f, 0.09f, 0.2f, 0.09f, fur);
        B(f, f.Tail, 0f, 0.15f, 0.0f, 0.102f, 0.08f, 0.12f, Cream);

        var compass = f.Pivot("Compass", f.Torso, new Vector3(0f, 0.12f, 0.2f));
        foreach (int k in new[] { 0, 1 }) B(f, compass, 0f, 0f, k * 0.003f, 0.2f, 0.2f, 0.04f, Brass, rz: k * 45f);
        foreach (int k in new[] { 0, 1 }) B(f, compass, 0f, 0f, 0.022f + k * 0.002f, 0.145f, 0.145f, 0.01f, White, rz: k * 45f);
        var needle = f.Pivot("Needle", compass, new Vector3(0f, 0f, 0.034f));
        B(f, needle, 0f, 0.035f, 0f, 0.024f, 0.07f, 0.008f, Red);
        B(f, needle, 0f, -0.035f, 0f, 0.024f, 0.07f, 0.008f, Navy);
        foreach (int s in Sides) B(f, f.Torso, s * 0.085f, 0.27f, 0.168f, 0.02f, 0.16f, 0.012f, Leather, rz: s * -24f);

        var head = Head(f, fur);
        B(f, head, 0f, 0.09f, 0.245f, 0.22f, 0.13f, 0.1f, Cream);
        B(f, head, 0f, 0.145f, 0.3f, 0.08f, 0.05f, 0.03f, Black);
        B(f, head, 0f, 0.06f, 0.297f, 0.1f, 0.016f, 0.01f, Black);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.165f, 0.08f, 0.203f, 0.12f, 0.15f, 0.012f, Cream);
            B(f, head, s * 0.115f, 0.265f, 0.203f, 0.06f, 0.035f, 0.012f, Cream);
            // Blissfully shut: an arch each.
            foreach (int k in Sides) B(f, head, s * 0.115f + k * 0.024f, 0.205f, 0.21f, 0.06f, 0.022f, 0.016f, Black, rz: k * -28f);
            B(f, head, s * 0.18f, 0.135f, 0.212f, 0.055f, 0.03f, 0.008f, blush);
            var ear = f.Pivot("Ear", head, new Vector3(s * 0.19f, 0.35f, 0.02f), new Vector3(0f, 0f, s * -10f));
            B(f, ear, 0f, 0.04f, 0f, 0.12f, 0.1f, 0.08f, fur);
            B(f, ear, 0f, 0.105f, 0f, 0.065f, 0.05f, 0.07f, fur);
            B(f, ear, 0f, 0.045f, 0.042f, 0.06f, 0.07f, 0.008f, Cream);
        }
        B(f, head, 0f, 0.385f, 0f, 0.26f, 0.05f, 0.3f, felt);
        B(f, head, 0f, 0.44f, 0f, 0.2f, 0.09f, 0.22f, felt);
        B(f, head, 0f, 0.42f, 0f, 0.208f, 0.025f, 0.228f, hem);
        B(f, head, 0f, 0.62f, 0f, 0.028f, 0.3f, 0.028f, Leather);
        var vane = f.Pivot("Vane", head, new Vector3(0f, 0.6f, 0f));
        // The vane is a fish: the wind takes its tail.
        B(f, vane, 0f, 0f, 0.09f, 0.04f, 0.1f, 0.2f, Brass);
        B(f, vane, 0f, 0f, 0.2f, 0.033f, 0.06f, 0.05f, Brass);
        B(f, vane, 0f, 0f, -0.06f, 0.044f, 0.03f, 0.14f, Brass);
        B(f, vane, 0f, 0f, -0.16f, 0.056f, 0.14f, 0.07f, Red);
        B(f, vane, 0f, 0.02f, 0.16f, 0.052f, 0.025f, 0.025f, Black);
        var cups = f.Pivot("Cups", head, new Vector3(0f, 0.775f, 0f));
        for (int i = 0; i < 4; i++)
        {
            var arm = f.Pivot("Cup", cups, Vector3.zero, new Vector3(0f, i * 90f, 0f));
            B(f, arm, 0f, 0f, 0.08f, 0.018f, 0.018f, 0.16f, Leather);
            B(f, arm, 0.02f, 0f, 0.17f, 0.07f, 0.07f, 0.06f, i % 2 == 0 ? Red : White);
        }
        f.Posing = fig =>
        {
            float t = Time.time;
            fig.ArmR.localRotation = Quaternion.Euler(-20f, 0f, 128f);
            cups.localRotation = Quaternion.Euler(0f, t * 260f, 0f);
            vane.localRotation = Quaternion.Euler(0f, 60f + Mathf.Sin(t * 0.785f) * 35f, 0f);
            needle.localRotation = Quaternion.Euler(0f, 0f, 30f + Mathf.Sin(t * 3.93f) * 40f);
        };
    }

    // 4. The old rover: a husky in a cocked hat and a long red coat, his spyglass set to the eye with the patch on it.
    public static void Rover(BlockFigure f)
    {
        Color fur = new Color(0.13f, 0.16f, 0.22f), coat = new Color(0.36f, 0.02f, 0.05f), felt = new Color(0.03f, 0.025f, 0.035f);
        Color ice = new Color(0.12f, 0.6f, 1f);
        f.Frame(legs: Navy, feet: Leather, torso: coat, sleeves: coat, paws: White, girth: 1.05f, stature: 1.06f);
        float front = 0.13f * 1.05f;
        foreach (int s in Sides)
        {
            B(f, f.Torso, s * 0.125f, 0.13f, 0.005f, 0.15f, 0.44f, 0.31f, coat);
            B(f, f.Torso, s * 0.056f, 0.13f, 0.163f, 0.022f, 0.452f, 0.012f, Brass);
            for (int i = 0; i < 3; i++) B(f, f.Torso, s * 0.12f, 0.1f + i * 0.08f, 0.165f, 0.03f, 0.03f, 0.014f, Brass);
        }
        B(f, f.Torso, 0f, 0.2f, front + 0.004f, 0.1f, 0.28f, 0.012f, White);
        B(f, f.Torso, 0f, 0.05f, 0.006f, 0.412f, 0.06f, 0.342f, Leather);
        B(f, f.Torso, 0f, 0.05f, 0.175f, 0.09f, 0.08f, 0.014f, Brass);
        foreach (var arm in new[] { f.ArmL, f.ArmR })
        {
            B(f, arm, 0f, -0.15f, 0f, 0.155f, 0.075f, 0.175f, coat);
            B(f, arm, 0f, -0.115f, 0f, 0.167f, 0.016f, 0.187f, Brass);
        }
        Tail(f, fur, White);

        var head = Head(f, fur);
        // The husky's mask: white from the cheeks up over each eye.
        B(f, head, 0f, 0.085f, 0.202f, 0.42f, 0.16f, 0.012f, White);
        B(f, head, 0f, 0.09f, 0.25f, 0.2f, 0.12f, 0.12f, White);
        B(f, head, 0f, 0.145f, 0.315f, 0.08f, 0.05f, 0.03f, Black);
        B(f, head, 0.03f, 0.055f, 0.313f, 0.09f, 0.014f, 0.008f, Black, rz: 12f);
        B(f, head, 0.07f, 0.03f, 0.304f, 0.025f, 0.045f, 0.025f, Shine);
        foreach (int s in Sides)
        {
            B(f, head, s * 0.115f, 0.21f, 0.202f, 0.13f, 0.12f, 0.011f, White);
            var ear = f.Pivot("Ear", head, new Vector3(s * 0.22f, 0.27f, -0.03f), new Vector3(0f, 0f, s * -78f));
            B(f, ear, 0f, 0.06f, 0f, 0.11f, 0.12f, 0.08f, fur);
            B(f, ear, 0f, 0.14f, 0f, 0.06f, 0.06f, 0.07f, fur);
        }
        Eye(f, head, -1, 0.2f, 0.085f, 0.085f, ice);
        B(f, head, -0.115f, 0.258f, 0.213f, 0.12f, 0.03f, 0.02f, fur, rz: 10f);
        B(f, head, 0.12f, 0.2f, 0.214f, 0.17f, 0.15f, 0.018f, Black);
        B(f, head, 0f, 0.266f, 0.01f, 0.472f, 0.022f, 0.41f, Black);
        // A cocked hat: the crown, the brim turned up on three sides and edged with gold.
        B(f, head, 0f, 0.38f, 0f, 0.56f, 0.03f, 0.48f, felt);
        B(f, head, 0f, 0.46f, -0.01f, 0.36f, 0.15f, 0.32f, felt);
        foreach (int s in Sides)
        {
            var brim = f.Pivot("Brim", head, new Vector3(s * 0.15f, 0.385f, 0.2f), new Vector3(8f, s * 32f, 0f));
            B(f, brim, 0f, 0.075f, 0f, 0.36f, 0.16f, 0.035f, felt);
            B(f, brim, 0f, 0.16f, 0f, 0.372f, 0.022f, 0.046f, Brass);
        }
        B(f, head, 0f, 0.46f, -0.235f, 0.54f, 0.16f, 0.035f, felt);
        B(f, head, 0f, 0.545f, -0.235f, 0.552f, 0.022f, 0.046f, Brass);
        B(f, head, 0f, 0.465f, 0.335f, 0.09f, 0.03f, 0.02f, White);
        foreach (int s in Sides) foreach (int k in Sides) B(f, head, s * 0.05f, 0.465f + k * 0.018f, 0.335f, 0.034f, 0.034f, 0.026f, White);
        B(f, head, 0.29f, 0.53f, -0.14f, 0.05f, 0.24f, 0.09f, Red, rx: -28f, rz: -20f);

        var glass = f.Pivot("Spyglass", head, new Vector3(0.12f, 0.2f, 0.225f), new Vector3(-7f, 14f, 0f));
        B(f, glass, 0f, 0f, 0.05f, 0.055f, 0.055f, 0.12f, Brass);
        B(f, glass, 0f, 0f, 0.16f, 0.09f, 0.09f, 0.13f, Leather);
        B(f, glass, 0f, 0f, 0.29f, 0.115f, 0.115f, 0.14f, Brass);
        B(f, glass, 0f, 0f, 0.363f, 0.085f, 0.085f, 0.008f, Glass);
        f.Posing = fig =>
        {
            fig.ArmR.localRotation = Quaternion.Euler(-128f, -8f, 0f);
            fig.ArmL.localRotation = Quaternion.Euler(8f, 0f, -14f);
        };
    }
}
