using System;
using System.Collections.Generic;
using UnityEngine;

// The stage map's scene as its mockup draws it: shapes, the scenes' colours and the numbers of the motion, written by
// Tools/Mockup/map_scene.mjs (Docs/art/MAP_SCENE.md). In the mockup's units, x from the scene's middle.
[Serializable]
public sealed class MapDrawing
{
    public string[] names, days;   // each colour of the drawing, and what it is by day
    public MapSky[] scenes;
    public Node[] nodes;
    public Gradient[] gradients;
    public Drift[] drifting;
    public Fall[] falls;
    public Curtain[] curtains;
    public Swell[] swells;
    public Band[] sea, deck;       // where drops of rain land
    public Drift[] flock;

    // What moves or fades by itself, under its parent. cls: its part in the motion; fade: the scene's value it shows by.
    [Serializable] public sealed class Node { public int parent, index; public string cls, fade; public float x, y, turn; public Shape[] shapes; }
    // ops: M, L, C, Z, their points in v. fill and stroke: a name, a colour or "@" and a gradient. over: the colour that lies behind it.
    [Serializable] public sealed class Shape { public string fill, stroke, over, ops; public float wide, alpha; public bool round, dots; public float[] v; }
    [Serializable] public sealed class Gradient { public string id; public float r; public Stop[] stops; }
    [Serializable] public sealed class Stop { public float at, alpha; public string color; }
    [Serializable] public sealed class Drift { public float at, x, y, size, wind; public bool high; }
    [Serializable] public sealed class Fall { public float @long, speed, run; }
    [Serializable] public sealed class Curtain { public float y, tall, k, o; public string foot, head; }
    [Serializable] public sealed class Swell { public float at, run, roll; }
    [Serializable] public sealed class Band { public float from, to; public int layer; }

    static MapDrawing _loaded;
    public static MapDrawing Load() => _loaded ??= JsonUtility.FromJson<MapDrawing>(AssetService.Get<TextAsset>("Drawings/MapScene").text);

    Dictionary<string, int> _index;
    // -1: not a name, a colour of its own.
    public int IndexOf(string name)
    {
        if (_index == null)
        {
            _index = new Dictionary<string, int>();
            for (int i = 0; i < names.Length; i++) _index[names[i]] = i;
        }
        return _index.TryGetValue(name, out int at) ? at : -1;
    }

    public MapSky Scene(string name) => Array.Find(scenes, scene => scene.name == name) ?? scenes[0];
}

// A scene of the map: the few colours it gives, and which parts of the drawing show, 0 to 1.
[Serializable]
public sealed class MapSky
{
    public string name, sky, sea, light, glow, ray, under, smoke;
    public float moon, stars, rain, snow, full, low, aurora, lava, sun;   // sun below 0: as the others leave it
}

// The light a scene puts on the drawing: every colour worked out from the few it gives, by one formula (lookOf in the mockup).
public sealed class MapLight
{
    public enum Part { Moon, Sun, Snowing, Full, Low, Aurora, Clouds, Lava, GreenLand, Banks, Path, Stars, Rain, Cast, Calm }
    static readonly string[] Parts = { "moon", "sun", "snowing", "full", "low", "aurora", "clouds", "lava", "green-land", "banks", "path", "stars", "rain", "cast", "calm" };
    public static int PartOf(string fade) => Array.IndexOf(Parts, fade);

    public readonly Color[] Colors;
    readonly float[] _parts = new float[Parts.Length];
    readonly MapDrawing _drawing;

    public float this[Part part] => _parts[(int)part];
    public float Value(int part) => _parts[part];
    public Color this[string name] => Colors[_drawing.IndexOf(name)];

    MapLight(MapDrawing drawing)
    {
        _drawing = drawing;
        Colors = new Color[drawing.names.Length];
    }

