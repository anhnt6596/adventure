using UnityEngine;

// The camera taken over for a skill's own shot and given back. In a battle BattleCamera places it anew every frame, and
// where that has it is where the shot returns to; elsewhere that is where it was taken from. Whoever uses it places
// it in LateUpdate, after BattleCamera (DefaultExecutionOrder 100). In a battle all of it runs slower meanwhile, the
// skill and those fighting alike.
public sealed class SkillShot
{
    const float Slow = .5f;   // the battle's speed during it, in times its own
    const float Fov = 40f;
    // Seconds from the skill leaving the admiral's hands to the cut to the battle's own view: it is seen on its way.
    public const float CutAfter = .09f;

    BattleCamera _rig;
    Vector3 _eye;
    Quaternion _rotation;
    float _fov;
    float _speed, _slowed;   // the battle's speed before, and during it

    public Camera Camera { get; private set; }
    public bool On => Camera != null;

    public void Begin(Camera follow)
    {
        if (follow == null || On) return;
        Camera = follow;
        follow.TryGetComponent(out _rig);
        _eye = follow.transform.position;
        _rotation = follow.transform.rotation;
        _fov = follow.fieldOfView;
        _speed = _slowed = Time.timeScale;
        if (_rig != null) Time.timeScale = _slowed = _speed * Slow;
    }

    // Low and close to an admiral, never quite still: it drifts round him from one place to the other (u, 0 to 1).
    // at: where he sits (world). focus, from it, and the places, from the focus: in the frame's axes, z ahead of him.
    public void Close(Transform frame, Vector3 at, Vector3 focus, Vector3 from, Vector3 to, float u)
    {
        if (!On) return;
        var t = Camera.transform;
        if (_rig != null) (_eye, _rotation) = (t.position, t.rotation);
        var offset = frame.TransformVector(Vector3.Lerp(from, to, u)) * Mathf.Max(1f, 1.48f / Camera.aspect);   // a narrow screen sees as much
        t.SetPositionAndRotation(at + frame.TransformVector(focus) + offset, Quaternion.LookRotation(-offset));
        Camera.fieldOfView = Fov;
    }

    public void End()
    {
        if (!On) return;
        // A rig has already put it in its place for this frame; what was noted is a frame old.
        if (_rig == null || !_rig.isActiveAndEnabled) Camera.transform.SetPositionAndRotation(_eye, _rotation);
        Camera.fieldOfView = _fov;
        Camera = null;
        if (Time.timeScale == _slowed) Time.timeScale = _speed;   // not when it was paused or set anew meanwhile
    }
}
