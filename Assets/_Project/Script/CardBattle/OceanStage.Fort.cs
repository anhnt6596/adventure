using System;
using UnityEngine;
using Object = UnityEngine.Object;

// The cats' side of the opening: the first battle's island half past one off the bow, a cannon on its shore under two
// tall flags, its gunner, and the shot that lands beside the ship.
public sealed partial class OceanStage
{
    // The ship is not there yet: the base faces the course she sails, so from here the island is seen at an angle.
    const float Bearing = 45f, ShoreY = SeaLevel - CatIslandMix.SeaLevel;
    static readonly Vector2 Afar = new(-55.3f, -55f), Base = new(41f, 51.3f);   // where its base lies from the ship; the base's place on the island
    static readonly Vector3 GunAt = new(5f, ShoreY, -4.3f), GunnerAt = new(1.8f, ShoreY, -5.3f);

    static readonly Color CatRed = new Color(0.73f, 0.032f, 0.019f), CatDark = new Color(0.16f, 0.03f, 0.04f), CatWhite = new(.97f, .95f, .9f);
    static readonly Color Gold = new(1f, .8f, .2f), Iron = new(.24f, .25f, .28f), Wood = new(.45f, .27f, .14f);

    // Seconds the ball is in the air, and the splash after it.
    public const float Flight = 1.05f;
    const int Drops = 150, Column = 80, Puffs = 9;
    static readonly int[] DropColors = { 0xffffff, 0xbdf0ff, 0x62cdf0 };

    struct Drop
    {
        public float Around, Up, Out, Size, Spin;
        public Color Color;
    }

    Transform _isle, _gun, _muzzle, _gunner, _ball;
    readonly Transform[] _flags = new Transform[2], _puffs = new Transform[Puffs];
    readonly Material[] _smoke = new Material[Puffs];
    readonly Drop[] _drops = new Drop[Drops];
    BlockMesh _spray;
    GameObject _sprayPiece;
    float _laidAt, _squares, _upset = -9f, _fired = -9f;
    bool _struck = true;
    Vector3 _shotFrom, _shotTo;

    // Answers the floor of the sea round the island, in the stage's frame.
    DepthSea.Bed BuildFort(string island)
    {
        _isle = Pivot(transform, new Vector3(Afar.x, 0f, Afar.y), new Vector3(0f, Turned, 0f));
        var bed = BuildIsland(island);

        var battery = Pivot(_isle, GunAt, new Vector3(0f, -Bearing, 0f));
        battery.localScale = Vector3.one * .95f;
        Block(battery, new(0f, .42f, 0f), new(2.7f, .84f, 2.5f), Rgb(0x8f959c), still: true);
        Block(battery, new(0f, .88f, 0f), new(2.9f, .12f, 2.7f), Rgb(0x6d727b), still: true);
        foreach (int k in new[] { -1, 1 }) Block(battery, new(k * .68f, 1.32f, .2f), new(.24f, .8f, 1.7f), Wood);
        _gun = Pivot(battery, new(0f, 1.75f, .1f), new(17f, 0f, 0f));
        _gun.localScale = Vector3.one * 1.3f;
        Block(_gun, new(0f, 0f, .1f), new(.84f, .84f, 1f), Iron);
        Block(_gun, new(0f, 0f, -1.1f), new(.64f, .64f, 1.6f), Iron);
        Block(_gun, new(0f, 0f, -1.98f), new(.84f, .84f, .24f), Gold);
        Block(_gun, new(0f, 0f, -2.105f), new(.46f, .46f, .02f), new Color(.05f, .05f, .06f));
        _muzzle = Pivot(_gun, new(0f, 0f, -2.25f));

        _gunner = Pivot(_isle, GunnerAt);
        _gunner.localScale = Vector3.one * 1.5f;
        BuildKitten(Pivot(_gunner, Vector3.zero, new(0f, -12f, 0f)));

        for (int i = 0; i < _flags.Length; i++) _flags[i] = BuildFlag(new Vector3(i == 0 ? -6f : 6f, ShoreY, 2.6f), 8.6f, 2.7f);
        _isle.gameObject.SetActive(false);
        return bed;
    }

