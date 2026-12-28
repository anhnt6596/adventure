using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The scene behind the map's wheel: sky, islands, sea and the ship's rail, going by as the ship turns and moving by itself besides
// (Docs/art/MAP_SCENE.md). Shapes and numbers come from the mockup (MapDrawing); this places them. On a screen of another width nothing is
// stretched: the ways things go and where they start are shares of the width, so each is in view for the same part of a turn on all.
public sealed class MapScene : VisualElement
{
    const float Unit = MapPicture.Unit, Middle = 240f;   // the wheel's middle, down the mockup's height
    const float Drawn = 600f;                            // how wide the mockup's scene is: what its places are shares of
    const int Notches = 8;                               // in a turn of the wheel
    const float Corner = .733f;                          // where on its way the sun is at first, in the upper right
    const float Wave = 178f, Tile = 300f, Bank = 260f, PuffSize = 35f;
    const float FadeTime = .7f;

    readonly MapDrawing _drawing;
    readonly VisualElement _world = new VisualElement { pickingMode = PickingMode.Ignore };
    readonly List<MapPicture> _all = new List<MapPicture>();
    readonly Dictionary<string, MapPicture[]> _parts;
    readonly MapPicture[] _gulls;
    readonly int[] _layers;   // of each fall
    readonly MapPicture _sun, _sunlight, _moonlight, _moonpath, _rings, _fish, _bolt, _crater;
    readonly MapPicture[] _drift, _puffs, _strokes, _swells, _banks, _falls, _flashes, _shades, _curtains;
    readonly MapDrops _onSea, _onDeck;

    MapLight _light, _from, _to;
    float _fade = 1f;
    float _wide = Drawn;   // of the scene in view, in the mockup's units
    float _time, _stepped, _about;

    // What the wheel's wood takes of the light: its face and its side.
    public event Action<Color, Color> Lit;

    public string Name { get; private set; }
    public static IEnumerable<string> Names => MapDrawing.Load().scenes.Select(scene => scene.name);

    // still: a picture of it, standing still, without the wheel's post.
    public MapScene(bool still = false)
    {
        _drawing = MapDrawing.Load();
        pickingMode = PickingMode.Ignore;
        AddToClassList("map__scene");
        _world.AddToClassList("map__world");
        Add(_world);
        var classed = new List<(string cls, MapPicture part)>();
        var gulls = new List<MapPicture>();
        var layers = new List<int>();
        int curtain = 0;
        foreach (var node in _drawing.nodes)
        {
            MapPicture part = node.cls switch
            {
                "curtain" => new MapCurtain(_drawing, _drawing.curtains[curtain++]),
                "shade" => new MapShade(_drawing, node.index),
                "drops-sea" => new MapDrops(_drawing, node.index, _drawing.sea, "sea"),
                "drops-deck" => new MapDrops(_drawing, node.index, _drawing.deck, "floor"),
                _ => new MapPicture(_drawing, node.shapes),
            };
            // Set before it is shown: they may not change after.
            if (node.cls.Length > 0) part.usageHints = UsageHints.DynamicTransform | UsageHints.DynamicColor;
            else if (node.fade.Length > 0) part.usageHints = UsageHints.DynamicColor;
            part.FadeBy(MapLight.PartOf(node.fade));
            part.Place(node.x, node.y);
            if (node.turn != 0f) part.Turn(node.turn);
            if (node.cls.Length > 0) classed.Add((node.cls, part));
            if (node.cls == "fall") layers.Add(node.index);
            var parent = node.parent < 0 ? _world : _all[node.parent];
            // Each gull flies by itself: they are shapes of one kind, so an element for each.
            if (node.parent >= 0 && _drawing.nodes[node.parent].cls == "birds")
            {
                foreach (var shape in node.shapes)
                {
                    var gull = new MapPicture(_drawing, new[] { shape }) { usageHints = UsageHints.DynamicTransform };
                    gulls.Add(gull);
                    parent.Add(gull);
                }
                part.Own = 0f;
            }
            else parent.Add(part);
            _all.Add(part);
        }
        _all.AddRange(gulls);
        _gulls = gulls.ToArray();
        _layers = layers.ToArray();
        _parts = classed.GroupBy(c => c.cls).ToDictionary(g => g.Key, g => g.Select(c => c.part).ToArray());
        MapPicture One(string cls) => _parts[cls][0];
        (_sun, _sunlight, _moonlight, _moonpath, _rings) = (One("sun"), One("sunlight"), One("moonlight"), One("moonpath"), One("rings"));
        (_fish, _bolt, _crater) = (One("fish"), One("bolt"), One("crater"));
        (_drift, _puffs, _strokes, _swells, _banks) = (_parts["drift"], _parts["puff"], _parts["stroke"], _parts["swell"], _parts["bank"]);
        (_falls, _flashes, _shades, _curtains) = (_parts["fall"], _parts["flash"], _parts["shade"], _parts["curtain"]);
        (_onSea, _onDeck) = ((MapDrops)One("drops-sea"), (MapDrops)One("drops-deck"));
        _strokePlaces = _drawing.nodes.Where(node => node.cls == "stroke").Select(node => new Vector2(node.x, node.y)).ToArray();
        _fish.Own = _bolt.Own = 0f;
        foreach (var flash in _flashes) flash.Own = 0f;

        RegisterCallback<GeometryChangedEvent>(e =>
        {
            _wide = Mathf.Max(1f, e.newRect.width / Unit);
            _world.style.top = e.newRect.height * .5f - Middle * Unit;
            Move();
        });
        if (still) _parts["mast"][0].style.display = DisplayStyle.None;
        else schedule.Execute(Step).Every(Kit.EachFrame);
    }

