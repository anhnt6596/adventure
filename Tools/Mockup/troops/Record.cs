// Plays each troop through its moves as a battle drives it (Troop.cs) and writes what every box does, frame by frame,
// to one file per troop. Unity's axes are turned to three.js's here: z and the turns about x and y change sign.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Mockup;

static class Record
{
    const float Dt = 1f / 60f;
    const float Unit = 2048f;      // lengths are written as whole numbers of 1/Unit

    // One troop on its stage: what is recorded (Root), its figure, and what a clip asks of it.
    sealed class Rig
    {
        public Transform Root;
        public BlockFigure Figure;
        public Damageable Self;
        public DynamicUnit Mover;
        public Action Catch, Gust;
        public Actor Actor;
    }

    sealed class Clip
    {
        public string Name;
        public float Length, Speed, Far;   // Speed: how fast the ground goes by; Far: how far ahead there is something to see
        public int Every = 1;
        public bool Hall;                  // on the throne of the cats' hall, which the page builds round it
        public bool Once;                  // plays to an end, with nothing to join its start to
        public Vector3? Target;
        public Func<Rig, Action<float>> Start;
        public Func<bool> Done;            // ends it before Length
        public List<float> Venom;          // the dummy poisoned: the seconds it starts and stops, by turns (PoisonLook)
    }

    static readonly List<short> Data = new List<short>();
    static string _config;

    // Recorded as ever but left out of the page's list, so that it does not grow too long to look through. Take one out to show it.
    static readonly HashSet<string> Hidden = new HashSet<string>
    {
        "DaggerDog", "SmokeDog", "GuardDog", "FatCat", "FlyingCat", "BombCat",
        "Navigator2", "Navigator3", "Navigator4", "Navigator5",
    };

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        _config = File.ReadAllText(args[0]).Replace("\r", "");
        ModelScales.Read(File.ReadAllText(Path.Combine(Path.GetDirectoryName(args[0]), "../../Resources/Models/ModelScales.asset")));
        var index = new List<string>();
        void Add(string side, string id, string name, string role, Func<Rig> build, params Clip[] clips)
        {
            if (args.Length > 2)   // a look on trial: only these, each beside its own
            {
                if (Array.IndexOf(args, id, 2) < 0) return;
                id += ".trial";
            }
            string body = Write(id, build, clips, out string seen);
            File.WriteAllText(Path.Combine(args[1], id + ".js"), body);
            if (!Hidden.Contains(id)) index.Add($"{{\"id\":\"{id}\",\"side\":\"{side}\",\"name\":\"{name}\",\"role\":\"{role}\"}}");
            Console.WriteLine($"{id,-16} {body.Length / 1024,5} KB  {seen}");
        }
        void Soldier(string side, TroopFigure kind, string name, string role, TroopStats stats) =>
            Add(side, kind.ToString(), name, role, () => Troop(kind, stats), Moves(stats));

        var melee = Card("melee"); var ranged = Card("ranged");
        var wizard = Card("wizard"); var guardian = Card("guardian"); var bomber = Stats("\n  bomber:");
        var flyer = Stats("\n  - id: BalloonCat"); flyer.flying = true;
        var witch = Card("wizard"); witch.flying = true;

        // No card of his own yet: he walks and falls as the bone thrower, and shoots at half the hut's pace.
        var marksman = Card("ranged"); marksman.attackSpeed = Archer.attackSpeed * 0.5f; marksman.timing = Archer.timing; marksman.skill.mana = 0f; marksman.bodyRadius = ModelScales.Of(TroopFigure.BoneDog) / 3.2f;
        // She keeps to the island and never fights.
        Add("dog", "HagglerDog", "Bà Mặc Cả", "Hậu cần, không ra trận", () => Still(TroopFigure.HagglerDog, ModelScales.Of(TroopFigure.HagglerDog)),
            Idle(), new Clip { Name = "Chạm vào: mặc cả", Length = 4f, Start = r => At(0.15f, () => r.Figure.Cast((_, _) => { })) });
        // The village's, met on the pier: it does not fight.
        Add("dog", "Puppy", "Cún Con Bến Tàu", "Trong cảnh về đảo, không ra trận", () => Still(TroopFigure.Puppy, ModelScales.Of(TroopFigure.Puppy)), Idle(), Walk(1.4f));
        Soldier("dog", TroopFigure.BoneDog, "Cún Phang Xương", "Cận chiến", melee);
        Soldier("dog", TroopFigure.ThrowingDog, "Cún Liệng Xương", "Ném xa", ranged);
        Soldier("dog", TroopFigure.GuardDog, "Cún Nện Đất", "Hộ pháp", guardian);
        Soldier("dog", TroopFigure.WizardDog, "Cún Phù Thủy", "Phép", wizard);
        Soldier("dog", TroopFigure.CrossbowDog, "Cún Bắn Nỏ", "Bắn xa, chậm", marksman);
        Add("dog", "Fisher", "Cún Giật Cần", "Câu cá trên tàu", Fishing,
            new Clip { Name = "Ngồi câu", Length = 8f, Every = 2, Start = _ => _ => { } },
            new Clip { Name = "Giật cá", Length = FisherShip.CatchLength + 0.8f, Start = r => At(0.2f, r.Catch) });

        Mover("dog", TroopFigure.SnackDog, "Cún Ăn Vặt", "Đỡ đòn, ăn bánh hồi máu", Card("snack"), "Kĩ năng: ăn bánh", 3.3f, far: 0f,
            beat: r => HitSpark.Healed(r.Root.position, r.Root.lossyScale.y));
        Mover("dog", TroopFigure.JellyDog, "Cún Thạch", "Chết thì tách đôi", Card("melee"), "Kĩ năng: đè bẹp", 1.9f, Split(), 0f);
        var pup = Card("melee"); pup.skill.mana = 0f;
        Soldier("dog", TroopFigure.JellyPup, "Cún Thạch Nhỏ", "Chết là hết", pup);

        Mover("dog", TroopFigure.MedicDog, "Bác Sĩ Cục", "Đỡ đòn, tự tiêm rồi to tới hết trận", Card("medic"), "Kĩ năng: tự tiêm, to lên", 2.4f, far: 0f);

