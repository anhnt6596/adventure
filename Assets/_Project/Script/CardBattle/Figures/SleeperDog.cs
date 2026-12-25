using UnityEngine;
using static DogParts;

// A navigator to change to: a silver corgi in her pyjamas and a drooping nightcap, a sleep mask with wide-awake eyes
// painted on it, an alarm clock in her arms and a bubble at her nose.
public static class SleeperDog
{
    public static void Build(BlockFigure f)
    {
        Color fur = new Color(0.4f, 0.47f, 0.62f), silk = new Color(0.17f, 0.098f, 0.81f), pale = new Color(0.72f, 0.7f, 0.95f);
        Color pink = new Color(1f, 0.27f, 0.38f), moon = new Color(1f, 0.58f, 0.045f);
        f.Frame(legs: silk, feet: pink, torso: silk, sleeves: silk, paws: White, stature: 0.86f);
        // Bunny slippers.
        foreach (var leg in new[] { f.LegL, f.LegR })
        {
            B(f, leg, 0f, -0.18f, 0.04f, 0.155f, 0.09f, 0.21f, pink);
            foreach (int s in Sides) B(f, leg, s * 0.04f, -0.115f, 0.09f, 0.03f, 0.09f, 0.025f, pink, rx: -20f);
        }
        B(f, f.Torso, 0f, 0.01f, 0f, 0.4f, 0.05f, 0.3f, pale);
        foreach (int s in Sides) B(f, f.Torso, s * 0.09f, f.Neck - 0.03f, 0.13f, 0.17f, 0.07f, 0.05f, pale, rz: s * 14f);
        foreach (var arm in new[] { f.ArmL, f.ArmR }) B(f, arm, 0f, -0.14f, 0f, 0.128f, 0.04f, 0.148f, pale);
        f.Tail = f.Pivot("Tail", f.Torso, new Vector3(0f, 0.09f, -0.15f));
        B(f, f.Tail, 0f, 0f, 0f, 0.12f, 0.11f, 0.08f, White);

        var head = Head(f, fur);
        B(f, head, 0f, 0.2f, 0.012f, 0.1f, 0.375f, 0.392f, White);
        B(f, head, 0f, 0.075f, 0.205f, 0.36f, 0.14f, 0.02f, White);
        B(f, head, 0f, 0.09f, 0.25f, 0.2f, 0.11f, 0.1f, White);
        B(f, head, 0f, 0.13f, 0.305f, 0.075f, 0.05f, 0.03f, Black);
        B(f, head, 0.01f, 0.058f, 0.3f, 0.05f, 0.03f, 0.012f, Mouth);
        B(f, head, 0f, 0.215f, 0.01f, 0.475f, 0.03f, 0.41f, pink);
        foreach (int s in Sides)
        {
            // The mask over each eye, and the eye painted on it.
            B(f, head, s * 0.112f, 0.215f, 0.22f, 0.2f, 0.145f, 0.03f, pink);
            B(f, head, s * 0.112f, 0.215f, 0.236f, 0.13f, 0.11f, 0.014f, Shine);
            B(f, head, s * 0.1f, 0.212f, 0.245f, 0.06f, 0.075f, 0.014f, Black);
            for (int k = 0; k < 3; k++) B(f, head, s * (0.075f + k * 0.045f), 0.292f, 0.236f, 0.014f, 0.04f, 0.014f, Black, rz: s * (10f - k * 22f));
            B(f, head, s * 0.18f, 0.095f, 0.219f, 0.06f, 0.035f, 0.01f, pink);
            var ear = f.Pivot("Ear", head, new Vector3(s * 0.2f, 0.33f, -0.02f), new Vector3(0f, 0f, s * -20f));
            B(f, ear, 0f, 0.09f, 0f, 0.16f, 0.18f, 0.07f, fur);
            B(f, ear, 0f, 0.2f, 0f, 0.09f, 0.08f, 0.06f, fur);
            B(f, ear, 0f, 0.09f, 0.036f, 0.09f, 0.14f, 0.012f, pink);
        }
        B(f, head, 0f, 0.385f, 0f, 0.27f, 0.06f, 0.33f, pale);
        B(f, head, 0f, 0.45f, -0.01f, 0.23f, 0.09f, 0.27f, silk);
        var cap = f.Pivot("Cap", head, new Vector3(0f, 0.49f, -0.03f), new Vector3(0f, 0f, 35f));
        B(f, cap, 0f, 0.05f, 0f, 0.16f, 0.14f, 0.18f, silk);
        var droop = f.Pivot("Droop", cap, new Vector3(0f, 0.11f, 0f), new Vector3(0f, 0f, 70f));
        B(f, droop, 0f, 0.09f, 0f, 0.11f, 0.2f, 0.12f, silk);
        B(f, droop, 0f, 0.21f, 0f, 0.13f, 0.11f, 0.13f, moon);
        var bubble = f.Pivot("Bubble", head, new Vector3(0.05f, 0.125f, 0.32f));
        foreach (int k in new[] { 0, 1 }) B(f, bubble, 0.05f, -0.02f, 0.03f + k * 0.006f, 0.1f, 0.1f, 0.07f, Glass, rz: k * 45f);
        B(f, bubble, 0.03f, 0.01f, 0.078f, 0.025f, 0.025f, 0.01f, Shine);

        var clock = f.Pivot("Clock", f.Torso, new Vector3(0f, 0.12f, 0.235f), new Vector3(0f, 0f, -8f));
        foreach (int k in new[] { 0, 1 }) B(f, clock, 0f, 0f, k * 0.006f, 0.21f, 0.21f, 0.08f, Red, rz: k * 45f);
        foreach (int k in new[] { 0, 1 }) B(f, clock, 0f, 0f, 0.045f + k * 0.005f, 0.155f, 0.155f, 0.012f, White, rz: k * 45f);
        B(f, clock, 0f, 0.028f, 0.06f, 0.016f, 0.07f, 0.01f, Black);
        B(f, clock, 0.02f, 0f, 0.06f, 0.055f, 0.016f, 0.01f, Black);
        foreach (int s in Sides) B(f, clock, s * 0.075f, 0.135f, 0f, 0.075f, 0.05f, 0.06f, Brass, rz: s * -35f);
        f.Posing = fig =>
        {
            float breath = Mathf.Sin(Time.time * 1.571f);
            BothPaws(fig, -62f, 24f);
            bubble.localScale = Vector3.one * (0.85f + breath * 0.35f);
            fig.Head.localRotation = Quaternion.Euler(6f + breath * 4f, 0f, 9f);
            fig.Torso.localRotation = Quaternion.Euler(2f + breath * 2f, 0f, 0f);
        };
    }
}
