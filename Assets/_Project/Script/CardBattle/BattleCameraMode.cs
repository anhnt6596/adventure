using UnityEngine;

// The battle camera eases toward its pivot and distance over a few frames: enough to soften a drag or a wheel
// notch, short enough that the field still feels held. Drag maths must not read this eased pose; it uses Target,
// where the camera is heading, or the grabbed spot would creep while the finger is still.
public class BattleCameraMode : ICameraMode
{
    const float Sharpness = 14f;   // per second; higher follows tighter

    Vector3 _pivot;
    float _distance;

    public static (Vector3 position, Quaternion rotation) Target(CameraRig rig)
    {
        var rot = Quaternion.Euler(rig.Pitch, rig.Yaw, 0f);
        return (rig.Pivot + rot * new Vector3(0f, 0f, -rig.Distance), rot);
    }

    public void Enter(CameraRig rig)
    {
        _pivot = rig.Pivot;
        _distance = rig.Distance;
    }

    public (Vector3 position, Quaternion rotation) Solve(CameraRig rig, float dt)
    {
        float k = dt > 0f ? 1f - Mathf.Exp(-Sharpness * dt) : 1f;
        _pivot = Vector3.Lerp(_pivot, rig.Pivot, k);
        _distance = Mathf.Lerp(_distance, rig.Distance, k);

        var rot = Quaternion.Euler(rig.Pitch, rig.Yaw, 0f);
        return (_pivot + rot * new Vector3(0f, 0f, -_distance), rot);
    }
}
