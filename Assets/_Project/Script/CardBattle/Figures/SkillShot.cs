using UnityEngine;

// The camera taken over for a skill's own shot and given back. In a battle a rig places the camera anew every frame, and
// where the rig has it is where the shot returns to; elsewhere that is where it was taken from. Whoever uses it places
// it in LateUpdate, after the rig (DefaultExecutionOrder 100).
public sealed class SkillShot
{
    CameraRig _rig;
    Vector3 _eye;
    Quaternion _rotation;
    float _fov, _distance;

    public Camera Camera { get; private set; }
    public bool On => Camera != null;
    // How the view it returns to looks at the field.
    public Quaternion Home => _rotation;
    public float HomeFov => _fov;

    // distance: how far off the view it returns to looks, when there is no rig to tell.
    public void Begin(Camera follow, float distance = 10f)
    {
        if (follow == null || On) return;
        Camera = follow;
        follow.TryGetComponent(out _rig);
        _eye = follow.transform.position;
        _rotation = follow.transform.rotation;
        _fov = follow.fieldOfView;
        _distance = distance;
    }

    // back: how far it is on its way home, 0 to 1.
    public void Place(Vector3 eye, Quaternion rotation, float fov, float back)
    {
        if (!On) return;
        var t = Camera.transform;
        Follow(t);
        t.SetPositionAndRotation(Vector3.Lerp(eye, _eye, back), Quaternion.Slerp(rotation, _rotation, back));
        Camera.fieldOfView = Mathf.Lerp(fov, _fov, back);
    }

    // The same, swinging home about what it looks at, so the way back never cuts through what lies between.
    public void Orbit(Vector3 focus, Vector3 offset, float fov, float back)
    {
        if (!On) return;
        var t = Camera.transform;
        Follow(t);
        Vector3 look = _eye + _rotation * Vector3.forward * _distance;
        focus = Vector3.Lerp(focus, look, back);
        offset = Vector3.Slerp(offset, _eye - look, back);
        t.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
        Camera.fieldOfView = Mathf.Lerp(fov, _fov, back);
    }

    void Follow(Transform camera)
    {
        if (_rig == null) return;
        (_eye, _rotation, _distance) = (camera.position, camera.rotation, _rig.Distance);
    }

    public void End()
    {
        if (!On) return;
        // A rig has already put it in its place for this frame; what was noted is a frame old.
        if (_rig == null || !_rig.isActiveAndEnabled) Camera.transform.SetPositionAndRotation(_eye, _rotation);
        Camera.fieldOfView = _fov;
        Camera = null;
    }
}
