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
    int _chaptersShown;    // how many stand open on the sheet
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
    int Furthest => Mathf.Min(Cards.OpenLevels, Config.levels.Length) - 1;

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

        int seen = Cards.MapShown, next = Furthest;
        bool fresh = next > seen && !Cards.Won(next);
        bool newChapter = fresh && Config.ChapterOf(next) > Config.ChapterOf(seen);
        _playing = fresh;
        int chapter = Config.ChapterOf(next) - (newChapter ? 1 : 0), shown = Config.ChapterOf(next) + (newChapter ? 0 : 1);
        again |= fresh || chapter != _chapter || shown != _chaptersShown;
        _chaptersShown = shown;
        if (again) Draw(chapter, hidden: fresh && !newChapter ? next : -1);
        Kit.OpenPage(Page, () =>
        {
            if (opened != _opened) return;
            _settled = true;
            if (!_playing) return;
            if (newChapter) LandChapter(Config.ChapterOf(next));
            else TurnTo(next);
        });
    }

    protected override void Make()
    {
        _helm = new MapHelm(Size) { Locked = _playing };
        _helm.Tapped += TapLevel;
        _helm.Scene.Show("day");   // every chapter's, until each is given its own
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
    public void Pick(int level, string wanted = null)
    {
        if (_playing) Seen();
        Draw(Config.ChapterOf(level));
        int place = level % Size;
        if (place < Size - 1) _helm.Set(place);   // the boss is in the middle
        Seek(level, wanted);
    }

    void Seek(int level, string wanted = null)
    {
        _sought = level;
        _wanted = wanted;
        _pointing = level >= 0;
    }

    VisualElement Pointed => _pointing && Config.ChapterOf(_sought) == _chapter ? _helm.Wheel.Face(_sought % Size)
        : _landed >= 0 ? _stamps[_landed] : null;

    void Popup(int level, string wanted = null)
    {
        Over(new StagePopup(Cards, Config, _uiSystem, level, wanted, _fight, _energy));
    }

    protected override void Draw()
    {
        if (!_playing) Draw(_chapter, keep: true);
    }

    // What was new has been shown.
    void Seen()
    {
        _playing = false;
        _chaptersShown = Config.ChapterOf(Furthest) + 1;
        Cards.MarkMapShown();
    }

    // ---- the picked chapter ----

    // hidden: a level just opened that still stands shut. keep: the wheel stays as it was turned.
    void Draw(int chapter, int hidden = -1, bool keep = false)
    {
        _chapter = chapter;
        if (Page.Contains(Header)) Header.Title = Title;   // not while a page over the map has it
        _sum.text = $"{Stars(chapter)}/{Size * 3}";

        var looks = new ShipWheel.Look[Size];
        var stars = new int[Size];
        int now = -1;
        for (int i = 0; i < Size; i++)
        {
            int level = chapter * Size + i;
            bool there = level < Config.levels.Length;
            looks[i] = there && Cards.Won(level) ? ShipWheel.Look.Won
                : there && Cards.LevelOpen(level) && level != hidden ? ShipWheel.Look.Now : ShipWheel.Look.Shut;
            stars[i] = Cards.Stars(level);
            if (looks[i] == ShipWheel.Look.Now || level == hidden) now = i;
        }
        _helm.Wheel.Show(Chapter(chapter).color, i => Config.LevelCode(chapter * Size + i), looks, stars);
        if (!keep) _helm.Set(Mathf.Max(0, hidden >= 0 ? now - 1 : now));
        if (chapter == _landed) _landed = -1;
        DrawSheet();
    }

    ChapterDef Chapter(int i) => Config.chapters[Mathf.Clamp(i, 0, Config.chapters.Length - 1)];
    int Stars(int chapter) => Enumerable.Range(chapter * Size, Size).Sum(Cards.Stars);

    void TapLevel(int place)
    {
        if (_playing) return;
        int level = _chapter * Size + place;
        if (level < Config.levels.Length && Cards.LevelOpen(level))
        {
            _pointing = false;
            _helm.Bring(place, () => Popup(level, level == _sought ? _wanted : null));
        }
        else Toast.Show(Page, L.Text(level == Config.levels.Length && Cards.Won(level - 1) ? "map.stageSoon" : "map.stageShut"));
    }

    // The wheel turns a notch, bringing the level just opened to the top, a little past it and back.
    void TurnTo(int level)
    {
        int place = level % Size;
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

    static Vector2 StampAt(int i) => new Vector2(i % 2 == 0 ? Left : Right, First + i * Step);

    void DrawSheet()
    {
        int count = Mathf.Min(Config.chapters.Length, _chaptersShown + 1);   // the open ones and a "?" for the next
        float tall = Mathf.Max(ViewHeight, 120f + count * Step);
        _sheet.Clear();
        _sheet.style.height = tall;
        Box(_sheet, "map__coasts").pickingMode = PickingMode.Ignore;
        var compass = Box(_sheet, "map__compass");
        compass.pickingMode = PickingMode.Ignore;
        compass.style.left = (count % 2 == 0 ? 148f : 560f) - 110f;
        compass.style.top = tall - 70f - 110f;
        for (int i = 0; i + 1 < count; i++)
        {
            var course = Box(_sheet, "map__course");
            course.pickingMode = PickingMode.Ignore;
            bool back = i % 2 != 0;
            course.style.left = back ? Left - 8f : Left;
            course.style.top = StampAt(i).y - 8f;
            if (back) course.style.scale = new Scale(new Vector3(-1f, 1f, 1f));
            course.style.opacity = i + 1 < _chaptersShown ? .9f : .4f;
        }
        _stamps.Clear();
        for (int i = 0; i < count; i++) _stamps.Add(AddStamp(i));
        // Where it was, but never with the picked chapter out of sight.
        float at = _list.scrollOffset.y, wanted = _drawn ? at : Step * (_chapter - 1);
        var offset = new Vector2(0f, Mathf.Max(0f, Mathf.Min(Step * _chapter, Mathf.Max(Step * (_chapter - 2), wanted))));
        void Scroll() => _list.scrollOffset = offset;
        if (_drawn) _list.schedule.Execute(Scroll);
        else _sheet.RegisterCallbackOnce<GeometryChangedEvent>(_ => Scroll());
        _drawn = true;
    }

    readonly List<VisualElement> _stamps = new List<VisualElement>();
    bool _drawn;

    VisualElement AddStamp(int i)
    {
        bool shut = i >= _chaptersShown;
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
        else Toast.Show(Page, L.Text(Cards.Won(Config.levels.Length - 1) ? "map.stageSoon" : "map.chapterShut"));
    }

    // A chapter just opened: its stamp lands where the "?" was, and the arrow points at it.
    void LandChapter(int chapter)
    {
        _chaptersShown = chapter + 1;
        DrawSheet();
        Reveal.Land(_stamps[chapter], .1f);
        int opened = _opened;
        Page.schedule.Execute(() =>
        {
            if (!_playing || opened != _opened) return;
            _landed = chapter;
            Seen();                 // draws it all again
        }).StartingIn(900);
    }
}
