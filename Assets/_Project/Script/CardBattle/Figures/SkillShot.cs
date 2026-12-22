using UnityEngine;

// The camera taken over for a skill's own shot and given back. In a battle a rig places the camera anew every frame, and
// where the rig has it is where the shot returns to; elsewhere that is where it was taken from. Whoever uses it places
// it in LateUpdate, after the rig (DefaultExecutionOrder 100).
public sealed class SkillShot
{
    CameraRig _rig;
    Vector3 _eye;
    Quaternion _rotation;
    float _fov;

    public Camera Camera { get; private set; }
    public bool On => Camera != null;
    // How the view it returns to looks at the field.
    public Quaternion Home => _rotation;
    public float HomeFov => _fov;

    public void Begin(Camera follow)
    {
        if (follow == null || On) return;
        Camera = follow;
        follow.TryGetComponent(out _rig);
        _eye = follow.transform.position;
        _rotation = follow.transform.rotation;
        _fov = follow.fieldOfView;
    }

    // back: how far it is on its way home, 0 to 1.
    public void Place(Vector3 eye, Quaternion rotation, float fov, float back)
    {
        if (!On) return;
        var t = Camera.transform;
        if (_rig != null) (_eye, _rotation) = (t.position, t.rotation);
        t.SetPositionAndRotation(Vector3.Lerp(eye, _eye, back), Quaternion.Slerp(rotation, _rotation, back));
        Camera.fieldOfView = Mathf.Lerp(fov, _fov, back);
    }

    public void End()
    {
        if (!On) return;
        Camera.transform.SetPositionAndRotation(_eye, _rotation);
        Camera.fieldOfView = _fov;
        Camera = null;
    }
}
