using UnityEngine;

// Rigid parts sampled in the same local frame as the admiral pieces.
public sealed class HoundFigure : MonoBehaviour
{
    public enum Coat { Ember, Flint, Patch }

    [System.Serializable]
    class Part
    {
        public string model, color;
        public float[] idle, run, bite;
    }

    [System.Serializable]
    class Motion
    {
        public Part[] parts;
        public float period;
    }

    static readonly Motion[] Clips = new Motion[3];
    Motion _motion;
    Transform[] _parts;
    GameObject _visual;
    SmokeBomb _smoke;
    float _time, _stride, _bite = 1f;
    public bool Running { get; set; }
    public bool Shown { get; private set; } = true;

    public static HoundFigure Create(Coat coat, Transform parent, float scale)
    {
        string name = "Hound" + coat;
        var motion = Clips[(int)coat] ??= JsonUtility.FromJson<Motion>(AssetService.Get<TextAsset>(ModelKey.Of(name)).text);
        var dog = new GameObject(name) { layer = BattleVisual.Layer }.AddComponent<HoundFigure>();
        dog.transform.SetParent(parent, false);
        dog.transform.localScale = Vector3.one * scale;
        dog._motion = motion;
        dog._time = (int)coat * .7f;
        dog._visual = new GameObject("Rig") { layer = BattleVisual.Layer };
        var root = dog._visual.transform;
        root.SetParent(dog.transform, false);
        dog._parts = new Transform[motion.parts.Length];
        for (int i = 0; i < motion.parts.Length; i++)
        {
            var part = motion.parts[i];
            if (string.IsNullOrEmpty(part.model))
            {
                ColorUtility.TryParseHtmlString(part.color, out var color);
                dog._parts[i] = BlockFigure.Cube(root, Vector3.zero, Vector3.one, color, solo: true).transform;
            }
            else
            {
                var pivot = new GameObject(part.model) { layer = BattleVisual.Layer }.transform;
                pivot.SetParent(root, false);
                AdmiralFigure.Model(part.model, pivot);
                dog._parts[i] = pivot;
            }
        }
        dog.Pose();
        return dog;
    }

    public void Show(bool visible, bool animate = true)
    {
        Shown = visible;
        _bite = 1f;
        if (animate)
        {
            if (!_smoke) _smoke = SmokeBomb.Attach(_visual, 1.42f * transform.lossyScale.y);
            _smoke.Show(visible);
        }
        else
        {
            if (_smoke) _smoke.gameObject.SetActive(false);
            _visual.SetActive(visible);
        }
    }

    public void Bite()
    {
        if (Shown && _bite >= .7f) _bite = 0f;
    }

    void Update()
    {
        if (!_visual.activeSelf) return;
        _time += Time.deltaTime;
        _bite += Time.deltaTime;
        _stride = Mathf.MoveTowards(_stride, Running ? 1f : 0f, Time.deltaTime * 9f);
        Pose();
    }

    void Pose()
    {
        float idle = Mathf.Repeat(_time, 3f);
        float run = Mathf.Repeat(_time, _motion.period) / _motion.period;
        float attack = Mathf.SmoothStep(0f, 1f, Mathf.Min(_bite, .7f - _bite) / .1f);
        for (int i = 0; i < _parts.Length; i++)
        {
            var t = _parts[i];
            var p = _motion.parts[i];
            Sample(t, p.idle, idle / 3f, 1f);
            if (idle > 2.75f) Sample(t, p.idle, 0f, Mathf.SmoothStep(0f, 1f, (idle - 2.75f) * 4f));
            if (_stride > 0f) Sample(t, p.run, run, _stride);
            if (attack > 0f) Sample(t, p.bite, _bite / .7f, attack);
        }
    }

    static void Sample(Transform t, float[] clip, float phase, float weight)
    {
        var pos = t.localPosition;
        var rot = t.localRotation;
        var size = t.localScale;
        float frame = phase * (clip.Length / 10 - 1);
        int index = Mathf.Min((int)frame, clip.Length / 10 - 2);
        AdmiralFigure.Set(t, clip, index, frame - index);
        if (weight >= 1f) return;
        t.SetLocalPositionAndRotation(Vector3.Lerp(pos, t.localPosition, weight), Quaternion.Slerp(rot, t.localRotation, weight));
        t.localScale = Vector3.Lerp(size, t.localScale, weight);
    }
}
