using UnityEngine;
using UnityEngine.UIElements;

// The three admirals to choose from, on a round platform that rises out of the foredeck: part of the ship, so it rocks
// with her. It turns the short way to the chosen one; they come and go in the smoke the hounds use.
public sealed partial class OceanStage
{
    static readonly Vector3 Stand = new(0f, Deck, -2.95f / Width);   // in hold widths
    const float Ring = .86f, StandTop = .15f, RiseTime = .5f, Below = 2.2f;
    // The admirals' mockup's own units (their heights below) in the platform's, and in the figure's model.
    const float Tall = 1.12f / 1.4f, FigureUnit = .6175f;
    static readonly float[] Heights = { 1.7f, 1.375f, 1.9f }, Necks = { .75f, .75f, .6f };

    static readonly (float radius, float height, float y, int color)[] Discs =
    {
        (1.42f, .12f, .04f, 0x6f4127), (1.36f, .1f, .09f, 0xffc23c), (1.27f, .1f, .1f, 0x2f62b8),
        (.5f, .1f, .105f, 0xffc23c), (.4f, .1f, .11f, 0x2f62b8),
    };

    sealed class Candidate
    {
        public Transform Body, Root;
        public AdmiralFigure Figure;
        public SmokeBomb Smoke;
        public float Height;
        public bool Here;
        public Vector3 HeadAt;
        public Quaternion HeadTurn, PropTurn;
    }

    Candidate[] _admirals;
    Transform _platform, _ring;
    float _raised, _turned;
    int _chosen;
    bool _raising, _alone;

    // The one in front.
    public int Front => (_chosen % 3 + 3) % 3;
    public bool Settled => Mathf.Abs(_turned - _chosen * -120f) < 4f;
    public void Turn(int steps) => _chosen += steps;
    public void RaisePlatform() => _raising = true;
    // The chosen one stays; the other two go up in smoke.
    public void LeaveAlone() => _alone = true;

    void BuildAdmirals(string[] models)
    {
        _platform = Pivot(_ship, Stand);
        _platform.localScale = Vector3.one / Width;
        foreach (var (radius, height, y, color) in Discs)
        {
            var disc = Piece(_platform, Own(Disc(radius, height)), BlockFigure.Material(Rgb(color), true), true);
            disc.transform.localPosition = Vector3.up * y;
        }
        _ring = Pivot(_platform, Vector3.zero);
        _admirals = new Candidate[models.Length];
        for (int i = 0; i < _admirals.Length; i++)
        {
            var foot = Pivot(Pivot(_ring, Vector3.zero, new Vector3(0f, i * 120f, 0f)), new Vector3(0f, StandTop, -Ring));
            var body = Pivot(foot, Vector3.zero);
            var root = Pivot(body, Vector3.zero);
            root.localScale = Vector3.one * (Tall / FigureUnit);
            var figure = AdmiralFigure.Create(models[i], root);
            figure.StandImmediately();
            figure.transform.localPosition = -figure.StandingOrigin;
            float height = Heights[i] * Tall;
            var smoke = SmokeBomb.Attach(body.gameObject, height);
            _admirals[i] = new Candidate
            {
                Body = body, Root = root, Figure = figure, Height = height, Smoke = smoke,
                HeadAt = figure.HeadPiece.localPosition, HeadTurn = figure.HeadPiece.localRotation,
                PropTurn = figure.PropPiece != null ? figure.PropPiece.localRotation : Quaternion.identity
            };
            body.gameObject.SetActive(false);
        }
        _platform.gameObject.SetActive(false);
    }

    void TurnPlatform(float dt)
    {
        _raised = Mathf.MoveTowards(_raised, _raising ? 1f : 0f, dt / RiseTime);
        _platform.gameObject.SetActive(_raised > 0f);
        if (_raised <= 0f) return;
        float left = _raised - 1f, up = 1f + 2.2f * left * left * left + 1.2f * left * left;   // a small overshoot as it stops
        _platform.localPosition = Stand + Vector3.down * (Below / Width * (1f - up));
        _turned += (_chosen * -120f - _turned) * (1f - Mathf.Exp(-dt * 7f));
        _ring.localRotation = Quaternion.Euler(0f, _turned, 0f);
        for (int i = 0; i < _admirals.Length; i++)
        {
            var a = _admirals[i];
            bool front = i == Front, here = _raised > .7f && (front || !_alone);
            if (here != a.Here) a.Smoke.Show(a.Here = here);
            a.Body.localScale = Vector3.one * (front ? 1.06f : .94f);
            float away = Mathf.DeltaAngle(0f, i * 120f + _turned);   // those behind look out to the front too
            Idle(a, i, 180f - away * .85f);
        }
    }

