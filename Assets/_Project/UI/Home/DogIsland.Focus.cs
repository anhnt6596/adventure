using System;
using UnityEngine;
using UnityEngine.UIElements;

// The camera gone close to one building, asked for (a card's button) or by a long press on it, until the player drags or
// zooms out: then it draws back to their distance, on the side it is looking from.
public sealed partial class DogIsland
{
    const float HoldTime = .45f;
    // The eye's way goes over the island: so much higher at the middle for each unit of ground it covers.
    const float Climb = .3f;

    Spot _focus;
    View _near;         // of the building
    View? _from;        // where the eye set off; none: from where it is at the next frame
    View? _seen;        // the last frame's
    float _gone = 1f, _wayTime = 1f;
    float _held;

    // Each building's best side, the aim this high over its foot. The mockup's angles.
    static (float up, float yaw, float pitch, float far) CloseUp(Building building) => building switch
    {
        Building.Castle => (4.5f, -13.8f, 17.2f, 38f),
        Building.Wheel => (2.2f, -17.2f, 28.6f, 19f),
        Building.Chests => (2f, -20.6f, 18.9f, 17f),
        Building.Lookout => (9.6f, -58.4f, 16.6f, 47f),
        Building.Balloon => (6f, 42.4f, 13.8f, 31f),
        Building.Lighthouse => (5.3f, -37.2f, 18.3f, 33f),
        Building.Fishing => (1f, -8f, 24f, 17f),
        _ => throw new ArgumentOutOfRangeException(nameof(building), building, null)
    };

    public void Focus(Building building)
    {
        var spot = _spots[(int)building];
        var (up, yaw, pitch, far) = CloseUp(building);
        _near = new View(transform.InverseTransformPoint(spot.node.position) + Vector3.up * up, yaw, pitch, far);
        _focus = spot;
        SetOff();
    }

    void Unfocus()
    {
        if (_focus == null) return;
        KeepSide();
        _focus = null;
        SetOff();
    }

    // The island is seen from the side the camera has now: leaving a building does not swing it round.
    void KeepSide()
    {
        if (_seen == null) return;
        _yaw = _yawWas = _seen.Value.Yaw;
        _glide.Stop();
    }

    void SetOff()
    {
        _from = null;
        _gone = 0f;
    }

    void ForgetFocus()
    {
        if (_focus != null) KeepSide();
        _focus = null;
        _seen = null;
        _gone = 1f;
    }

    // A finger resting on a building goes to it, and is done: letting go opens nothing.
    void Hold(float dt)
    {
        if (_press == null || _press == _focus) { _held = 0f; return; }
        if ((_held += dt) < HoldTime) return;
        _held = 0f;
        var spot = _press;
        _press = null;
        Release(_pointer);
        Bounce(spot);
        Focus((Building)_spots.IndexOf(spot));
    }

    View Seen(float dt)
    {
        var end = (_focus != null ? _near : Lobby).Fitted(Narrow);
        if (_gone < 1f)
        {
            if (_from == null)
            {
                _from = _seen ?? Lobby.Fitted(Narrow);
                _wayTime = Mathf.Clamp(.7f + Ground(_from.Value, end) / 110f, .8f, 1.6f);
            }
            _gone = Mathf.Min(1f, _gone + dt / _wayTime);
            if (_gone < 1f) end = View.Between(_from.Value, end, Soft(_gone), Climb * Ground(_from.Value, end));
        }
        _seen = end;
        return end;
    }

    static float Ground(View a, View b)
    {
        var way = a.Eye - b.Eye;
        return new Vector2(way.x, way.z).magnitude;
    }

    // Close to a building only its own label is up.
    void ShowTag(Spot spot) =>
        spot.tag.style.visibility = spot == _focus || _focus == null && _gone >= 1f ? Visibility.Visible : Visibility.Hidden;
}
