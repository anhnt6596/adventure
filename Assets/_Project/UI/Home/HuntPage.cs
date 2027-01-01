using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// Truy Quét, a full page (Docs/design/GAME.md, Truy Quét; Docs/ui-mockups/endless.html): one wide row a ring, three zones that never overlap.
// At the left the chapter's stamp, name and rounds cleared; in the middle its map scene standing still; at the right the next round's prizes,
// or a stamp once all are cleared, over the buttons that take a run.
public sealed class HuntPage : FullPage
{
    Action<int> _run;
    ScrollView _list;
    readonly List<Row> _rows = new List<Row>();

    sealed class Row
    {
        public VisualElement Frame, Count, Next, Prizes, Seal, Acts, Shut;
        public Slant Crest, Loot;
        public HuntButton Skip, Fight;
    }

    public HuntPage(VisualElement root) : base(root)
    {
        Page.styleSheets.Add(Kit.Style("StageMap"));   // the stamps and the scenes
        Page.styleSheets.Add(Kit.Style("HuntPage"));
    }

    protected override string Title => L.Text("hunt.title");
    protected override PageHeader.Currency Shown => PageHeader.Currency.Gems;

    // run: a run of a ring, by its place in the config's hunts.
    public void Bind(CardCollection cards, CardBattleConfig config, Action<int> run)
    {
        _run = run;
        Open(cards, config);
        Kit.OpenPage(Page);
    }

    protected override void Make()
    {
        _list = new ScrollView();
        _list.AddToClassList("hunts");
        Kit.Swipe(_list);
        Page.Add(_list);
        for (int i = 0; i < Config.hunts.Length; i++) _list.Add(Make(i));
        Page.Add(Kit.CornerBack(Close));
    }

    VisualElement Make(int ring)
    {
        var hunt = Config.hunts[ring];
        int c = hunt.Chapter(Config);
        var chapter = c >= 0 ? Config.chapters[c] : null;
        var row = new Row { Frame = Box(null, "hunt") };
        _rows.Add(row);
        // The scene first, under the cut sides of the other two.
        var view = MapScene.Picture(chapter != null ? chapter.scene : "day");
        view.AddToClassList("hunt__view");
        row.Frame.Add(view);
        Box(view, "hunt__dim");

        row.Crest = new Slant(Slant.Edge.Right);
        row.Crest.AddToClassList("hunt__crest");
        row.Frame.Add(row.Crest);
        var stand = Box(row.Crest, "hunt__stamp");
        stand.Add(new ChapterStamp(chapter));
        var words = Box(row.Crest, "hunt__words");
        words.Add(Text(chapter != null ? L.Text("chapter." + chapter.id) : hunt.chapter, "hunt__name"));
        words.Add(row.Count = Text("", "hunt__count"));

        Box(row.Frame, "hunt__gap");

        row.Loot = new Slant(Slant.Edge.Left);
        row.Loot.AddToClassList("hunt__loot");
        row.Frame.Add(row.Loot);
        var top = Box(row.Loot, "hunt__top");
        row.Next = Box(top, "hunt__next");
        row.Next.Add(Text(L.Text("hunt.next"), "hunt__next-word"));
        row.Prizes = Box(row.Next, "hunt__prizes");
        row.Seal = Text(L.Text("hunt.done"), "hunt__seal");
        top.Add(row.Seal);
        row.Acts = Box(row.Loot, "hunt__acts");
        row.Acts.Add(row.Skip = new HuntButton(Cards, Config, hunt, L.Text("hunt.skip"), false, Kit.Size.Medium, () => Skip(ring)));
        row.Skip.AddToClassList("hunt__skip");
        row.Acts.Add(row.Fight = new HuntButton(Cards, Config, hunt, L.Text("hunt.fight"), true, Kit.Size.Medium, () => _run?.Invoke(ring)));
        row.Fight.AddToClassList("hunt__fight");
        row.Shut = Box(row.Loot, "hunt__shut");
        Box(row.Shut, "hunt__lock").AddToClassList("icon--lock");
        row.Shut.Add(Text(L.Text("hunt.shut", 1 + c), "hunt__shut-word"));
        // Shut, the whole row says what opens it.
        var cover = Box(row.Frame, "hunt__cover");
        Kit.Tap(cover, () => Toast.Show(Page, L.Text("hunt.shut", 1 + c)));
        return row.Frame;
    }

