using System;
using UnityEngine;
using UnityEngine.InputSystem;

// The battle's camera, the only thing that places it. It looks at a spot on the ground from an angle and a distance.
// The battle sends it to a view (Go), which the player may take over on the way: a drag takes the spot, the wheel the
// distance, Q and E the turn, each at once, and the rest still gets there. Only what is shown on purpose is kept from
// the player's hand (Hold), until Release. A skill's own shot draws over it for its time (SkillShot, after it in
// LateUpdate). It moves on the real clock, so it comes to rest softly while the world stands still.
[RequireComponent(typeof(Camera))]
public class BattleCamera : MonoBehaviour
{
    public const float GoTime = 0.5f;      // seconds it trails where it is going; it never starts, turns or stops at once
    const float TurnStep = 45f, TurnSpeed = 8f;   // Q and E: to the next whole step, at their own quick pace
    const float KeySpeed = 12f;
    const float DragFrom = 12f;            // screen pixels a press must travel before it drags instead of tapping
    const float ZoomStep = 1.15f;          // distance factor per scroll notch
    const float Sharpness = 14f;           // per second: what is drawn eases to where it is; softens a drag or a wheel notch
    const float InView = 0.6f;             // share of the way from the middle of the view to its edge

    Camera _view;
    CardBattleConfig _config;
    Bounds _bounds;

    // Where it is, and where it is drawn, a few frames behind. Drag maths read the first, or the grabbed spot would
    // creep while the finger is still.
    Vector3 _at, _drawnAt;
    float _pitch, _yaw, _distance, _drawnDistance;

    // Where it is going: null for what is there already or was taken by the player.
    Func<Vector3?> _toAt;
    float? _toDistance;
    float _toPitch, _toYaw;
    bool _turned;       // the turn is the player's own
    bool _pastEdge;
    float _time = GoTime;
    Vector3 _aim, _speed;
    float _zoomSpeed, _pitchSpeed, _yawSpeed;

    DragGlide _glide;
    Vector2 _pressScreen;
    Vector3 _grab;      // the ground point the current press took hold of
    float _shake, _shakeTime, _shakeLeft;

    public Camera View => _view != null ? _view : _view = GetComponent<Camera>();
    public Vector3 At => _at;
    public float Pitch => _pitch;
    public float Yaw => _yaw;
    public float Distance => _distance;
    // It shows something on purpose: the player's hand does not move it.
    public bool Held { get; private set; }
    // The current press began on the field; it has become a drag.
    public bool Pressed { get; private set; }
    public bool Dragged { get; private set; }

    // bounds: the ground the view stays on.
    public void Open(CardBattleConfig config, Bounds bounds, Vector3 at, CameraView angle)
    {
        _config = config;
        _bounds = bounds;
        View.fieldOfView = config.cameraFov;
        View.farClipPlane = Mathf.Max(View.farClipPlane, config.cameraMaxDistance * 3f);
        Put(at, angle);
    }

    // ---------- the battle's side ----------

    // There at once.
    public void Put(Vector3 at, CameraView angle)
    {
        LetGo();
        _glide.Stop();
        Face(angle.pitch, angle.yaw);
        _distance = angle.distance;
        _at = Framed(at);
        Cut();
    }

    // On from where something else left the camera, looking the way it is about to: nothing moves.
    public void TakeOver()
    {
        LetGo();
        Vector3 at = transform.position + transform.forward * _distance;
        _at = new Vector3(at.x, 0f, at.z);
        enabled = true;
        Cut();
    }

    public void Go(Vector3 at, CameraView angle)
    {
        Go(at, angle.distance);
        FaceSoon(angle.pitch, angle.yaw);
    }

    // The angle kept.
    public void Go(Vector3 at) => Go(at, _distance);

    void Go(Vector3 at, float distance)
    {
        Head(() => at, distance, GoTime);
        Held = false;
    }

    // Kept on a spot that may move; null leaves it at the last one. pastEdge: it may lead off the map.
    public void Hold(Func<Vector3?> at, float distance, float time = GoTime)
    {
        Head(at, distance, time);
        Held = true;
    }

    // time 0: there at once, a cut.
    public void Hold(Vector3 at, CameraView angle, float time = GoTime, bool pastEdge = false)
    {
        Hold(() => at, angle.distance, time);
        FaceSoon(angle.pitch, angle.yaw);
        _pastEdge = pastEdge;
        if (time > 0f) return;
        Face(angle.pitch, angle.yaw);
        _distance = angle.distance;
        _at = pastEdge ? new Vector3(at.x, 0f, at.z) : Framed(at);
        Cut();
    }

    // Kept as it is, whatever it was on the way to.
    public void Stay()
    {
        LetGo();
        _glide.Stop();
        FaceSoon(_pitch, _yaw);
        Held = true;
    }

    // The player's again, sliding to a stop as after a drag.
    public void Release()
    {
        if (!Held) return;
        LetGo();
        _glide.Release(_speed);
    }