    // A scene's band from the sky to the sea, standing still, filling the frame it is put in by its height: as the map draws it, cut at the sides.
    public static VisualElement Picture(string name)
    {
        const float Top = 40f, Bottom = 370f;   // of the mockup's scene
        var frame = new VisualElement { pickingMode = PickingMode.Ignore };
        frame.AddToClassList("map__picture");
        var scene = new MapScene(still: true);
        scene.style.right = scene.style.bottom = StyleKeyword.Auto;
        scene.style.transformOrigin = new TransformOrigin(0, 0);
        scene.style.height = 2f * (Middle - Top) * Unit;
        frame.Add(scene);
        frame.RegisterCallback<GeometryChangedEvent>(e =>
        {
            float size = e.newRect.height / ((Bottom - Top) * Unit);
            scene.style.width = e.newRect.width / size;
            scene.style.scale = new Scale(new Vector3(size, size, 1f));
        });
        scene.Show(name, fade: false);
        return frame;
    }

    readonly Vector2[] _strokePlaces;

    // How far the wheel has turned the ship, in notches, all in all: it goes on from chapter to chapter.
    public float About
    {
        get => _about;
        set
        {
            _about = value;
            Move();
        }
    }

    // The wheel's post is as large as the wheel.
    public float WheelScale
    {
        set
        {
            var mast = _parts["mast"][0];
            mast.Stretch(value, value);
            mast.Place(0f, Middle * (1f - value));
        }
    }

    // Into another scene; fade: from the light it stands in now, else at once.
    public void Show(string name, bool fade = true)
    {
        var scene = _drawing.Scene(name);
        if (scene.name == Name) return;
        Name = scene.name;
        _to = new MapLight(_drawing, scene);
        _from = _light;
        _fade = fade && _light != null ? 0f : 1f;
        if (_fade >= 1f) Light(_to);
    }

    void Light(MapLight light)
    {
        _light = light;
        foreach (var part in _all)
        {
            part.Lit(light);
            part.Fade();
        }
        Lit?.Invoke(light["wheel"], light["wheel-dark"]);
        Move();
    }

    void Step()
    {
        float now = Time.unscaledTime, passed = Mathf.Clamp(now - _stepped, 0f, .1f);   // no leap after a while out of sight
        _stepped = now;
        if (_light == null) return;
        _time += passed;
        if (_fade < 1f)
        {
            _fade = Mathf.Min(1f, _fade + passed / FadeTime);
            Light(_fade >= 1f ? _to : MapLight.Between(_from, _to, _fade * _fade * (3f - 2f * _fade)));
        }
        else Move();
    }

    // ---- the ways things go ----

    public static float Chance(float seed)
    {
        double v = Math.Sin(seed * 127.1) * 43758.5453;
        return (float)(v - Math.Floor(v));
    }

    static float Between(float from, float to) => UnityEngine.Random.Range(from, to);
    static float Side => UnityEngine.Random.value < .5f ? -1f : 1f;

    // Half the way round of a thing, by how high it stands: high up the eye takes in two thirds of the way, at the horizon half of it.
    float Sky => .75f * _wide;
    float Sea => _wide;
    float HalfAt(float y) => Mathf.LerpUnclamped(Sky, Sea, (y - 72f) / (318f - 72f));
    static float Pace(float half) => 2f * half / Notches;   // how far a notch carries it
    float Share(float at) => at * _wide / Drawn;            // a place of the mockup's on this screen

