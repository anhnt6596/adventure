using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Random = UnityEngine.Random;

// A crate or a barrel off some ship.
public sealed partial class SeaLife
{
    sealed class Drift
    {
        public bool Round, Wet, Sinking;
        public Vector2 At, Flow, Push;
        public float Age, Life, Y = -Deep, Rise, Turn, Spin, Tip = .5f, Tipping;
        public float Fish, Hunter;   // the age at which each comes
    }

    static readonly Color Silver = ((Color)JointedBlocks.Hex(0xcfdde6)).linear, Steel = ((Color)JointedBlocks.Hex(0x9fc4dc)).linear;

    Transform _crate;
    readonly Renderer[] _kinds = new Renderer[2];   // the crate, the barrel
    readonly List<Mesh> _wares = new();
    Drift _drift;
    Vector2 _wreck;   // where it is, or was last

    void BuildCrate()
    {
        const int wood = 0xb97a3d, edge = 0x8a5229, hoop = 0x5d6670;
        _crate = new GameObject("Drifting") { layer = gameObject.layer }.transform;
        _crate.SetParent(transform, false);
        var box = new List<JointedBlocks.Block> { new(0f, 0f, 0f, 1.2f, 1.2f, 1.2f, wood) };
        for (int n = 0; n < 4; n++)
        {
            float i = (n & 1) == 0 ? -.58f : .58f, k = (n & 2) == 0 ? -.58f : .58f;
            box.Add(new(i, 0f, k, .22f, 1.36f, .22f, edge));
            box.Add(new(i, k, 0f, .21f, .21f, .94f, edge));
            box.Add(new(0f, i, k, .94f, .21f, .21f, edge));
        }
        var barrel = new List<JointedBlocks.Block>
        {
            new(0f, 0f, 0f, .8f, 1.5f, 1.12f, wood), new(0f, 0f, 0f, 1.12f, 1.49f, .8f, wood), new(0f, 0f, 0f, .98f, 1.48f, .98f, wood),
            new(0f, 0f, 0f, .72f, 1.56f, .72f, 0xa86b33),
        };
        foreach (float y in new[] { -.42f, .42f })
        {
            barrel.Add(new(0f, y, 0f, .84f, .13f, 1.2f, hoop));
            barrel.Add(new(0f, y, 0f, 1.2f, .12f, .84f, hoop));
            barrel.Add(new(0f, y, 0f, 1.05f, .11f, 1.05f, hoop));
        }
        _kinds[0] = Ware("Crate", box);
        _kinds[1] = Ware("Barrel", barrel);
    }

    Renderer Ware(string name, List<JointedBlocks.Block> blocks)
    {
        var mesh = new BlockMesh(name);
        foreach (var block in blocks) mesh.Add(block.At, block.Size, Quaternion.identity, ((Color)block.Color).linear);
        mesh.Apply();
        _wares.Add(mesh.Mesh);
        var part = new GameObject(name) { layer = gameObject.layer };
        part.transform.SetParent(_crate, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh.Mesh;
        var shown = part.AddComponent<MeshRenderer>();
        shown.sharedMaterial = _look;
        shown.shadowCastingMode = ShadowCastingMode.Off;
        shown.receiveShadows = false;
        shown.lightProbeUsage = LightProbeUsage.Off;
        shown.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return shown;
    }

    void SetAdrift()
    {
        float a = Facing + Random.Range(-.5f, .5f), way = Random.value < .5f ? 1f : -1f;
        _drift = new Drift
        {
            Round = Random.value < .4f, At = Way(a) * _far,
            Flow = new Vector2(-Sin(a), Cos(a)) * (.38f * way),   // along the shore, as the current sets
            Turn = Random.value * 6f, Spin = .12f * way, Life = Random.Range(75f, 95f),
            Fish = Random.Range(9f, 14f), Hunter = Random.value < .75f ? Random.Range(30f, 40f) : float.PositiveInfinity
        };
        _wreck = _drift.At;
        _kinds[0].enabled = !_drift.Round;
        _kinds[1].enabled = _drift.Round;
        _crate.gameObject.SetActive(true);
    }

    void EndDrift()
    {
        _drift = null;
        _crate.gameObject.SetActive(false);
    }

    void Knock(Drift s, Vector2 from)
    {
        s.Push = (s.At - from).normalized * 2f;
        s.Spin = 1.6f;
        s.Tipping += 2.6f;
        s.Rise -= 1.6f;
        Splash(s.At, 1.3f, 8);
    }

    bool Float(Drift s, float dt)
    {
        s.Age += dt;
        s.Sinking = s.Age > s.Life;
        float heavy = Ease((s.Age - s.Life + 14f) / 14f), down = s.Sinking ? Deep * Ease((s.Age - s.Life) / 9f) : 0f;
        s.Push *= Exp(-.8f * dt);
        _wreck = s.At += (s.Flow + s.Push) * dt;
        // The water bears it up: out of the deep it shoots past the surface, falls back and settles.
        float rest = .16f + .09f * Sin(_time * 1.5f) + .05f * Sin(_time * 2.3f) - .42f * heavy - down;
        s.Rise += ((rest - s.Y) * (s.Wet ? 16f : 3f) - s.Rise * (s.Wet ? 2.6f : .7f)) * dt;
        s.Y += s.Rise * dt;
        if (!s.Wet && s.Y > -.1f)
        {
            s.Wet = true;
            s.Rise = Min(s.Rise, 3.6f);
            Splash(s.At, 1.5f, 10);
        }
        s.Spin += (.12f * Sign(s.Spin) - s.Spin) * Near(.7f, dt);
        s.Turn += s.Spin * dt;
        // A barrel lies on its side and rolls; a crate rides on a slant.
        s.Tipping += (-(s.Tip - (s.Round ? PI / 2f : .16f) - .5f * heavy) * 6f - s.Tipping * 1.5f) * dt;
        s.Tip += s.Tipping * dt;
        _crate.SetLocalPositionAndRotation(new Vector3(s.At.x, _sea + s.Y, s.At.y),
            Turn(s.Tip + .09f * Sin(_time * 1.25f), s.Turn, .1f * Sin(_time * 1.6f + 1f)));
        // What floats draws small fish into its shade, and they draw the shark.
        if (s.Age > s.Fish && !s.Sinking)
        {
            s.Fish = float.PositiveInfinity;
            float a = Random.value * 6f;
            var places = new List<Vector2> { Way(a) * 18f };
            for (int i = 0; i < 46; i++) places.Add(Way(a + i * .8f) * (1.5f + .5f * Sin(i * 1.3f)));
            Gather(new SeaTrack(places), s, -1, Silver, Steel);
        }
        if (s.Age > s.Hunter && _prowl == null && !s.Sinking)
        {
            s.Hunter = float.PositiveInfinity;
            // Round and round, closer each time; then it has to know what the thing is, and off.
            float a = Random.value * 6f, end = a + .5f + 14f * .75f;
            var places = new List<Vector2> { Way(a) * 26f };
            for (int i = 0; i < 14; i++) places.Add(Way(a + .5f + i * .75f) * (8f - 3.4f * i / 13f));
            places.Add(Way(end + .5f) * 2.1f);
            places.Add(Way(end + 2.6f) * 9f);
            places.Add(Way(end + 2.9f) * 28f);
            Prowl(new SeaTrack(places), Job.Crate);
        }
        if (s.Sinking)
            foreach (var school in _schools)
                if (school.On && school.Under == s) Scatter(school, s.At);
        return s.Age < s.Life + 9f;
    }
}
