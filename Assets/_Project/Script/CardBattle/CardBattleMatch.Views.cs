using UnityEngine;
using UnityEngine.InputSystem;

// The battle's own camera angles, one for each part of it (CardBattleConfig). Each is seen from its own spot on the
// field, so it holds on any map.
public enum BattleView { Opening, Forming, Overview, Fight, BaseFalls }

public partial class CardBattleMatch
{
    Vector3 _openingAt;   // the spot the opening angle looks from

    // The spot an angle's look is counted from.
    Vector3 AnchorOf(BattleView view) => view switch
    {
        BattleView.Forming => World.DeckFormation(FormationColumns, FormationRows).Middle,
        BattleView.Overview or BattleView.Fight => World.BridgeMiddle,
        BattleView.BaseFalls => World.EnemyBasePosition,
        _ => _openingAt,
    };

    // The way the player's side looks, and its right.
    (Vector3 ahead, Vector3 right) Ways()
    {
        Vector3 ahead = World.EnemyBasePosition - World.PlayerBasePosition;
        ahead.y = 0f;
        ahead = ahead.sqrMagnitude > 1e-6f ? ahead.normalized : Vector3.forward;
        return (ahead, Vector3.Cross(Vector3.up, ahead));
    }

    Vector3 LookOf(BattleView view)
    {
        var (ahead, right) = Ways();
        Vector2 look = _config.ViewOf(view).look;
        return AnchorOf(view) + right * look.x + ahead * look.y;
    }

    // Goes over to one of the battle's angles, and is the player's again once there.
    void EaseCamera(BattleView view)
    {
        HoldCamera(view, LookOf(view));
        _untilThere = true;
    }

    // ...or stays, looking at a spot from that angle.
    void HoldCamera(BattleView view, Vector3 at, float time = FollowTime)
    {
        var angle = _config.ViewOf(view);
        FollowWithCamera(() => at, angle.distance, time);
        _facing = new Vector2(angle.pitch, angle.yaw);
    }

    // Stays on the admiral in his chair, seen from ahead and a little to the side, in the upper part of the picture: what
    // is written goes under him.
    void FaceAdmiral()
    {
        const float Pitch = 24f, Aside = 140f, Distance = 9f, Above = 0.45f;   // Above: of the way from the middle of the picture to its top
        var admiral = World.Ship != null ? World.Ship.Officer(AdmiralFigure.NameOf(Collection.Admiral)) : null;
        if (admiral == null || _camera == null) return;
        float yaw = Quaternion.LookRotation(Ways().ahead).eulerAngles.y - Aside;
        Vector3 at = admiral.transform.position, way = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        // The camera looks at a spot on the ground: the one past him by his height, and back toward it by what lifts him.
        float up = Above * Distance * Mathf.Tan(_config.cameraFov * 0.5f * Mathf.Deg2Rad);
        at += way * (at.y / Mathf.Tan(Pitch * Mathf.Deg2Rad) - up / Mathf.Sin(Pitch * Mathf.Deg2Rad));
        FollowWithCamera(() => at, Distance);
        _pastEdge = true;   // the ship lies off the map
        _facing = new Vector2(Pitch, yaw);
    }

#if UNITY_EDITOR
    // For the window that sets the angles (DogvsCat/Cheats/Camera).
    public bool CameraFree => _camera != null && _pivot != null && World != null && !Paused
        && (State == MatchState.Forming || State == MatchState.Starting || State == MatchState.Playing);
    public bool DebugTurning { get; set; }   // the right mouse button turns the camera

    // The camera as it stands, as one of the angles.
    public CameraView DebugView(BattleView view)
    {
        var (ahead, right) = Ways();
        Vector3 off = _pivot.position - AnchorOf(view);
        return new CameraView
        {
            pitch = _camera.Pitch, yaw = Mathf.DeltaAngle(0f, _camera.Yaw), distance = _camera.Distance,
            look = new Vector2(Vector3.Dot(off, right), Vector3.Dot(off, ahead)),
        };
    }

    // Puts it there at once.
    public void DebugSetView(BattleView view, CameraView angle)
    {
        var (ahead, right) = Ways();
        _follow = null;
        _glide.Stop();
        Face(angle.pitch, angle.yaw);
        _camera.Distance = angle.distance;
        Vector3 at = AnchorOf(view) + right * angle.look.x + ahead * angle.look.y;
        _pivot.position = Framed(new Vector3(at.x, 0f, at.z));
        _camera.SnapToTarget();
    }

    void Face(float pitch, float yaw)
    {
        _facing = new Vector2(Mathf.Clamp(pitch, 5f, 89f), yaw);
        _turning = Vector2.zero;
        _camera.Pitch = _facing.x;
        _camera.Yaw = Mathf.Repeat(yaw, 360f);
    }

    void DebugTurn()
    {
        const float DegreesPerPixel = 0.2f;
        var mouse = Mouse.current;
        if (!DebugTurning || mouse == null || !mouse.rightButton.isPressed) return;
        Vector2 by = mouse.delta.ReadValue() * DegreesPerPixel;
        if (by == Vector2.zero) return;
        _follow = null;
        Face(_camera.Pitch - by.y, _camera.Yaw + by.x);
    }
#endif
}
