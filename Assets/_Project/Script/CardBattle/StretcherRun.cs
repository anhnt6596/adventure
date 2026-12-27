using System.Collections.Generic;
using UnityEngine;

// The fallen taken off between two rounds, up the ramp, over the fore deck and aft past the keep: two sailors run with
// the first on a stretcher, and there is only the one stretcher, so each of the others is dragged along by a leg. They
// keep to the side, clear of the squares, for the next round is being drawn up meanwhile. It is gone once they are.
[DefaultExecutionOrder(100)]   // after the figures have posed themselves, or each would turn the hurt one back upright
public sealed class StretcherRun : MonoBehaviour
{
    const float Pace = 2.8f;          // world units a second
    const float Apart = 1.25f;        // from the bearer in front to the one behind
    const float Follows = 1.5f;       // from one party's last to the next one's first
    const float FadeOver = 1f;        // the last stretch of the way, over which they go
    const float Hands = 0.16f, HandsUp = 0.255f;   // a sailor's hands: out from his middle, and off the deck
    const float LegBehind = 0.24f, LegUp = 0.2f;   // where the dragged one's feet are held
    static readonly Color Pole = new Color(0.45f, 0.27f, 0.13f), Cloth = new Color(0.93f, 0.89f, 0.78f);
    static readonly int FadeId = Shader.PropertyToID("_Fade");

    // One party: with a stretcher, or dragging.
    sealed class Party
    {
        public BlockFigure Lead, Rear, Hurt;
        public Transform Stretcher;    // null: dragged
        public Renderer[] Boards;
        public float Height, Behind;   // the hurt one's; how far back along the way the party starts
        public float Length => Rear != null ? Apart : LegBehind + Height;
    }

    readonly List<Party> _parties = new List<Party>();
    Vector3[] _way;
    const float StartsBack = 3.5f;    // they come in from this far out on the bridge
    float _length, _gone = -StartsBack;
    MaterialPropertyBlock _faded;

    public bool Done { get; private set; }

    // Over the head of the first one dragged, while he is well in the picture; null otherwise.
    public Vector3? Complaint
    {
        get
        {
            if (_parties.Count < 2) return null;
            var party = _parties[1];
            float at = _gone - party.Behind;
            return at > party.Length && at < _length - FadeOver ? party.Hurt.transform.position + Vector3.up * 0.5f : (Vector3?)null;
        }
    }

    public static StretcherRun Go(DogShip ship, IReadOnlyList<TroopFigure> hurt)
    {
        var run = new GameObject("Stretcher").AddComponent<StretcherRun>();
        run.transform.SetParent(ship.transform.parent, false);
        run._way = ship.WayAft;
        for (int i = 1; i < run._way.Length; i++) run._length += Vector3.Distance(run._way[i - 1], run._way[i]);
        run._faded = new MaterialPropertyBlock();
        float behind = 0f;
        for (int i = 0; i < hurt.Count; i++)
        {
            var party = new Party { Behind = behind, Height = ModelScales.Of(hurt[i]), Lead = run.Sailor() };
            party.Hurt = BlockFigure.Create(hurt[i], run.Spot(), party.Height);
            if (i == 0)
            {
                party.Rear = run.Sailor();
                party.Stretcher = run.Spot();
                party.Boards = new[]
                {
                    BlockFigure.Cube(party.Stretcher, new Vector3(-Hands, 0f, 0f), new Vector3(0.035f, 0.035f, Apart - 0.02f), Pole),
                    BlockFigure.Cube(party.Stretcher, new Vector3(Hands, 0f, 0f), new Vector3(0.035f, 0.035f, Apart - 0.02f), Pole),
                    BlockFigure.Cube(party.Stretcher, new Vector3(0f, -0.008f, 0f), new Vector3(2f * Hands - 0.04f, 0.02f, 0.8f), Cloth),
                };
            }
            run._parties.Add(party);
            behind += party.Length + Follows;
        }
        run.LateUpdate();
        return run;
    }

