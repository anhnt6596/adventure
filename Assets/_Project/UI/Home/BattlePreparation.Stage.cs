using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;
using Seat = CardCollection.Seat;

sealed partial class BattlePreparation
{
    ModelStudio _studio;
    string _lineup;
    readonly Transform[] _places = new Transform[3];
    IVisualElementScheduledItem _rock;

    void Stage()
    {
        var sky = Box(_canvas, "pr-stage");
        for (int i = 0; i < 2; i++)
        {
            var cloud = Box(sky, "pr-cloud");
            cloud.style.left = i == 0 ? -95 : 1680;
            cloud.style.top = 100 + 36 * i;
            Box(cloud, "pr-puff");
        }
        Box(sky, "pr-sea");
        var rail = Box(sky, "pr-rail");
        for (int i = 0; i < 9; i++) Box(rail, "pr-post");
        for (int i = 0; i < 3; i++)
            Box(sky, "pr-plank").style.top = 492 + 54 * i;
        string stage = _config.levels[_level].name;
        Text(sky, "pr-stage-title", stage == "Level " + (_level + 1) ? L.Text("prep.stage", _level + 1) : stage);
        Text(sky, "pr-objective", L.Text(_config.levels[_level].mode switch
        {
            LevelMode.Defend => "prep.objective.defend",
            LevelMode.Boss => "prep.objective.boss",
            _ => "prep.objective"
        }));

        string key = $"{At(Seat.Left)}|{_cards.Admiral}|{At(Seat.Right)}";
        if (_lineup != key)
        {
            ReleaseStudio();
            _lineup = key;
            if (ModelStudio.Supported) CreateStudio();
        }
        foreach (var seat in Seats)
        {
            int index = (int)seat;
            bool main = index == 1;
            int x = 327 + 274 * index;
            if (At(seat) == null)
            {
                var add = Box(sky, "pr-add-seat", () => OpenOfficers(seat));
                add.style.left = x - 56;
                Box(add, "icon--plus").AddToClassList("pr-seat-plus");
                continue;
            }
            var shadow = Box(sky, "pr-shadow");
            shadow.style.left = x - 99;
            shadow.style.top = main ? 504 : 485;
            if (_places[index] == null)
            {
                var image = Portrait(sky, At(seat), main, "pr-round");
                image.style.position = Position.Absolute;
                image.style.top = 339;
                image.style.left = x - (main ? 90 : 75);
            }
            var tag = Box(sky, "pr-tag");
            tag.style.left = x - 136;
            tag.style.top = main ? 542 : 524;
            if (main) Box(tag, "pr-tag-crown");
            Text(tag, main ? "pr-gold" : "pr-white", CardFace.NameOf(Def(At(seat))));
        }
        if (_studio != null)
        {
            var view = new Image { image = _studio.Picture, pickingMode = PickingMode.Ignore };
            view.AddToClassList("pr-preview");
            sky.Add(view);
        }
        foreach (var seat in Seats)
            if (At(seat) != null)
                Box(sky, "pr-seat-hit", () => OpenOfficers(null)).style.left = 190 + 274 * (int)seat;
        if (At(Seat.Left) != null && At(Seat.Right) != null)
            Box(sky, "pr-crew-edit", () => OpenOfficers(null));
    }

    // Seen from a little above and turned off straight ahead, so each shows a top, a front and a side: face on and level
    // they are one flat patch under the studio's soft light.
    const float LineupRise = 14f, LineupTurn = 18f;

    // One transparent camera for the whole lineup, isolated from the world and the portrait studio.
    void CreateStudio()
    {
        _studio = new ModelStudio("Briefing lineup", 810f, 1080, 432);
        var down = Quaternion.Euler(LineupRise, 0f, 0f);
        _studio.Camera.transform.SetLocalPositionAndRotation(down * Vector3.back * 10f, down);
        _studio.Camera.orthographic = true;
        _studio.Camera.orthographicSize = 2;
        foreach (var seat in Seats)
        {
            string model = AdmiralFigure.NameOf(At(seat));
            if (model == null) continue;
            int i = (int)seat;
            var place = new GameObject(model) { layer = BattleVisual.Layer }.transform;
            place.SetParent(_studio.Stage, false);
            var figure = AdmiralFigure.Create(model, place);
            if (figure == null) continue;
            figure.StandHere();
            place.localPosition = new Vector3((i - 1) * 274f / 108f, i == 1 ? -1.86f : -1.68f, 0);
            place.localScale = Vector3.one * (i == 1 ? 2.74f : 2.4f);
            _places[i] = place;
        }
        void Rock()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_places[i] == null) continue;
                float t = Time.unscaledTime * 1.8f + i;
                _places[i].localRotation = Quaternion.Euler(0, 180 + LineupTurn + (i - 1) * 14 + 3 * Mathf.Sin(t), 2 * Mathf.Cos(t));
            }
        }
        Rock();
        _rock = schedule.Execute(Rock).Every(Kit.EachFrame);
    }

    void ReleaseStudio()
    {
        _lineup = null;
        _rock?.Pause();
        _rock = null;
        System.Array.Clear(_places, 0, _places.Length);
        _studio?.Dispose();
        _studio = null;
    }
}
