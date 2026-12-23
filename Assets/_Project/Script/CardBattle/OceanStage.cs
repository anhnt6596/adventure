using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// The opening's stage: the dogs' ship at sea, shot at from the cats' island, and the choice of the first admiral on her
// foredeck, exactly as Docs/ui-mockups/opening.html draws it; its numbers are the mockup's (which counts z the other
// way for the camera and the shots). OpeningSequence tells the story on it. The ship stays at the origin, bow to -z,
// and the sea runs past her. All of it keeps the stage's own clock, so nothing falls out of step on a slow machine.
public sealed partial class OceanStage : MonoBehaviour
{
    public enum Mood { Calm, Startled, Point, Salute }

    // Where the camera stands, what it looks at, and its angle.
    public sealed class Shot
    {
        public readonly Vector3 Eye, Aim;
        public readonly float Fov;
        public Shot(Vector3 eye, Vector3 aim, float fov) => (Eye, Aim, Fov) = (eye, aim, fov);
    }

    public static readonly Shot Sail = new(new(7f, 5.2f, -13.6f), new(.5f, .6f, -.2f), 38f);
    public static readonly Shot Lookout = new(new(.35f, 1.5f, -1.55f), new(-13.4f, -3.4f, -19.6f), 42f);
    public static readonly Shot Cannon = new(new(-30f, 5.6f, -44f), new(-52.5f, 1.9f, -48.2f), 36f);
    public static readonly Shot Orders = new(new(-.1f, 1.7f, -7.1f), new(-2.2f, .85f, -3.3f), 36f);
    public static readonly Shot Choice = new(new(0f, 1.75f, -8.7f), new(0f, .98f, -2.9f), 35f);
    public static readonly Shot Reply = new(new(.8f, 1.2f, -7.2f), new(.05f, .5f, -3.8f), 33f);
    // What the camera passes on its way to the lookout, over the navigator's shoulder.
    public static readonly Vector3 OverShoulder = new(.2f, 3.1f, -8.5f);

    const float Width = 3.6f, Deck = .02f;             // the ship's hold width, and her deck in hold widths
    const float SeaLevel = DogShip.WaterY * Width;
    const float FarClip = 250f;                        // the sky's clouds stand past the fog
    const float DescentTime = 6f, TurnFrom = 196f, TurnTo = 27f, DescentAway = 53f, DescentRise = 60f;
    static readonly Vector3 Sunward = new(9f, 16f, -8f);
    static readonly Vector3 Post = new(-.745f, Deck + .215f, -.86f);   // the navigator's, up the port bow turret, in hold widths

    [SerializeField] Shader sea, vapour;

    uint _seed = 5;
    Camera _view;
    Transform _ship, _navigator;
    float _clock, _shake;
    Swing _roll, _bob;   // what a shot landing close sets going

    Shot _goal = Sail;
    Vector3 _eye = Sail.Eye, _aim = Sail.Aim, _fromEye = Sail.Eye, _fromAim = Sail.Aim;
    Vector3? _past;
    float _fov = Sail.Fov, _fromFov = Sail.Fov, _moved, _moving;
    bool _descending;

    Mood _mood;
    float _moodAt, _yaw = 180f;
    Vector2 _left, _right;   // the navigator's arms: pitch, and out to the side

    // island: the first battle's, by its name in the island kit.
    public void Open(Camera view, string[] admirals, string island)
    {
        _view = view;
        BattleIsland.Light(view);
        BattleIsland.Sunny(view, 1f);
        BattleSky.Behind(view, "Look/Sky");
        RenderSettings.sun.transform.rotation = Quaternion.LookRotation(-Sunward);
        view.farClipPlane = FarClip;
        _ship = DogShip.Create(transform, Width, BattleColors.PlayerStructure, Vector3.back, navigator: false).transform;
        _navigator = Pivot(_ship, Post);
        _navigator.localScale = Vector3.one / Width;
        var navigator = BlockFigure.Create(f => NavigatorDog.Build(f, holding: false), _navigator, ModelScales.Of(TroopFigure.AnnouncerDog), "NavigatorDogFree");
        navigator.Posing += PoseNavigator;   // after her scarf's own
        BuildFort(island);
        BuildSea();
        BuildShot();
        BuildAdmirals(admirals);
        LateUpdate();
    }

