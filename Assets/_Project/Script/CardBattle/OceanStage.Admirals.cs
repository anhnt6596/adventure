using UnityEngine;
using UnityEngine.UIElements;

// The three admirals to choose from, on the red carpet of the ship's dais: part of the ship, so they rock with her. They
// turn the short way to the chosen one, and come and go in the smoke the hounds use.
public sealed partial class OceanStage
{
    static readonly Vector3 Stand = new(0f, .214f, .125f);   // the middle of the carpet, in hold widths
    const float Ring = .86f;
    // The admirals' mockup's own units (their heights below) in the stage's.
    const float Tall = 1.12f / 1.4f;
    static readonly float[] Heights = { 1.7f, 1.375f, 1.9f };

    sealed class Candidate
    {
        public Transform Body, Root;
        public AdmiralFigure Figure;
        public SmokeBomb Smoke;
        public float Height, Size;
        public bool Here;
    }

    Candidate[] _admirals;
    Transform _company, _ring;
    float _turned;
    int _chosen;
    bool _here, _alone;

    // The one in front.
    public int Front => (_chosen % 3 + 3) % 3;
    public bool Settled => Mathf.Abs(_turned - _chosen * -120f) < 4f;
    public void Turn(int steps) => _chosen += steps;
    public void BringAdmirals() => _here = true;
    // The chosen one stays; the other two go up in smoke.
    public void LeaveAlone() => _alone = true;

    void BuildAdmirals(string[] models)
    {
        _company = Pivot(_ship, Stand);
        _company.localScale = Vector3.one / Width;
        _ring = Pivot(_company, Vector3.zero);
        _admirals = new Candidate[models.Length];
        for (int i = 0; i < _admirals.Length; i++)
        {
            var foot = Pivot(Pivot(_ring, Vector3.zero, new Vector3(0f, i * 120f, 0f)), new Vector3(0f, 0f, -Ring));
            var body = Pivot(foot, Vector3.zero);
            var root = Pivot(body, Vector3.zero);
            var figure = AdmiralFigure.Create(models[i], root);
            float size = Tall / (AdmiralFigure.Unit * figure.transform.localScale.x);
            root.localScale = Vector3.one * size;
            figure.StandHere();
            float height = Heights[i] * Tall;
            var smoke = SmokeBomb.Attach(body.gameObject, height);
            _admirals[i] = new Candidate
            {
                Body = body, Root = root, Figure = figure, Height = height, Size = size, Smoke = smoke
            };
            body.gameObject.SetActive(false);
        }
        _company.gameObject.SetActive(false);
    }

    void TurnAdmirals(float dt)
    {
        _company.gameObject.SetActive(_here);
        if (!_here) return;
        _turned += (_chosen * -120f - _turned) * (1f - Mathf.Exp(-dt * 7f));
        _ring.localRotation = Quaternion.Euler(0f, _turned, 0f);
        for (int i = 0; i < _admirals.Length; i++)
        {
            var a = _admirals[i];
            bool front = i == Front, here = front || !_alone;
            if (here != a.Here) a.Smoke.Show(a.Here = here);
            a.Body.localScale = Vector3.one * (front ? 1.06f : .94f);
            float away = Mathf.DeltaAngle(0f, i * 120f + _turned);   // those behind look out to the front too
            var (breath, lean) = a.Figure.Idle(_clock);
            a.Root.localRotation = Quaternion.Euler(0f, 180f - away * .85f, lean);
            a.Root.localScale = new Vector3(1f, 1f + breath, 1f) * a.Size;
        }
    }

    // Just over the head of the one in front, on the panel.
    public Vector2 OverFront(VisualElement root) => OnPanel(root, _admirals[Front], _admirals[Front].Height * 1.06f + .06f);

    Vector2 OnPanel(VisualElement root, Candidate a, float up) =>
        root.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, a.Body.position + Vector3.up * up, _view));

    // How many steps to turn to the admiral at a point of the panel; 0 when none is there or he is in front already.
    // The one whose middle is nearest across the screen: the front one's wide things never take a tap meant for those
    // behind him.
    public int StepsTo(VisualElement root, Vector2 point)
    {
        int hit = -1;
        float nearest = float.MaxValue;
        for (int i = 0; i < _admirals.Length; i++)
        {
            var a = _admirals[i];
            if (!a.Here) continue;
            Vector2 foot = OnPanel(root, a, 0f), head = OnPanel(root, a, a.Height);
            float tall = foot.y - head.y, away = Mathf.Abs(point.x - foot.x);
            if (point.y > foot.y + tall * .15f || point.y < head.y - tall * .15f || away > tall * .5f || away >= nearest) continue;
            (hit, nearest) = (i, away);
        }
        return hit < 0 ? 0 : ((hit - Front + 3) % 3) switch { 1 => 1, 2 => -1, _ => 0 };
    }
}
