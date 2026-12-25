using System.Collections.Generic;
using UnityEngine;

// An admiral (Docs/art/ADMIRALS.md) built from his pieces, models made from the admirals' mockup
// (Tools/Blender/admirals_export.js): his seated and standing bodies, the one head and the one held prop, each with
// its look baked on <name>Skin, placed along the stand-up move sampled from the mockup (<who>Move.json). The origin is
// the seat as a chair has it, the figure facing +z, in the ship model's units. Seated at first; Standing gets him up
// or sits him down over the move's half second.
public class AdmiralFigure : MonoBehaviour
{
    public const float MoveTime = 0.55f;
    public const float Unit = .6175f;   // one unit of the admirals' mockup, as the models have it

    [System.Serializable]
    class Track
    {
        public float swap;
        public float[] k, seat, stand, head, prop, table;
    }

    Track _track;
    Transform _seat, _stand, _head, _prop;
    float _k, _goal;
    string _who;
    Vector3 _headAt;
    Quaternion _headTurn, _propTurn;

    internal bool Seated => _k == 0f && _goal == 0f;
    internal Transform HeadPiece => _head;
    internal Transform PropPiece => _prop;
    internal void ShowCast(bool active)
    {
        if (active)
        {
            _seat.gameObject.SetActive(false);
            _stand.gameObject.SetActive(false);
        }
        else
        {
            if (_prop != null) _prop.gameObject.SetActive(true);
            Pose(_k);
        }
    }

    // An admiral has one id, his card's, his pictures' and his models' alike: "Admiral" and his name. Null for no admiral's.
    const string Prefix = "Admiral";
    public static string CardOf(string who) => Prefix + who;
    public static string NameOf(string cardId) =>
        cardId != null && cardId.StartsWith(Prefix, System.StringComparison.Ordinal) ? cardId.Substring(Prefix.Length) : null;

    // The admiral called who ("Chief", "Bang", "Frost") under parent, at his standard scale, seated with his feet on the
    // floor under his chair; null if his models are missing.
    public static AdmiralFigure Create(string who, Transform parent)
    {
        string name = CardOf(who);
        var json = AssetService.Get<TextAsset>(ModelKey.Of(name + "Move"));
        if (json == null)
        {
            Debug.LogError($"[AdmiralFigure] no move '{name}Move'.");
            return null;
        }
        var go = new GameObject(name) { layer = parent.gameObject.layer };
        go.transform.SetParent(parent, false);
        var a = go.AddComponent<AdmiralFigure>();
        a._who = who;
        a._track = JsonUtility.FromJson<Track>(json.text);
        float scale = ModelScales.Of(name);
        go.transform.localScale = Vector3.one * scale;
        go.transform.localPosition = Vector3.up * (a.FloorDepth * (scale - 1f));
        a._seat = a.Piece(name + "Seated");
        a._stand = a.Piece(name + "Standing");
        a._head = a.Piece(name + "Head");
        a._prop = a._track.prop != null && a._track.prop.Length > 0 ? a.Piece(name + "Prop") : null;
        a.Pose(0f);
        return a;
    }

    // One of an admiral's models (or his table's things) under parent, on its skin.
    public static FigureModel Model(string name, Transform parent)
    {
        var model = FigureModel.Spawn(name, parent, Color.white);
        if (model == null) return null;
        var skin = Skin(name);
        foreach (var r in model.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = skin;
        return model;
    }

    // The middle of him, head to foot, in the world; what he holds left out.
    public Vector3 Middle
    {
        get
        {
            Bounds? all = null;
            foreach (var part in new[] { _seat, _stand, _head })
                foreach (var r in part.GetComponentsInChildren<Renderer>())
                {
                    var b = all ?? r.bounds;
                    b.Encapsulate(r.bounds);
                    all = b;
                }
            return all?.center ?? transform.position;
        }
    }

    // Standing, or getting up; false: seated, or sitting down.
    public bool Standing
    {
        get => _goal > 0.5f;
        set => _goal = value ? 1f : 0f;
    }

    public void StandImmediately()
    {
        _goal = _k = 1f;
        Pose(_k);
    }

    // On his feet at the parent's origin, ready to Idle.
    public void StandHere()
    {
        StandImmediately();
        transform.localPosition = -StandingOrigin * transform.localScale.x;
        _headAt = _head.localPosition;
        _headTurn = _head.localRotation;
        if (_prop != null) _propTurn = _prop.localRotation;
    }

    // The standing idle, as in the admirals' mockup: the Chieftain nods, the Guild Master sways, Lady Frost tilts her
    // head and turns her parasol; all of them breathe. How much taller the breath makes him and how far he leans, in
    // degrees, are for the parent, whose origin is at his feet.
    public (float breath, float lean) Idle(float clock)
    {
        bool sways = _who == "Bang", frost = _who == "Frost";
        float breath = (sways ? .015f : .012f) * Mathf.Sin(clock * (sways || frost ? 1.2f : 1.4f));
        if (sways) return (breath, 2.5f * Mathf.Sin(clock * .9f));
        var tilt = frost ? Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(clock * 1.2f)) : Quaternion.Euler(4f * Mathf.Sin(clock * .9f), 0f, 0f);
        // The head's piece turns about its middle; the neck is below it.
        var origin = StandingOrigin;
        var neck = new Vector3(_headAt.x, origin.y + (frost ? .6f : .75f) * Unit, origin.z);
        _head.localPosition = neck + tilt * (_headAt - neck);
        _head.localRotation = tilt * _headTurn;
        if (frost && _prop != null) _prop.localRotation = _propTurn * Quaternion.Euler(0f, 5f * Mathf.Sin(clock * .5f), 0f);
        return (breath, 0f);
    }

