using System.Collections.Generic;
using UnityEngine;

// An arrow tower, either side's: a small open lookout on four stilts, a rail in the side's colour round its floor
// and an archery target hung on its front corner to say what it is, with two crossbowmen up on it (dogs, or the
// enemy's cats; the code calls them dogs). The tower shoots as one; the dogs take the shots in turn, and each bolt
// leaves the crossbow of the dog whose turn it is.
//
// Built in footprint widths (the stilts stand on a square one wide) and scaled to the structure's size.
public class ArcherHut : MonoBehaviour, IShooterView
{
    const float FlashTime = 0.08f;
    const float Floor = 0.65f;        // top of the floor the dogs stand on
    const float DogHeight = 0.55f;    // shows over the rail from the waist up
    const float StiltTop = 1f;        // the stilts stand up past the rail at the corners
    const float Corner = 0.38f;       // stilts stand this far out from the middle, both ways
    const float BoltGrow = 2.5f;      // a bolt swells to this many times its size in the crossbow as it flies off
    const float BigBoltSize = 2f;     // a crit's bolt, against an ordinary one
    static readonly Color Trail = new Color(1f, 1f, 1f, 0.6f);
    const float DogSpacing = 0.2f;    // either side of the middle

    static readonly Color Wood = new Color(0.62f, 0.44f, 0.27f);
    static readonly Color WoodDark = new Color(0.42f, 0.28f, 0.16f);
    static readonly Color Shaft = new Color(0.7f, 0.55f, 0.35f);
    static readonly Color Head = new Color(0.45f, 0.48f, 0.52f);
    static readonly Color Fletch = new Color(0.95f, 0.95f, 0.92f);
    static readonly Color TargetRed = new Color(0.85f, 0.2f, 0.18f);
    static readonly Color TargetWhite = new Color(0.96f, 0.94f, 0.88f);
    static readonly Color TargetGold = new Color(1f, 0.8f, 0.2f);

    readonly List<Renderer> _parts = new List<Renderer>();
    FigureModel _model;   // its Blender model, if it has one (BlockBake): the boxes not in _parts
    readonly List<Material> _paint = new List<Material>();
    readonly BlockFigure[] _dogs = new BlockFigure[2];
    BlockFigure _shooter;
    int _turn;
    float _flash;

    // The next bolt is a crit's, drawn bigger.
    public bool BigBolt { get; set; }

    // Top of the dogs' heads, in world units above the structure's foot.
    public float Height { get; private set; }

    public static ArcherHut Build(BattleStructure structure, float radius, Color side,
                                  TroopFigure archer = TroopFigure.CrossbowDog)
    {
        var root = new GameObject("ArcherHut") { layer = BattleVisual.Layer }.transform;
        root.SetParent(structure.transform, false);
        float scale = radius * 2f * 0.9f;
        root.localScale = Vector3.one * scale;

        var hut = root.gameObject.AddComponent<ArcherHut>();
        BlockBake.Begin("ArcherHut", root, side);
        hut.Lookout(root, side);
        hut.Target(root);
        for (int i = 0; i < hut._dogs.Length; i++)
        {
            var spot = new GameObject("Spot") { layer = root.gameObject.layer }.transform;
            spot.SetParent(root, false);
            spot.localPosition = new Vector3((i == 0 ? -1f : 1f) * DogSpacing, Floor, 0.05f);
            hut._dogs[i] = BlockFigure.Create(archer, spot, DogHeight);
        }
        hut.Height = Mathf.Max(Floor + DogHeight, StiltTop) * scale;
        hut._model = BlockBake.End();
        structure.Health.Damaged += _ => hut.Flash();
        return hut;
    }

    // The stilts from the ground up past the rail, the floor on them, and the rail: front and back run the full
    // width, the sides fit between them.
    void Lookout(Transform root, Color side)
    {
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            Part(root, new Vector3(x * Corner, StiltTop * 0.5f, z * Corner), new Vector3(0.08f, StiltTop, 0.08f), WoodDark);
        Part(root, new Vector3(0f, Floor - 0.03f, 0f), new Vector3(0.9f, 0.06f, 0.9f), Wood);
        for (int s = -1; s <= 1; s += 2)
        {
            Part(root, new Vector3(0f, Floor + 0.1f, s * 0.43f), new Vector3(0.9f, 0.2f, 0.04f), side);
            Part(root, new Vector3(s * 0.43f, Floor + 0.1f, 0f), new Vector3(0.04f, 0.2f, 0.82f), side);
        }
    }