        var mortar = Card("mortar");
        var gunnery = Moves(mortar).ToList();
        gunnery.Insert(3, new Clip { Name = "Địch tới gần", Length = 3.4f, Start = r => t => r.Figure.Cowering = t >= 0.3f && t < 2.4f });
        Add("dog", "MortarDog", "Cún Pháo Vồng", "Bắn xa, nổ lan", () => Troop(TroopFigure.MortarDog, mortar), gunnery.ToArray());
        Add("dog", "SwordDog", "Độc Cô Cầu Bại", "Bản nháp · nhanh, đánh đau, máu ít", () => Acted(new SwordDog(), 0.66f),
            Idle(), Walk(2.2f), Act("Đánh", "Cuts", 0.9f, reach: 0.75f, times: 3), Act("Kĩ năng: một bước", "Step", 3.2f, 2.7f, 1.35f, once: true), Hurt(), Death(null));
        Add("dog", "MermaidDog", "Chó Tiên Cá", "Bản nháp · hỗ trợ, đàn cho đồng đội đánh nhanh", () => Acted(new MermaidDog(), ModelScales.Of("MermaidDog")),
            Idle(), Walk(1.2f, "Bơi"), Act("Đánh", "Pluck", 1f, 1.8f, 1.8f, times: 2), Act("Kĩ năng: dạo đàn", "Tune", 2.4f, once: true), Hurt(), Death(null));
        // Down in his barrel in a fight, his head out of it while drawn up; each poisoned dart that lands poisons the dummy,
        // as Poison does a troop: its seconds start over, a bite's bubbles each quarter second.
        var barrel = Card("barrel");
        Clip Barrelled(Clip c, string name, Action<BarrelDog, BlockFigure> first)
        {
            var start = c.Start;
            c.Name = name;
            c.Start = r => { first((BarrelDog)r.Figure.Moves, r.Figure); return start(r); };
            return c;
        }
        Clip Fighting(Clip c, string name) => Barrelled(c, name, (d, _) => d.InFight = true);
        Clip Bared(Clip c, string name) => Barrelled(c, name, (d, _) => { d.InFight = true; d.Break(true); });
        Clip Venomous(Clip c)
        {
            var start = c.Start;
            c.Venom = new List<float>();
            c.Length = 3f * c.Length;   // dart after dart, the poison kept on
            c.Start = r =>
            {
                r.Figure.Venomous = true;
                var drive = start(r);
                Damageable hooked = null;
                float now = 0f, left = 0f, bite = 0f;
                return t =>
                {
                    drive(t);
                    if (_dummy != null && hooked != _dummy)
                    {
                        hooked = _dummy;
                        hooked.Damaged += _ => { if (left <= 0f) c.Venom.Add(now); left = barrel.poisonSeconds; };
                    }
                    float dt = t - now;
                    now = t;
                    if (left <= 0f || hooked == null) return;
                    left -= dt;
                    for (bite += dt; bite >= 0.25f; bite -= 0.25f) PoisonLook.Bubbles(hooked.transform.position, 0.42f);
                    if (left <= 0f) { c.Venom.Add(now); bite = 0f; }
                };
            };
            return c;
        }
        Clip Darts() => Moves(barrel)[2];
        Add("dog", "BarrelDog", "Cún Thùng Gỗ", "Đỡ đòn, thổi phi tiêu", () => Troop(TroopFigure.BarrelDog, barrel),
            Barrelled(Idle(), "Xếp quân", (_, _) => { }), Fighting(Idle(), "Trong trận: đứng"), Fighting(Walk(barrel.speed), "Đi"), Fighting(new Clip
            {
                Length = 2.4f, Once = true,
                Start = r => t => r.Figure.Moving = t < 1f ? Vector3.forward * barrel.speed : Vector3.zero,
            }, "Dừng, thả thùng"),
            Fighting(Darts(), "Đánh"), Fighting(Venomous(Darts()), "Đánh: tẩm độc"), Fighting(Hurt(), "Trúng đòn"),
            Barrelled(new Clip { Length = 3.4f, Once = true, Start = _ => _ => { } }, "Mất 3/4 máu: vỡ thùng", (d, _) => { d.InFight = true; d.Burst(); }),
            Bared(Idle(), "Hết thùng: đứng"), Bared(Walk(barrel.speed), "Hết thùng: đi"),
            Bared(Darts(), "Hết thùng: đánh"), Bared(Venomous(Darts()), "Hết thùng: tẩm độc"),
            Bared(Hurt(), "Hết thùng: trúng đòn"), Bared(Death(barrel), "Chết"));
        // One in the game whose skill is a move of his own: stats, for his pace.
        void Mover(string side, TroopFigure kind, string name, string role, TroopStats stats, string skill, float length, Clip death = null, float far = 0.65f, Action<Rig> beat = null)
        {
            stats.skill.mana = 0f;
            var moves = Moves(stats).ToList();
            moves.Insert(3, new Clip { Name = skill, Length = length, Far = far, Start = r => At(0.15f, () => r.Figure.Cast((_, _) => beat?.Invoke(r))) });
            if (death != null) moves[moves.Count - 1] = death;
            Add(side, kind.ToString(), name, role, () => Troop(kind, stats), moves.ToArray());
        }
        // Planted behind his shield he does nothing else for a while, then takes it up.
        var knight = Stats("\n  - id: ShieldWoodCat"); knight.skill.mana = 0f;
        Clip[] Guarded()
        {
            var moves = Moves(knight).ToList();
            var planted = new Clip { Name = "Kĩ năng: chống khiên", Length = 5f, Far = 0.6f, Once = true };
            planted.Start = r =>
            {
                Bulwark wall = null;
                int blows = 0;
                return t =>
                {
                    if (t >= 0.2f && t < 4f && wall == null) wall = new Bulwark(Vector3.forward * knight.bodyRadius, Vector3.forward, Number(Block("ShieldWoodCat"), "reach") * BattleWorld.Tile, 0.5f, Teams.Enemy);
                    if (wall != null && blows < 3 && t >= 1.4f + blows * 0.8f) wall.Struck(new Vector3(-0.5f + 0.5f * blows++, 0.45f, knight.bodyRadius));
                    if (t >= 4f && r.Figure.Planted) wall.Lower();
                    r.Figure.Planted = t >= 0.2f && t < 4f;
                };
            };
            moves.Insert(3, planted);
            return moves.ToArray();
        }
        Mover("dog", TroopFigure.ChefDog, "Cún Đầu Bếp", "Sát thủ, mạnh đánh thường", Card("chef"), "Kĩ năng: chặt liên hoàn", 2.4f);
        Mover("dog", TroopFigure.DaggerDog, "Cún Dao Găm", "Sát thủ, mạnh đánh thường", Card("chef"), "Kĩ năng: đâm liên hoàn", 2.4f);
        Add("dog", "MagicDog", "Cún Ảo Thuật", "Bản nháp · sát thủ, mạnh kĩ năng", () => Acted(new MagicDog(), 0.6f),
            Idle(), Walk(1.8f), Act("Đánh", "Throw", 1.1f, 1.8f, 1.8f, times: 2), Act("Kĩ năng: ra sau lưng", "Smoke", 2.6f, 2.4f, 1.8f, once: true), Hurt(), Death(null));
        Add("dog", "SmokeDog", "Cún Bóng Khói", "Bản nháp · sát thủ, mạnh kĩ năng", () => Acted(new SmokeDog(), 0.6f),
            Idle(), Walk(1.8f), Act("Đánh", "Throw", 1.1f, 1.8f, 1.8f, times: 2), Act("Kĩ năng: ra sau lưng", "Smoke", 2.6f, 2.4f, 1.8f, once: true), Hurt(), Death(null));
        Mover("dog", TroopFigure.ReaperDog, "Cún Thợ Gặt", "Đánh lan", Card("reaper"), "Kĩ năng: xoáy", 2.8f);
        // The one with nothing to lose: at a quarter of his health, and brought down for the first time.
        var desperate = Card("desperate");
        Clip[] LastStand()
        {
            var moves = Moves(desperate).ToList();
            Clip Wounded(string of, string name)
            {
                var clip = Moves(desperate).First(c => c.Name == of);
                var start = clip.Start;
                clip.Name = name;
                clip.Start = r => { r.Figure.Desperate = true; r.Figure.SwingRate = 1f + desperate.frenzy * 0.75f; return start(r); };
                return clip;
            }
            moves.InsertRange(3, new[]
            {
                Wounded("Đứng yên", "Máu ít"), Wounded("Đánh", "Máu ít: đánh nhanh"),
                new Clip { Name = "Gục rồi gượng dậy", Length = 2.8f, Start = r => t => r.Figure.Downed = t >= 0.3f && t < 2.3f },
            });
            return moves.ToArray();
        }
        Add("dog", "PegDog", "Lão Chân Gỗ", "Sát thủ, liều chết", () => Troop(TroopFigure.PegDog, desperate), LastStand());