    Transform Spot()
    {
        var spot = new GameObject("Spot") { layer = BattleVisual.Layer }.transform;
        spot.SetParent(transform, false);
        return spot;
    }

    BlockFigure Sailor() => BlockFigure.Create(TroopFigure.PlainDog, Spot(), ModelScales.Of(TroopFigure.PlainDog));

    void LateUpdate()
    {
        _gone += Pace * Time.deltaTime;
        Done = true;
        foreach (var party in _parties)
        {
            float at = _gone - party.Behind;
            Done &= at >= _length;
            float shown = Shown(at);
            Walk(party.Lead, at);
            if (party.Stretcher != null) Carry(party, at);
            else Drag(party, at);
            foreach (var one in new[] { party.Lead, party.Rear, party.Hurt })
            {
                if (one == null) continue;
                one.transform.parent.gameObject.SetActive(shown > 0f);
                one.Fade = shown;
            }
        }
        if (Done) Destroy(gameObject);
    }

    float Shown(float at) => Mathf.Clamp01((_length - at) / FadeOver);

    void Carry(Party party, float at)
    {
        Walk(party.Rear, at - Apart);
        Arms(party.Lead, 28f);
        Arms(party.Rear, -28f);
        Vector3 up = Vector3.up * (HandsUp + 0.008f * Mathf.Sin(at * 5f));
        Vector3 front = On(at, out _) + up, back = On(at - Apart, out _) + up;
        Vector3 along = (front - back).normalized, middle = (front + back) * 0.5f;
        party.Stretcher.SetPositionAndRotation(middle, Quaternion.LookRotation(along));
        Vector3 lift = Vector3.up * (party.Hurt.LieLift * party.Height + 0.01f);
        Lie(party.Hurt, middle + along * (party.Height * 0.5f) + lift, -along);
        float shown = Shown(at);
        party.Stretcher.gameObject.SetActive(shown > 0f);
        _faded.SetFloat(FadeId, shown);
        foreach (var board in party.Boards) board.SetPropertyBlock(_faded);
    }

    void Drag(Party party, float at)
    {
        if (party.Lead.ArmR != null) party.Lead.ArmR.localRotation = Quaternion.Euler(48f, 0f, 0f);
        float bump = 0.01f * (1f + Mathf.Sin(at * 5f));
        Vector3 feet = On(at - LegBehind, out _) + Vector3.up * LegUp;
        Vector3 head = On(at - LegBehind - party.Height, out _) + Vector3.up * (0.2f * party.Height + bump);
        Lie(party.Hurt, feet, (head - feet).normalized);
        // His arms trail behind his head.
        if (party.Hurt.ArmL != null) party.Hurt.ArmL.localRotation = Quaternion.Euler(-172f, 0f, -14f);
        if (party.Hurt.ArmR != null) party.Hurt.ArmR.localRotation = Quaternion.Euler(-172f, 0f, 14f);
    }

    void Walk(BlockFigure one, float at)
    {
        one.transform.parent.position = On(at, out Vector3 way);
        one.Aim(way);
        one.Moving = way * Pace;
    }

    static void Arms(BlockFigure one, float swing) =>
        one.ArmL.localRotation = one.ArmR.localRotation = Quaternion.Euler(swing, 0f, 0f);

    // Flat on its back, from its feet toward its head.
    static void Lie(BlockFigure one, Vector3 feet, Vector3 toHead)
    {
        Vector3 across = Vector3.Cross(Vector3.up, -toHead);
        one.transform.SetPositionAndRotation(feet, Quaternion.LookRotation(Vector3.Cross(across, toHead), toHead));
    }

    // So far along the way, and which way it goes there; before its start, straight on back from it.
    Vector3 On(float at, out Vector3 way)
    {
        for (int i = 1; ; i++)
        {
            Vector3 leg = _way[i] - _way[i - 1];
            float length = leg.magnitude;
            way = leg / length;
            if (at < length || i == _way.Length - 1) return _way[i - 1] + way * Mathf.Min(at, length);
            at -= length;
        }
    }
}
