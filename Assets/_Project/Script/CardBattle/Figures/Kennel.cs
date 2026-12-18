using System.Collections.Generic;
using UnityEngine;

// The player's mob camp: a puppy kennel. A wooden doghouse with a roof in the side's colour stands in the corner of a
// fenced dirt yard with a food bowl, a ball and a few bones about. As the next puppy comes due one peeks further and
// further out of the door; when it comes out the house gives a little hop.
//
// The house is built in footprint widths and scaled to the structure's footprint; the yard in world units over the
// camp's whole cell, centred where it is told.
public class Kennel : MonoBehaviour
{
    const float FlashTime = 0.08f;
    const float HopTime = 0.25f;
    const float Hop = 0.15f;            // squash at the bottom of the hop, as a share of the height
    const float PeekFrom = 0.5f;        // the puppy starts to show when the next is this far along
    const float DoorYaw = 135f;         // the door looks out at the camera's default view, into the yard
    const float RoofTop = 0.86f;
    const float Picket = 0.16f;         // fence spacing, world units
    const float FenceHeight = 0.18f;

    static readonly Color Wood = new Color(0.85f, 0.65f, 0.4f);
    static readonly Color WoodDark = new Color(0.55f, 0.36f, 0.2f);
    static readonly Color Doorway = new Color(0.15f, 0.1f, 0.08f);
    static readonly Color Plaque = new Color(0.97f, 0.94f, 0.86f);
    static readonly Color Dirt = new Color(0.62f, 0.5f, 0.36f);
    static readonly Color Fence = new Color(0.96f, 0.95f, 0.9f);
    static readonly Color Ball = new Color(0.95f, 0.3f, 0.25f);
    static readonly Color PupWhite = new Color(0.97f, 0.97f, 0.95f);
    static readonly Color PupSpot = new Color(0.12f, 0.12f, 0.12f);

    readonly List<Renderer> _parts = new List<Renderer>();
    FigureModel _model;   // its Blender model, if it has one (BlockBake): the boxes not in _parts
    readonly List<Material> _paint = new List<Material>();
    Transform _house, _peek;
    Barracks _barracks;
    float _flash, _hop, _last;

    public float Height { get; private set; }

    public static Kennel Build(BattleStructure structure, float width, Vector3 yardCenter, float yardSide, Color side)
    {
        var root = new GameObject("Kennel") { layer = BattleVisual.Layer }.transform;
        root.SetParent(structure.transform, false);
        var kennel = root.gameObject.AddComponent<Kennel>();

        kennel._house = kennel.Pivot("House", root, Vector3.zero, new Vector3(0f, DoorYaw, 0f));
        kennel._house.localScale = Vector3.one * width;
        // The house only: the yard is built to the camp's size.
        BlockBake.Begin("Kennel", kennel._house, side);
        kennel.House(kennel._house, side);
        kennel._model = BlockBake.End();

        var yard = kennel.Pivot("Yard", root, Vector3.zero);
        yard.position = yardCenter;
        kennel.Yard(yard, yardSide, side, root.position);

        kennel.Height = RoofTop * width;
        structure.Health.Damaged += _ => kennel.Flash();
        return kennel;
    }

    // The camp's spawner is attached after the body is built, so it is looked up once both are in place.
    void Start() => _barracks = GetComponentInParent<Barracks>();

    // Front is +z. Walls, a gable roof in the side's colour with a bone along the ridge, an arched doorway with a
    // name plaque over it, and the peeking puppy inside the door.
    void House(Transform h, Color side)
    {
        Part(h, new Vector3(0f, 0.03f, 0f), new Vector3(0.86f, 0.06f, 0.86f), WoodDark);
        Part(h, new Vector3(0f, 0.27f, 0f), new Vector3(0.8f, 0.48f, 0.8f), Wood);
        // The gable ends, stepped up under the roof.
        Part(h, new Vector3(0f, 0.56f, 0f), new Vector3(0.56f, 0.12f, 0.8f), Wood);
        Part(h, new Vector3(0f, 0.67f, 0f), new Vector3(0.32f, 0.1f, 0.8f), Wood);
        Part(h, new Vector3(0f, 0.76f, 0f), new Vector3(0.1f, 0.08f, 0.8f), Wood);
        for (int s = -1; s <= 1; s += 2)
            Part(h, new Vector3(s * 0.21f, 0.665f, 0f), new Vector3(0.56f, 0.05f, 0.96f), side, new Vector3(0f, 0f, -s * 38f));
        var bone = Pivot("Bone", h, new Vector3(0f, RoofTop + 0.01f, 0f), new Vector3(90f, 0f, 0f));
        BoneProp.Build(bone, Vector3.zero, (p, c, s, col) => Part(p, c, s, col));

        Part(h, new Vector3(0f, 0.19f, 0.401f), new Vector3(0.3f, 0.3f, 0.01f), Doorway);
        Part(h, new Vector3(0f, 0.355f, 0.401f), new Vector3(0.2f, 0.06f, 0.01f), Doorway);
        Part(h, new Vector3(0f, 0.57f, 0.405f), new Vector3(0.26f, 0.08f, 0.01f), Plaque);

        // A spotted puppy's head, back inside the wall until it peeks.
        _peek = Pivot("Peek", h, new Vector3(0f, 0.17f, 0.25f));
        Part(_peek, Vector3.zero, new Vector3(0.22f, 0.18f, 0.2f), PupWhite);
        Part(_peek, new Vector3(0f, -0.03f, 0.11f), new Vector3(0.1f, 0.07f, 0.04f), PupWhite);
        Part(_peek, new Vector3(0f, -0.01f, 0.135f), new Vector3(0.04f, 0.03f, 0.015f), PupSpot);
        for (int s = -1; s <= 1; s += 2)
        {
            Part(_peek, new Vector3(s * 0.05f, 0.03f, 0.101f), new Vector3(0.03f, 0.035f, 0.01f), PupSpot);
            Part(_peek, new Vector3(s * 0.12f, -0.01f, 0f), new Vector3(0.03f, 0.14f, 0.1f), PupSpot);
        }
    }