    // Moves the view just as far as it takes to have a spot well inside it; not at all when it is.
    public void BringIntoView(Vector3 at)
    {
        var (eye, rot) = Pose(_at, _distance);
        Vector3 to = Quaternion.Inverse(rot) * (at - eye);
        float tall = Mathf.Tan(_config.cameraFov * 0.5f * Mathf.Deg2Rad) * InView * to.z, wide = tall * View.aspect;
        var held = new Vector3(Mathf.Clamp(to.x, -wide, wide), Mathf.Clamp(to.y, -tall, tall), to.z);
        if (held == to) return;
        Vector3 ray = rot * held;
        _glide.Stop();
        _toAt = null;
        Move(at - (eye + ray * ((at.y - eye.y) / ray.y)));
    }

    // Dying away over its time; a lighter one does not cut a heavier one short.
    public void Shake(float size, float time)
    {
        if (_shakeLeft > 0f && _shake * (_shakeLeft / _shakeTime) > size) return;
        (_shake, _shakeTime, _shakeLeft) = (size, time, time);
    }

    public void Face(float pitch, float yaw)
    {
        FaceSoon(Mathf.Clamp(pitch, 5f, 89f), yaw);
        (_pitch, _yaw) = (_toPitch, _toYaw);
        _pitchSpeed = _yawSpeed = 0f;
    }

    void FaceSoon(float pitch, float yaw)
    {
        (_toPitch, _toYaw) = (pitch, Mathf.Repeat(yaw, 360f));
        _turned = false;
    }

    void Head(Func<Vector3?> at, float distance, float time)
    {
        (_toAt, _toDistance, _time) = (at, distance, time);
        _aim = _at;
        _speed = Vector3.zero;
        _zoomSpeed = 0f;
        _pastEdge = false;
        _glide.Stop();
    }

    void LetGo()
    {
        _toAt = null;
        _toDistance = null;
        _pastEdge = Held = false;
    }

    // ---------- the player's hand ----------