    // Where a thing going round stands, from the middle; it leaves and comes in out of view.
    float DriftAt(MapDrawing.Drift drift)
    {
        float half = drift.high ? Sky : HalfAt(drift.y);
        return Mathf.Repeat(Share(drift.at) + _about * Pace(half) + _time * drift.wind + half, 2f * half) - half;
    }

    void Move()
    {
        if (_light == null) return;
        float low = _light[MapLight.Part.Low], lava = _light[MapLight.Part.Lava], full = _light[MapLight.Part.Full];
        float along = Mathf.Repeat(Corner + _about / Notches, 1f) * 2f - 1f, sun = along * Sky;
        float light = 1f - Mathf.Abs(along * along * along);   // gone as it leaves, to come in again on the other side
        _sun.Place(sun, 72f + 18f * along * along + 112f * low);
        _sun.Stretch(1f + .3f * low, 1f + .3f * low);
        _sunlight.Own = _moonlight.Own = light;
        float ring = 1f + .035f * Mathf.Sin(_time * .9f);
        _rings.Stretch(ring, ring);
        foreach (var shade in _shades) ((MapShade)shade).Fall(sun, low, light * _light[MapLight.Part.Cast]);

        // The path on the water is the volcano's, where there is one.
        bool fire = lava > .5f;
        _moonpath.Own = fire ? 1f : light;
        _moonpath.Place(fire ? DriftAt(_drawing.drifting[_drift.Length - 1]) : sun, 0f);
        for (int k = 0; k < _strokes.Length; k++)
        {
            _strokes[k].Place(_strokePlaces[k].x, _strokePlaces[k].y);
            _strokes[k].Stretch((1f + .7f * Mathf.Max(full, low)) * (.78f + .3f * Mathf.Sin(_time * (1.3f + .13f * k) + 2.3f * k)), 1f);
        }

        for (int k = 0; k < _drift.Length; k++)
        {
            var drift = _drawing.drifting[k];
            _drift[k].Place(DriftAt(drift), drift.y);
            _drift[k].Stretch(drift.size, drift.size);
            // A narrow screen draws the stars closer together; none may stand on the moon.
            if (drift.high) _drift[k].Own = Mathf.Abs(Share(drift.at) - (Corner * 2f - 1f) * Sky) < 56f && Mathf.Abs(drift.y - 76f) < 56f ? 0f : 1f;
        }

        for (int k = 0; k < _swells.Length; k++)
        {
            var swell = _drawing.swells[k];
            _swells[k].Place(Mathf.Repeat(swell.at + _about * swell.run * Pace(Sea) + _time * swell.roll, Wave),
                (2.5f + 2.5f * _light[MapLight.Part.Rain]) * Mathf.Sin(_time * (1.1f + .25f * k) + 2f * k));
        }
        Leap();
        Fly();
        Pour();
    }

    // ---- visitors ----

    float _leapAt = 3f, _leapFrom, _leapWay, _leapAbout;
    bool _leaping;

    // Now and then a fish leaps from behind the middle wave: seldom, so that the wheel stays what one looks at.
    void Leap()
    {
        if (_time < _leapAt) return;
        if (!_leaping)
        {
            _leaping = true;
            _leapWay = Side;
            _leapFrom = Side * Share(Between(205f, 270f));
            _leapAbout = _about;
        }
        const float High = 66f, Wide = 80f;
        float p = (_time - _leapAt) / 1.2f;
        if (p > 1f)
        {
            _leaping = false;
            _leapAt = _time + Between(6f, 12f);
            _fish.Own = 0f;
            return;
        }
        _fish.Own = 1f;
        _fish.Place(_leapFrom + _leapWay * (p - .5f) * Wide + (_about - _leapAbout) * Pace(Sea), 368f - 4f * High * p * (1f - p));
        _fish.Stretch(_leapWay, 1f);
        _fish.Turn(_leapWay * Mathf.Atan2(-4f * High * (1f - 2f * p), Wide) * Mathf.Rad2Deg);
    }

    // The gulls are always somewhere round the ship, most of the time out of view: turned away from and back to, they are still there.
    void Fly()
    {
        float round = 1.5f * _wide, on = Share(700f) - 46f * _time + _about * Pace(HalfAt(185f));
        float lap = Mathf.Floor((on + round) / (2f * round)), x = on - lap * 2f * round, y = 160f + 50f * Chance(lap + 5f);
        for (int k = 0; k < _gulls.Length; k++)
        {
            var place = _drawing.flock[k];
            float beat = Mathf.Sin(_time * 7f + k * 1.7f) * (.55f + .45f * Mathf.Sin(_time * 1.1f + k));   // beats its wings a while, then glides
            _gulls[k].Place(x - place.x, y + place.y + 4f * Mathf.Sin(_time * 1.3f + k));
            _gulls[k].Stretch(place.size, place.size * (.9f + .3f * beat));
        }
    }