    // A dirt floor over the cell, a low white picket fence round it with gaps in the two sides toward the camera,
    // a bowl in the side's colour by the door, a ball and a few bones lying about.
    void Yard(Transform y, float side, Color team, Vector3 house)
    {
        Part(y, new Vector3(0f, 0.015f, 0f), new Vector3(side, 0.03f, side), Dirt);

        float half = side * 0.5f - 0.03f;
        int count = Mathf.Max(2, Mathf.RoundToInt(side / Picket));
        for (int edge = 0; edge < 4; edge++)
        {
            var rot = Quaternion.Euler(0f, edge * 90f, 0f);
            bool gate = edge == 1 || edge == 2;   // the +x side and the -z side
            for (int i = 0; i <= count; i++)
            {
                float along = -half + 2f * half * i / count;
                if (gate && Mathf.Abs(along) < side * 0.15f) continue;
                Part(y, rot * new Vector3(along, FenceHeight * 0.5f, half), new Vector3(0.035f, FenceHeight, 0.035f), Fence);
            }
            // The rails run either side of the gate.
            foreach (float h in new[] { 0.06f, 0.13f })
            {
                var turn = new Vector3(0f, edge * 90f, 0f);
                if (!gate)
                {
                    Part(y, rot * new Vector3(0f, h, half), new Vector3(2f * half, 0.025f, 0.02f), Fence, turn);
                    continue;
                }
                float gap = side * 0.15f, len = half - gap;
                for (int s = -1; s <= 1; s += 2)
                    Part(y, rot * new Vector3(s * (gap + len * 0.5f), h, half), new Vector3(len, 0.025f, 0.02f), Fence, turn);
            }
        }

        // In the yard's frame, toward the yard's middle from the house.
        Vector3 doorstep = y.InverseTransformPoint(house) * 0.45f;
        var bowl = Pivot("Bowl", y, doorstep + new Vector3(0.18f, 0.03f, 0f));
        Part(bowl, new Vector3(0f, 0.025f, 0f), new Vector3(0.14f, 0.05f, 0.14f), team);
        Part(bowl, new Vector3(0f, 0.05f, 0f), new Vector3(0.1f, 0.01f, 0.1f), WoodDark);
        Part(y, new Vector3(0.3f, 0.08f, -0.25f), new Vector3(0.1f, 0.1f, 0.1f), Ball, new Vector3(0f, 30f, 0f));
        foreach (var (x, z, yaw) in new[] { (-0.2f, -0.45f, 30f), (0.5f, 0.3f, -60f) })
        {
            var bone = Pivot("Bone", y, new Vector3(x, 0.05f, z), new Vector3(90f, yaw, 0f));
            bone.localScale = Vector3.one * 0.5f;
            BoneProp.Build(bone, Vector3.zero, (p, c, s, col) => Part(p, c, s, col));
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (_flash > 0f && (_flash -= dt) <= 0f) Paint(false);

        float progress = _barracks != null ? _barracks.Progress : 0f;
        if (progress < _last - 0.5f) _hop = HopTime;   // the timer started over: a puppy has just come out
        _last = progress;

        float peek = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PeekFrom, 1f, progress));
        _peek.localPosition = new Vector3(0f, 0.17f, Mathf.Lerp(0.25f, 0.43f, peek));

        float squash = 0f;
        if (_hop > 0f)
        {
            _hop -= dt;
            squash = Mathf.Sin((1f - _hop / HopTime) * Mathf.PI) * Hop;
        }
        float w = _house.localScale.x;
        _house.localScale = new Vector3(w, w * (1f - squash), w);
    }

    Transform Pivot(string name, Transform parent, Vector3 at, Vector3 euler = default)
    {
        var t = new GameObject(name) { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(euler);
        return t;
    }

    void Part(Transform parent, Vector3 center, Vector3 size, Color color, Vector3 euler = default)
    {
        var r = BlockFigure.Cube(parent, center, size, color, euler, takesShadows: true);
        if (r == null) return;   // its model brings it
        _parts.Add(r);
        _paint.Add(r.sharedMaterial);
    }

    void Flash()
    {
        _flash = FlashTime;
        Paint(true);
    }

    void Paint(bool white)
    {
        if (_model != null) _model.Flash = white ? 1f : 0f;
        for (int i = 0; i < _parts.Count; i++)
            if (_parts[i] != null) _parts[i].sharedMaterial = white ? BlockFigure.Material(Color.white, true) : _paint[i];
    }
}
