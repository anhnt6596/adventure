using System.Collections.Generic;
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
    public const float Tall = 1.42f;       // its height, at scale 1
    const float RunSpeed = 4.3f / Tall;    // the ground its run was animated to cover, in heights a second
    const float TopPace = 2f;              // the most its legs are sped up
    public bool Running { get; set; }
    float _pace = 1f;
    public bool Still { get; set; }        // held as it is
    public bool Biting => _bite < .7f;
    public float BiteRate { get; set; } = 1f;
    // How far ahead of its middle its nose is, at scale 1: standing, and where a full leap's bite lands.
    const float Nose = 1.05f, Leap = 1.76f;
    float _short;   // how much short of a full leap this bite falls

    internal readonly List<FigureModel> Models = new List<FigureModel>();
    internal readonly List<Renderer> Boxes = new List<Renderer>();

    // At this speed, in its heights a second; standing at none.
    public void Run(float speed)
    {
        Running = speed > .01f;
        if (Running) _pace = Mathf.Clamp(speed / RunSpeed, .5f, TopPace);
    }

    // Each one called wears the next coat, so a pack is never all alike.
    static int _next;
    public static HoundFigure CreateNext(Transform parent, float scale) => Create((Coat)(_next++ % 3), parent, scale);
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
                var box = BlockFigure.Cube(root, Vector3.zero, Vector3.one, color, solo: true);
                dog.Boxes.Add(box);
                dog._parts[i] = box.transform;
            }
            else
            {
                var pivot = new GameObject(part.model) { layer = BattleVisual.Layer }.transform;
                pivot.SetParent(root, false);
                dog.Models.Add(AdmiralFigure.Model(part.model, pivot));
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
            if (!_smoke) _smoke = SmokeBomb.Attach(_visual, Tall * transform.lossyScale.y);
            _smoke.Show(visible);
        }
        else
        {
            if (_smoke) _smoke.gameObject.SetActive(false);
            _visual.SetActive(visible);
        }
    }

    // reach: how far ahead of its middle the bite is to land, at scale 1; what it bites may stand nearer than a full leap.
    public void Bite(float reach = Leap)
    {
        if (!Shown || _bite < .7f) return;
        _bite = 0f;
        _short = Leap - Mathf.Clamp(reach, Nose, Leap);
    }

    void Update()
    {
        if (Still || !_visual.activeSelf) return;
        _time += Time.deltaTime * Mathf.Lerp(1f, _pace, _stride);
        _bite += Time.deltaTime * BiteRate;
        _stride = Mathf.MoveTowards(_stride, Running ? 1f : 0f, Time.deltaTime * 9f);
        Pose();
    }

    void Pose()
    {
        float idle = Mathf.Repeat(_time, 3f);
        float run = Mathf.Repeat(_time, _motion.period) / _motion.period;
        float attack = Mathf.SmoothStep(0f, 1f, Mathf.Min(_bite, .7f - _bite) / .1f);
        // Out with the leap and home with it, as the bite was animated.
        float leap = SkillFx.Smooth(.14f, .34f, _bite) - SkillFx.Smooth(.45f, .69f, _bite);
        _visual.transform.localPosition = Vector3.back * (_short * leap);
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