    void Update()
    {
        if (_k == _goal) return;
        _k = Mathf.MoveTowards(_k, _goal, Time.deltaTime / MoveTime);
        Pose(_k);
    }

    Transform Piece(string name)
    {
        var t = new GameObject(name) { layer = gameObject.layer }.transform;
        t.SetParent(transform, false);
        Model(name, t);
        return t;
    }

    // Every piece where the move has it at k (0 seated .. 1 standing): the seated body before the swap, the standing
    // one after; the head and the prop throughout.
    void Pose(float k)
    {
        _seat.gameObject.SetActive(k < _track.swap);
        _stand.gameObject.SetActive(k >= _track.swap);
        var ks = _track.k;
        int i = 0;
        while (i < ks.Length - 2 && ks[i + 1] <= k) i++;
        float t = Mathf.InverseLerp(ks[i], ks[i + 1], k);
        Set(_seat, _track.seat, i, t);
        Set(_stand, _track.stand, i, t);
        Set(_head, _track.head, i, t);
        if (_prop != null) Set(_prop, _track.prop, i, t);
    }

    internal static void Set(Transform piece, float[] v, int i, float t)
    {
        int a = i * 10, b = a + 10;
        piece.localPosition = Vector3.Lerp(new Vector3(v[a], v[a + 1], v[a + 2]), new Vector3(v[b], v[b + 1], v[b + 2]), t);
        piece.localRotation = Quaternion.Slerp(new Quaternion(v[a + 3], v[a + 4], v[a + 5], v[a + 6]),
            new Quaternion(v[b + 3], v[b + 4], v[b + 5], v[b + 6]), t);
        piece.localScale = Vector3.Lerp(new Vector3(v[a + 7], v[a + 8], v[a + 9]), new Vector3(v[b + 7], v[b + 8], v[b + 9]), t);
    }

    // Where his table's things (<name>Kit) lie from the seat, at the first chair's table.
    public Pose Table
    {
        get
        {
            var t = _track.table;
            return new Pose(new Vector3(t[0], t[1], t[2]), new Quaternion(t[3], t[4], t[5], t[6]));
        }
    }

    // The standing feet's height below the origin (the seat), in the ship model's units.
    public float FloorDepth => -StandingOrigin.y;
    public Vector3 StandingOrigin
    {
        get
        {
            int offset = (_track.k.Length - 1) * 10;
            return new Vector3(_track.stand[offset], _track.stand[offset + 1], _track.stand[offset + 2]);
        }
    }

    // One material per admiral model, shared by every admiral: Look/ClothNoShadows with its baked skin as the picture.
    static readonly Dictionary<string, Material> Skins = new Dictionary<string, Material>();

    static Material Skin(string name)
    {
        if (Skins.TryGetValue(name, out var m) && m != null) return m;
        var picture = AssetService.Get<Texture2D>(ModelKey.Of(name + "Skin"));
        if (picture == null) Debug.LogError($"[AdmiralFigure] no skin '{name}Skin'.");
        m = new Material(AssetService.Get<Material>("Look/ClothNoShadows")) { name = name + "Skin" };
        m.SetTexture("_BaseMap", picture);
        m.SetColor("_BaseColor", Color.white);
        return Skins[name] = m;
    }
}
