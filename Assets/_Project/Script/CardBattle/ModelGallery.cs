using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// A dev viewer for every model in the card battle: pick one from a list (troops, bosses, card models, emblems), turn
// round it and zoom (drag, wheel), and play its moves: the ones every figure has, and a boss's named ones. Everything
// is built in code at Play; the scene holds only this (see DogvsCat/Gallery).
public class ModelGallery : MonoBehaviour
{
    public CardBattleConfig config;

    const float PanelWidth = 230f;
    static readonly TroopFigure[] Bosses =
    {
        TroopFigure.PersianCat, TroopFigure.BeggarCat, TroopFigure.MonkCat, TroopFigure.ZitherCat,
        TroopFigure.LionCat, TroopFigure.NinjaCat, TroopFigure.SamuraiCat,
    };
    static readonly string[] Tabs = { "Troops", "Bosses", "Cards", "Emblems", "Items" };

    readonly struct Entry
    {
        public readonly string Label;
        public readonly System.Func<Transform, Bounds?> Build;
        public Entry(string label, System.Func<Transform, Bounds?> build) { Label = label; Build = build; }
    }

    readonly List<Entry>[] _lists = { new List<Entry>(), new List<Entry>(), new List<Entry>(), new List<Entry>(), new List<Entry>() };
    int _tab, _picked = -1;
    Vector2 _scroll;
    Transform _stage;
    BlockFigure _figure;
    IBossSkills _boss;
    Camera _cam;
    float _yaw = 200f, _pitch = 20f, _distance = 4f;
    Vector3 _focus = Vector3.up * 0.5f;
    Target _target;

    // Something for a thrown shot to fly at, standing in front of the model.
    sealed class Target : IDamageable
    {
        public Vector3 Position { get; set; }
        public float HitRadius => 0.2f;
        public bool IsAlive => true;
        public int Team => Teams.Universal;
        public void TakeDamage(float amount, object source) { }
        public void ApplyKnockback(Vector3 shove) { }
    }

    void Start()
    {
        _cam = new GameObject("GalleryCamera").AddComponent<Camera>();
        _cam.tag = "MainCamera";
        _cam.clearFlags = CameraClearFlags.SolidColor;
        _cam.backgroundColor = new Color(0.32f, 0.36f, 0.42f);
        _cam.fieldOfView = 35f;
        _cam.nearClipPlane = 0.05f;
        var light = new GameObject("GalleryLight").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ground.name = "Plate";
        Destroy(ground.GetComponent<Collider>());
        ground.transform.localScale = new Vector3(6f, 0.02f, 6f);
        ground.transform.position = Vector3.down * 0.02f;
        ground.GetComponent<Renderer>().sharedMaterial = BlockFigure.Material(new Color(0.55f, 0.62f, 0.48f));
        _stage = new GameObject("Stage") { layer = BattleVisual.Layer }.transform;
        _target = new Target();

        if (config != null)
            CardPortrait.Towers = id => System.Array.Find(config.towers, t => t != null && t.id == id);
        var bosses = new HashSet<TroopFigure>(Bosses);
        foreach (TroopFigure kind in System.Enum.GetValues(typeof(TroopFigure)))
            if (kind != TroopFigure.Capsule && !bosses.Contains(kind)) _lists[0].Add(Figure(kind));
        foreach (var kind in Bosses) _lists[1].Add(Figure(kind));
        if (config != null)
            foreach (var card in config.deck)
            {
                if (card == null || card.kind == CardKind.Troop) continue;
                var c = card;
                _lists[c.kind == CardKind.Passive ? 3 : 2].Add(new Entry($"{c.displayName} ({c.id})",
                    parent => CardPortrait.Build(c, parent, out var b) ? b : (Bounds?)null));
            }
        if (config != null)
            foreach (var item in config.items)
            {
                if (item == null) continue;
                var id = item.id;
                _lists[4].Add(new Entry($"{item.displayName} ({id})",
                    parent => CardPortrait.BuildItem(id, parent, out var b) ? b : (Bounds?)null));
            }
        Pick(0);
    }

    static Entry Figure(TroopFigure kind) => new Entry(kind.ToString(), parent =>
    {
        var figure = BlockFigure.Create(kind, parent, 1f);
        return Bounds(figure.transform);
    });

    void Pick(int index)
    {
        var list = _lists[_tab];
        if (index < 0 || index >= list.Count) return;
        _picked = index;
        Clear();
        var bounds = list[index].Build(_stage) ?? Bounds(_stage);
        _figure = _stage.GetComponentInChildren<BlockFigure>();
        _boss = _stage.GetComponentInChildren<IBossSkills>();
        // Whatever it built at the battle's ground level sits on the plate.
        _focus = bounds.center;
        _distance = Mathf.Max(1.5f, bounds.extents.magnitude * 3f);
    }

