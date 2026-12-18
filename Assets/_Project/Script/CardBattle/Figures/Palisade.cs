using UnityEngine;

// One piece of a barrier: two sharpened wooden stakes crossed in an X, legs splayed front and back along the way,
// and a length of rail through them below the crossing, running across the way the full width of the piece so the
// rails of pieces side by side join into one. On the home side a short flight of steps leads up to the rail: the way
// the player's troops climb over. Answers its height.
public static class Palisade
{
    static readonly Color Stake = new Color(0.62f, 0.44f, 0.26f);
    static readonly Color StakeDark = new Color(0.5f, 0.35f, 0.2f);
    static readonly Color Rail = new Color(0.42f, 0.28f, 0.16f);
    static readonly Color Step = new Color(0.7f, 0.52f, 0.32f);
    const float Lean = 35f;          // degrees each stake leans off upright
    const float StakeWidth = 0.08f;
    const float RailWidth = 0.07f;
    const float RailAt = 0.38f;      // the rail's height, as a share of the piece's
    const int Steps = 3;
    const float StepDepth = 0.1f;    // world units each step runs toward home
    const float StepWidth = 0.7f;    // as a share of the piece's width

    // across: the world axis across the way; home: the unit way toward the player's side; width: the piece's width.
    public static float Build(Transform parent, Vector3 across, Vector3 home, float width, float height)
    {
        bool acrossX = across == Vector3.right;
        float stakeLength = height / Mathf.Cos(Lean * Mathf.Deg2Rad);
        var stake = new Vector3(StakeWidth, stakeLength, StakeWidth);
        for (int side = -1; side <= 1; side += 2)
        {
            // Leaning about the across axis, so the X stands in the plane along the way.
            var tilt = acrossX ? new Vector3(side * Lean, 0f, 0f) : new Vector3(0f, 0f, side * Lean);
            BlockFigure.Cube(parent, Vector3.up * (height * 0.5f), stake, side < 0 ? Stake : StakeDark, tilt, takesShadows: true);
        }
        Vector3 rail = acrossX ? new Vector3(width, RailWidth, RailWidth) : new Vector3(RailWidth, RailWidth, width);
        BlockFigure.Cube(parent, Vector3.up * (height * RailAt), rail, Rail, takesShadows: true);

        // The steps: the highest by the rail, each lower one a step further toward home.
        float top = height * RailAt;
        for (int i = 0; i < Steps; i++)
        {
            float rise = top * (Steps - i) / Steps;
            Vector3 at = home * (StakeWidth + StepDepth * (i + 0.5f)) + Vector3.up * (rise * 0.5f);
            Vector3 size = acrossX ? new Vector3(width * StepWidth, rise, StepDepth) : new Vector3(StepDepth, rise, width * StepWidth);
            BlockFigure.Cube(parent, at, size, Step, takesShadows: true);
        }
        return height;
    }
}