    protected override void Draw()
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            var (row, hunt) = (_rows[i], Config.hunts[i]);
            bool open = Cards.HuntOpen(hunt), done = Cards.HuntCleared(hunt);
            int best = Cards.HuntBest(hunt), c = hunt.Chapter(Config);
            row.Frame.EnableInClassList("hunt--shut", !open);
            row.Frame.EnableInClassList("hunt--done", done);
            row.Crest.Color = open && c >= 0 ? Config.chapters[c].color : new Color32(143, 136, 153, 255);
            row.Loot.Color = open ? new Color32(255, 242, 205, 255) : new Color32(230, 220, 203, 255);
            ((Label)row.Count).text = open ? $"{best}/{hunt.rounds.Length}" : "";
            row.Prizes.Clear();
            if (open && !done)
                foreach (var prize in hunt.rounds[best].prizes)
                    row.Prizes.Add(RewardSlot.Of(prize, Config, prize.card, Cards).Explained(_uiSystem));
            row.Skip.Refresh();
            row.Fight.Refresh();
        }
    }

    // A ring cleared to the end, its run's rewards at once.
    void Skip(int ring)
    {
        var hunt = Config.hunts[ring];
        var given = Cards.SkipHunt(hunt);
        if (given.Count == 0) return;
        int c = hunt.Chapter(Config);
        Over(RewardPopup.Given(L.Text("hunt.skip"), L.Text("chapter." + Config.chapters[c].id), given, Cards, Config, _uiSystem));
    }

    static Label Text(string text, string cls)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(cls);
        return label;
    }

    // A zone of a row, one side cut on the slant over the scene, with the dark of the frame along the cut.
    sealed class Slant : VisualElement
    {
        public enum Edge { Left, Right }
        const float Cut = 56f, Rim = 8f;
        static readonly Color Dark = new Color32(53, 38, 64, 255);
        readonly Edge _edge;
        Color _color = Color.white;

        public Color Color
        {
            set
            {
                if (_color == value) return;
                _color = value;
                MarkDirtyRepaint();
            }
        }

        public Slant(Edge edge)
        {
            _edge = edge;
            generateVisualContent += Paint;
        }

        void Paint(MeshGenerationContext context)
        {
            float w = layout.width, h = layout.height;
            if (w <= 0f || h <= 0f) return;
            var p = context.painter2D;
            void Fill(Color color, params Vector2[] corners)
            {
                p.fillColor = color;
                p.BeginPath();
                p.MoveTo(corners[0]);
                for (int i = 1; i < corners.Length; i++) p.LineTo(corners[i]);
                p.ClosePath();
                p.Fill();
            }
            if (_edge == Edge.Right)
            {
                Fill(Dark, new Vector2(w - Cut, 0f), new Vector2(w + Rim, 0f), new Vector2(w - Cut + Rim, h), new Vector2(w - Cut, h));
                Fill(_color, Vector2.zero, new Vector2(w, 0f), new Vector2(w - Cut, h), new Vector2(0f, h));
                // The light on its upper part.
                float lit = .45f * h;
                Fill(new Color(1f, 1f, 1f, .14f), Vector2.zero, new Vector2(w, 0f), new Vector2(w - Cut * lit / h, lit), new Vector2(0f, lit));
            }
            else
            {
                Fill(Dark, new Vector2(Cut - Rim, 0f), new Vector2(Cut, 0f), new Vector2(0f, h), new Vector2(-Rim, h));
                Fill(_color, new Vector2(Cut, 0f), new Vector2(w, 0f), new Vector2(w, h), new Vector2(0f, h));
                const float Shine = 6f;
                Fill(Color.white, new Vector2(Cut, 0f), new Vector2(w, 0f), new Vector2(w, Shine), new Vector2(Cut - Cut * Shine / h, Shine));
            }
        }
    }
}