    // No ship is docked there yet, and the island's own water gives way to the open sea, which takes its floor.
    DepthSea.Bed BuildIsland(string name)
    {
        if (!CatIslandKit.Load()) return null;
        var island = CatIslandMix.Create(_isle, CatIslandKit.Preset(name), ship: false, sea: false);
        if (island == null) return null;
        island.transform.localPosition = new Vector3(-Base.x, ShoreY, -Base.y);
        _squares = island.Bed.Blocks;
        island.Bed.Turn = _isle.localEulerAngles.y;
        return island.Bed;
    }

    // The cannon's gunner, feet at the root, facing -z.
    public static void BuildKitten(Transform root)
    {
        var ink = Rgb(0x301e36);
        Block(root, new(0f, .23f, 0f), new(.38f, .46f, .33f), CatWhite);
        Block(root, new(0f, .39f, 0f), new(.41f, .1f, .35f), CatRed);
        Block(root, new(0f, .63f, 0f), new(.62f, .45f, .51f), CatWhite);
        foreach (int k in new[] { -1, 1 })
        {
            Block(root, new(k * .21f, .9f, 0f), new(.17f, .2f, .23f), CatWhite, new(0f, 0f, k * 14f));
            Block(root, new(k * .146f, .65f, -.266f), new(.065f, .11f, .035f), ink);
        }
        Block(root, new(0f, .56f, -.27f), new(.084f, .057f, .05f), CatDark);
    }

    Transform BuildFlag(Vector3 at, float height, float size)
    {
        var pole = Pivot(_isle, at);
        Block(pole, new(0f, height / 2f, 0f), new(.12f, height, .12f), Wood);
        Block(pole, new(0f, height + .06f, 0f), new(.2f, .14f, .2f), Gold);
        var flag = Pivot(pole, new(0f, height - .36f * size, 0f));
        flag.localScale = Vector3.one * size;
        Block(flag, new(.55f, 0f, 0f), new(1.1f, .68f, .04f), CatRed);
        Block(flag, new(.55f, -.03f, 0f), new(.36f, .3f, .06f), CatWhite);
        foreach (int k in new[] { -1, 1 }) Block(flag, new(.55f + k * .12f, .16f, 0f), new(.11f, .13f, .06f), CatWhite);
        return flag;
    }

    // The island comes in sight: laid on the sea's own squares, about Afar once she has lost her way (ahead: how far she still
    // runs), and passing by with them until then.
    public void Sight(float ahead = 0f)
    {
        if (_isle.gameObject.activeSelf) return;
        float square = Mathf.Max(1f, _squares);
        _laidAt = square * Mathf.Round((_run + ahead) / square);
        _sea.Lay(new Vector2(Base.x - Afar.y + _laidAt, Base.y + Afar.x));
        _isle.gameObject.SetActive(true);
    }

    // The gunner jumps, twice, finding no shot left.
    public void Upset() => _upset = _clock;

    void MoveFort()
    {
        _isle.localPosition = new Vector3(Afar.x, 0f, Afar.y + _run - _laidAt);
        for (int i = 0; i < _flags.Length; i++)
            _flags[i].localRotation = Quaternion.Euler(0f, 24f * Mathf.Sin(_clock * 4f + i * 2f), 0f);
        float k = (_clock - _upset) / .38f, swing = k >= 0f && k < 2f ? Mathf.Sin(k * Mathf.PI) : 0f;
        _gunner.localPosition = GunnerAt + Vector3.up * (.8f * Mathf.Abs(swing));
        _gunner.localRotation = Quaternion.Euler(0f, 0f, .16f * Mathf.Rad2Deg * swing);
    }

    // ---------- the shot, its splash and its smoke ----------

    void BuildShot()
    {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(ball.GetComponent<Collider>());
        ball.layer = BattleVisual.Layer;
        _ball = ball.transform;
        _ball.SetParent(transform, false);
        _ball.localScale = Vector3.one * .68f;
        ball.GetComponent<Renderer>().sharedMaterial = BlockFigure.Material(Rgb(0x26242e), false);
        ball.SetActive(false);

        for (int i = 0; i < Drops; i++)
        {
            bool core = i < Column;
            float around = Roll(0f, Mathf.PI * 2f), up = core ? Roll(3f, 11f) : Roll(4f, 8f);
            _drops[i] = new Drop
            {
                Around = around, Up = up, Out = core ? Roll(0f, 1.15f - up * .08f) : Roll(.8f, 3.1f),
                Size = core ? Roll(.2f, .46f) - up * .012f : Roll(.08f, .2f), Spin = core ? 0f : Roll(-6f, 6f),
                Color = Rgb(DropColors[i % DropColors.Length])
            };
        }
        _spray = new BlockMesh("Spray");
        _sprayPiece = Show(transform, _spray, Vapour(0xffffff, 0x3c6f8c, true));
        _sprayPiece.SetActive(false);

        var puff = new BlockMesh("Puff");
        puff.Add(Vector3.zero, Vector3.one, Quaternion.identity, Color.white);
        puff.Apply();
        for (int i = 0; i < Puffs; i++)
        {
            _smoke[i] = i > 0 ? Vapour(0xf4f1e8, 0x555555, true) : Vapour(0xffc74a, 0xaa5500, true);
            _puffs[i] = Show(transform, puff, _smoke[i]).transform;
            _puffs[i].gameObject.SetActive(false);
        }
    }