    // Once a frame while the player may move it. pointerFree: the pointer has nothing else in hand, such as a card.
    public void Hand(bool pointerFree, Func<Vector2, bool> overUi)
    {
        var pointer = Pointer.current;
        if (pointer != null && pointerFree) Drag(pointer, overUi);
        if (Held) return;

        var mouse = Mouse.current;
        float scroll = mouse != null ? mouse.scroll.ReadValue().y : 0f;
        if (scroll != 0f && (overUi == null || !overUi(mouse.position.ReadValue())))
        {
            _toDistance = null;
            _distance = Mathf.Clamp(_distance * Mathf.Pow(ZoomStep, -Mathf.Sign(scroll)), _config.cameraMinDistance, _config.cameraMaxDistance);
        }

        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.qKey.wasPressedThisFrame) Turn(-1f);
        if (kb.eKey.wasPressedThisFrame) Turn(1f);
        var way = new Vector3((kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f), 0f,
            (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
        if (way == Vector3.zero) return;
        _toAt = null;
        Move(Quaternion.Euler(0f, _yaw, 0f) * way.normalized * (KeySpeed * Time.unscaledDeltaTime));
    }

    void Turn(float way)
    {
        _toYaw = Mathf.Repeat((Mathf.Round(_toYaw / TurnStep) + way) * TurnStep, 360f);
        _turned = true;
    }

    // Measured on the ground under the pointer, so the grabbed spot stays under the finger.
    void Drag(Pointer pointer, Func<Vector2, bool> overUi)
    {
        Vector2 screen = pointer.position.ReadValue();
        if (pointer.press.wasPressedThisFrame)
        {
            Pressed = (overUi == null || !overUi(screen)) && Ground(screen, out _grab);
            _pressScreen = screen;
            _glide.Stop();
            Dragged = false;
        }
        else if (!pointer.press.isPressed || !Pressed)
        {
            if (pointer.press.wasReleasedThisFrame && !Dragged) _glide.Stop();
        }
        else if (Held) Pressed = Ground(screen, out _grab);   // released mid-press, it drags on from there
        else
        {
            if (!Dragged)
            {
                if ((screen - _pressScreen).sqrMagnitude <= DragFrom * DragFrom) return;
                Dragged = true;
                // On its way somewhere the ground has slid from under the finger: it takes hold here.
                if (_toAt != null && !Ground(screen, out _grab)) return;
            }
            _toAt = null;
            if (!Ground(screen, out Vector3 under)) return;
            var step = _grab - under;
            Move(step);
            _glide.Drag(step, Time.unscaledDeltaTime);
        }
    }

    // The ground under a screen point, seen from where the camera is rather than where it is drawn this frame.
    bool Ground(Vector2 screen, out Vector3 point)
    {
        point = default;
        var (pos, rot) = Pose(_at, _distance);
        var there = Matrix4x4.TRS(pos, rot, Vector3.one) * View.transform.worldToLocalMatrix;
        var ray = View.ScreenPointToRay(screen);
        ray = new Ray(there.MultiplyPoint3x4(ray.origin), there.MultiplyVector(ray.direction));
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float t)) return false;
        point = ray.GetPoint(t);
        return true;
    }

    // ---------- every frame ----------

    void LateUpdate()
    {
        if (_config == null) return;
        float dt = Time.unscaledDeltaTime;
        if (dt > 0f)
        {
            Swing(dt);
            Travel(dt);
        }
        float k = 1f - Mathf.Exp(-Sharpness * dt);
        _drawnAt = Vector3.Lerp(_drawnAt, _at, k);
        _drawnDistance = Mathf.Lerp(_drawnDistance, _distance, k);
        Draw();
    }

    void Swing(float dt)
    {
        _pitch = Mathf.SmoothDampAngle(_pitch, _toPitch, ref _pitchSpeed, _time, Mathf.Infinity, dt);
        if (_turned)
        {
            _yaw = Mathf.LerpAngle(_yaw, _toYaw, dt * TurnSpeed);
            _yawSpeed = 0f;
        }
        else _yaw = Mathf.SmoothDampAngle(_yaw, _toYaw, ref _yawSpeed, _time, Mathf.Infinity, dt);
    }

    void Travel(float dt)
    {
        if (_toDistance is float far)
        {
            _distance = Mathf.SmoothDamp(_distance, far, ref _zoomSpeed, _time, Mathf.Infinity, dt);
            if (!Held && Mathf.Abs(_distance - far) < 0.05f) _toDistance = null;
        }
        if (_toAt == null)
        {
            bool down = Pressed && Pointer.current != null && Pointer.current.press.isPressed;
            Move(down ? Vector3.zero : _glide.Step(dt));   // a zoom or a turn can push the view off the map too
            return;
        }
        if (_toAt() is Vector3 at) _aim = new Vector3(at.x, 0f, at.z);
        Vector3 before = _at, next = Vector3.SmoothDamp(_at, _aim, ref _speed, _time, Mathf.Infinity, dt);
        _at = _pastEdge ? next : Framed(next);
        // There by how fast it really moves, not by where it is: the map's edge may keep it short of the spot.
        if (!Held && _toDistance == null && Mathf.Abs(Mathf.DeltaAngle(_yaw, _toYaw)) < 0.5f && (_at - before).magnitude < 0.05f * dt)
            _toAt = null;
    }

    void Cut()
    {
        (_drawnAt, _drawnDistance) = (_at, _distance);
        Draw();
    }

    void Draw()
    {
        var (pos, rot) = Pose(_drawnAt, _drawnDistance);
        if (_shakeLeft > 0f)
        {
            _shakeLeft -= Time.deltaTime;
            pos += UnityEngine.Random.insideUnitSphere * (_shake * Mathf.Clamp01(_shakeLeft / _shakeTime));
        }
        transform.SetPositionAndRotation(pos, rot);
    }

    (Vector3 position, Quaternion rotation) Pose(Vector3 at, float distance)
    {
        var rot = Quaternion.Euler(_pitch, _yaw, 0f);
        return (at + rot * new Vector3(0f, 0f, -distance), rot);
    }

    void Move(Vector3 by) => _at = Framed(_at + by);

    // The spot moved, if need be, so the whole view stays on the map: the ground under each screen corner is kept
    // inside the bounds. A view wider than the map is centred on it.
    Vector3 Framed(Vector3 at)
    {
        at.y = 0f;
        if (_bounds.size == Vector3.zero) return at;
        var (eye, rot) = Pose(Vector3.zero, _distance);
        // The battle's own angle of view, not a skill shot's that has the camera for the moment.
        float tanV = Mathf.Tan(_config.cameraFov * 0.5f * Mathf.Deg2Rad), tanH = tanV * View.aspect;
        float minX = 0f, maxX = 0f, minZ = 0f, maxZ = 0f;
        for (int c = 0; c < 4; c++)
        {
            var ray = rot * new Vector3((c & 1) == 0 ? -tanH : tanH, (c & 2) == 0 ? -tanV : tanV, 1f);
            if (ray.y > -0.01f) ray.y = -0.01f;                  // a corner above the horizon: clamp to far ground
            Vector3 hit = eye + ray * (-eye.y / ray.y);
            minX = Mathf.Min(minX, hit.x); maxX = Mathf.Max(maxX, hit.x);
            minZ = Mathf.Min(minZ, hit.z); maxZ = Mathf.Max(maxZ, hit.z);
        }
        at.x = Fit(at.x, _bounds.min.x - minX, _bounds.max.x - maxX);
        at.z = Fit(at.z, _bounds.min.z - minZ, _bounds.max.z - maxZ);
        return at;
    }

    static float Fit(float v, float lo, float hi) => lo <= hi ? Mathf.Clamp(v, lo, hi) : (lo + hi) * 0.5f;
}