    void Clear()
    {
        for (int i = _stage.childCount - 1; i >= 0; i--) Destroy(_stage.GetChild(i).gameObject);
        _figure = null;
        _boss = null;
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 at = mouse.position.ReadValue();
            bool overPanel = at.x < PanelWidth || at.x > Screen.width - PanelWidth;
            if (!overPanel && (mouse.leftButton.isPressed || mouse.rightButton.isPressed))
            {
                Vector2 d = mouse.delta.ReadValue();
                _yaw += d.x * 0.3f;
                _pitch = Mathf.Clamp(_pitch - d.y * 0.3f, -10f, 85f);
            }
            float wheel = mouse.scroll.ReadValue().y;
            if (!overPanel && Mathf.Abs(wheel) > 0.01f) _distance = Mathf.Clamp(_distance * (wheel > 0f ? 0.9f : 1.1f), 0.5f, 60f);
        }
        _cam.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        _cam.transform.position = _focus - _cam.transform.forward * _distance;
        _cam.farClipPlane = _distance * 10f + 50f;
        if (_figure != null) _target.Position = _figure.transform.position + _figure.transform.forward * 3f + Vector3.up * 0.4f;
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(0f, 0f, PanelWidth, Screen.height), GUI.skin.box);
        int tab = GUILayout.SelectionGrid(_tab, Tabs, 3);
        if (tab != _tab)
        {
            _tab = tab;
            _scroll = Vector2.zero;
            Pick(0);
        }
        _scroll = GUILayout.BeginScrollView(_scroll);
        var list = _lists[_tab];
        for (int i = 0; i < list.Count; i++)
        {
            var style = i == _picked ? GUI.skin.box : GUI.skin.button;
            if (GUILayout.Button(list[i].Label, style)) Pick(i);
        }
        if (list.Count == 0) GUILayout.Label(config == null && _tab >= 2 ? "No config set on the Gallery object." : "Nothing here.");
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        GUILayout.BeginArea(new Rect(Screen.width - PanelWidth, 0f, PanelWidth, Screen.height), GUI.skin.box);
        if (_picked >= 0 && _picked < list.Count) GUILayout.Label(_boss != null ? $"{_boss.Title}\n{list[_picked].Label}" : list[_picked].Label);
        if (GUILayout.Button("Rebuild")) Pick(_picked);
#if UNITY_EDITOR
        if (GUILayout.Button("Export portraits")) ExportPortraits();
#endif
        if (_figure != null)
        {
            GUILayout.Space(8f);
            GUILayout.Label("Moves");
            Vector3 ahead = _figure.transform.forward;
            if (GUILayout.Button("Wind-up")) _figure.WindUp(ahead, 0.4f);
            if (GUILayout.Button("Strike")) _figure.Strike(ahead);
            if (GUILayout.Button("Wind-up + Strike")) StartCoroutine(Attack(_figure, ahead));
            if (_figure.Throws && GUILayout.Button("Throw")) _figure.Throw(_target, 8f, 0f, this);
            if (GUILayout.Button("Flash")) _figure.Flash();
            if (GUILayout.Button("Fall")) _figure.Fall();
            if (GUILayout.Button("Detonate"))
                _figure.Detonate(DeathBlast.FuseTime, at => BlastMark.Show(at, 1f, new Color(1f, 0.55f, 0.15f)));
        }
        if (_boss != null)
        {
            GUILayout.Space(8f);
            GUILayout.Label("Skills");
            foreach (var skill in _boss.Skills)
                if (GUILayout.Button(skill.Name)) skill.Play();
        }
        GUILayout.FlexibleSpace();
        GUILayout.Label("Drag: turn   Wheel: zoom");
        GUILayout.EndArea();
    }

#if UNITY_EDITOR
    // Shoots every card, figure and item picture afresh and writes each as a PNG under Resources, where CardPortrait
    // takes it in place of shooting at run time. Run it again after a model changes, or the game keeps the old picture.
    void ExportPortraits()
    {
        string folder = "Assets/_Project/Resources/" + CardPortrait.BakedFolder;
        System.IO.Directory.CreateDirectory(folder);
        var written = new List<string>();
        void Write(string file, Texture2D shot)
        {
            if (shot == null) return;
            string path = $"{folder}/{file}.png";
            System.IO.File.WriteAllBytes(path, shot.EncodeToPNG());
            Destroy(shot);
            written.Add(path);
        }
        if (config != null)
        {
            foreach (var card in config.deck)
                if (card != null) Write(CardPortrait.CardFile(card), CardPortrait.Fresh(card));
            foreach (var item in config.items)
                if (item != null) Write(CardPortrait.ItemFile(item.id), CardPortrait.FreshItem(item.id));
        }
        foreach (TroopFigure kind in System.Enum.GetValues(typeof(TroopFigure)))
            if (kind != TroopFigure.Capsule) Write(CardPortrait.FigureFile(kind), CardPortrait.FreshFigure(kind));

        UnityEditor.AssetDatabase.Refresh();
        foreach (var path in written)
            if (UnityEditor.AssetImporter.GetAtPath(path) is UnityEditor.TextureImporter importer)
            {
                importer.textureType = UnityEditor.TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        Debug.Log($"[Gallery] exported {written.Count} portraits to {folder}");
    }
#endif

    static System.Collections.IEnumerator Attack(BlockFigure figure, Vector3 ahead)
    {
        figure.WindUp(ahead, 0.4f);
        yield return new WaitForSeconds(0.4f);
        if (figure != null) figure.Strike(ahead);
    }

    static Bounds Bounds(Transform t)
    {
        var renderers = t.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(t.position + Vector3.up * 0.5f, Vector3.one);
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}