        Soldier("cat", TroopFigure.RecklessCat, "Mèo Liều", "Lính đảo đầu", Read(Block("RecklessCat")));
        var stick = Read(Block("StickCat"));
        var stickMoves = Moves(stick).ToList();
        stickMoves.Insert(3, new Clip
        {
            Name = "Kĩ năng: mài vuốt, vụt văng", Length = 3.3f, Once = true, Far = 2.05f,
            Start = r =>
            {
                StickCatSkill skill = null;
                return t =>
                {
                    if (skill != null || t < 0.1f) return;
                    (skill = new StickCatSkill()).Build(r.Figure);
                    skill.Play("Homer");
                };
            },
        });
        Add("cat", "StickCat", "Mèo Gậy", "Cận chiến", () => Troop(TroopFigure.StickCat, stick), stickMoves.ToArray());
        Add("cat", "SiameseCat", "Mèo Xiêm Phóng Xương Cá", "Ném xa · đã vào game", () => Acted(new SiameseCat(), 0.56f),
            Idle(), Walk(1f), Act("Đánh", "Throw", 1.1f, 1.7f, 1.7f, times: 2),
            Act("Kĩ năng: phóng xuyên hàng", "Pierce", 2.4f, 2.7f, once: true, prepare: a => ((SiameseCat)a).Line()), Hurt(), Death(null));
        Add("cat", "SumoCat", "Mèo Sumo", "Bản nháp · thay Mèo Mập", () => Acted(new SumoCat(), 0.76f),
            Idle(), Walk(1f), Act("Đánh", "Stomp", 1.5f, reach: 0.75f, times: 2), Hurt(), Death(null));
        Soldier("cat", TroopFigure.FatCat, "Mèo Mập", "Hộ pháp", guardian);
        Soldier("cat", TroopFigure.WizardCat, "Mèo Phù Thủy", "Phép", wizard);
        Soldier("cat", TroopFigure.FlyingWizardCat, "Mèo Phù Thủy Cưỡi Chổi", "Phép, bay", witch);
        Add("cat", "BalloonCat", "Mèo Bóng Bay", "Bản nháp · thay Mèo Bay", () => Acted(new BalloonCat(), BalloonCat.Tallness, BalloonCat.High),
            Idle(), Walk(1f, "Bay"), Act("Đánh", "Throw", 1.2f, 1.7f, 1.7f, times: 2), Hurt(), Act("Chết", "Die", 2f, 1.2f, once: true));
        Soldier("cat", TroopFigure.FlyingCat, "Mèo Bay", "Ném xa, bay", flyer);
        var bang = Death(bomber);
        var go = bang.Start;
        bang.Start = r => { var fall = go(r); return t => { if (t >= 0.3f && t - Dt < 0.3f) ((FuseCat)r.Actor).Light(); fall(t); ((FuseCat)r.Actor).Burn(); }; };
        Add("cat", "FuseCat", "Mèo Đầu Bom Mới", "Bản nháp · thay Mèo Đầu Bom", () => Acted(new FuseCat(), 0.6f),
            Idle(), Walk(1.2f, "Chạy"), Act("Đánh", "Slap", 1f, reach: 0.6f, times: 2), Hurt(), bang);
        var loaded = Idle(); loaded.Name = "Đầy mana: móc nằm trong nòng"; loaded.Start = r => At(Dt * 1.5f, () => ((WhaleCat)r.Actor).Ready = true);
        Add("cat", "WhaleCat", "Mèo Săn Cá Voi", "Bản nháp · móc địch gần nhất kéo về", () => Acted(new WhaleCat(), ModelScales.Of("WhaleCat")),
            Idle(), Walk(1f), Act("Đánh: phang báng súng", "Butt", 1.4f, reach: 0.65f, times: 2), loaded,
            Act("Kĩ năng: bắn móc, kéo về", "Harpoon", 2.6f, 2.4f, once: true, prepare: a => ((WhaleCat)a).Line()), Hurt(), Death(null));
        Soldier("cat", TroopFigure.BombCat, "Mèo Đầu Bom", "Chết thì nổ", bomber);
        Soldier("cat", TroopFigure.CrossbowCat, "Mèo Nỏ", "Bắn xa", Stats("\n  - id: CrossbowCat"));

        Add("cat", "ShieldWoodCat", "Mèo Khiên Gỗ", "Đỡ đòn", () => Troop(TroopFigure.ShieldWoodCat, knight), Guarded());
        Add("cat", "ShieldSteelCat", "Mèo Khiên Thép", "Chưa vào màn nào", () => Troop(TroopFigure.ShieldSteelCat, knight), Guarded());
        // Struck while his mana is full, he is gone from there to whoever threw, and fights him; the straw one stays.
        var black = Stats("\n  - id: BlackCat"); black.skill.mana = 0f;
        Action<float> Slips(Rig r)
        {
            const float Aims = 0.7f, Winds = 0.35f, Shoots = 0.2f;
            Vector3 there = new Vector3(1.35f, 0f, 1.9f), way = there.normalized, near = there - way * 0.55f;
            var spot = new GameObject("Thrower").transform;
            spot.position = there;
            spot.rotation = Quaternion.LookRotation(-way);
            var thrower = BlockFigure.Create(TroopFigure.ThrowingDog, spot, ModelScales.Of(TroopFigure.ThrowingDog));
            float slipped = -1f, next = 0.45f;
            bool wound = false;
            r.Self.Damaged += _ =>
            {
                if (slipped >= 0f) return;
                slipped = 0f;
                r.Figure.Primed = false;
                var left = new GameObject("Straw").transform;
                BlockFigure.Create(TroopFigure.StrawDoll, left, ModelScales.Of(TroopFigure.StrawDoll));
                BossFx.Puff(Vector3.up * 0.25f, 0.24f, 18);
                r.Mover.transform.rotation = Quaternion.LookRotation(way);
                r.Figure.Cast(null);
            };
            Action<float> winds = At(Aims, () => thrower.WindUp(-way, Winds)), throws = At(Aims + Winds, () => { thrower.Strike(-way); thrower.Throw(r.Self, 7f, 1f, thrower); });
            return t =>
            {
                if (slipped < 0f) r.Figure.Primed = true;
                winds(t);
                throws(t);
                if (slipped < 0f) return;
                slipped += Dt;
                r.Mover.transform.position = Vector3.Lerp(Vector3.zero, near, slipped / Shoots);
                if (!wound && slipped >= next) { wound = true; r.Figure.WindUp(way, black.timing.windup); }
                if (!wound || slipped < next + black.timing.windup) return;
                (wound, next) = (false, next + 1f / black.attackSpeed);
                r.Figure.Strike(way);
                thrower.Flash();
            };
        }
        var shadow = Moves(black).ToList();
        shadow.Insert(3, new Clip { Name = "Đầy mana: sẵn sàng né", Length = 8f, Every = 2, Start = r => At(Dt * 1.5f, () => r.Figure.Primed = true) });
        shadow.Insert(4, new Clip { Name = "Kĩ năng: để lại hình nộm, nhảy tới", Length = 4.9f, Far = 1.9f, Once = true, Start = Slips });
        Add("cat", "BlackCat", "Mèo Áo Đen", "Sát thủ", () => Troop(TroopFigure.BlackCat, black), shadow.ToArray());

