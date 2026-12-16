using UnityEngine;

// Something dropped into the field: it starts high above where it was put and falls there, gathering speed, then
// the component goes.
public class FallIn : MonoBehaviour
{
    const float Height = 6f;
    const float Time = 0.5f;

    Vector3 _rest;
    float _t;

    void Awake()
    {
        _rest = transform.position;
        transform.position = _rest + Vector3.up * Height;
    }

    void Update()
    {
        _t = Mathf.Min(1f, _t + UnityEngine.Time.deltaTime / Time);
        transform.position = _rest + Vector3.up * Height * (1f - _t * _t);
        if (_t >= 1f) Destroy(this);
    }
}
