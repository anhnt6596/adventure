using UnityEngine;

// What is seen of an unseen wall (Bulwark): the door its bearer holds, as wide as all it covers and see-through. It comes up
// out of the ground, gives a little at each blow it takes, and sinks away.
sealed class WallGhost : MonoBehaviour
{
    static readonly LoosePool<WallGhost> Resting = new LoosePool<WallGhost>("WallGhost");
    static readonly Color Frame = new Color(1f, 0.72f, 0.32f, 0.42f), Panel = new Color(1f, 0.82f, 0.5f, 0.2f), Knob = new Color(1f, 0.9f, 0.45f, 0.6f);
    const float High = 0.95f, Thick = 0.05f, Beam = 0.09f;
    const float Waits = 0.2f, Rises = 0.18f, Sinks = 0.15f;   // it waits for its bearer to drive his own in
    const float Gives = 0.09f, Kick = 0.18f;                  // how far back a blow drives it, and for how long

    const float Ahead = 0.16f;                                // it is seen this far before the wall: clear of the door in his paw, short of a foe come up to strike

    float _age, _sinking, _kicked;
    Vector3 _foot;

    // foot: the middle of its foot on the ground. way: where it faces, level. half: how far it goes to each side.
    public static WallGhost Raise(Vector3 foot, Vector3 way, float half)
    {
        var ghost = Resting.Take(out bool fresh);
        if (fresh) ghost.Build();
        (ghost._foot, ghost._age, ghost._sinking, ghost._kicked) = (foot + way * Ahead, 0f, -1f, Kick);
        ghost.transform.SetPositionAndRotation(ghost._foot, Quaternion.LookRotation(way));
        ghost.transform.localScale = new Vector3(half * 2f, 0f, 1f);
        return ghost;
    }

    public void Sink() => _sinking = 0f;
    public void Struck() => _kicked = 0f;

    // One wide: it is stretched to what it covers.
    void Build()
    {
        void Box(float x, float y, float z, float w, float h, float d, Color c) =>
            BlockFigure.Cube(transform, new Vector3(x, y, z), new Vector3(w, h, d), c, default, false);
        const float Post = 0.045f, Bay = (1f - Post * 4f) / 3f;
        for (int i = 0; i < 4; i++) Box(-0.5f + Post * 0.5f + i * (Post + Bay), High * 0.5f, 0f, Post, High, Thick, Frame);
        for (int i = 0; i < 3; i++)
        {
            float x = -0.5f + Post + Bay * 0.5f + i * (Post + Bay);
            foreach (float y in new[] { Beam * 0.5f, High * 0.52f, High - Beam * 0.5f }) Box(x, y, 0f, Bay, Beam, Thick, Frame);
            float low = High * 0.52f - Beam * 1.5f, top = High * 0.48f - Beam * 1.5f;
            Box(x, Beam + low * 0.5f, 0f, Bay, low, Thick * 0.4f, Panel);
            Box(x, High - Beam - top * 0.5f, 0f, Bay, top, Thick * 0.4f, Panel);
        }
        Box(0.5f - Post * 1.5f - Bay * 0.12f, High * 0.52f, Thick * 1.1f, 0.03f, 0.07f, 0.05f, Knob);
    }

    void Update()
    {
        _age += Time.deltaTime;
        _kicked += Time.deltaTime;
        if (_sinking >= 0f) _sinking += Time.deltaTime;
        if (_sinking > Sinks) { Resting.Rest(this); return; }
        float up = Mathf.Clamp01((_age - Waits) / Rises), size = up * (1f + 0.6f * (1f - up));   // past its height and back
        if (_sinking >= 0f) size *= 1f - _sinking / Sinks;
        var scale = transform.localScale;
        transform.localScale = new Vector3(scale.x, size, 1f);
        float back = _kicked < Kick ? Gives * Mathf.Sin(Mathf.PI * _kicked / Kick) : 0f;
        transform.position = _foot - transform.forward * back;
    }
}