        // The first chapter's: he sits on the hall's throne, comes down from it, and fights among the troops.
        var lord = Stats("\n  - id: MunCat");
        const float HallSize = 1.146f;   // CatFort.Scale where he sits
        Action<float> Seated(Rig r, bool leaves)
        {
            var moves = (MunCat)r.Figure.Moves;
            moves.Sit();
            return t =>
            {
                const float Sits = 0.3f;
                float since = leaves ? Mathf.Max(0f, t - Sits) : 0f;
                if (since > 0f && since <= Dt * 1.5f) moves.Rise();
                var (high, ahead) = moves.Down(since, HallSize);
                r.Figure.transform.localPosition = new Vector3(0f, high, ahead);
                r.Mover.Velocity = since > 0f && !r.Figure.InBlow ? Vector3.forward * moves.Pace : Vector3.zero;
            };
        }
        (lord.skill.mana, lord.gale, lord.galeThrough) = (0f, Number(Block("MunCat"), "gale"), true);
        var chief = Moves(lord).ToList();
        chief.Insert(1, new Clip { Name = "Ngồi ngai", Length = 8f, Every = 2, Hall = true, Start = r => Seated(r, false) });
        chief.Insert(2, new Clip { Name = "Rời ngai, xuống trận", Length = 6f, Once = true, Hall = true, Start = r => Seated(r, true) });
        var chop = chief[4].Start;
        (chief[4].Name, chief[4].Start) = ("Đánh: bổ móc, gió chém 3 ô", r =>
        {
            CombatWorld.Instance.Bodies.Remove(_dummy);   // the dogs are there to be hit
            var row = Dogs(false, (0, 1), (0, 2), (0, 3));
            var drive = chop(r);
            return t => { drive(t); foreach (var dog in row) dog.Tick(); };
        });
        chief.Insert(5, new Clip
        {
            Name = "Kĩ năng: quét bán nguyệt 3 ô", Length = 2.6f, Far = 1.8f, Once = true,
            Start = r =>
            {
                var dogs = Dogs(true, (-1, 1), (0, 1), (1, 1), (-1, 2), (0, 2), (2, 0), (0, 3), (3, 0));
                var cast = At(0.15f, () => r.Figure.Cast((beat, beats) =>
                {
                    foreach (var dog in dogs) if (dog.Turn <= -90f + 180f * (beat + 1) / beats) dog.Hit();
                }));
                return t => { cast(t); foreach (var dog in dogs) dog.Tick(); };
            },
        });
        chief[^1].Name = "Hết máu: gục xuống";
        Add("boss", "MunCat", "Lãnh Chúa Mun", "Trùm chapter 1", () => Troop(TroopFigure.MunCat, lord), chief.ToArray());
        Add("boss", "PersianCat", "Mèo Ba Tư", "Boss ngồi thảm bay", Persian,
            new Clip { Name = "Ngồi thảm", Length = 8f, Every = 2, Start = _ => _ => { } },
            new Clip { Name = "Ném búi lông", Length = 4f, Far = 3f, Target = Vector3.forward * 3f, Start = _ => _ => { } },
            new Clip { Name = "Thổi gió", Length = 2f, Far = 2.4f, Start = r => At(0.2f, r.Gust) }, Hurt());
        foreach (var (kind, name) in new[] { (TroopFigure.MonkCat, "Mèo Đại Sư"),
                     (TroopFigure.ZitherCat, "Mèo Cầm Ma"), (TroopFigure.NinjaCat, "Mèo Ninja"),
                     (TroopFigure.SamuraiCat, "Mèo Samurai") })
        {
            Scene.Clear(1);
            var skills = Still(kind, 1f).Root.GetComponent<IBossSkills>().Skills.Select(s => s.Name).ToArray();
            var clips = new List<Clip> { Idle() };
            if (kind != TroopFigure.ZitherCat) clips.Add(Walk(1f));
            for (int i = 0; i < skills.Length; i++)
            {
                int n = i;
                BossMoves boss = null;
                float over = -1f;
                clips.Add(new Clip
                {
                    Name = skills[i], Length = 8f, Far = 3f,
                    Start = r => { boss = r.Root.GetComponent<BossMoves>(); over = -1f; return At(0.2f, boss.Skills[n].Play); },
                    // Over once the move has let go and its effects are gone (what he drank keeps him swaying a while).
                    Done = () =>
                    {
                        if (Time.time < 0.3f || boss.Busy || Scene.Roots.Any(t => t.name.StartsWith("Fx") || t.name == "BlastMark")) return false;
                        if (over < 0f) over = Time.time;
                        return Time.time > over + (skills[n] == "Uống Rượu" ? 4f : 0.4f);
                    },
                });
            }
            clips.Add(Hurt());
            clips.Add(Death(null));
            Add("boss", kind.ToString(), name, "Boss", () => Still(kind, 1f), clips.ToArray());
        }
        // Those that fight for either side: the last clip shows the cats' colour.
        void Wild(string id, string name, string role, float height, Func<Beast> make, params Clip[] moves)
        {
            var idle = Idle(); idle.Name = "Khăn phe mèo"; idle.Start = r => At(Dt * 1.5f, ((Beast)r.Actor).ForCats);   // a colour is only noted when it changes
            Add("wild", id, name, "Bản nháp · " + role, () => Acted(make(), height), moves.Append(idle).ToArray());
        }
        Wild("Mole", "Chuột Chũi", "chui đất, trồi lên hàng sau", 0.52f, () => new Mole(), Idle(), Walk(1.1f), Act("Đánh", "Claw", 1.2f, reach: 0.6f, times: 2),
            Act("Kĩ năng: chui đất", "Dig", 3.4f, 2.4f, Mole.Travel + 0.55f, once: true), Hurt(), Death(null));
        Wild("Hive", "Tổ Ong", "đứng yên, thả ong", 0.72f, () => new Hive(), Idle(), Act("Thả ong", "Release", 4.5f, 1.6f, 1.6f), Hurt(), Act("Vỡ tổ", "Break", 3f, once: true));
        Wild("Bee", "Ong", "ong của tổ", 0.26f, () => new Bee(), Idle(), Walk(1.8f, "Bay"), Act("Chích", "Sting", 1f, reach: 0.55f, times: 3), Hurt(), Death(null));
        Wild("Turtle", "Rùa", "đi rất chậm, đỡ đòn", 0.68f, () => new Turtle(), Idle(), Walk(0.45f), Act("Đánh", "Bite", 1.6f, reach: 0.9f, times: 2),
            Act("Kĩ năng: rụt vào mai", "Tuck", 3.9f), Hurt(), LieDown());
        Wild("Rhino", "Tê Giác", "húc thẳng một đường", 0.82f, () => new Rhino { Places = 2 }, Idle(), Walk(1f), Act("Đánh", "Gore", 1.4f, reach: 1.1f, times: 2),
            Act("Đầu trận: lao húc", "Charge", 3.4f, Rhino.Dash, 1.9f, once: true), Hurt(), LieDown());
        Wild("Frog", "Ếch", "phóng lưỡi to, nuốt địch ít máu", 0.52f, () => new Frog(), Idle(), Walk(1.2f), Act("Đánh", "Lick", 1.3f, reach: 1.25f, times: 2),
            Act("Kĩ năng: phóng lưỡi to", "Lash", 1.3f, 2.2f, once: true, prepare: a => ((Frog)a).Bait(0.9f)),
            Act("Kĩ năng: nuốt địch ít máu, hồi máu", "Gulp", 1.6f, 2.2f, once: true, prepare: a => ((Frog)a).Bait(0.15f)), Hurt(), LieDown());
        Wild("Hedgehog", "Nhím", "đánh gần bị gai đâm lại", 0.6f, () => new Hedgehog(), Idle(), Walk(1f), Act("Đánh", "Ram", 1.2f, reach: 0.7f, times: 2),
            Act("Bị đánh gần: gai đâm", "Prick", 1.5f, reach: 0.65f), Act("Kĩ năng: bắn gai", "Shoot", 2.5f, 1.2f, 1.2f), Hurt(), LieDown());
        Wild("Skunk", "Chồn Hôi", "xả khói thối làm địch chậm", 0.66f, () => new Skunk(), Idle(), Walk(1.2f), Act("Đánh", "Slap", 1.2f, reach: 0.65f, times: 2),
            Act("Kĩ năng: xả khói", "Reek", 4.4f, 1.4f, 1.3f), Hurt(), LieDown());
        Wild("Beaver", "Hải Ly", "ném rìu xuyên đường, phải đi nhặt lại", Beaver.Height, () => new Beaver(), Idle(), Walk(1.2f),
            Act("Đánh: ném rìu rồi đi nhặt", "Throw", 4.2f, Beaver.Far, once: true, prepare: a => ((Beaver)a).Range(Beaver.Far)),
            Act("Gần mép: rìu dừng ở mép", "Rim", 2.8f, 2.4f, once: true, prepare: a => ((Beaver)a).Range(2f)), Hurt(), Death(null));
        Wild("Chameleon", "Tắc Kè Hoa", "tàng hình cho địch mất dấu, rồi quất lưỡi", 0.6f, () => new Chameleon(), Idle(), Walk(0.9f), Act("Đánh", "Shot", 1.5f, reach: 1.6f, far: 1.5f, times: 2),
            Act("Kĩ năng: tàng hình rồi đánh mạnh", "Vanish", 3.8f, 1.5f, once: true, prepare: a => ((Chameleon)a).Bait()), Hurt(), LieDown());

