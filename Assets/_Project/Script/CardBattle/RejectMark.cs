using UnityEngine;

// A red X on the ground where a card could not be placed: pops in, holds, then shrinks away.
public class RejectMark : MonoBehaviour
{
    const float Life = 0.6f;
    const float Size = 1.2f;
    static readonly Color Red = new Color(1f, 0.15f, 0.15f);

    float _age;

    public static void Show(Vector3 at)
    {
        var go = new GameObject("RejectMark");
        go.transform.position = at + Vector3.up * 0.05f;
        go.AddComponent<RejectMark>();
        Bar(go.transform, 45f);
        Bar(go.transform, -45f);
    }

    static void Bar(Transform parent, float yaw)
    {
        var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bar.GetComponent<Collider>());
        bar.layer = BattleVisual.Layer;
        bar.transform.SetParent(parent, false);
        bar.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        bar.transform.localScale = new Vector3(Size, 0.05f, Size * 0.18f);
        BattleVisual.Recolor(bar, Red);
    }

    void Update()
    {
        _age += Time.unscaledDeltaTime;
        float t = _age / Life;
        if (t >= 1f) { Destroy(gameObject); return; }

        float scale;
        if (t < 0.2f) scale = Mathf.Lerp(0.4f, 1.15f, t / 0.2f);
        else if (t < 0.65f) scale = Mathf.Lerp(1.15f, 1f, (t - 0.2f) / 0.45f);
        else scale = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.65f) / 0.35f);
        transform.localScale = Vector3.one * scale;
    }
}
