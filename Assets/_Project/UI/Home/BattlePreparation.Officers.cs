using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;
using Seat = CardCollection.Seat;

sealed partial class BattlePreparation
{
    readonly VisualElement[] _portraits = new VisualElement[3];
    readonly List<Button> _promote = new();
    bool _moving;
    Seat? _preferredSeat;

    void OpenOfficers(Seat? preferred)
    {
        _preferredSeat = preferred;
        _picker = true;
        _pending = null;
        Refresh();
    }

    VisualElement Portrait(VisualElement parent, string id, bool captain, string cls)
    {
        var frame = Box(parent, cls);
        frame.EnableInClassList("pr-captain", captain);
        var card = Def(id);
        if (card == null) Text(frame, "pr-plus", "+");
        else
        {
            var art = Box(frame, "pr-art");
            art.style.backgroundImage = CardPortrait.For(card);
            if (cls == "pr-officer" || cls == "pr-spare")
                Text(frame, "pr-name", CardFace.NameOf(card));
        }
        if (captain) Box(frame, "pr-crown");
        return frame;
    }

    void Picker()
    {
        _promote.Clear();
        var shade = Box(_canvas, "pr-shade");
        var modal = Box(shade, "pr-picker");
        Text(modal, "pr-title", L.Text("prep.pick"));
        var inside = Box(modal, "pr-inside");
        var row = Box(inside, "pr-officers");
        bool vacancies = At(Seat.Left) == null || At(Seat.Right) == null;
        foreach (var seat in Seats)
        {
            string id = At(seat);
            var column = Box(row, "pr-column");
            bool commander = seat == Seat.Commander;
            var frame = _portraits[(int)seat] = Portrait(column, id, commander, "pr-officer");
            if (seat == _preferredSeat && id == null) Box(frame, "pr-glow");
            if (_pending != null)
            {
                if (!vacancies || id == null)
                {
                    Target(frame);
                    frame.RegisterCallback<ClickEvent>(_ => Assign(seat, _pending));
                }
            }
            else if (!commander && id != null)
            {
                frame.RegisterCallback<ClickEvent>(_ => Assign(seat, null));
                _promote.Add(ButtonAt(column, "pr-promote", L.Text("prep.promote"), () => Promote(seat)));
            }
            else if (commander) Text(column, "pr-role", L.Text("prep.commander"));
        }
        if (_pending != null)
            Text(inside, "pr-hint", L.Text(vacancies ? "prep.choose" : "prep.swap", CardFace.NameOf(Def(_pending))))
                .AddToClassList("body-text");

        _reserve = Scroll(inside, "pr-reserve", true);
        foreach (var card in _config.deck.Where(c => c != null && c.kind == CardKind.Admiral &&
                     _cards.Owns(c.id) && !Seats.Any(s => At(s) == c.id)))
        {
            var item = Portrait(_reserve, card.id, false, "pr-spare");
            item.EnableInClassList("pr-focus", _pending == card.id);
            if (_pending == card.id) Box(item, "pr-glow");
            item.RegisterCallback<ClickEvent>(_ =>
            {
                if (_moving) return;
                if (_preferredSeat is Seat preferred && At(preferred) == null)
                    Assign(preferred, card.id);
                else if ((At(Seat.Left) == null) != (At(Seat.Right) == null))
                    Assign(At(Seat.Left) == null ? Seat.Left : Seat.Right, card.id);
                else
                {
                    _pending = _pending == card.id ? null : card.id;
                    Refresh();
                }
            });
        }
        if (_reserve.contentContainer.childCount == 0)
            Text(_reserve, "pr-empty", L.Text("prep.empty")).AddToClassList("body-text");
        ButtonAt(modal, "pr-picker-done", L.Text("prep.done"), () =>
        {
            if (_moving) return;
            _picker = false;
            _preferredSeat = null;
            _pending = null;
            Refresh();
        });
    }

    void Assign(Seat seat, string id)
    {
        if (_moving) return;
        _pending = null;
        _preferredSeat = null;
        _cards.AssignOfficer(seat, id);
    }

    // Changed synchronously rebuilds the roster with the final seats. Animate those cards from their old positions.
    void Promote(Seat from)
    {
        if (_moving) return;
        _moving = true;
        _cards.SetAdmiral(At(from));
        var center = _portraits[1];
        var side = _portraits[(int)from];
        foreach (var b in _promote) b.style.visibility = Visibility.Hidden;
        float start = Time.unscaledTime;
        void Animate()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - start) / .44f);
            float dx = (from == Seat.Left ? -382 : 382) * (1 - Mathf.SmoothStep(0, 1, t));
            float arc = Mathf.Sin(t * Mathf.PI);
            center.style.translate = new Translate(dx, -46 * arc);
            side.style.translate = new Translate(-dx, 55 * arc);
            center.style.scale = new Scale(Vector3.one * Mathf.Lerp(.88f, 1, t));
            side.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.13f, 1, t));
            if (t < 1) return;
            foreach (var b in _promote) b.style.visibility = Visibility.Visible;
            _moving = false;
        }
        Animate();
        schedule.Execute(Animate).Every(Kit.EachFrame).Until(() => !_moving);
    }
}
