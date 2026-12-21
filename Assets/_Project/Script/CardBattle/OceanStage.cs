using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class OceanStage : MonoBehaviour
{
    [SerializeField] Shader sea;
    [SerializeField] Vector3 highEye, sailingEye, deckEye, deckCenter;

    const float Width = 3.6f;
    Camera _view;
    Material _water;
    Mesh _surface;
    Transform _ship;
    float _started, _approach, _deck, _shake;
    readonly Transform[] _places = new Transform[3];
    float _rotation;
    int _selected;

    public void Open(Camera view)
    {
        _view = view;
        BattleIsland.Light(view);
        var water = new GameObject("Sea") { layer = BattleVisual.Layer };
        water.transform.SetParent(transform, false);
        water.transform.localPosition = Vector3.up * (DogShip.WaterY * Width);
        _surface = new Mesh { name = "Open sea" };
        _surface.vertices = new[]
        {
            new Vector3(-150f, 0f, -150f), new Vector3(-150f, 0f, 150f),
            new Vector3(150f, 0f, 150f), new Vector3(150f, 0f, -150f)
        };
        _surface.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        water.AddComponent<MeshFilter>().sharedMesh = _surface;
        _water = new Material(sea);
        _water.SetVector("_Area", new Vector4(200f, 200f, 1f, 1f));
        var renderer = water.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = _water;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _ship = DogShip.Create(transform, Width, BattleColors.PlayerStructure, Vector3.back).transform;
        _started = Time.unscaledTime;
        LateUpdate();
    }

    void OnDestroy()
    {
        if (_surface != null) Destroy(_surface);
        if (_water != null) Destroy(_water);
    }

    void LateUpdate()
    {
        if (_view == null || _ship == null) return;
        float elapsed = Time.unscaledTime - _started;
        var course = Vector3.back * (32f * (1f - Mathf.Exp(-elapsed * 0.05f)));
        _ship.localPosition = course + Vector3.up * (0.032f * Mathf.Sin(elapsed * 1.7f));
        _ship.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 1.1f) * 0.75f);
        var eye = Vector3.Lerp(Vector3.Lerp(highEye, sailingEye, _approach), deckEye, _deck);
        var focus = Vector3.Lerp(Vector3.up * 0.38f, deckCenter + Vector3.up * 0.35f, _deck);
        eye += new Vector3(Mathf.Sin(elapsed * 73f), Mathf.Cos(elapsed * 58f), 0f) * _shake;
        _view.fieldOfView = Mathf.Lerp(43f, 35f, _deck);
        _view.transform.SetPositionAndRotation(transform.position + course + eye, Quaternion.LookRotation(focus - eye));
        if (_places[0] == null) return;
        _rotation = Mathf.MoveTowardsAngle(_rotation, _selected * 120f, Time.unscaledDeltaTime * 320f);
        for (int index = 0; index < _places.Length; index++)
        {
            float angle = (index * 120f - _rotation) * Mathf.Deg2Rad;
            var place = _places[index];
            place.localPosition = (deckCenter + new Vector3(1.2f * Mathf.Sin(angle), 0f, -0.52f * Mathf.Cos(angle))) / Width;
            place.localRotation = Quaternion.Euler(0f, 180f + 14f * Mathf.Sin(angle), 0f);
        }
    }

    public void Arrange(string[] models)
    {
        for (int index = 0; index < models.Length; index++)
        {
            var place = new GameObject(models[index]) { layer = BattleVisual.Layer }.transform;
            place.SetParent(_ship, false);
            place.localScale = Vector3.one / Width;
            var figure = AdmiralFigure.Create(models[index], place);
            figure.Standing = true;
            figure.transform.localPosition = -figure.StandingOrigin;
            _places[index] = place;
        }
    }

    public bool Turning => Mathf.Abs(Mathf.DeltaAngle(_rotation, _selected * 120f)) > 0.1f;
    public void Select(int index) => _selected = index;
    public void Approach(float progress) => _approach = Mathf.SmoothStep(0f, 1f, progress);
    public void FocusDeck(float progress) => _deck = Mathf.SmoothStep(0f, 1f, progress);

    public void Solo()
    {
        for (int index = 0; index < _places.Length; index++)
            _places[index].gameObject.SetActive(index == _selected);
    }

    public Vector2 PanelPoint(VisualElement root, int index)
    {
        var world = _places[index].position + Vector3.up * 0.47f;
        return root.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, world, _view));
    }

    public async UniTask CannonSplash(VisualElement root, CancellationToken token)
    {
        var effects = new VisualElement { pickingMode = PickingMode.Ignore };
        effects.StretchToParentSize();
        root.Add(effects);
        var bits = new VisualElement[19];
        for (int index = 0; index < bits.Length; index++)
        {
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.style.position = Position.Absolute;
            part.style.width = part.style.height = index == 0 ? 34 : 12 + index % 4 * 5;
            part.style.backgroundColor = index == 0 ? (Color)new Color32(49, 40, 56, 255) :
                index % 2 == 0 ? Color.white : new Color32(154, 231, 255, 255);
            part.style.borderTopLeftRadius = part.style.borderTopRightRadius =
                part.style.borderBottomLeftRadius = part.style.borderBottomRightRadius = index == 0 ? 17 : 4;
            effects.Add(part);
            bits[index] = part;
        }
        try
        {
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < 1.25f)
            {
                float elapsed = Time.unscaledTime - start;
                float burst = (elapsed - 0.45f) / 0.8f;
                var hit = _ship.position + new Vector3(4.8f, DogShip.WaterY * Width, -1f);
                var center = root.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, hit, _view));
                bits[0].style.display = burst < 0f ? DisplayStyle.Flex : DisplayStyle.None;
                bits[0].style.left = center.x + (1f - elapsed / 0.45f) * 590f;
                bits[0].style.top = center.y - (1f - elapsed / 0.45f) * 740f;
                _shake = burst < 0f ? 0f : 0.12f * Mathf.Clamp01(1f - burst * 2f);
                for (int index = 1; index < bits.Length; index++)
                {
                    var part = bits[index];
                    part.style.opacity = burst < 0f ? 0f : Mathf.Clamp01((1f - burst) * 3f);
                    part.style.left = center.x + Mathf.Sin(index * 4.2f) * 155f * burst;
                    part.style.top = center.y - (320f + index % 5 * 155f) * burst * (1f - burst);
                }
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }
        }
        finally
        {
            _shake = 0f;
            effects.RemoveFromHierarchy();
        }
    }
}