    // Hung below the floor on the front-right stilt, facing out of the corner and a little askew: square rings
    // stepping out toward the gold, each one standing proud of the one behind it.
    void Target(Transform root)
    {
        const float standOff = 0.06f;   // from the stilt's middle, clear of it
        var hang = new GameObject("Target") { layer = gameObject.layer }.transform;
        hang.SetParent(root, false);
        hang.localPosition = new Vector3(Corner, Floor * 0.6f, -Corner);
        hang.localRotation = Quaternion.Euler(0f, -45f, 6f);

        Part(hang, new Vector3(0f, 0.17f, 0.01f - standOff), new Vector3(0.02f, 0.03f, 0.02f), WoodDark);   // the nail
        var rings = new[] { (0.28f, TargetRed), (0.21f, TargetWhite), (0.14f, TargetRed), (0.06f, TargetGold) };
        for (int i = 0; i < rings.Length; i++)
        {
            var (width, color) = rings[i];
            Part(hang, new Vector3(0f, 0f, -standOff - i * 0.008f), new Vector3(width, width, 0.02f), color);
        }
    }

    void Part(Transform parent, Vector3 center, Vector3 size, Color color)
    {
        var r = BlockFigure.Cube(parent, center, size, color, takesShadows: true);
        if (r == null) return;   // its model brings it
        _parts.Add(r);
        _paint.Add(r.sharedMaterial);
    }

    // The next dog in turn draws the shot; both turn to the target.
    public void WindUp(Vector3 direction, float duration)
    {
        _shooter = _dogs[_turn];
        _turn = (_turn + 1) % _dogs.Length;
        foreach (var dog in _dogs) dog.Aim(direction);
        _shooter.WindUp(direction, duration);
    }

    public void Strike(Vector3 direction)
    {
        if (_shooter != null) _shooter.Strike(direction);
    }

    // A bolt from the shooting dog's crossbow: leaves it at the crossbow's size, swells as it flies and draws a trail,
    // so it reads from the camera's distance.
    public void Shoot(IDamageable target, float speed, float damage, object source)
    {
        var dog = _shooter != null ? _shooter : _dogs[0];
        ThrownProp.Launch(dog.Muzzle.position, target, speed, damage, source, Bolt, dog.transform.lossyScale.x,
            tumble: false, grow: BoltGrow * (BigBolt ? BigBoltSize : 1f), trail: Trail);
    }

    // Point along +z, in the dog's body heights: a shaft, a metal head and a cross of white flights.
    static void Bolt(Transform root)
    {
        BlockFigure.Cube(root, Vector3.zero, new Vector3(0.025f, 0.025f, 0.3f), Shaft);
        BlockFigure.Cube(root, new Vector3(0f, 0f, 0.16f), new Vector3(0.045f, 0.045f, 0.05f), Head, shadow: false);
        BlockFigure.Cube(root, new Vector3(0f, 0f, -0.13f), new Vector3(0.07f, 0.008f, 0.06f), Fletch, shadow: false);
        BlockFigure.Cube(root, new Vector3(0f, 0f, -0.13f), new Vector3(0.008f, 0.07f, 0.06f), Fletch, shadow: false);
    }

    void Flash()
    {
        _flash = FlashTime;
        Paint(true);
        foreach (var dog in _dogs) dog.Flash();
    }

    void Update()
    {
        if (_flash > 0f && (_flash -= Time.deltaTime) <= 0f) Paint(false);
    }

    void Paint(bool white)
    {
        if (_model != null) _model.Flash = white ? 1f : 0f;
        for (int i = 0; i < _parts.Count; i++)
            if (_parts[i] != null) _parts[i].sharedMaterial = white ? BlockFigure.Material(Color.white, true) : _paint[i];
    }
}