        void Navigator(string id, string name, string role, Action<BlockFigure> build) =>
            Add("navigator", id, name, role, () => Still(at => BlockFigure.Create(build, at, 1f, "Draft"), 1f), Idle());
        Add("navigator", "AnnouncerDog", "Cô Áo Mưa", "Đang dùng · cầm ngược ống nhòm", () => Still(TroopFigure.AnnouncerDog, 1f), Idle());
        Navigator("AnnouncerDogFree", "Cô Áo Mưa, tay rảnh", "Trong cảnh · ống nhòm đeo cổ", f => NavigatorDog.Build(f, holding: false));
        Add("navigator", "SleeperDog", "Cô Ngủ Gật", "Bịt mắt vẽ mắt mở", () => Still(TroopFigure.SleeperDog, 1f), Idle());
        Add("navigator", "LadyDog", "Tiểu Thư Xù", "Ô che hết trời", () => Still(TroopFigure.LadyDog, 1f), Idle());
        Navigator("Navigator2", "Cụ Râu Bạc", "Lông mày che mắt", Drafts.OldHand);
        Navigator("Navigator3", "Nhóc Loa To", "Nồi làm mũ, loa to hơn người", Drafts.Hailer);
        Navigator("Navigator4", "Thầy Gió", "Đội máy đo gió", Drafts.Prophet);
        Navigator("Navigator5", "Lão Chột", "Ngắm bằng mắt bịt", Drafts.Rover);
        Add("herald", "HeraldDog", "Quan Truyền Lệnh", "Mang chiếu chỉ của đức vua",
            () => Still(TroopFigure.HeraldDog, 1f), Idle(), Walk(2f, "Chạy"));
        if (args.Length == 2) File.WriteAllText(Path.Combine(args[1], "index.js"), "window.TROOPS=[\n" + string.Join(",\n", index) + "\n];\n");
    }

    // ---------- the cards' numbers ----------
    static string Block(string id)
    {
        int at = _config.IndexOf($"\n  - id: {id}\n", StringComparison.Ordinal);
        int end = Regex.Match(_config.Substring(at + 5), @"\n  (- id:|\w)").Index;   // the next one, or what follows the last
        return end > 0 ? _config.Substring(at, end + 5) : _config.Substring(at);
    }

    static float Number(string text, string key)
    {
        var m = Regex.Match(text, $@"\n\s*{key}: (-?[\d.]+)");
        if (!m.Success) throw new Exception("no " + key);
        return float.Parse(m.Groups[1].Value);
    }

    static TroopStats Card(string id) => Read(Block(id).Substring(Block(id).IndexOf("\n    troop:", StringComparison.Ordinal)));
    static TroopStats Stats(string heading) => Read(_config.Substring(_config.IndexOf(heading, StringComparison.Ordinal)));

    static TroopStats Read(string text)
    {
        // A card with no splash or blast of its own writes none: only its own lines count.
        int end = Regex.Match(text, @"\n    (camp|perks):").Index;
        string own = end > 0 ? text.Substring(0, end) : text;
        float Maybe(string key) => Regex.IsMatch(own, $@"\n\s*{key}: ") ? Number(own, key) : 0f;
        string timing = own.Substring(own.IndexOf("timing:", StringComparison.Ordinal));   // a skill has a windup too, written before it
        return new TroopStats
        {
            attackSpeed = Number(own, "attackSpeed"), range = Number(own, "range"), speed = Number(own, "speed"),
            bodyRadius = Number(own, "bodyRadius"), splash = Maybe("splash"), deathBlast = Maybe("deathBlast"),
            deathBlastRadius = Maybe("deathBlastRadius"), hitsAir = Maybe("hitsAir") > 0f, frenzy = Maybe("frenzy"),
            timing = new AttackTiming { windup = Number(timing, "windup"), projectileSpeed = Number(own, "projectileSpeed") },
            skill = Skill(own),
        };
    }

    static TroopSkill Skill(string own)
    {
        int at = own.IndexOf("\n    troopSkill:", StringComparison.Ordinal);
        if (at < 0) return new TroopSkill();
        string text = own.Substring(at);
        // A kind that strikes no blow of its own may write neither: those stay as the class has them.
        var skill = new TroopSkill { mana = Number(text, "mana"), kind = Regex.IsMatch(text, @"\n\s*kind: ") ? (SkillKind)(int)Number(text, "kind") : SkillKind.HeavyBlow };
        if (Regex.IsMatch(text, @"\n\s*reach: ")) skill.reach = Number(text, "reach");
        if (Regex.IsMatch(text, @"\n\s*damage: ")) skill.damage = Number(text, "damage");
        if (Regex.IsMatch(text, @"\n\s*windup: ")) skill.windup = Number(text, "windup");
        return skill;
    }

    // ---------- the troops ----------
    // A dog of the other side to show a blow on: thrown out onto its back by it, or only pushed a step.
    sealed class Struck
    {
        public float Turn;   // which way it is from whoever strikes, degrees
        public BlockFigure Figure;
        public Vector3 At;
        public bool Thrown;
        float _hit = -1f;

        public void Hit()
        {
            if (_hit >= 0f && (Thrown || Time.time - _hit < 0.6f)) return;
            _hit = Time.time;
            Figure.Flash();
            BossFx.Burst(At + Vector3.up * 0.3f, 8, 0.05f, new Color(0.96f, 0.97f, 1f), 1.8f, 0.3f, 4f);
        }

        public void Tick()
        {
            float age = _hit < 0f ? -1f : Time.time - _hit;
            if (age < 0f) return;
            var spot = Figure.transform.parent;
            var away = Quaternion.Euler(0f, Turn, 0f);
            float t = Mathf.Clamp01(age / 0.35f), lies = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - 0.95f) / 0.3f));
            float back = Mathf.Clamp01(age / 0.08f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - 0.2f) / 0.4f)));
            spot.position = At + (Thrown ? away * new Vector3(0f, 0f, 0.4f * t) + Vector3.up * (0.8f * t * (1f - t) + 0.07f * t * lies) : away * new Vector3(0f, 0f, 0.1f * back));
            spot.rotation = away * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(Thrown ? -90f * t * lies : -16f * back, 0f, 0f);
        }
    }

    // On the squares so far to the side and ahead of who strikes.
    static Struck[] Dogs(bool thrown, params (int side, int ahead)[] squares) => squares.Select(s =>
    {
        var at = new Vector3(s.side, 0f, s.ahead) * BattleField.Side;
        var spot = new GameObject("Dog").transform;
        var body = spot.gameObject.AddComponent<Damageable>();
        float turn = Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg;
        spot.position = at;
        spot.rotation = Quaternion.Euler(0f, turn + 180f, 0f);
        var dog = new Struck { At = at, Turn = turn, Thrown = thrown, Figure = BlockFigure.Create(TroopFigure.BoneDog, spot, ModelScales.Of(TroopFigure.BoneDog)) };
        body.SetHitRadius(0.1f);
        body.Damaged += _ => dog.Hit();
        CombatWorld.Instance.Bodies.Add(body);
        return dog;
    }).ToArray();

    static BattleWorld World = new BattleWorld();
    static Damageable _dummy;

    static readonly TroopStats Archer = new TroopStats
        { bodyRadius = 0.55f * 0.72f / 3.2f, range = 1f, attackSpeed = 0.74f, timing = new AttackTiming { windup = 0.45f, projectileSpeed = 12f } };

    static Rig Troop(TroopFigure kind, TroopStats stats)
    {
        stats ??= Archer;
        var troop = new GameObject("Troop").AddComponent<Troop>();
        troop.Stats = stats;
        var self = troop.gameObject.AddComponent<Damageable>();
        self.SetHitRadius(stats.bodyRadius);
        var figure = BlockFigure.Create(kind, troop, ModelScales.Of(kind.ToString(), stats.bodyRadius * 3.2f));
        figure.SlamArea = BattleField.Slam;
        if (stats.flying) figure.transform.localPosition = Vector3.up * global::Troop.FlyHeight;
        self.Damaged += _ => figure.Flash();
        HitSpark.Watch(self, stats.bodyRadius * 1.6f + (stats.flying ? global::Troop.FlyHeight : 0f));
        return new Rig { Root = figure.transform, Figure = figure, Self = self, Mover = troop };
    }

    // A troop that is only an idea yet: its own builder, on a stand-in's numbers.
    static Rig Draft(Action<BlockFigure> build, TroopStats stats, float height, float lift = 0f)
    {
        var troop = new GameObject("Troop").AddComponent<Troop>();
        troop.Stats = stats;
        var self = troop.gameObject.AddComponent<Damageable>();
        self.SetHitRadius(stats.bodyRadius);
        var figure = BlockFigure.Create(build, troop.transform, height, "Draft");
        figure.transform.localPosition = Vector3.up * lift;
        self.Damaged += _ => figure.Flash();
        HitSpark.Watch(self, height * 0.5f + lift);
        return new Rig { Root = figure.transform, Figure = figure, Self = self, Mover = troop };
    }

    static Rig Acted(Actor actor, float height, float lift = 0f)
    {
        var stats = Card("melee");
        stats.bodyRadius = height / 3.2f;
        var rig = Draft(actor.Build, stats, height, lift);
        rig.Actor = actor;
        actor.Self = rig.Self;
        return rig;
    }

    // A draft's own move, played times over; reach: where the one it strikes stands.
    static Clip Act(string name, string move, float length, float far = 0f, float reach = 0f, int times = 1, bool once = false,
                    Func<Actor, Action<float>> start = null, Action<Actor> prepare = null) => new Clip
    {
        Name = name, Length = length * times, Far = far, Once = once,
        Target = reach > 0f || far > 0f && start != null ? Vector3.forward * (reach > 0f ? reach : far) : (Vector3?)null,
        Start = r =>
        {
            var actor = r.Actor;
            if (_dummy != null)
            {
                actor.Foe = _dummy;
                actor.Target = _dummy.transform.position;
                actor.Strike = () => _dummy.TakeDamage(1f, r.Mover);
            }
            prepare?.Invoke(actor);
            if (start != null) return start(actor);
            int played = 0;
            return t => { if (played < times && t >= played * length) { played++; actor.Play(move); } };
        },
    };

    static Rig Still(TroopFigure kind, float height) => Still(at => BlockFigure.Create(kind, at, height), height);

    static Rig Still(Func<Transform, BlockFigure> create, float height)
    {
        var at = new GameObject("Spot");
        var self = at.AddComponent<Damageable>();
        self.SetHitRadius(height * 0.25f);
        var figure = create(at.transform);
        self.Damaged += _ => figure.Flash();
        HitSpark.Watch(self, height * 0.5f);
        return new Rig { Root = figure.transform, Figure = figure, Self = self };
    }

    static BattleStructure Structure(float radius)
    {
        var s = new GameObject("Structure").AddComponent<BattleStructure>();
        s.Health = s.gameObject.AddComponent<Damageable>();
        s.Health.SetHitRadius(radius);
        return s;
    }

    static Rig Persian()
    {
        var def = new BossDef();
        var s = Structure(def.body.radius);
        s.Health.Team = Teams.Player;   // whose foe the dummy is
        World.Playing = true;
        var boss = BossCat.Build(s, World, def, new TroopStats(), Vector3.forward);
        HitSpark.Watch(s.Health, 0.7f);
        return new Rig
        {
            Root = s.transform, Figure = s.GetComponentInChildren<BlockFigure>(), Self = s.Health,
            Gust = () =>
            {
                var ahead = new GameObject("Ahead").AddComponent<Damageable>();
                ahead.transform.position = Vector3.forward * 3f;
                boss.StartCoroutine((IEnumerator)typeof(BossCat).GetMethod("Gust", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(boss, new object[] { ahead }));
            },
        };
    }

    static Rig Fishing()
    {
        var at = new GameObject("Deck").transform;
        var ship = FisherShip.Create(at);
        return new Rig { Root = at, Figure = ship.Figure, Catch = ship.Catch };
    }

    // ---------- their moves ----------
    static Action<float> At(float when, Action what)
    {
        bool done = false;
        return t => { if (!done && t >= when) { done = true; what(); } };
    }

    static Clip Idle() => new Clip { Name = "Đứng yên", Length = 8f, Every = 2, Start = _ => _ => { } };

    static Clip Walk(float speed, string name = "Đi") => new Clip
    {
        Name = name, Length = 4f, Every = speed > 2f ? 1 : 2, Speed = speed,   // quick feet need every frame
        Start = r =>
        {
            if (r.Mover != null) r.Mover.Velocity = Vector3.forward * speed;
            r.Figure.Moving = Vector3.forward * speed;
            return _ => { };
        },
    };

    static Clip Hurt() => new Clip
    {
        Name = "Trúng đòn", Length = 1.2f,
        Start = r => At(0.2f, () => r.Self.TakeDamage(1f, Striker())),
    };

    static Component Striker()
    {
        var t = new GameObject("Striker").transform;
        t.position = Vector3.forward * 2f;
        return t;
    }

    static Clip Death(TroopStats stats)
    {
        bool blast = stats != null && stats.deathBlast > 0f;
        return new Clip
        {
            Name = blast ? "Chết rồi nổ" : "Chết", Length = blast ? 2.6f : 2f, Once = true, Far = blast ? 1f : 0f,
            Start = r => At(0.3f, () =>
            {
                if (blast) r.Figure.Detonate(DeathBlast.FuseTime, at =>
                    DeathBlast.Go(at, stats.deathBlast, stats.damageKind, stats.hitsAir, stats.deathBlastRadius * BattleWorld.Tile, Teams.Player));
                else r.Figure.Fall();
                r.Figure.transform.SetParent(null);   // a draft follows no unit: it does not let go of the troop by itself
                // The troop goes with its last breath; its body stays behind and plays the fall (Troop.Spawn).
                if (r.Mover != null) UnityEngine.Object.Destroy(r.Mover.gameObject);
            }),
        };
    }

    // The big jelly's end: it bursts, and two small ones spring out to either side (BattleWorld's brood, Troop.SpringFrom).
    static Clip Split()
    {
        const float dies = 0.3f, fuse = 0.28f, fly = 0.42f, apart = 0.36f;
        return new Clip
        {
            Name = "Chết, tách đôi", Length = 2.4f, Once = true,
            Start = r =>
            {
                var small = new BlockFigure[2];
                bool landed = false;
                var die = At(dies, () =>
                {
                    r.Figure.Detonate(fuse, at =>
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            small[i] = BlockFigure.Create(TroopFigure.JellyPup, new GameObject("Spot").transform, ModelScales.Of("JellyPup", 0.44f));
                            small[i].Jolt(6f);
                        }
                    });
                    if (r.Mover != null) UnityEngine.Object.Destroy(r.Mover.gameObject);
                });
                return t =>
                {
                    die(t);
                    if (small[0] == null) return;
                    float k = Mathf.Clamp01((t - dies - fuse) / fly);
                    for (int i = 0; i < 2; i++)
                    {
                        small[i].transform.parent.position = new Vector3((i * 2 - 1) * Mathf.Lerp(0.14f, apart, k), 1.6f * k * (1f - k), 0f);
                        if (k >= 1f && !landed) small[i].Jolt(-9f);
                    }
                    landed |= k >= 1f;
                };
            },
        };
    }

    // One on four legs sinks where it stands instead of toppling.
    static Clip LieDown()
    {
        var clip = Act("Chết", "Die", 2f, once: true);
        var start = clip.Start;
        clip.Start = r => { var go = start(r); return t => { if (t >= 0.2f) go(t); }; };
        return clip;
    }

    static Clip[] Moves(TroopStats given)
    {
        var stats = given ?? Archer;
        bool shoots = stats.timing.projectileSpeed > 0f;
        float reach = shoots && stats.splash > 0f ? stats.range * BattleWorld.Tile : shoots ? 1.7f : stats.range * BattleWorld.Tile + stats.bodyRadius + 0.2f;
        var clips = new List<Clip> { Idle() };
        if (stats.flying) clips.Add(Walk(stats.speed, "Bay"));
        else if (given != null) clips.Add(Walk(stats.speed));
        clips.Add(new Clip
        {
            Name = "Đánh", Length = 2f / stats.attackSpeed, Far = shoots ? reach : 0f, Target = Vector3.forward * reach,
            Start = r => Attack(r, stats),
        });
        if (stats.skill.mana > 0f)
            clips.Add(new Clip
            {
                Name = stats.skill.kind == SkillKind.Rift ? "Kĩ năng: bổ mỏ neo rẽ đất 3 ô" : "Kĩ năng", Length = stats.skill.windup + 2f,
                Far = stats.skill.kind == SkillKind.Rift ? stats.skill.reach * BattleWorld.Tile : 0f, Target = Vector3.forward * reach,
                Start = r => Primed(r, stats),
            });
        clips.Add(Hurt());
        if (given != null) clips.Add(Death(stats));
        return clips.ToArray();
    }

    // Full of mana for a moment, then its skill's blow.
    static Action<float> Primed(Rig r, TroopStats stats)
    {
        var blow = Attack(r, stats, skill: true, landed: () => r.Figure.Primed = false);
        r.Figure.Primed = stats.skill.kind == SkillKind.HeavyBlow;
        return t => { if (t >= 1f) blow(t); };
    }

    // The troop's own attack beats (AttackRunner), wired as Troop.Spawn and ArcherHut wire them.
    static Action<float> Attack(Rig r, TroopStats stats, bool skill = false, Action landed = null)
    {
        var f = r.Figure;
        float speed = stats.timing.projectileSpeed;
        Action<IDamageable> fire = null;
        if (speed > 0f && stats.gale > 0f)   // as Troop.Blow
            fire = _ => Gale.Launch(r.Mover.transform.position, f.transform.forward, stats.gale * BattleWorld.Tile, stats.galeThrough, 1f, Teams.Player, r.Mover, f.Gale, air: false);
        else if (speed > 0f && f.Fires) fire = t => f.Fire(t, speed, 1f, r.Mover);
        else if (speed > 0f && stats.splash > 0f)   // as Troop.Lob
            fire = t => BattleShell.Launch(f.Muzzle.position, t.Position, Mathf.Max(0.5f, stats.range * BattleWorld.Tile / speed), 1f,
                stats.splash * BattleWorld.Tile, Teams.Player, new Color(0.1f, 0.1f, 0.12f), r.Mover, shown: DeathBlast.Show);
        else if (stats.splash > 0f) fire = t => r.Mover.StartCoroutine(Smash(r, t, stats.splash * BattleWorld.Tile));
        var runner = new AttackRunner(stats.timing, 1f, stats.attackSpeed, Color.white, r.Mover, r.Mover.transform,
            () => f.transform.position, f, fire) { Speed = f.SwingRate };
        if (skill)   // its mana is full: the next blow is the heavy one (Troop.HeavyBlow)
            runner.Empower(stats.skill.windup, t =>
            {
                landed?.Invoke();
                if (stats.skill.kind == SkillKind.Rift)   // as Troop.Rift
                {
                    Gale.Launch(r.Mover.transform.position, f.transform.forward, stats.skill.reach * BattleWorld.Tile, true, 1f, Teams.Player, r.Mover, f.Gale, air: false);
                    return true;
                }
                t.TakeDamage(1f, r.Mover);
                HitSpark.Heavy(t.Position + Vector3.up * (stats.bodyRadius * 1.6f));
                return true;
            });
        return _ => runner.Tick(_dummy, true, Dt);
    }

    static IEnumerator Smash(Rig r, IDamageable target, float radius)
    {
        while (r.Figure.InBlow && !r.Figure.Landed) yield return null;
        target.TakeDamage(1f, r.Mover);
        BlastMark.Show(r.Figure.BlowPoint + Vector3.forward * 0.15f, radius, new Color(0.75f, 0.65f, 0.5f));
    }

    // ---------- the recording ----------
    static string F(float v) => MathF.Round(v, 4).ToString("0.####");
    static int Hex(Color c) => (Byte(c.r) << 16) | (Byte(c.g) << 8) | Byte(c.b);
    static int Byte(float v) => (int)MathF.Round(Mathf.Clamp01(v) * 255f);

    static void Put(List<short> to, float v, float unit)
    {
        float n = MathF.Round(v * unit);
        if (MathF.Abs(n) > short.MaxValue) throw new Exception("too far to write: " + v);
        to.Add((short)n);
    }
    static void Position(List<short> to, Vector3 p) { Put(to, p.x, Unit); Put(to, p.y, Unit); Put(to, -p.z, Unit); }
    static void Turn(List<short> to, Quaternion q) { Put(to, -q.x, 32767f); Put(to, -q.y, 32767f); Put(to, q.z, 32767f); Put(to, q.w, 32767f); }
    static void Size(List<short> to, Vector3 s) { Put(to, s.x, Unit); Put(to, s.y, Unit); Put(to, s.z, Unit); }

    // Keeps a run of values, or only the first when nothing in it changes: "offset,count".
    static string Keep(List<short> run, int width)
    {
        int count = run.Count / width;
        bool still = true;
        for (int i = width; i < run.Count && still; i++) still = run[i] == run[i - width];
        if (still) count = 1;
        int at = Data.Count;
        Data.AddRange(run.Take(count * width));
        return $"{at},{count}";
    }

    // What a renderer looks like: its shape, and for a trail or a ring what it is drawn with.
    static string Look(Renderer r)
    {
        if (r is TrailRenderer t) return $"\"k\":\"trail\",\"w\":{F(t.startWidth)},\"t\":{F(t.time)},\"c\":{Hex(t.startColor)},\"a\":{F(t.startColor.a)}";
        if (r is LineRenderer l) return $"\"k\":\"ring\",\"r\":{F(l.Radius)},\"w\":{F(l.startWidth)},\"c\":{Hex(l.startColor)},\"a\":{F(l.startColor.a)}";
        var filter = r.GetComponent<MeshFilter>();
        string kind = filter != null ? filter.sharedMesh.name.StartsWith("AtlasBox") ? "atlas" : filter.sharedMesh.name.ToLowerInvariant() : r.Shape.ToString().ToLowerInvariant();
        string faces = kind == "atlas" ? $",\"f\":\"{filter.sharedMesh.name.Split(' ')[1]}\"" : "";
        Color c = r.sharedMaterial != null ? r.sharedMaterial.color : Color.white;
        return $"\"k\":\"{kind}\"{faces},\"c\":{Hex(c)},\"a\":{F(c.a)},\"s\":{(r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On ? 1 : 0)}";
    }

    static bool Shown(Renderer r) => !r.Dead() && r.enabled && r.gameObject.activeInHierarchy;
    static bool Dead(this Renderer r) => r == null;
    static int Paint(Renderer r) => r.sharedMaterial != null ? Hex(Color.Lerp(r.sharedMaterial.color, Color.white, r.Flash)) : 0xffffff;

    sealed class Effect
    {
        public Renderer R;
        public string Look;
        public int From;
        public readonly List<short> P = new List<short>(), Q = new List<short>(), S = new List<short>();
        public readonly List<int> Colours = new List<int>(), Shows = new List<int>();
        public int Colour, Frames;
        public bool Show = true;
    }

    static string Write(string id, Func<Rig> build, Clip[] clips, out string seen)
    {
        Data.Clear();
        string nodes = null;
        var written = new List<string>();
        var said = new StringBuilder();
        int known = 0, places = 0;
        foreach (var clip in clips)
        {
            Scene.Clear(7);
            CombatWorld.Instance.Bodies.Clear();
            World = new BattleWorld();
            var rig = build();
            places = rig.Actor?.Places ?? 0;
            _dummy = null;
            if (clip.Target is Vector3 at)
            {
                _dummy = new GameObject("Dummy").AddComponent<Damageable>();
                _dummy.transform.position = at;
                HitSpark.Watch(_dummy, 0.32f);
                CombatWorld.Instance.Bodies.Add(_dummy);
            }
            var drive = clip.Start(rig);

            // Every part of the figure, in the order it was built: the same in every clip.
            var all = rig.Root.GetComponentsInChildren<Transform>(true);
            var order = new Dictionary<Transform, int>();
            for (int i = 0; i < all.Length; i++) order[all[i]] = i;
            var skins = all.Select(t => t.GetComponent<Renderer>()).ToArray();
            if (nodes == null)
            {
                known = all.Length;
                nodes = string.Join(",\n", all.Select((t, i) => "{\"p\":" + (i == 0 ? -1 : order[t.parent]) +
                    (skins[i] is null ? $",\"n\":\"{t.name}\"" : "," + Look(skins[i])) + "}"));
            }
            if (all.Length != known) throw new Exception($"{id}/{clip.Name}: built differently from the first clip");

            var p = all.Select(_ => new List<short>()).ToArray();
            var q = all.Select(_ => new List<short>()).ToArray();
            var s = all.Select(_ => new List<short>()).ToArray();
            var colours = all.Select(_ => new List<int>()).ToArray();
            var parts = all.Select(_ => new List<int>()).ToArray();
            var shows = all.Select(_ => new List<int>()).ToArray();
            var fade = new List<string>();
            float faded = 1f;
            var effects = new Dictionary<Renderer, Effect>(ReferenceEqualityComparer.Instance);
            var mine = new HashSet<Renderer>(skins.Where(r => r is not null), ReferenceEqualityComparer.Instance);

            int frames = (int)MathF.Round(clip.Length / Dt), n = 0;
            for (int frame = 0; frame < frames; frame++)
            {
                drive(Time.time);
                Scene.Frame(Dt);
                if (clip.Done != null && clip.Done()) break;
                if (frame % clip.Every != 0) continue;
                float whole = 0f;   // the figure's own fade: its most solid part; a part fading by itself shows as its share of that
                for (int i = 0; i < all.Length; i++) if (skins[i] is Renderer o && Shown(o)) whole = MathF.Max(whole, o.Fade);
                if (whole <= 0f) whole = faded;
                if (whole != faded) { faded = whole; fade.Add($"{n},{F(faded)}"); }
                for (int i = 0; i < all.Length; i++)
                {
                    var t = all[i];
                    Position(p[i], i == 0 ? t.position : t.localPosition);
                    Turn(q[i], i == 0 ? t.rotation : t.localRotation);
                    Size(s[i], i == 0 ? t.lossyScale : t.localScale);
                    if (skins[i] is not Renderer r) continue;
                    Change(shows[i], n, Shown(r) ? 1 : 0, 1);
                    Change(colours[i], n, Paint(r), -1);
                    Change(parts[i], n, (int)MathF.Round(100f * (faded > 0f ? MathF.Min(1f, r.Fade / faded) : 1f)), 100);
                }
                foreach (var r in Scene.All())
                {
                    if (mine.Contains(r)) continue;
                    if (!effects.TryGetValue(r, out var e))
                    {
                        if (!Shown(r)) continue;
                        effects[r] = e = new Effect { R = r, Look = Look(r), From = n };
                    }
                    var t = r.transform;
                    Position(e.P, t.position);
                    Turn(e.Q, t.rotation);
                    Size(e.S, t.lossyScale);
                    Change(e.Shows, e.Frames, Shown(r) ? 1 : 0, 1);
                    Change(e.Colours, e.Frames, Paint(r), -1);
                    e.Frames++;
                }
                n++;
            }

            var tracks = Enumerable.Range(0, all.Length).Select(i =>
                $"[{Keep(p[i], 3)},{Keep(q[i], 4)},{Keep(s[i], 3)}]");
            string Events(List<int>[] lists) => string.Join(",", lists.Select((l, i) => (l, i)).Where(x => x.l.Count > 2 || x.l.Count == 2 && x.l[0] != 0 || lists == shows && x.l.Count > 0)
                .Select(x => $"\"{x.i}\":[{string.Join(",", x.l)}]"));
            var fx = effects.Values.Select(e => $"{{\"at\":{e.From},\"n\":{e.Frames},{e.Look},\"m\":[{Keep(e.P, 3)},{Keep(e.Q, 4)},{Keep(e.S, 3)}]" +
                (e.Shows.Count > 0 ? $",\"v\":[{string.Join(",", e.Shows)}]" : "") +
                (e.Colours.Count > 2 ? $",\"cs\":[{string.Join(",", e.Colours)}]" : "") + "}");
            written.Add($"{{\"name\":\"{clip.Name}\",\"n\":{n},\"fps\":{60 / clip.Every},\"speed\":{F(clip.Speed)},\"far\":{F(clip.Far)},\"once\":{(clip.Once ? 1 : 0)}" +
                (clip.Hall ? ",\"hall\":1" : "") +
                (clip.Target is Vector3 d ? $",\"target\":{F(d.z)}" : "") +
                (clip.Venom is { Count: > 0 } v ? $",\"venom\":{{\"c\":{Hex(PoisonLook.Venom)},\"k\":{F(PoisonLook.Cast)},\"t\":[{string.Join(",", v.Select(F))}]}}" : "") +
                $",\"m\":[{string.Join(",", tracks)}],\"v\":{{{Events(shows)}}},\"cs\":{{{Events(colours)}}},\"fs\":{{{Events(parts)}}},\"fade\":[{string.Join(",", fade)}],\n\"fx\":[{string.Join(",\n", fx)}]}}");
            said.Append($"{clip.Name} {n * clip.Every / 60f:0.0}s/{effects.Count}  ");
        }
        seen = said.ToString();
        string bytes = Convert.ToBase64String(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(Data)));
        return $"// Generated by Tools/Mockup/troops/build.mjs from the game's code.\nTROOP({{\"id\":\"{id}\",\"unit\":{F(Unit)}," +
            (id == "Fisher" ? $"\"water\":{F(FisherShip.Water)}," : "") +
            (places > 0 ? $"\"places\":{places},\"place\":{F(BattleWorld.Tile / BattleWorld.SlotsPerSide)}," : "") +
            $"\"nodes\":[{nodes}],\n\"clips\":[{string.Join(",\n", written)}],\n\"data\":\"{bytes}\"}});\n";
    }

    // Notes a value at the frame it changes: frame, value, frame, value... usual: what it is taken to be at the start.
    static void Change(List<int> to, int frame, int value, int usual)
    {
        int was = to.Count > 0 ? to[to.Count - 1] : usual;
        if (value == was) return;
        to.Add(frame);
        to.Add(value);
    }
}
