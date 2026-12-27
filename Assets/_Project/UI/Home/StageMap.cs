using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The stage map, a full page (Docs/design/UI_DESIGN.md, Stage map; Docs/ui-mockups/stage-map.html): the chapters stamped down a sheet on
// the left, the ship's wheel of the one picked on the right with its scene behind it (MapHelm), a tap on a level turning it to the top and
// opening its popup. A level or a chapter opened since the map was
// last seen is played once: the wheel turns to it, or its stamp lands.
public sealed class StageMap : FullPage
{
    const float Step = 284f, First = 144f, Left = 200f, Right = 512f;   // the stamps, from side to side down the sheet
    const float ViewHeight = 964f;
    const float TurnTime = .9f, LightTime = .5f;

    Action<int> _fight;
    Action _energy;
    readonly StarRow _star = new StarRow(54f, 1);
    readonly Label _sum = new Label();
    ScrollView _list;
    VisualElement _sheet;
    MapHelm _helm;
    int _opened;           // how many times it was: what was playing when it closed does not go on in the next
    int _chapter;
    readonly HashSet<int> _open = new HashSet<int>();   // the chapters that stand open on the sheet
    bool _showing;         // see _playing
    bool _settled;
    int _landed = -1;      // the chapter just opened, until it is looked at
    int _sought = -1;      // the level the player was led to: just opened, or giving what they came for (_wanted)
    string _wanted;
    bool _pointing;        // the arrow stands over it, until a level is tapped

    // What was just opened is being shown: nothing redraws or answers.
    bool _playing
    {
        get => _showing;
        set
        {
            _showing = value;
            if (_helm != null) _helm.Locked = value;
        }
    }

    int Size => Config.chapterSize;

    readonly VisualElement _score = new VisualElement();

    public StageMap(VisualElement root) : base(root)
    {
        Page.styleSheets.Add(Kit.Style("StageMap"));
        _score.styleSheets.Add(Kit.Style("StageMap"));
        _score.AddToClassList("map__score");
        _star.Show(1);
        _score.Add(_star);
        _sum.AddToClassList("map__sum");
        _score.Add(_sum);
    }

    protected override string Title => Config != null ? L.Text("chapter." + Chapter(_chapter).id) : "";
    protected override VisualElement TitleExtra => _score;
    protected override PageHeader.Currency Shown => PageHeader.Currency.Energy;

    // fight: into a level.
    public void Bind(CardCollection cards, CardBattleConfig config, Action<int> fight, Action energy)
    {
        _fight = fight;
        _energy = energy;
        _settled = false;
        _playing = true;   // drawn below, once it is known what is new
        bool again = Open(cards, config) || _landed >= 0;
        _landed = -1;
        Seek(-1);
        int opened = ++_opened;

        // New chapters land while the one that opened them is in view; a new level turns the wheel.
        var fresh = Cards.NewOnMap;
        var chapters = fresh.Where(level => Config.PlaceOf(level) == 0).Select(Config.ChapterOf).ToList();
        int next = chapters.Count > 0 || fresh.Count == 0 ? Cards.NextLevel : fresh.Contains(Cards.NextLevel) ? Cards.NextLevel : fresh[0];
        _playing = fresh.Count > 0;
        int chapter = chapters.Count > 0 ? Config.ChapterNamed(Config.chapters[chapters[0]].after[0]) : Config.ChapterOf(next);
        var open = OpenChapters().Except(chapters).ToList();
        again |= _playing || chapter != _chapter || !_open.SetEquals(open);
        _open.Clear();
        _open.UnionWith(open);
        if (again) Draw(chapter, hidden: _playing && chapters.Count == 0 ? next : -1);
        Kit.OpenPage(Page, () =>
        {
            if (opened != _opened) return;
            _settled = true;
            if (!_playing) return;
            if (chapters.Count > 0) LandChapters(chapters);
            else TurnTo(next);
        });
    }

    protected override void Make()
    {
        _helm = new MapHelm(Size) { Locked = _playing };
        _helm.Tapped += TapLevel;
        Page.Add(_helm);

        var paper = Box(Page, "map__paper");
        _list = new ScrollView(ScrollViewMode.Vertical);
        _list.AddToClassList("map__list");
        Kit.Swipe(_list);
        paper.Add(_list);
        _sheet = Box(_list, "map__sheet");
        Box(paper, "map__fold").pickingMode = PickingMode.Ignore;

        Page.Add(Kit.CornerBack(Close));
        var arrow = new GuideArrow(() => _settled && !_playing ? Pointed : null);
        Page.Add(arrow);
    }

    // Leads to a level: it stands at the top under the arrow. wanted: the item or card the player came for, marked among its rewards.
    void Pick(int level, string wanted)
    {
        if (_playing) Seen();
        Draw(Config.ChapterOf(level));
        int place = Config.PlaceOf(level);
        if (place < Size - 1) _helm.Set(place);   // the boss is in the middle
        Seek(level, wanted);
    }

