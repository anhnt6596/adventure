using UnityEngine;
using UnityEngine.UIElements;

// The parts of the map's scene whose shape itself changes from frame to frame, each drawn whole by one element.

// A curtain of the aurora: upright rays side by side, each bright at its foot and fading upward, hung in folds that go by with the sky.
public sealed class MapCurtain : MapPicture
{
    const float Ray = 5f;
    const int Steps = 16;   // of brightness, worked out once for a light
    static readonly float[] Stops = { 0f, .1f, .4f, .7f, 1f }, Strengths = { 0f, .9f, .45f, .25f, 0f };

    readonly MapDrawing.Curtain _curtain;
    readonly Color[,] _colors = new Color[5, Steps + 1];
    float _half, _time, _gone;
    MapLight _colored;

    public MapCurtain(MapDrawing drawing, MapDrawing.Curtain curtain) : base(drawing, new MapDrawing.Shape[0], new Rect(-600f, -40f, 1200f, 300f))
    {
        _curtain = curtain;
        generateVisualContent += Draw;
    }

    // half: how far it hangs to each side; gone: how far the ship's turning has carried it.
    public void Move(float half, float time, float gone)
    {
        _half = half;
        _time = time;
        _gone = gone;
        MarkDirtyRepaint();
    }

    void Draw(MeshGenerationContext context)
    {
        if (Light == null || _half <= 0f) return;
        if (_colored != Light)
        {
            _colored = Light;
            Color foot = MapLight.Hex(_curtain.foot), head = MapLight.Hex(_curtain.head), sky = Light["sky"];
            for (int stop = 0; stop < Stops.Length; stop++)
                for (int step = 0; step <= Steps; step++)
                    _colors[stop, step] = MapLight.Veil(stop < 3 ? foot : head, Strengths[stop] * step / Steps, sky);
        }
        int count = Mathf.CeilToInt((2f * _half + 8f) / Ray);
        float y = _curtain.y, k = _curtain.k, t = _time;
        for (int i = 0; i < count; i++)
        {
            float x = i * Ray - _half - 4f, at = x - _gone;
            float foot = y + 34f * Mathf.Sin(at / 74f + t * .2f + k) + 13f * Mathf.Sin(at / 31f - t * .33f + 2f * k);
            float high = _curtain.tall * (.7f + .2f * Mathf.Sin(at / 47f - t * .4f + k) + .1f * Mathf.Sin(at / 11f + t * .9f));
            float bright = _curtain.o * (.55f + .3f * Mathf.Sin(at / 61f + t * .45f + 3f * k) + .15f * Mathf.Sin(at / 13f - t * 1.1f + k));
            int step = Mathf.RoundToInt(Mathf.Clamp01(bright) * Steps), first = Corners.Count;
            for (int stop = 0; stop < Stops.Length; stop++)
            {
                float up = foot - high * Stops[stop];
                Corners.Add(Corner(At(x, up), _colors[stop, step]));
                Corners.Add(Corner(At(x + Ray, up), _colors[stop, step]));
                if (stop > 0) Band(first + stop * 2 - 2, first + stop * 2, 2);
            }
        }
        Upload(context);
    }
}

// The shadow of a post of the rail on the deck, from its foot toward us and away from the sun.
public sealed class MapShade : MapPicture
{
    readonly float _post;
    float _lean, _strong;

    // post: where it stands, from the middle.
    public MapShade(MapDrawing drawing, float post) : base(drawing, new MapDrawing.Shape[0], new Rect(-60f, -4f, 120f, 44f))
    {
        _post = post;
        generateVisualContent += Draw;
    }

    public void Fall(float sun, float low, float strong)
    {
        float lean = (_post - sun) / 6.5f * (1f + .8f * low);
        if (Mathf.Abs(lean - _lean) < .02f && Mathf.Abs(strong - _strong) < .002f) return;
        _lean = lean;
        _strong = strong;
        MarkDirtyRepaint();
    }

    void Draw(MeshGenerationContext context)
    {
        if (Light == null || _strong < .004f) return;
        var p = context.painter2D;
        p.fillColor = MapLight.Veil(Light["shade"], _strong, Light["floor"]);
        p.BeginPath();
        p.MoveTo(At(-14f, -4f));
        p.LineTo(At(22f, -4f));
        p.LineTo(At(22f, 0f));
        p.LineTo(At(22f + _lean, 40f));
        p.LineTo(At(_lean - 14f, 40f));
        p.LineTo(At(-14f, 0f));
        p.ClosePath();
        p.Fill();
    }
}

// The rings where drops of rain land: on the water they go along with the layer of sea they are on, on the deck they stay with the ship.
public sealed class MapDrops : MapPicture
{
    readonly MapDrawing.Band[] _bands;
    readonly string _on;
    readonly int _many;
    float _wide, _time, _about, _pace;

    // many: over the mockup's width; a wider screen has more.
    public MapDrops(MapDrawing drawing, int many, MapDrawing.Band[] bands, string on) : base(drawing, new MapDrawing.Shape[0], new Rect(-600f, 320f, 1200f, 170f))
    {
        _many = many;
        _bands = bands;
        _on = on;
        generateVisualContent += Draw;
    }

    // about: notches turned; pace: how far one carries the sea.
    public void Move(float wide, float time, float about, float pace)
    {
        _wide = wide;
        _time = time;
        _about = about;
        _pace = pace;
        MarkDirtyRepaint();
    }

    void Draw(MeshGenerationContext context)
    {
        if (Light == null || _wide <= 0f) return;
        var p = context.painter2D;
        p.lineWidth = 1.6f * Unit;
        var behind = Light[_on];
        float room = _wide + 60f;
        int count = Mathf.RoundToInt(_many * room / 660f);
        for (int k = 0; k < count; k++)
        {
            float age = _time / (.55f + .3f * MapScene.Chance(k + 9)) + MapScene.Chance(k) * 5f;
            int turn = Mathf.FloorToInt(age);
            float gone = age - turn, size = 3f + 9f * gone;
            var band = _bands[Mathf.Min(_bands.Length - 1, (int)(MapScene.Chance(turn * 5 + k) * _bands.Length))];
            float carried = 0f;
            if (band.layer >= 0)
            {
                var swell = Drawing.swells[band.layer];
                carried = _about * swell.run * _pace + _time * swell.roll;
            }
            float x = Mathf.Repeat(room * MapScene.Chance(turn * 13 + k * 7) + carried, room) - room * .5f;
            float y = Mathf.Lerp(band.from, band.to, MapScene.Chance(turn * 17 + k * 3));
            Ring(p, x, y, size, size * .32f, MapLight.Veil(new Color32(230, 240, 247, 255), .75f * (1f - gone), behind));
        }
    }

    void Ring(Painter2D p, float x, float y, float wide, float high, Color color)
    {
        const float K = .5523f;
        p.strokeColor = color;
        p.BeginPath();
        p.MoveTo(At(x - wide, y));
        p.BezierCurveTo(At(x - wide, y - high * K), At(x - wide * K, y - high), At(x, y - high));
        p.BezierCurveTo(At(x + wide * K, y - high), At(x + wide, y - high * K), At(x + wide, y));
        p.BezierCurveTo(At(x + wide, y + high * K), At(x + wide * K, y + high), At(x, y + high));
        p.BezierCurveTo(At(x - wide * K, y + high), At(x - wide, y + high * K), At(x - wide, y));
        p.ClosePath();
        p.Stroke();
    }
}