    public MapLight(MapDrawing drawing, MapSky scene) : this(drawing)
    {
        Color sky = Hex(scene.sky), sea = Hex(scene.sea), light = Hex(scene.light), glow = Hex(scene.glow), ray = Hex(scene.ray);
        // The dimmer the light, the more the air's own colour lies over things, most on what stands far off.
        var air = Color.Lerp(sky, light, .6f);
        float dim = 1f - Bright(light);
        var near = Color.Lerp(Color.white, light, .65f);   // the wheel and the fish keep more of their own colour: they are looked at
        bool smoky = !string.IsNullOrEmpty(scene.smoke), under = !string.IsNullOrEmpty(scene.under);
        var smoke = smoky ? Hex(scene.smoke) : default;
        for (int i = 0; i < Colors.Length; i++)
        {
            string name = drawing.names[i];
            var day = Hex(drawing.days[i]);
            Color Lit(Color by, float thick) => Color.Lerp(day * by, air, dim * thick);
            bool Is(params string[] kinds) => Array.Exists(kinds, kind => name.StartsWith(kind, StringComparison.Ordinal));
            var color = name switch
            {
                "sky" => sky,
                "ray" => ray,
                "sea-far" => sea,
                "sea" => sea * (Color)new Color32(199, 227, 236, 255),
                "sea-near" => sea * (Color)new Color32(144, 193, 211, 255),
                "glow" => glow,
                "glow-near" => Color.Lerp(glow, Color.white, .3f),
                "beam-near" => Color.Lerp(sky, ray, .8f),
                "beam" => Color.Lerp(sky, ray, .2f),
                "beam-far" => Color.Lerp(sky, ray, .11f),
                "gull" => Bright(sky) < 110f / 255f ? Color.Lerp(sky, light, .65f) : Color.Lerp(sky, new Color32(83, 95, 133, 255), .75f),
                "bank" when smoky => smoke,
                "bank-dark" when smoky => smoke * (Color)new Color32(205, 205, 205, 255),
                "cloud" when smoky => Color.Lerp(smoke, light, .3f),
                "cloud-under" when under => Hex(scene.under),
                "cloud-under" when smoky => Color.Lerp(smoke, light, .08f),
                _ when Is("wheel", "fish") => Lit(near, 0f),
                _ => Lit(light, Is("sand", "green", "trunk", "leaf", "rock", "snow", "foot") ? 1.1f : .75f),
            };
            color.a = 1f;
            Colors[i] = color;
        }
        float sun = scene.sun >= 0f ? scene.sun : 1f - Mathf.Max(scene.moon, scene.rain);
        void Set(Part part, float value) => _parts[(int)part] = value;
        Set(Part.Moon, scene.moon);
        Set(Part.Sun, sun);
        Set(Part.Snowing, scene.snow);
        Set(Part.Full, scene.full);
        Set(Part.Low, scene.low);
        Set(Part.Aurora, scene.aurora);
        Set(Part.Clouds, 1f - scene.aurora);
        Set(Part.Lava, scene.lava);
        Set(Part.GreenLand, 1f - scene.lava);
        Set(Part.Banks, Mathf.Max(scene.rain, scene.lava));
        Set(Part.Path, Mathf.Max(scene.moon, scene.low, scene.lava));
        Set(Part.Stars, scene.stars);
        Set(Part.Rain, scene.rain);
        Set(Part.Cast, Mathf.Max(scene.moon, sun, .15f));
        Set(Part.Calm, 1f - Mathf.Max(scene.rain, scene.lava));
    }

    // On the way from one light to another.
    public static MapLight Between(MapLight from, MapLight to, float k)
    {
        var light = new MapLight(to._drawing);
        for (int i = 0; i < light.Colors.Length; i++) light.Colors[i] = Color.Lerp(from.Colors[i], to.Colors[i], k);
        for (int i = 0; i < light._parts.Length; i++) light._parts[i] = Mathf.Lerp(from._parts[i], to._parts[i], k);
        return light;
    }

    public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var color) ? color : Color.magenta;
    static float Bright(Color c) => c.r * .3f + c.g * .6f + c.b * .1f;

    // How thick a see-through colour must be to look over the one behind as it does in the mockup: the game mixes light, a browser mixes the
    // numbers of the colours, and the same thickness would come out brighter here.
    public static float Thick(Color color, float alpha, Color behind)
    {
        if (alpha <= 0f || alpha >= 1f || QualitySettings.activeColorSpace != ColorSpace.Linear) return alpha;
        Color wanted = Color.Lerp(behind, color, alpha).linear, full = color.linear, back = behind.linear;
        Vector3 way = new Vector3(full.r - back.r, full.g - back.g, full.b - back.b), go = new Vector3(wanted.r - back.r, wanted.g - back.g, wanted.b - back.b);
        float length = way.sqrMagnitude;
        return length < 1e-5f ? alpha : Mathf.Clamp01(Vector3.Dot(go, way) / length);
    }

    public static Color Veil(Color color, float alpha, Color behind)
    {
        color.a = Thick(color, alpha, behind);
        return color;
    }
}