    // A shot at a place on the sea; flown: how much of the way the ball has already come when it is first seen.
    public void Fire(float x, float z, float flown = 0f)
    {
        _shotFrom = _muzzle.position;
        _shotTo = new Vector3(x, SeaLevel, z);
        _fired = _clock - flown * Flight;
        _struck = false;
    }

    void MoveShot()
    {
        float age = _clock - _fired, k = age / Flight, burst = age - Flight;
        bool flying = k >= 0f && k < 1f;
        _ball.gameObject.SetActive(flying);
        if (flying) _ball.localPosition = Vector3.Lerp(_shotFrom, _shotTo, k) + Vector3.up * (36f * k * (1f - k));
        if (burst >= 0f && !_struck)
        {
            _struck = true;
            float near = Mathf.Clamp01(1.6f - new Vector2(_shotTo.x, _shotTo.z).magnitude / 14f);   // the ship is at 0, 0
            _shake = Mathf.Max(_shake, .2f * near);
            _roll.Knock(7f * near, 4.2f);
            _bob.Knock(.13f * near, 5f);
        }
        _sea.Hit = new Vector4(_shotTo.x, _shotTo.z, _struck && burst < 3f ? burst : -1f, 0f);

        bool spraying = burst >= 0f && burst < 2.2f;
        _sprayPiece.SetActive(spraying);
        if (spraying) Spray(burst);

        for (int i = 0; i < Puffs; i++)
        {
            float life = i > 0 ? 1.6f : .12f, q = age / life, a = i * 2.4f;
            bool on = q >= 0f && q < 1f;
            _puffs[i].gameObject.SetActive(on);
            if (!on) continue;
            float blown = q * (.85f + i * .16f), curl = .35f * (.4f + q);
            _puffs[i].localPosition = _shotFrom + new Vector3(.35f + blown + Mathf.Cos(a) * curl,
                q * (.5f + i * .16f) + Mathf.Sin(a) * curl, .35f + blown - Mathf.Cos(a) * curl);
            _puffs[i].localScale = Vector3.one * (i > 0 ? (.5f + i % 3 * .14f) * (.7f + q * 1.3f) : 1.5f);
            _puffs[i].localRotation = Quaternion.Euler(a * Mathf.Rad2Deg, (a + q) * Mathf.Rad2Deg, 0f);
            _smoke[i].SetFloat(OpacityId, i > 0 ? 1f - q * q : 1f);
        }
        _gun.localPosition = new Vector3(0f, 1.75f, .1f + (age >= 0f ? .34f * Mathf.Exp(-age * 7f) : 0f));
    }

    void Spray(float burst)
    {
        _spray.Clear();
        for (int i = 0; i < Drops; i++)
        {
            var drop = _drops[i];
            float y = SeaLevel + drop.Up * burst - 5.6f * burst * burst, wide = drop.Out * (.3f + burst);
            float size = y < SeaLevel - .3f ? 0f : drop.Size * Mathf.Clamp01(1.5f - burst * .5f);
            if (size <= 0f) continue;
            float spin = drop.Spin * burst * Mathf.Rad2Deg;
            _spray.Add(new Vector3(_shotTo.x + Mathf.Sin(drop.Around) * wide, y, _shotTo.z - Mathf.Cos(drop.Around) * wide),
                new Vector3(size, i < Column ? size * 2.3f : size, size), Quaternion.Euler(spin, drop.Around * Mathf.Rad2Deg, spin), drop.Color);
        }
        _spray.Apply();
    }
}
