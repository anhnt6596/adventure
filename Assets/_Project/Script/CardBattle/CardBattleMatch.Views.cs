using UnityEngine;
using UnityEngine.InputSystem;

// The battle's own camera angles, one for each part of it (CardBattleConfig). Each is seen from its own spot on the
// field, so it holds on any map.
public enum BattleView { Opening, Forming, Fight, BaseFalls }

public partial class CardBattleMatch
{
    Vector3 _openingAt;   // the spot the opening angle looks from

    // The spot an angle's look is counted from.
    Vector3 AnchorOf(BattleView view) => view switch
    {
        BattleView.Forming or BattleView.Fight => World.BridgeMiddle,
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

    // Goes over to one of the battle's angles; the player may take it on the way.
    void EaseCamera(BattleView view) => _camera.Go(LookOf(view), _config.ViewOf(view));

    // Drawing up is seen from one spot with both sides in the picture, where the camera stays.
    public void ShowField()
    {
#if UNITY_EDITOR
        if (DebugTurning) { EaseCamera(BattleView.Forming); return; }
#endif
        HoldCamera(BattleView.Forming, LookOf(BattleView.Forming));
    }

    // ...or stays, looking at a spot from that angle.
    void HoldCamera(BattleView view, Vector3 at) => _camera.Hold(at, _config.ViewOf(view));

    // Stays on the admiral in his chair, seen from ahead and a little to the side. above: where the middle of him is, of the
    // way from the middle of the picture to its top.
    // On his feet since a duel, it is there that he is looked at.
    public void FaceAdmiral(float time = BattleCamera.GoTime, float above = 0f)
    {
        const float Aside = 140f, Away = 8.7f, Chest = 0.55f;
        if (World.ChampionFigure is BlockFigure walks && walks != null)
        {
            Face(walks.transform.position + Vector3.up * (Chest * walks.transform.lossyScale.y), Quaternion.LookRotation(Ways().ahead).eulerAngles.y - Aside, Away, time, above);
            return;
        }
        var admiral = World.Ship != null ? World.Ship.Officer(AdmiralFigure.NameOf(Collection.Admiral)) : null;
        if (admiral == null) return;
        float yaw = Quaternion.LookRotation(Ways().ahead).eulerAngles.y - Aside;
        Face(admiral.Middle, yaw, Away, time, above);
    }

    // Stays on the throne in the cats' base, seen from ahead and a little to the side, the boss in it or not; a base without one is left.
    public void FaceThrone(float time = BattleCamera.GoTime)
    {
        const float Aside = 14f, Away = 2.8f, Middle = .1f;   // the last two in widths of the base
        var fort = World.Fort;
        if (fort == null || fort.Seat == null) return;
        Face(fort.Seat.position + Vector3.up * (Middle * fort.Width), Quaternion.LookRotation(Ways().ahead).eulerAngles.y - Aside, Away * fort.Width, time);
    }

    // Stays on the boss where he was beaten, on his knees, seen from ahead and well to the side; one who never came down, on his throne.
    void FaceBeaten(float time)
    {
        const float Aside = 35f, Away = 7f, Chest = 0.4f;
        if (_boss == null) { FaceThrone(); return; }
        Face(_boss.transform.position + Vector3.up * (Chest * _boss.transform.lossyScale.y), Quaternion.LookRotation(Ways().ahead).eulerAngles.y - Aside, Away, time);
    }

    // Stays on a spot off the ground, seen from that side. away: from it to the camera, along its look.
    void Face(Vector3 at, float yaw, float away, float time, float above = 0f)
    {
        const float Pitch = 24f;
        Vector3 way = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        // The camera looks at a spot on the ground: the one the line through it comes down on, and back toward it by what
        // lifts it, from as much farther off.
        float sin = Mathf.Sin(Pitch * Mathf.Deg2Rad), tan = Mathf.Tan(Pitch * Mathf.Deg2Rad);
        float back = above * away * Mathf.Tan(_config.cameraFov * 0.5f * Mathf.Deg2Rad) / sin;
        float distance = away + at.y / sin - back * Mathf.Cos(Pitch * Mathf.Deg2Rad);
        // The ship lies off the map, the base at its edge.
        _camera.Hold(at + way * (at.y / tan - back), new CameraView { pitch = Pitch, yaw = yaw, distance = distance }, time, pastEdge: true);
    }

    // What the results are written on lies over the middle of the picture: he moves up out of it.
    public void RaiseAdmiral() => FaceAdmiral(BattleCamera.GoTime, 0.6f);

#if UNITY_EDITOR
    // For the window that sets the angles (DogvsCat/Cheats/Camera).
    public bool CameraFree => World != null && !Paused
        && (State == MatchState.Forming || State == MatchState.Starting || State == MatchState.Playing);
    public bool DebugTurning { get; set; }   // the right mouse button turns the camera

    // The camera as it stands, as one of the angles.
    public CameraView DebugView(BattleView view)
    {
        var (ahead, right) = Ways();
        Vector3 off = _camera.At - AnchorOf(view);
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
        _camera.Put(AnchorOf(view) + right * angle.look.x + ahead * angle.look.y, angle);
    }

    void DebugTurn()
    {
        const float DegreesPerPixel = 0.2f;
        var mouse = Mouse.current;
        if (!DebugTurning || mouse == null || !mouse.rightButton.isPressed) return;
        Vector2 by = mouse.delta.ReadValue() * DegreesPerPixel;
        if (by == Vector2.zero) return;
        _camera.Face(_camera.Pitch - by.y, _camera.Yaw + by.x);
    }
#endif
}