    // As Pick, its popup open at once with an arrow at the button to fight, unless a guide is about to point there itself.
    public StagePopup PickToFight(int level, string wanted = null, bool urge = true)
    {
        Pick(level, wanted);
        return Popup(level, wanted, urge);
    }

    void Seek(int level, string wanted = null)
    {
        _sought = level;
        _wanted = wanted;
        _pointing = level >= 0;
    }

    VisualElement Pointed => _pointing && Config.ChapterOf(_sought) == _chapter ? _helm.Wheel.Face(Config.PlaceOf(_sought))
        : _landed >= 0 ? _stamps[_landed] : null;

    IEnumerable<int> OpenChapters() => Enumerable.Range(0, Config.chapters.Length).Where(Cards.ChapterOpen);

    StagePopup Popup(int level, string wanted = null, bool urge = false)
    {
        var popup = new StagePopup(Cards, Config, _uiSystem, level, wanted, _fight, _energy, urge);
        Over(popup);
        return popup;
    }

    protected override void Draw()
    {
        if (!_playing) Draw(_chapter, keep: true);
    }

    // What was new has been shown.
    void Seen()
    {
        _playing = false;
        _open.UnionWith(OpenChapters());
        Cards.MarkMapShown();
    }

    // ---- the picked chapter ----

    // hidden: a level just opened that still stands shut. keep: the wheel stays as it was turned.
    void Draw(int chapter, int hidden = -1, bool keep = false)
    {
        _chapter = chapter;
        _helm.Scene.Show(Chapter(chapter).scene);
        if (Page.Contains(Header)) Header.Title = Title;   // not while a page over the map has it
        _sum.text = $"{Stars(chapter)}/{Size * 3}";

        var looks = new ShipWheel.Look[Size];
        var stars = new int[Size];
        int now = -1;
        for (int i = 0; i < Size; i++)
        {
            int level = Config.LevelAt(chapter, i);   // -1: not made yet
            looks[i] = Cards.Won(level) ? ShipWheel.Look.Won
                : Cards.LevelOpen(level) && level != hidden ? ShipWheel.Look.Now : ShipWheel.Look.Shut;
            stars[i] = Cards.Stars(level);
            if (looks[i] == ShipWheel.Look.Now || level >= 0 && level == hidden) now = i;
        }
        _helm.Wheel.Show(Chapter(chapter).color, i => $"{1 + chapter}-{1 + i}", looks, stars);
        if (!keep) _helm.Set(Mathf.Max(0, hidden >= 0 ? now - 1 : now));
        if (chapter == _landed) _landed = -1;
        DrawSheet();
    }

    ChapterDef Chapter(int i) => Config.chapters[Mathf.Clamp(i, 0, Config.chapters.Length - 1)];
    int Stars(int chapter) => Enumerable.Range(0, Size).Sum(place => Cards.Stars(Config.LevelAt(chapter, place)));

    void TapLevel(int place)
    {
        if (_playing) return;
        int level = Config.LevelAt(_chapter, place);
        if (Cards.LevelOpen(level))
        {
            _pointing = false;
            _helm.Bring(place, () => Popup(level, level == _sought ? _wanted : null));
        }
        else Toast.Show(Page, L.Text(level < 0 && Cards.Won(Config.LevelAt(_chapter, place - 1)) ? "map.stageSoon" : "map.stageShut"));
    }

    // The wheel turns a notch, bringing the level just opened to the top, a little past it and back.
    void TurnTo(int level)
    {
        int place = Config.PlaceOf(level);
        bool lit = false;
        int opened = _opened;
        bool Left() => !_playing || opened != _opened;
        Page.schedule.Execute(() =>
        {
            if (Left()) return;
            _helm.TurnTo(place, TurnTime, 1.4f, k =>
            {
                if (k <= .6f || lit) return;
                lit = true;
                _helm.Wheel.Light(place, LightTime);
                Page.schedule.Execute(() => { if (!Left()) { Seen(); Seek(level); } }).StartingIn((long)(LightTime * 1000f));
            });
        }).StartingIn(350);
    }

    // ---- the sheet of chapters ----

    // The chapters on the sheet, each with its place: the open ones, and a "?" for each that comes next. One goes a row below all it comes
    // after; alone in its row it stands on the side its row's turn gives, two share it, a third goes a row down.
    readonly Dictionary<int, (int row, float x)> _at = new Dictionary<int, (int row, float x)>();

    Vector2 StampAt(int chapter) => new Vector2(_at[chapter].x, First + _at[chapter].row * Step);

    int PlaceStamps()
    {
        var rows = new List<List<int>>();
        _at.Clear();
        for (int i = 0; i < Config.chapters.Length; i++)
        {
            var after = Config.chapters[i].after.Select(Config.ChapterNamed).ToList();
            if (!_open.Contains(i) && !after.All(_open.Contains) || !after.All(_at.ContainsKey)) continue;
            int row = after.Count == 0 ? 0 : 1 + after.Max(c => _at[c].row);
            while (row < rows.Count && rows[row].Count > 1) row++;
            while (rows.Count <= row) rows.Add(new List<int>());
            rows[row].Add(i);
            _at[i] = (row, 0f);
        }
        for (int row = 0; row < rows.Count; row++)
            for (int k = 0; k < rows[row].Count; k++)
                _at[rows[row][k]] = (row, (rows[row].Count == 1 ? row % 2 : k) == 0 ? Left : Right);
        return rows.Count;
    }