    void LateUpdate()
    {
        if (_ship == null) return;
        float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
        _clock += dt;
        _shake *= Mathf.Exp(-dt * 3.2f);
        _roll.Step(4.2f, dt);
        _bob.Step(5f, dt);
        _ship.localPosition = Vector3.up * (.032f * Mathf.Sin(_clock * 1.7f) + _bob.At);
        _ship.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_clock * 1.1f) * .75f + _roll.At);
        Drift(dt);
        TurnPlatform(dt);
        MoveFort();
        MoveNavigator(dt);
        MoveShot();
        MoveCamera();
        MoveClouds();
        ShowSea();
    }

    // A rocking that dies away. A knock changes its speed, never its place, so it cannot jump.
    struct Swing
    {
        const float Fade = .9f;
        public float At;
        float _speed;

        public void Knock(float reach, float rate) => _speed += reach * rate;

        public void Step(float rate, float dt)
        {
            _speed -= (rate * rate * At + 2f * Fade * _speed) * dt;
            At += _speed * dt;
        }
    }

    // Cuts the shooting short, wherever it had got to, as the player skips to the choice.
    public void SkipShots()
    {
        Sight();
        _sailing = false;
        _way = 0f;
        foreach (var o in _passing) o.Gone = true;
        _fired = -9f;
        _struck = true;
    }

    // ---------- time ----------

    public async UniTask During(float seconds, Action<float> step, CancellationToken token)
    {
        float start = _clock;
        while (true)
        {
            float k = seconds > 0f ? Mathf.Clamp01((_clock - start) / seconds) : 1f;
            step?.Invoke(k);
            if (k >= 1f) return;
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
    }

    public UniTask Later(float seconds, CancellationToken token) => During(seconds, null, token);

    // ---------- the camera ----------

    // Down out of the sky and round the ship in one sweep: from over her wake, past her port side, to ahead of the bow.
    // One curve for coming down and one for turning, so the speed never jumps; the turn starts a little after, once the
    // clouds are aside. The distance shrinks by an even share, so the ship grows evenly in the picture.
    public async UniTask Descend(Action<float> step, CancellationToken token)
    {
        float away = Sail.Eye.magnitude, rise = Mathf.Asin(Sail.Eye.y / away) * Mathf.Rad2Deg;
        _descending = true;
        try
        {
            await During(DescentTime, k =>
            {
                _parted = k;
                step(k);
                float down = Ease(k), round = Mathf.Lerp(TurnFrom, TurnTo, Ease((k - .1f) / .9f)) * Mathf.Deg2Rad;
                float far = DescentAway * Mathf.Pow(away / DescentAway, down), up = Mathf.Lerp(DescentRise, rise, down) * Mathf.Deg2Rad;
                _eye = new Vector3(Mathf.Sin(round) * Mathf.Cos(up), Mathf.Sin(up), -Mathf.Cos(round) * Mathf.Cos(up)) * far;
                _aim = Sail.Aim * down;
                _fov = Mathf.Lerp(43f, Sail.Fov, down);
            }, token);
        }
        finally
        {
            _descending = false;
        }
        Look(Sail, 0f, null);
    }

    // Takes the camera to a shot (0 seconds: a straight cut); done once it has come to rest. Passing by a point, it
    // turns its head the short way round while it travels the curve.
    public async UniTask Travel(Shot shot, float seconds, CancellationToken token, Vector3? past = null)
    {
        if (_goal == shot && _clock - _moved >= _moving) return;
        Look(shot, seconds, past);
        await Later(seconds, token);
    }

    void Look(Shot shot, float seconds, Vector3? past)
    {
        (_goal, _past, _moved, _moving) = (shot, past, _clock, seconds);
        (_fromEye, _fromAim, _fromFov) = (_eye, _aim, _fov);
    }

    void MoveCamera()
    {
        if (!_descending)
        {
            float k = _moving > 0f ? Ease((_clock - _moved) / _moving) : 1f;
            if (_past is Vector3 past) Pan(past, k);
            else (_eye, _aim) = (Vector3.Lerp(_fromEye, _goal.Eye, k), Vector3.Lerp(_fromAim, _goal.Aim, k));
            _fov = Mathf.Lerp(_fromFov, _goal.Fov, k);
        }
        var eye = _eye + new Vector3(Mathf.Sin(_clock * .37f) * .12f + Mathf.Sin(_clock * 73f) * _shake,
            Mathf.Sin(_clock * .51f) * .06f + Mathf.Cos(_clock * 58f) * _shake, 0f);
        _view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(_aim - eye));
        _view.fieldOfView = _fov;
    }

    void Pan(Vector3 past, float k)
    {
        static (float turn, float up, float far) Facing(Vector3 way) =>
            (Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Mathf.Asin(way.y / way.magnitude), way.magnitude);
        var a = Facing(_fromAim - _fromEye);
        var b = Facing(_goal.Aim - _goal.Eye);
        float turn = Mathf.LerpAngle(a.turn, b.turn, k) * Mathf.Deg2Rad, up = Mathf.Lerp(a.up, b.up, k);
        _eye = _fromEye * ((1f - k) * (1f - k)) + past * (2f * k * (1f - k)) + _goal.Eye * (k * k);
        _aim = _eye + new Vector3(Mathf.Sin(turn) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(turn) * Mathf.Cos(up)) * Mathf.Lerp(a.far, b.far, k);
    }

    // ---------- the navigator ----------

    public void Act(Mood mood) => (_mood, _moodAt) = (mood, _clock);

    void MoveNavigator(float dt)
    {
        float since = _clock - _moodAt, k = Ease(since / .22f), sway = Mathf.Sin(_clock * 1.6f) * 4f;
        // Startled or pointing, she turns to the island the shot came from, and points with the arm on the camera's side.
        float facing = _mood switch { Mood.Startled or Mood.Point => -180f + Bearing, Mood.Salute => 168f, _ => 180f };
        _yaw = Mathf.MoveTowardsAngle(_yaw, facing, 480f * dt);
        float hop = _mood == Mood.Startled ? Mathf.Sin(Mathf.Min(1f, since / .34f) * Mathf.PI) * .07f : 0f;
        _navigator.localPosition = Post + Vector3.up * Mathf.Max(0f, hop);
        var (left, right, wide) = _mood switch
        {
            Mood.Startled => (-150f, -150f, 24f),
            Mood.Point => (-112f + 3f * Mathf.Sin(_clock * 7f), 8f, 8f),
            Mood.Salute => (4f, -128f, 34f),
            _ => (sway, -sway, 0f)
        };
        _left = Vector2.Lerp(_left, new Vector2(left, -wide), k);
        _right = Vector2.Lerp(_right, new Vector2(right, wide), k);
    }

    void PoseNavigator(BlockFigure figure)
    {
        figure.transform.localRotation = Quaternion.Euler(0f, _yaw, 0f);
        figure.ArmL.localRotation = Quaternion.Euler(_left.x, 0f, _left.y);
        figure.ArmR.localRotation = Quaternion.Euler(_right.x, 0f, _right.y);
    }

    // ---------- building ----------

    static float Ease(float k) => Mathf.SmoothStep(0f, 1f, k);

    // The mockup's own dice, thrown in its order, so every heap of cloud and drop of spray lies where it has it.
    float Roll(float from, float to)
    {
        _seed = unchecked(_seed * 1664525u + 1013904223u);
        return from + (to - from) * (_seed / 4294967296f);
    }

    static Transform Pivot(Transform parent, Vector3 at, Vector3 turn = default)
    {
        var pivot = new GameObject("Pivot") { layer = BattleVisual.Layer }.transform;
        pivot.SetParent(parent, false);
        pivot.SetLocalPositionAndRotation(at, Quaternion.Euler(turn));
        return pivot;
    }

    static Transform Block(Transform parent, Vector3 at, Vector3 size, Color color, Vector3 turn = default, bool still = false) =>
        BlockFigure.Cube(parent, at, size, color, turn, solo: true, takesShadows: still).transform;

    // The mockups give a colour as its linear albedo, which is what the block materials take.
    static Color Rgb(int hex) => Hex(hex).linear;
    static Color Hex(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
}
