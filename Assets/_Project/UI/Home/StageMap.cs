using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The stage map, a full page (Docs/design/UI_DESIGN.md, Stage map; Docs/ui-mockups/stage-map.html): the chapters stamped down a sheet on
// the left, the ship's wheel of the one picked on the right, a tap on a level opening its popup. A level or a chapter opened since the map was
// last seen is played once: the wheel turns to it, or its stamp lands.
public sealed class StageMap : FullPage
{
    const float Step = 284f, First = 144f, Left = 200f, Right = 512f;   // the stamps, from side to side down the sheet
    const float ViewHeight = 964f, WheelRoom = 940f, DeckHeight = 1200f;
    const float TurnTime = .9f, LightTime = .5f;

    Action<int> _fight;
    Action _energy;
    readonly StarRow _star = new StarRow(54f, 1);
    readonly Label _sum = new Label();
    ScrollView _list;
    VisualElement _sheet, _sea, _board;
    ShipWheel _wheel;
    int _opened;           // how many times it was: what was playing when it closed does not go on in the next
    int _chapter;
    int _chaptersShown;    // how many stand open on the sheet
    bool _playing;         // what was just opened is being shown: nothing redraws or answers
    bool _settled;
    int _landed = -1;      // the chapter just opened, until it is looked at
    VisualElement _pointed;   // what the arrow stands over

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
        _sea = Box(Page, "map__sea");
        _board = Box(_sea, "map__board");
        var deck = Box(_board, "map__deck");
        deck.pickingMode = PickingMode.Ignore;
        _wheel = new ShipWheel(Size);
        _wheel.Tapped += TapLevel;
        _board.Add(_wheel);
        _sea.RegisterCallback<GeometryChangedEvent>(e =>
        {
            // On a narrow screen the wheel shrinks, and the deck behind it only as far as it still fills the height.
            float scale = Mathf.Min(1f, e.newRect.width / WheelRoom), room = Mathf.Max(1f, e.newRect.height / (DeckHeight * scale));
            _board.style.scale = new Scale(new Vector3(scale, scale, 1f));
            deck.style.scale = new Scale(new Vector3(room, room, 1f));
        });

        var paper = Box(Page, "map__paper");
        _list = new ScrollView(ScrollViewMode.Vertical);
        _list.AddToClassList("map__list");
        Kit.Swipe(_list);
        paper.Add(_list);
        _sheet = Box(_list, "map__sheet");
        Box(paper, "map__fold").pickingMode = PickingMode.Ignore;

        Page.Add(Kit.CornerBack(Close));
        // Over the header, so that it shows whole over the level at the top.
        var arrow = new GuideArrow(() => _settled && !_playing ? _pointed : null);
        Page.Add(arrow);
    }

    // To a level's popup, wherever the map stands. wanted: the item or card the player came for, marked among the rewards.
    public void Pick(int level, string wanted = null)
    {
        if (_playing) Seen();
        Draw(Config.ChapterOf(level));
        Over(new StagePopup(Cards, Config, _uiSystem, level, wanted, _fight, _energy));
    }

    protected override void Draw()
    {
        if (!_playing) Draw(_chapter);
    }

    // What was new has been shown.
    void Seen()
    {
        _playing = false;
        _chaptersShown = Config.ChapterOf(Furthest) + 1;
        Cards.MarkMapShown();
    }

    // ---- the picked chapter ----

    // hidden: a level just opened that still stands shut.
    void Draw(int chapter, int hidden = -1)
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
        _wheel.Show(Chapter(chapter).color, i => Config.LevelCode(chapter * Size + i), looks, stars);
        _wheel.Top = Mathf.Max(0, hidden >= 0 ? now - 1 : now);
        if (chapter == _landed) _landed = -1;
        DrawSheet();
        _pointed = now >= 0 ? _wheel.Place(now) : _landed >= 0 ? _stamps[_landed] : null;
    }

    ChapterDef Chapter(int i) => Config.chapters[Mathf.Clamp(i, 0, Config.chapters.Length - 1)];
    int Stars(int chapter) => Enumerable.Range(chapter * Size, Size).Sum(Cards.Stars);

    void TapLevel(int place)
    {
        if (_playing) return;
        int level = _chapter * Size + place;
        if (level < Config.levels.Length && Cards.LevelOpen(level)) Pick(level);
        else Toast.Show(Page, L.Text(level == Config.levels.Length && Cards.Won(level - 1) ? "map.stageSoon" : "map.stageShut"));
    }

    // The wheel turns a notch, bringing the level just opened to the top, a little past it and back.
    void TurnTo(int level)
    {
        int place = level % Size;
        float start = Time.unscaledTime + .35f;
        bool lit = false;
        int opened = _opened;
        IVisualElementScheduledItem motion = null;
        void Turn()
        {
            if (!_playing || opened != _opened) { motion.Pause(); return; }
            float t = Mathf.Clamp01((Time.unscaledTime - start) / TurnTime), p = t - 1f;
            const float Past = 1.4f;
            _wheel.Top = place - 1 + 1f + (Past + 1f) * p * p * p + Past * p * p;
            if (t > .6f && !lit)
            {
                lit = true;
                _wheel.Light(place, LightTime);
            }
            if (Time.unscaledTime < start + TurnTime * .6f + LightTime) return;
            motion.Pause();
            Seen();
        }
        motion = Page.schedule.Execute(Turn).Every(Kit.EachFrame);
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