    void DrawSheet()
    {
        int count = PlaceStamps();
        float tall = Mathf.Max(ViewHeight, 120f + count * Step);
        _sheet.Clear();
        _sheet.style.height = tall;
        Box(_sheet, "map__coasts").pickingMode = PickingMode.Ignore;
        var compass = Box(_sheet, "map__compass");
        compass.pickingMode = PickingMode.Ignore;
        compass.style.left = (count % 2 == 0 ? 148f : 560f) - 110f;
        compass.style.top = tall - 70f - 110f;
        foreach (int i in _at.Keys)
            foreach (var before in Config.chapters[i].after)
            {
                Vector2 from = StampAt(Config.ChapterNamed(before)), to = StampAt(i) + Vector2.down * 122f;
                var course = Box(_sheet, "map__course");
                course.pickingMode = PickingMode.Ignore;
                course.generateVisualContent += context => Course(context.painter2D, from, to);
                course.style.opacity = _open.Contains(i) ? .9f : .4f;
            }
        _stamps.Clear();
        foreach (int i in _at.Keys) _stamps[i] = AddStamp(i);
        int picked = _at.TryGetValue(_chapter, out var at0) ? at0.row : 0;
        // Where it was, but never with the picked chapter out of sight.
        float at = _list.scrollOffset.y, wanted = _drawn ? at : Step * (picked - 1);
        var offset = new Vector2(0f, Mathf.Max(0f, Mathf.Min(Step * picked, Mathf.Max(Step * (picked - 2), wanted))));
        void Scroll() => _list.scrollOffset = offset;
        if (_drawn) _list.schedule.Execute(Scroll);
        else _sheet.RegisterCallbackOnce<GeometryChangedEvent>(_ => Scroll());
        _drawn = true;
    }

    readonly Dictionary<int, VisualElement> _stamps = new Dictionary<int, VisualElement>();
    bool _drawn;

    // The dashed way from one stamp to another: across, round a corner, then down.
    static void Course(Painter2D p, Vector2 from, Vector2 to)
    {
        const float Round = 118f, Dash = 20f, Apart = 50f;
        float side = Mathf.Sign(to.x - from.x), across = Mathf.Abs(to.x - from.x), round = Mathf.Min(across, Round);
        float straight = across - round, bend = round * Mathf.PI * .5f, all = straight + bend + (to.y - from.y - round);
        Vector2 At(float d)
        {
            if (d < straight) return from + new Vector2(side * d, 0f);
            if (d >= straight + bend) return new Vector2(to.x, from.y + round + d - straight - bend);
            float a = (d - straight) / round;
            return from + new Vector2(side * (straight + round * Mathf.Sin(a)), round * (1f - Mathf.Cos(a)));
        }
        p.strokeColor = new Color32(168, 103, 58, 255);
        p.lineWidth = 10f;
        p.lineCap = LineCap.Round;
        for (float d = 0f; d + Dash <= all; d += Apart)
        {
            p.BeginPath();
            p.MoveTo(At(d));
            p.LineTo(At(d + Dash * .5f));
            p.LineTo(At(d + Dash));
            p.Stroke();
        }
    }

    VisualElement AddStamp(int i)
    {
        bool shut = !_open.Contains(i);
        var place = Box(_sheet, "map__chapter");
        place.style.left = StampAt(i).x;
        place.style.top = StampAt(i).y;
        if (i == _chapter) Box(place, "map__picked");
        place.Add(new ChapterStamp(shut ? null : Chapter(i), shut));
        place.RegisterCallback<ClickEvent>(_ => TapChapter(i, shut));
        if (shut) return place;
        var row = Box(place, "map__stars");
        row.pickingMode = PickingMode.Ignore;
        var star = new StarRow(46f, 1);
        star.Show(1);
        row.Add(star);
        var sum = new Label($"{Stars(i)}/{Size * 3}") { pickingMode = PickingMode.Ignore };
        row.Add(sum);
        return place;
    }

    void TapChapter(int i, bool shut)
    {
        if (_playing) return;
        if (!shut) Draw(i);
        else Toast.Show(Page, L.Text(Cards.ChapterReached(i) ? "map.stageSoon" : "map.chapterShut"));
    }

    // Chapters just opened: each one's stamp lands where its "?" was, and the arrow points at the first.
    void LandChapters(List<int> chapters)
    {
        _open.UnionWith(chapters);
        DrawSheet();
        for (int i = 0; i < chapters.Count; i++) Reveal.Land(_stamps[chapters[i]], .1f + .25f * i);
        int opened = _opened;
        Page.schedule.Execute(() =>
        {
            if (!_playing || opened != _opened) return;
            _landed = chapters[0];
            Seen();                 // draws it all again
        }).StartingIn(650 + 250 * chapters.Count);
    }
}
