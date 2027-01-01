using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// One level, over the map, the lobby or the page it was looked for on: who stands there, what winning gives, and into it or skip it. Skipping waits for three stars. Styles: StageMap.uss.
public sealed class StagePopup : VisualElement, PageHeader.ISpends
{
    public PageHeader.Currency Spends => PageHeader.Currency.Energy;

    static readonly int[] SkipTimes = { 1, 5 };

    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly IUISystem _ui;
    readonly int _level;
    readonly string _wanted;
    readonly Action<int> _fight;
    readonly Action _energy;
    readonly VisualElement _body = new VisualElement();
    Button _go;
    internal VisualElement FightButton => _cards.CanAffordLevel(_level) ? _go : null;   // for a guide; null short of the energy

    // urge: an arrow at the button to fight, while there is the energy for it.
    public StagePopup(CardCollection cards, CardBattleConfig config, IUISystem ui, int level, string wanted,
        Action<int> fight, Action energy, bool urge = false)
    {
        _cards = cards;
        _config = config;
        _ui = ui;
        _level = level;
        _wanted = wanted;
        _fight = fight;
        _energy = energy;
        styleSheets.Add(Kit.Style("StageMap"));
        AddToClassList("stage-popup");
        _body.AddToClassList("stage-info");
        var overlay = Kit.Popup(L.Text("map.info"), _body, RemoveFromHierarchy);
        overlay.RegisterCallback<ClickEvent>(e => { if (e.target == overlay) RemoveFromHierarchy(); });
        Add(overlay);
        if (urge) Add(new GuideArrow(() => FightButton));
        focusable = true;
        RegisterCallback<KeyDownEvent>(e =>
        {
            if (e.keyCode == KeyCode.Escape) { e.StopPropagation(); RemoveFromHierarchy(); }
        });
        RegisterCallback<AttachToPanelEvent>(_ => { _cards.Changed += Build; Build(); Focus(); });
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Build);
        // Energy comes back by the clock, without a word.
        int held = _cards.Energy;
        schedule.Execute(() => { if (held != _cards.Energy) { held = _cards.Energy; Build(); } }).Every(1000);
    }

    void Build()
    {
        _body.Clear();
        Left(Box(_body, "stage-info__left"));
        var right = Box(_body, "stage-info__right");

        var def = _config.levels[_level];
        int rounds = 1 + def.laterRounds.Length;
        var label = Box(right, "stage-info__label");
        Text(label, L.Text("map.enemies"));
        if (rounds > 1) Text(label, L.Text("map.rounds", rounds)).AddToClassList("stage-info__rounds");
        var enemies = Row(right);
        foreach (var id in def.Enemies())
        {
            var troop = Array.Find(_config.troops, t => t.id == id);
            if (troop == null) continue;
            var cell = Box(enemies, "stage-info__enemy");
            var face = Box(cell, "stage-info__face");
            var art = CardPortrait.Art(troop.stats.enemyFigure);
            face.EnableInClassList("stage-info__face--drawn", art != null);
            face.style.backgroundImage = art ?? CardPortrait.Of(troop.stats.enemyFigure);
        }

        Text(Box(right, "stage-info__label"), L.Text(_cards.Won(_level) ? "map.rewards" : "map.firstRewards"));
        var rewards = Row(right);
        foreach (var slot in StageRewards.Of(_level, _cards, _config))
        {
            rewards.Add(slot.Explained(_ui));
            if (_wanted == null || slot.Id != _wanted) continue;
            slot.AddToClassList("reward-slot--wanted");
            var have = Text(slot, L.Text("map.have", _cards.Item(_wanted) != null ? _cards.Items(_wanted) : _cards.Shards(_wanted)));
            have.AddToClassList("reward-slot__count");
            have.AddToClassList("reward-slot__have");
        }
        Actions(Box(right, "stage-info__actions"));
    }

    void Left(VisualElement side)
    {
        var chapter = _config.chapters[_config.ChapterOf(_level)];
        Text(side, L.Text("chapter." + chapter.id)).AddToClassList("stage-info__chapter");
        if (_config.EndsChapter(_level))
        {
            var boss = Box(side, "stage-info__boss");
            Box(boss, "icon--goal-cat").AddToClassList("stage-info__cat");
        }
        else side.Add(new ChapterStamp(chapter));
        Text(side, L.Text("map.stage", 1 + _config.PlaceOf(_level))).AddToClassList("stage-info__stage");
        var stars = new StarRow(72f);
        stars.Show(_cards.Stars(_level));
        side.Add(stars);
        side.Add(Kit.Button(L.Text("map.admirals"), Kit.Role.Blue, Kit.Size.Medium, () => _ui.ShowIn(this, new AdmiralPicker(_cards, _config))));
    }

    void Actions(VisualElement row)
    {
        int cost = _cards.EnergyCost(_level);
        foreach (int times in SkipTimes)
        {
            var skip = Kit.Button("", _cards.Skippable(_level) ? Kit.Role.Blue : Kit.Role.Grey, Kit.Size.Large, () => Skip(times));
            skip.AddToClassList("stage-info__skip");
            Kit.Price(skip, $"{L.Text("map.skip")}\nx{times}", "icon--energy", cost * times, _cards.Energy < cost * times);
            row.Add(skip);
        }
        var fight = _go = Kit.Button("", Kit.Role.Green, Kit.Size.Large, () => _fight(_level));
        fight.AddToClassList("stage-info__fight");
        Kit.Price(fight, L.Text("lobby.battle"), "icon--energy", cost, !_cards.CanAffordLevel(_level));
        row.Add(fight);
    }

    void Skip(int times)
    {
        if (!_cards.Skippable(_level)) { Toast.Show(this, L.Text("map.skipStars")); return; }
        if (!_cards.CanSkip(_level, times)) { _energy(); return; }
        var items = new List<string>();
        var shards = new List<Prize>();
        var (coins, xp) = _cards.Skip(_level, times, items, shards);
        _ui.ShowIn(this, RewardPopup.Skipped(_level, times, coins, xp, items, shards, _cards, _config, _ui));
    }

    static ScrollView Row(VisualElement parent)
    {
        var row = new ScrollView(ScrollViewMode.Horizontal);
        row.AddToClassList("stage-info__row");
        Kit.Swipe(row);
        parent.Add(row);
        return row;
    }

    static VisualElement Box(VisualElement parent, string cls)
    {
        var box = new VisualElement();
        box.AddToClassList(cls);
        parent.Add(box);
        return box;
    }

    static Label Text(VisualElement parent, string text)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        parent.Add(label);
        return label;
    }
}
