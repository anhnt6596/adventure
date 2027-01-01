using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The opening's stage: the dogs' ship at sea, shot at from the cats' island, and the choice of the first admiral on her
// fore deck, exactly as Docs/ui-mockups/opening.html draws it; its numbers are the mockup's (which counts z the other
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

    public static readonly Shot Sail = new(new(7.3f, 5.3f, -14.2f), new(.5f, .35f, -.2f), 38f);
    public static readonly Shot Lookout = new(new(.83f, 1f, -1.2f), new(-13.4f, -3.4f, -19.6f), 42f);
    public static readonly Shot Cannon = new(new(-28f, 6.8f, -43.2f), new(-52.5f, 2.6f, -48.4f), 36f);
    public static readonly Shot Orders = new(new(-3.2f, 1.45f, -6.8f), new(-1.6f, .7f, -2.8f), 36f);
    public static readonly Shot Choice = new(new(0f, .5f, -6.1f), new(0f, .86f, -1.8f), 40f);
    public static readonly Shot Reply = new(new(.8f, 1.5f, -6f), new(.05f, .45f, -2.7f), 33f);
    // What the camera passes on its way to the lookout, over the navigator's shoulder.
    public static readonly Vector3 OverShoulder = new(.2f, 3.1f, -8.5f);

    const float Width = 3.6f;                          // the ship's hold width
    const float SeaLevel = DogShip.WaterY * Width;
    const float FarClip = 250f;                        // the sky's clouds stand past the fog
    const float DescentTime = 6f, TurnFrom = 196f, TurnTo = 27f, DescentAway = 53f, DescentRise = 60f;
    const float Turned = -90f;                         // how far round the cats' island stands here from where it is in the battle

    [SerializeField] Shader vapour;

    uint _seed = 5;
    Camera _view;
    DogShip _dogs;
    Transform _ship, _navigator;
    float _clock, _shake;
    Swing _roll, _bob;   // what a shot landing close sets going

    Shot _goal = Sail;
    Vector3 _eye = Sail.Eye, _aim = Sail.Aim, _fromEye = Sail.Eye, _fromAim = Sail.Aim;
    Vector3? _past;
    float _fov = Sail.Fov, _fromFov = Sail.Fov, _moved, _moving;
    bool _descending, _warming;

    Mood _mood;
    float _moodAt, _yaw = 180f;
    Vector2 _left, _right;   // the navigator's arms: pitch, and out to the side

    // first: the first battle. It is one scene with this: the same island, and the same sun over the same side of it.
    public void Open(Camera view, string[] admirals, LevelDef first)
    {
        _view = view;
        BattleIsland.Light(view, null, first.sunAt, Turned);
        BattleSky.Behind(view, "Look/BattleSky");
        view.farClipPlane = FarClip;
        view.layerCullDistances = new float[32];   // the camera flies up to the island: none of its small things may come on as it nears
        var ship = DogShip.Create(transform, Width, BattleColors.PlayerStructure, Vector3.back, navigator: false);
        ship.SeatOfficers(null);   // who sits there is chosen here
        ship.Struck += hard => _shake = Mathf.Max(_shake, .035f * hard);
        _dogs = ship;
        _ship = ship.transform;
        _navigator = Pivot(_ship, DogShip.LookOut);
        _navigator.localScale = Vector3.one / Width;
        var navigator = BlockFigure.Create(f => NavigatorDog.Build(f, holding: false), _navigator, ModelScales.Of(TroopFigure.AnnouncerDog), "NavigatorDogFree");
        navigator.Posing += PoseNavigator;   // after her scarf's own
        BuildSea(BuildFort(first.island));
        BuildShot();
        BuildAdmirals(admirals);
        LateUpdate();
    }

    // Everything that comes in later, drawn once: its shaders and shapes would else be made ready in the middle of a
    // camera's flight, and halt it. Under something that hides the picture.
    public async UniTask WarmUp(CancellationToken token)
    {
        var away = new List<GameObject>();
        void Wake(GameObject part)
        {
            if (part.activeSelf) return;
            part.SetActive(true);
            away.Add(part);
        }
        Wake(_isle.gameObject);
        Wake(_company.gameObject);
        foreach (var a in _admirals) Wake(a.Body.gameObject);
        foreach (var puff in _puffs) Wake(puff.gameObject);
        Wake(_ball.gameObject);
        Spray(.3f);
        Wake(_sprayPiece);
        _warming = true;   // nothing moves, nor is put away again
        LightFar(true);
        const float All = 300f;
        _view.cullingMatrix = Matrix4x4.Ortho(-All, All, -All, All, -All, All) * _view.worldToCameraMatrix;
        try
        {
            for (int i = 0; i < 2; i++) await UniTask.Yield(PlayerLoopTiming.Update, token);   // a picture in between
        }
        finally
        {
            _warming = false;
            if (_view != null) _view.ResetCullingMatrix();
            foreach (var part in away)
                if (part != null) part.SetActive(false);
        }
    }

    // The sun's shadows fall a little way off only; with the island in sight, along the whole way to it, so that none come
    // on while the camera flies over. Back to the ship is a straight cut, where the change is not seen.
    const float FarShadows = 130f;
    UniversalRenderPipelineAsset _pipeline;
    float _nearShadows;

    void LightFar(bool far)
    {
        if (_pipeline == null)
        {
            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_pipeline == null) return;
            _nearShadows = _pipeline.shadowDistance;
        }
        float reach = far ? Mathf.Max(FarShadows, _nearShadows) : _nearShadows;
        if (_pipeline.shadowDistance != reach) _pipeline.shadowDistance = reach;
    }

    void LateUpdate()
    {
        if (_ship == null || _warming) return;
        float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
        _clock += dt;
        _shake *= Mathf.Exp(-dt * 3.2f);
        _roll.Step(4.2f, dt);
        _bob.Step(5f, dt);
        _ship.localPosition = Vector3.up * (.032f * Mathf.Sin(_clock * 1.7f) + _bob.At);
        _ship.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_clock * 1.1f) * .75f + _roll.At);
        Drift(dt);
        TurnAdmirals(dt);
        MoveFort();
        MoveNavigator(dt);
        MoveShot();
        MoveCamera();
        MoveClouds();
        ShowSea(dt);
        LightFar(_isle.gameObject.activeSelf && (_goal == Sail || _goal == Lookout || _goal == Cannon));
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
        _near = 0f;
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
        _near = float.MaxValue;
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
        _near = _clock;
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
        float facing = _mood switch { Mood.Startled or Mood.Point => -180f + Bearing, Mood.Salute => 190f, _ => 180f };
        _yaw = Mathf.MoveTowardsAngle(_yaw, facing, 480f * dt);
        float hop = _mood == Mood.Startled ? Mathf.Sin(Mathf.Min(1f, since / .34f) * Mathf.PI) * .07f : 0f;
        _navigator.localPosition = DogShip.LookOut + Vector3.up * Mathf.Max(0f, hop);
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