    // ---- weather ----

    // What does not show in this light does no work.
    void Pour()
    {
        float rain = _light[MapLight.Part.Rain], snow = _light[MapLight.Part.Snowing], lava = _light[MapLight.Part.Lava];
        const float Slant = .2f;
        if (rain > 0f || snow > 0f || lava > 0f)
            for (int k = 0; k < _falls.Length; k++)
            {
                // Snow comes down slowly, swaying, and sparks go up so; rain straight along its slant.
                var fall = _drawing.falls[_layers[k]];
                float gone = _time * fall.speed;
                bool soft = fall.@long <= 0f;
                float across = Mathf.Abs(gone) * (soft ? .4f : Slant) + (soft ? 12f * Mathf.Sin(_time * .7f + 2f * k) : 0f);
                _falls[k].Place(Mathf.Repeat(across + _about * fall.run * Pace(Sea), Tile), Mathf.Repeat(gone, Tile));
            }
        if (rain > 0f || lava > 0f)
            for (int k = 0; k < _banks.Length; k++)
                _banks[k].Place(Mathf.Repeat(k * 90f + _time * (6f + 5f * k) + _about * Pace(Sky), Bank), 0f);
        if (lava > 0f) Smoke();
        if (_light[MapLight.Part.Aurora] > 0f)
            foreach (var curtain in _curtains) ((MapCurtain)curtain).Move(_wide * .5f, _time, _about * Pace(Sky));
        if (rain <= 0f) return;
        Strike();
        _onSea.Move(_wide, _time, _about, Pace(Sea));
        _onDeck.Move(_wide, _time, _about, Pace(Sea));
    }

    static readonly Color PuffColor = new Color32(93, 55, 67, 255);

    // The volcano's smoke, puff after puff, leaning with the wind; its glow breathes.
    void Smoke()
    {
        var sky = _light["sky"];
        for (int k = 0; k < _puffs.Length; k++)
        {
            float p = Mathf.Repeat(_time / 9f + k / (float)_puffs.Length, 1f), size = (9f + 26f * p) / PuffSize;
            _puffs[k].Place(1f + 44f * p * p + 5f * Mathf.Sin(5f * p + k), -72f - 125f * p);
            _puffs[k].Stretch(size, size);
            _puffs[k].Own = MapLight.Thick(PuffColor, .85f * Mathf.Min(1f, 8f * p) * (1f - p * p), sky);
        }
        _crater.Own = .8f + .2f * Mathf.Sin(_time * 2.1f) * Mathf.Sin(_time * .7f);
    }

    static readonly Color FlashColor = new Color32(238, 244, 255, 255);
    float _boltWhen = -1f, _boltAt, _boltWay, _boltAbout;
    bool _struck;

    // Lightning, once in a while: the sky lights up behind clouds and islands, twice and softly, and a bolt stands at one side of the wheel.
    void Strike()
    {
        if (_boltWhen < 0f || _time - _boltWhen > 1f)
        {
            _boltWhen = _time + (_boltWhen < 0f ? 3f : Between(8f, 18f));
            _boltAt = Side * Share(Between(215f, 265f));
            _boltWay = Side;
            _struck = false;
        }
        float age = _time - _boltWhen;
        if (age >= 0f && !_struck)
        {
            _struck = true;
            _boltAbout = _about;
        }
        float bright = age < 0f ? 0f : age < .08f ? 1f : age < .17f ? .3f : age < .27f ? .85f : Mathf.Max(0f, .85f * (1f - (age - .27f) / .55f));
        var sky = _light["sky"];
        float soft = Mathf.Min(1f, .4f + sky.g * 255f / 250f);   // a dark sky lights up less, or it would dazzle
        for (int k = 0; k < _flashes.Length; k++) _flashes[k].Own = MapLight.Thick(FlashColor, bright * (k > 0 ? .14f : .6f) * soft, sky);
        _bolt.Own = age < .42f ? bright : 0f;
        if (bright <= 0f) return;
        _bolt.Place(_boltAt + (_about - _boltAbout) * Pace(Sea), 36f);
        _bolt.Stretch(_boltWay, 1f);
    }
}
