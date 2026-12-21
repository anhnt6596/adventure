using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;
using Seat = CardCollection.Seat;

sealed partial class BattlePreparation
{
    GameObject _studio;
    RenderTexture _preview;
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
        Text(sky, "pr-objective", L.Text("prep.objective"));

        string key = $"{At(Seat.Left)}|{_cards.Admiral}|{At(Seat.Right)}";
        if (_lineup != key)
        {
            ReleaseStudio();
            _lineup = key;
            if (SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32)) CreateStudio();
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
        if (_preview != null)
        {
            var view = new Image { image = _preview, pickingMode = PickingMode.Ignore };
            view.AddToClassList("pr-preview");
            sky.Add(view);
        }
        foreach (var seat in Seats)
            if (At(seat) != null)
                Box(sky, "pr-seat-hit", () => OpenOfficers(null)).style.left = 190 + 274 * (int)seat;
        if (At(Seat.Left) != null && At(Seat.Right) != null)
            Box(sky, "pr-crew-edit", () => OpenOfficers(null));
    }

    // One transparent camera for the whole lineup, isolated from the world and the portrait studio.
    void CreateStudio()
    {
        _studio = new GameObject("Briefing lineup");
        _studio.transform.position = Vector3.down * 810;
        _preview = new RenderTexture(1080, 432, 24, RenderTextureFormat.ARGB32);
        var cam = new GameObject("Lineup camera").AddComponent<Camera>();
        cam.transform.SetParent(_studio.transform, false);
        cam.transform.localPosition = Vector3.back * 10;
        cam.orthographic = true;
        cam.orthographicSize = 2;
        cam.nearClipPlane = .1f;
        cam.farClipPlane = 16;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.clear;
        cam.cullingMask = 1 << BattleVisual.Layer;
        cam.targetTexture = _preview;
        cam.allowHDR = false;
        foreach (var seat in Seats)
        {
            string model = OpeningSequence.ModelFor(At(seat));
            if (model == null) continue;
            int i = (int)seat;
            var place = new GameObject(model) { layer = BattleVisual.Layer }.transform;
            place.SetParent(_studio.transform, false);
            var figure = AdmiralFigure.Create(model, place);
            if (figure == null) continue;
            figure.StandImmediately();
            var pieces = figure.GetComponentsInChildren<Renderer>();
            if (pieces.Length == 0) continue;
            var bounds = pieces[0].bounds;
            foreach (var piece in pieces) bounds.Encapsulate(piece.bounds);
            figure.transform.localPosition = new Vector3(0, _studio.transform.position.y - bounds.min.y, 0);
            place.localPosition = new Vector3((i - 1) * 274f / 108f, i == 1 ? -1.86f : -1.68f, 0);
            place.localScale = Vector3.one * ((i == 1 ? 3.16f : 2.78f) / Mathf.Max(.01f, bounds.size.y));
            _places[i] = place;
        }
        void Rock()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_places[i] == null) continue;
                float t = Time.unscaledTime * 1.8f + i;
                _places[i].localRotation = Quaternion.Euler(0, 180 + (i - 1) * 14 + 3 * Mathf.Sin(t), 2 * Mathf.Cos(t));
            }
        }
        Rock();
        _rock = schedule.Execute(Rock).Every(33);
    }

    void ReleaseStudio()
    {
        _lineup = null;
        _rock?.Pause();
        _rock = null;
        System.Array.Clear(_places, 0, _places.Length);
        if (_studio != null)
        {
            _studio.SetActive(false);
            _studio.GetComponentInChildren<Camera>(true).targetTexture = null;
            Object.Destroy(_studio);
        }
        if (_preview != null)
        {
            _preview.Release();
            Object.Destroy(_preview);
            _preview = null;
        }
    }
}
