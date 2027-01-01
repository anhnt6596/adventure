using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// The island's camera flown by a scene instead of turned by the player, and the ship coming in to her berth.
public sealed partial class DogIsland
{
    // Round a point at a distance; the angles in degrees, the lens the height of its picture in degrees.
    public readonly struct View
    {
        public readonly Vector3 Aim;
        public readonly float Yaw, Pitch, Far, Lens;
        readonly bool _stands;

        public View(Vector3 aim, float yaw, float pitch, float far, float lens = 32f, bool stands = false) =>
            (Aim, Yaw, Pitch, Far, Lens, _stands) = (aim, yaw, pitch, far, lens, stands);

        // Standing at one point and looking at another: for flying close among things.
        public static View From(Vector3 eye, Vector3 look, float lens)
        {
            var way = look - eye;
            float far = way.magnitude;
            return new View(look, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Mathf.Asin(-way.y / far) * Mathf.Rad2Deg, far, lens, true);
        }

        // Part of the way from one to another, the eye on a straight way, or over what is between by so much at the middle.
        public static View Between(View from, View to, float k, float rise) =>
            From(Vector3.Lerp(from.Eye, to.Eye, k) + Vector3.up * (4f * rise * k * (1f - k)), Vector3.Lerp(from.Aim, to.Aim, k),
                Mathf.Lerp(from.Lens, to.Lens, k));

        public Vector3 Eye => Aim + Quaternion.Euler(Pitch, Yaw, 0f) * Vector3.back * Far;

        // For a page this many times too narrow: further off, or from where it stands with a wider lens.
        public View Fitted(float narrow) => _stands
            ? new View(Aim, Yaw, Pitch, Far, 2f * Mathf.Atan(Mathf.Tan(Lens * .5f * Mathf.Deg2Rad) * narrow) * Mathf.Rad2Deg)
            : new View(Aim, Yaw, Pitch, Far * narrow, Lens);
    }

    float Narrow
    {
        get
        {
            float aspect = _page == null ? 0f : _page.layout.width / _page.layout.height;
            return float.IsFinite(aspect) && aspect > 0f ? Mathf.Max(1f, 1.58f / aspect) : 1f;
        }
    }

    View _shot;   // fitted
    bool _directed;
    bool _staged;   // a scene has played on it: its cast stands there, the ship is turned
    Transform _berth;
    Vector3? _moored;

    // Where the player has the camera.
    public View Lobby => new(new Vector3(-2f, 5f, 0f), _yaw, _pitch, 119f * _zoom);

    // The camera is a scene's, standing here, until Release.
    public void Cut(View view)
    {
        Release(_second);
        Release(_pointer);
        ForgetFocus();
        if (!_directed) OpenSky(true);
        _directed = _staged = true;
        _shot = view.Fitted(Narrow);
    }

    public void Release()
    {
        _directed = false;
        OpenSky(false);
    }

    // Setting off and coming to rest softly.
    static float Soft(float t) => t * t * t * (t * (6f * t - 15f) + 10f);

    // From where it stands to a view, setting off and coming to rest softly, the eye on a straight way,
    // or over what is between by so much at the middle.
    public async UniTask Glide(View to, float seconds, CancellationToken token, float rise = 0f)
    {
        View from = _shot, end = to.Fitted(Narrow);
        await Over(seconds, token, t =>
        {
            float k = Soft(t);
            _shot = View.Between(from, end, k, rise);
        });
    }

    // A scene that sets the camera (Cut) and the rest itself, each frame, for so many seconds.
    public UniTask Play(float seconds, CancellationToken token, System.Action<float> step) =>
        Over(seconds, token, t => step(t * seconds));

    // The gull, there only while a scene flies her. Wings in two joints, left then right: inner, tip.
    Transform _scout;
    readonly Transform[] _wings = new Transform[4];

    void ReadScout(BinaryReader r, List<Transform> all)
    {
        _scout = all[r.ReadUInt16()];
        for (int i = 0; i < 4; i++) _wings[i] = all[r.ReadUInt16()];
        DismissScout();
    }

    public void DismissScout() => _scout.gameObject.SetActive(false);

    // beat: her wings up and down, -1 to 1; fold: 0 spread, 1 laid along her body.
    public void Scout(Vector3 at, Quaternion turn, float beat, float fold)
    {
        _scout.gameObject.SetActive(true);
        _scout.SetLocalPositionAndRotation(at, turn);
        for (int i = 0; i < 2; i++)
        {
            float k = i == 0 ? -1f : 1f, open = 1f - fold;
            _wings[2 * i].localRotation = Quaternion.Euler(0f, -k * 77f * fold, k * (7f + 29f * beat) * open);
            _wings[2 * i + 1].localRotation = Quaternion.Euler(0f, -k * 14f * fold, k * (-11.5f + 19.5f * beat) * open);
        }
    }

    // The elder, who stands before his house: where he is instead, facing that way.
    Transform _elder;
    public void Elder(Vector3 at, Vector3 facing) =>
        _elder.SetLocalPositionAndRotation(at, Quaternion.LookRotation(-facing));   // his nose is at -z

    public Vector3 Offshore { get; private set; }   // the ship, from her berth

    // Her wake, laid as she comes in, dying away once she lies there. FullWay: units a second, her pace far out.
    const float FullWay = 8f, WakeLife = 13f, ShipSize = 6f / 3.6f;   // the ship here (island.js, shipScale) against hers in battle
    ShipWake _wake;
    float _wasAway;

    void Wash(float dt)
    {
        if (_moored == null || !_sea || dt <= 0f) return;
        if (!_wake)
        {
            _wake = ShipWake.Create(_sea.transform, 0f, FullWay, WakeLife, ShipSize);
            _wake.Light(_sea.Lit);
            _wasAway = Offshore.x;
            // She has been under way for a while.
            const float step = .1f;
            if (_wasAway > 0f)
                for (float ago = WakeLife; ago > 0f; ago -= step) Sail(step, _wasAway + FullWay * ago, FullWay);
        }
        Sail(dt, Offshore.x, (_wasAway - Offshore.x) / dt);
        _wasAway = Offshore.x;
    }

    // Straight in, toward -x.
    void Sail(float dt, float away, float speed)
    {
        Vector3 berth = _moored.Value;
        _wake.Sail(dt, new Vector2(berth.x + away, berth.z), -90f, speed);
    }

    // The ship, home from sea, this far out from her berth.
    public void Moor(float away)
    {
        if (!_berth) return;
        if (_moored == null)
        {
            _moored = _berth.localPosition;
            _berth.localRotation *= Quaternion.Euler(0f, 180f, 0f);   // the bake has her with her stern to the island
        }
        Offshore = Vector3.right * away;
        _berth.localPosition = _moored.Value + Offshore;
    }

    // Cancelled with the token, and when the island is gone.
    async UniTask Over(float seconds, CancellationToken token, System.Action<float> step)
    {
        for (float t = 0f; ; t += Mathf.Min(Time.unscaledDeltaTime, .06f))
        {
            step(Mathf.Clamp01(t / seconds));
            if (t >= seconds) return;
            await UniTask.Yield(PlayerLoopTiming.Update, token);
            if (!this) throw new System.OperationCanceledException();
        }
    }
}
