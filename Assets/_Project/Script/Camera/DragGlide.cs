using UnityEngine;

// What a camera dragged by the player does when let go: it runs on at the drag's last speed and slows to a stop. The
// owner moves its own thing (a pivot, an angle) by the steps. The same feel wherever a view is dragged.
public struct DragGlide
{
    const float Damping = 5f;      // how fast it slows down, per second
    const float Sampling = 0.4f;   // weight of the newest frame in the release speed

    Vector3 _speed;

    public void Stop() => _speed = Vector3.zero;

    // As if let go at this speed, a second.
    public void Release(Vector3 speed) => _speed = speed;

    // While held: how far it was dragged this frame, nothing included. most: the furthest it may run on once let go.
    public void Drag(Vector3 step, float dt, float most = float.PositiveInfinity)
    {
        if (dt > 0f) _speed = Vector3.ClampMagnitude(Vector3.Lerp(_speed, step / dt, Sampling), most * Damping);
    }

    // While let go: how far it runs on this frame.
    public Vector3 Step(float dt)
    {
        if (_speed.sqrMagnitude <= 0.01f) return Vector3.zero;
        var step = _speed * dt;
        _speed *= Mathf.Exp(-Damping * dt);
        return step;
    }
}
