using UnityEngine;

// The wind off a Guild Master's palm (Docs/ui-mockups/bang-fight.js): the shape of a palm pressed out of the air, growing as it
// goes, three rings drawn after it and streaks beside it; dust is raised where it ends.
sealed class PalmWind : MonoBehaviour
{
    const float High = 0.42f, Flight = 0.28f, Fades = 0.22f;
    const int Rings = 3, Streaks = 14, Puffs = 10;
    static readonly Color Pale = Color.white, Air = SkillFx.Hex(0xbdeef5), Dust = SkillFx.Hex(0xf2ead6);
    static readonly int ColorId = Shader.PropertyToID("_BaseColor");
    static Material _air;
    static MaterialPropertyBlock _block;

    public static readonly GaleLook Look = new GaleLook
    {
        Starts = 0.18f, Flight = Flight, Slows = 1.6f,
        Build = gale => gale.gameObject.AddComponent<PalmWind>().Build(),
        Draw = gale => gale.GetComponent<PalmWind>().Draw(gale),
    };

    Transform _palm;
    readonly Transform[] _rings = new Transform[Rings], _streaks = new Transform[Streaks];

    Transform Piece(string label, Mesh mesh, Transform parent)
    {
        if (_air == null) _air = SkillFx.Unlit(Color.white);
        return SkillFx.Piece(label, parent, mesh, _air);
    }

    void Build()
    {
        _palm = new GameObject("Palm") { layer = gameObject.layer }.transform;
        _palm.SetParent(transform, false);
        void Chunk(float x, float y, float w, float h, float d, float turn)
        {
            var t = Piece("Chunk", SkillFx.Cube, _palm);
            t.localPosition = new Vector3(x, y, 0f);
            t.localRotation = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg);
            t.localScale = new Vector3(w, h, d);
        }
        Chunk(0f, 0f, 0.52f, 0.46f, 0.12f, 0f);
        Chunk(-0.2f, 0.4f, 0.115f, 0.3f, 0.11f, 0.07f);
        Chunk(-0.067f, 0.45f, 0.115f, 0.4f, 0.11f, 0.02f);
        Chunk(0.067f, 0.44f, 0.115f, 0.38f, 0.11f, -0.02f);
        Chunk(0.2f, 0.38f, 0.115f, 0.28f, 0.11f, -0.07f);
        Chunk(-0.35f, 0.02f, 0.13f, 0.32f, 0.11f, 0.75f);
        for (int i = 0; i < Rings; i++)
        {
            _rings[i] = Piece("Ring", SkillFx.Hoop, transform);
            _rings[i].localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        for (int i = 0; i < Streaks; i++) _streaks[i] = Piece("Streak", SkillFx.Cube, transform);
    }

    static void Tint(Transform piece, Color colour, float alpha)
    {
        _block ??= new MaterialPropertyBlock();
        colour.a = alpha;
        _block.SetColor(ColorId, colour);
        piece.GetComponent<Renderer>().SetPropertyBlock(_block);
    }

    bool Draw(Gale gale)
    {
        float over = Mathf.Max(0f, gale.Over), left = 1f - SkillFx.Smooth(0f, Fades, over), at = gale.Front;
        float size = Mathf.Lerp(0.2f, 0.62f, SkillFx.Smooth(0f, Flight, gale.Age)) + 0.12f * SkillFx.Smooth(0f, Fades, over);
        _palm.localPosition = new Vector3(0f, High, at);
        _palm.localScale = Vector3.one * size;
        foreach (Transform chunk in _palm) Tint(chunk, Pale, 0.82f * left);
        for (int i = 0; i < Rings; i++)
        {
            float z = at - 0.2f - i * 0.2f;
            _rings[i].gameObject.SetActive(z > 0.3f);
            _rings[i].localPosition = new Vector3(0f, High + 0.03f, z);
            _rings[i].localScale = Vector3.one * (size * (0.62f - 0.1f * i));
            Tint(_rings[i], Air, (0.62f - 0.14f * i) * left);
        }
        for (int i = 0; i < Streaks; i++)
        {
            float turn = i * 2.4f, r = size * (0.45f + 0.35f * (i * 0.37f % 1f)), z = at + 0.02f - i * 0.29f % 1f * 0.7f;
            _streaks[i].gameObject.SetActive(z > 0.4f);
            _streaks[i].localPosition = new Vector3(Mathf.Cos(turn) * r, High + 0.04f + Mathf.Sin(turn) * r * 0.9f, z);
            _streaks[i].localScale = new Vector3(0.02f, 0.02f, 0.16f + 0.22f * (i * 0.61f % 1f));
            Tint(_streaks[i], Pale, 0.7f * left);
        }
        if (gale.Over >= 0f && gale.Drawn == 0)
        {
            gale.Drawn = 1;
            for (int i = 0; i < Puffs; i++)
            {
                float a = i * Mathf.PI * 2f / Puffs;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.8f);
                BossFx.Bit(transform.TransformPoint(way * 0.12f + new Vector3(0f, 0.05f, at)), Vector3.one * 0.085f, Dust, transform.rotation * (way * 0.9f + Vector3.up * 0.25f), 0.45f, 0f, 160f);
            }
        }
        return over < Fades;
    }
}
