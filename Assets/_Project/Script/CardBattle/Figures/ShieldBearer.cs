using UnityEngine;

// One behind a great shield, a weapon in his right paw. He swings the shield aside to strike past it. Planted, it is driven
// into the ground and he sits tight behind it, doing nothing else.
abstract class ShieldBearer : KeyedMoves
{
    static readonly Color Dust = new Color(0.8f, 0.7f, 0.52f), Earth = new Color(0.4f, 0.28f, 0.14f);

    protected abstract void Dress(BlockFigure f);

    // Where the shield is built, round its middle; it reaches 0.375 down from there, to the ground.
    protected Transform Shield()
    {
        LeftGrip();
        F.ArmL.localScale = V(1f, 1.25f, 1f);
        var shield = F.Pivot("Shield", GripL, V(0.13f, -0.1f, 0.13f));
        // Dead on his back, he has it lying flat on top of him.
        F.Settling = k =>
        {
            GripL.localRotation = Quaternion.Slerp(GripL.localRotation, Quaternion.identity, k);
            shield.localPosition = Vector3.Lerp(shield.localPosition, V(0.235f, -0.03f, 0.2f), k);
        };
        return shield;
    }

    protected sealed override void Lay(BlockFigure f)
    {
        Dress(f);
        Rest = new Key { R = V(-20f, 0f, 20f), Held = V(-128f, 22f), L = V(-83f, 26f), HeldL = V(0f, 6f), Head = V(4f) };
        Stride = Rest with { L = V(-106f, 26f), HeldL = V(-8f, 6f), Torso = V(4f), Head = V(0f) };   // carried clear of the ground, upright however he leans
        ArmSwing = 5f;
        var aside = Rest with { R = V(-160f, 0f, 26f), Held = V(-205f, 0f, 24f), L = V(-70f, -28f), HeldL = V(0f, -34f), Torso = V(-10f, 14f), Head = V(4f, -12f), LegL = -16f, LegR = 16f };
        var blow = Rest with { R = V(-66f, -8f), Held = V(-72f, -8f), L = V(-112f, -44f), HeldL = V(-14f, -46f), Torso = V(18f, -14f), Head = V(-10f, 12f), At = V(0f, 0f, 0.1f), LegL = 28f, LegR = -34f, Snap = true };
        Attack = new Move(1f, new[] { aside with { T = 0.42f }, blow with { T = 0.5f }, blow with { T = 0.68f } }, (0.49f, null));

        Stance = new Move(0.75f, new[]
        {
            Rest with { T = 0.22f, L = V(-118f, 22f), HeldL = V(-6f, 4f), Torso = V(-10f), At = V(0f, 0.05f), LegL = 0f, LegR = 0f },
            Rest with { T = 0.34f, L = V(-62f, 26f), HeldL = V(0f, 4f), Torso = V(8f), Head = V(-2f), Low = 0.075f, LegL = -34f, LegR = 34f, Snap = true },
        }, (0.32f, DriveIn));
    }

    protected override bool Stands => F.Planted;
    protected override bool StanceTakesAll => true;

    void DriveIn()
    {
        Vector3 at = World(0f, 0f, 0.3f);
        at.y = F.transform.position.y + 0.03f;
        BossFx.Ring(at, 0.6f * Tall, Dust);
        BossFx.Burst(at, 10, 0.07f, Earth, 1.5f, 0.35f, 5f);
    }
}
