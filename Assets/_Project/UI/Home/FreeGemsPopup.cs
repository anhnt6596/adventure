using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// The balloon's gems: each ad watched to the end pays some, so many times a day. It stays open for the next one.
public sealed class FreeGemsPopup : VisualElement
{
    readonly CardCollection _cards;
    readonly VisualElement _prize, _purse;
    readonly VisualElement[] _turns;
    readonly Label _note;
    readonly Button _watch;
    bool _waiting;

    // purse: the lobby's gem count, where the gems fly to.
    public FreeGemsPopup(CardCollection cards, CardBattleConfig config, VisualElement purse)
    {
        _cards = cards;
        _purse = purse;
        AddToClassList("free-gems");
        var body = new VisualElement();
        body.AddToClassList("free-gems__body");
        var prize = Part(body, "free-gems__prize");
        _prize = Part(prize, "icon--gem");
        prize.Add(Text("free-gems__amount", $"+{config.adGems}"));
        var turns = Part(body, "free-gems__turns");
        _turns = new VisualElement[config.adGemsPerDay];
        for (int i = 0; i < _turns.Length; i++) _turns[i] = Part(turns, "free-gems__turn");
        body.Add(_note = Text("free-gems__note"));
        _watch = Kit.Button("", Kit.Role.Purple, Kit.Size.Large, () => Watch().Forget());
        _watch.AddToClassList("free-gems__watch");
        Part(_watch, "free-gems__play");
        _watch.Add(Text("free-gems__label", L.Text("refill.watch")));
        body.Add(_watch);

        var overlay = Kit.Popup(L.Text("lobby.freeGems"), body, Close);
        Add(overlay);
        overlay.RegisterCallback<ClickEvent>(e => { if (e.target == overlay) Close(); });
        focusable = true;
        RegisterCallback<NavigationCancelEvent>(e => { Close(); e.StopPropagation(); });
        RegisterCallback<AttachToPanelEvent>(_ => { _cards.Changed += Refresh; Refresh(); Focus(); });
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Refresh);
        schedule.Execute(Refresh).Every(1000);   // the turns come back at midnight
    }

    static VisualElement Part(VisualElement parent, string cls)
    {
        var part = new VisualElement { pickingMode = PickingMode.Ignore };
        part.AddToClassList(cls);
        parent.Add(part);
        return part;
    }

    static Label Text(string cls, string text = "")
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(cls);
        return label;
    }

    void Close()
    {
        if (!_waiting) RemoveFromHierarchy();
    }

    void Refresh()
    {
        int left = _cards.AdGemsLeft;
        for (int i = 0; i < _turns.Length; i++) _turns[i].EnableInClassList("free-gems__turn--used", i >= left);
        _note.text = left > 0 ? L.Text("refill.left", left, _turns.Length) : L.Text("gems.tomorrow");
        _watch.SetEnabled(left > 0 && !_waiting);
    }

    async UniTaskVoid Watch()
    {
        if (_waiting || _cards.AdGemsLeft <= 0) return;
        _waiting = true;
        Refresh();
        bool paid = false;
        try
        {
            paid = await AdService.ShowRewarded() && _cards.ClaimAdGems() > 0;
        }
        finally
        {
            _waiting = false;
            Refresh();
        }
        if (paid && panel != null) Fly();
    }

    void Fly()
    {
        var gem = Part(this, "icon--gem");
        gem.AddToClassList("free-gems__flying");
        Vector2 from = this.WorldToLocal(_prize.worldBound.center), to = this.WorldToLocal(_purse.worldBound.center);
        float start = Time.unscaledTime;
        void Move()
        {
            float t = (Time.unscaledTime - start) / .52f;
            if (t >= 1f) { gem.RemoveFromHierarchy(); return; }
            float go = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.23f, 1f, t));
            var at = Vector2.Lerp(from, to, go);
            gem.style.left = at.x;
            gem.style.top = at.y - 36f * Mathf.Sin(Mathf.Clamp01(t / .46f) * Mathf.PI);
            gem.style.scale = new Scale(Vector3.one * Mathf.Lerp(t < .23f ? 1f + 1.5f * t : 1.35f, .6f, go));
        }
        Move();
        gem.schedule.Execute(Move).Every(16);
    }
}