    // Each one's standing idle, as in the admirals' mockup: the Chieftain nods, the Guild Master sways, Lady Frost
    // tilts her head and turns her parasol; all of them breathe.
    void Idle(Candidate a, int who, float yaw)
    {
        float breath = who == 0 ? .012f * Mathf.Sin(_clock * 1.4f) : (who == 1 ? .015f : .012f) * Mathf.Sin(_clock * 1.2f);
        a.Root.localRotation = Quaternion.Euler(0f, yaw, who == 1 ? 2.5f * Mathf.Sin(_clock * .9f) : 0f);
        a.Root.localScale = new Vector3(1f, 1f + breath, 1f) * (Tall / FigureUnit);
        if (who == 1) return;
        var tilt = who == 0 ? Quaternion.Euler(4f * Mathf.Sin(_clock * .9f), 0f, 0f) : Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(_clock * 1.2f));
        // The head's piece turns about its middle; the neck is below it.
        var neck = new Vector3(a.HeadAt.x, a.Figure.StandingOrigin.y + Necks[who] * FigureUnit, a.Figure.StandingOrigin.z);
        a.Figure.HeadPiece.localPosition = neck + tilt * (a.HeadAt - neck);
        a.Figure.HeadPiece.localRotation = tilt * a.HeadTurn;
        if (who == 2 && a.Figure.PropPiece != null)
            a.Figure.PropPiece.localRotation = a.PropTurn * Quaternion.Euler(0f, 5f * Mathf.Sin(_clock * .5f), 0f);
    }

    // Just over the head of the one in front, on the panel.
    public Vector2 OverFront(VisualElement root)
    {
        var a = _admirals[Front];
        var over = a.Body.position + Vector3.up * (a.Height * 1.06f + .06f);
        return root.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, over, _view));
    }

    // How many steps to turn to the admiral at a point of the panel; 0 when none is there or he is in front already.
    public int StepsTo(VisualElement root, Vector2 point)
    {
        var ray = _view.ViewportPointToRay(new Vector3(point.x / root.layout.width, 1f - point.y / root.layout.height, 0f));
        int hit = -1;
        float nearest = float.MaxValue;
        for (int i = 0; i < _admirals.Length; i++)
            foreach (var part in _admirals[i].Body.GetComponentsInChildren<Renderer>())
                if (part.bounds.IntersectRay(ray, out float distance) && distance < nearest) (hit, nearest) = (i, distance);
        return hit < 0 ? 0 : ((hit - Front + 3) % 3) switch { 1 => 1, 2 => -1, _ => 0 };
    }

    static Mesh Disc(float radius, float height)
    {
        const int Round = 32;
        var points = new Vector3[Round * 3 + 1];
        var normals = new Vector3[points.Length];
        var triangles = new int[Round * 9];
        points[^1] = Vector3.up * (height / 2f);
        normals[^1] = Vector3.up;
        for (int i = 0; i < Round; i++)
        {
            float a = i * Mathf.PI * 2f / Round;
            var way = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            points[i] = points[i + Round] = way * radius + Vector3.up * (height / 2f);
            points[i + Round * 2] = way * radius + Vector3.down * (height / 2f);
            normals[i] = Vector3.up;
            normals[i + Round] = normals[i + Round * 2] = way;
            int next = (i + 1) % Round, t = i * 9;
            (triangles[t], triangles[t + 1], triangles[t + 2]) = (points.Length - 1, i, next);
            (triangles[t + 3], triangles[t + 4], triangles[t + 5]) = (i + Round, i + Round * 2, next + Round);
            (triangles[t + 6], triangles[t + 7], triangles[t + 8]) = (next + Round, i + Round * 2, next + Round * 2);
        }
        return new Mesh { name = "Disc", vertices = points, normals = normals, triangles = triangles };
    }
}
