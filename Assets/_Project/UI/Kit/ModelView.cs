using UnityEngine;
using UnityEngine.UIElements;

// A card's model in 3D, turned round by dragging across it; let go, it turns on and slows to a stop. A tap has it show
// one of its moves (FigureMoves).
public sealed class ModelView : VisualElement
{
    const int Width = 1200, Height = 1100;
    const float Fov = 26f, Margin = 1.02f;
    const float Room = 1.257f;     // how much taller the picture is than what is framed: a weapon swung wide is not cut at its edge
    const float DegreesPerPixel = .45f;
    const float Friction = 3.5f;   // how fast the turn dies out once let go, a second

    const float TapSlop = 12f;     // a press that wanders no further is a tap

    readonly Image _picture;
    ModelStudio _studio;
    Transform _table;
    string _shown;
    FigureMoves _moves;
    float _yaw, _speed, _wandered;
    int _pointer = -1;

    public ModelView()
    {
        _picture = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
        _picture.StretchToParentSize();
        Add(_picture);
        RegisterCallback<PointerDownEvent>(e =>
        {
            if (_pointer >= 0 || _table == null) return;
            _pointer = e.pointerId;
            _speed = _wandered = 0f;
            this.CapturePointer(_pointer);
            e.StopPropagation();
        });
        RegisterCallback<PointerMoveEvent>(e =>
        {
            if (e.pointerId != _pointer) return;
            _wandered += ((Vector2)e.deltaPosition).magnitude;
            float turn = -e.deltaPosition.x * DegreesPerPixel;
            _yaw += turn;
            _speed = Mathf.Lerp(_speed, turn / Mathf.Max(.004f, Time.unscaledDeltaTime), .4f);
        });
        RegisterCallback<PointerUpEvent>(e =>
        {
            if (e.pointerId != _pointer) return;
            this.ReleasePointer(_pointer);
            if (_wandered > TapSlop) return;
            _speed = 0f;
            if (_moves != null) _moves.Play();
        });
        RegisterCallback<PointerCaptureOutEvent>(_ => _pointer = -1);
        RegisterCallback<DetachFromPanelEvent>(_ => Clear3D());
        schedule.Execute(Turn).Every(Kit.EachFrame);
    }

    // Puts the card's model up, unless it is up already; false when it has none. lit: off, it stands in the grey of a
    // card not had yet.
    public bool Show(CardDef card, bool lit)
    {
        _picture.tintColor = lit ? Color.white : Color.gray;
        if (_shown == card.id && _studio != null) return true;
        Clear3D();
        if (!ModelStudio.Supported) return false;
        var studio = new ModelStudio("Card model", 830f, Width, Height);
        var table = new GameObject("Table") { layer = BattleVisual.Layer }.transform;
        table.SetParent(studio.Stage, false);
        if (!CardPortrait.BuildModel(card, table, out var bounds, out float yaw, out float rise))
        {
            studio.Dispose();
            return false;
        }
        _studio = studio;
        _table = table;
        _shown = card.id;
        _yaw = yaw;
        _speed = 0f;
        // It turns about its own middle, and has room to: framed by how far it reaches on every side.
        Vector3 middle = bounds.center;
        foreach (Transform part in table) part.position -= new Vector3(middle.x - table.position.x, 0f, middle.z - table.position.z);
        middle = new Vector3(table.position.x, middle.y, table.position.z);
        float round = Mathf.Max(bounds.extents.x, bounds.extents.z) * Height / Width;
        float distance = Mathf.Max(bounds.extents.y, round) * Margin / Mathf.Tan(Fov * .5f * Mathf.Deg2Rad) + round;
        distance *= Room;
        var cam = studio.Camera;
        cam.fieldOfView = Fov;
        cam.farClipPlane = distance * 3f;
        float tilt = rise * Mathf.Deg2Rad;
        cam.transform.position = middle + new Vector3(0f, Mathf.Sin(tilt), -Mathf.Cos(tilt)) * distance;
        cam.transform.LookAt(middle);
        _moves = FigureMoves.Of(card, table);
        _picture.image = studio.Picture;
        Turn();
        return true;
    }

    void Turn()
    {
        if (_table == null) return;
        if (_pointer < 0)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            _yaw += _speed * dt;
            _speed *= Mathf.Exp(-Friction * dt);
        }
        _table.localRotation = Quaternion.Euler(0f, _yaw, 0f);
    }

    public void Clear3D()
    {
        _picture.image = null;
        _studio?.Dispose();
        _studio = null;
        _table = null;
        _moves = null;
        _shown = null;
    }
}
