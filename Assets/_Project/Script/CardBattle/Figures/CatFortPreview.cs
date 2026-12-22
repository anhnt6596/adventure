using UnityEngine;

// Gallery playback of cat-forts.js. The FBX contains the seated pose, with a separate
// mesh for each joint. The practice shield belongs only to the demonstration.
public sealed class CatFortPreview
{
    public static readonly string[] Labels =
    {
        "Quán Mèo May Mắn", "Chợ Cá Cờ", "Hải đăng Đuôi Sọc",
        "Boss · Điện Hoa Mai", "Boss · Tàu Mắt Đen", "Boss · Đền Mặt Trời",
        "Cối Xay Gió", "Tiệm Sushi", "Nhà Nấm Đỏ",
        "Boss · Cung Trăng", "Boss · Lò Rèn", "Boss · Vườn Anh Đào",
        "Trạm Khinh Khí Cầu", "Tàu Ngầm Cá Vàng", "Ga Hơi Nước",
        "Boss · Điện Băng", "Boss · Rương Báu", "Boss · Bạch Tuộc"
    };

    readonly Transform _seat, _body, _head, _leftLeg, _rightLeg, _leftArm, _rightArm;
    readonly Transform _wheel, _balloon, _scope, _shield;
    readonly Vector3 _balloonHome;
    float _elapsed = -1f;
    public bool HasBoss => _body != null;
    public bool Deployed => _elapsed >= 0f;
    public Vector3 Focus => _body.position + Vector3.up * .5f;
    public float CameraTurn { get; private set; }

    public CatFortPreview(Transform parent, int number)
    {
        // Coral paint in the mockup, authored in linear RGB like Figure's vertex colours.
        Color coral = new Color32(0xf4, 0x49, 0x36, 255);
        var model = FigureModel.Spawn($"CatFort{number:00}", parent, coral.linear);
        if (model == null) return;
        _wheel = model.Part("Windmill");
        _scope = model.Part("Periscope");
        _balloon = model.Part("Balloon");
        if (_balloon != null) _balloonHome = _balloon.localPosition;
        _seat = model.Part("BossSeat");
        if (_seat == null) return;
        _body = model.Part("Body");
        _head = model.Part("Head");
        _leftLeg = model.Part("LegL");
        _rightLeg = model.Part("LegR");
        _leftArm = model.Part("ArmL");
        _rightArm = model.Part("ArmR");
        var target = FigureModel.Spawn("CatFortShield", model.Part("ShieldAt"), coral.linear);
        if (target != null)
        {
            _shield = target.transform;
            _shield.gameObject.SetActive(false);
        }
        Tick(0f);
    }

    public void Toggle()
    {
        _elapsed = Deployed ? -1f : 0f;
        if (_shield != null) _shield.gameObject.SetActive(Deployed);
        Tick(0f);
    }

    public void Tick(float dt)
    {
        CameraTurn = 0f;
        float time = Time.time;
        if (_wheel != null) _wheel.localRotation = Quaternion.Euler(0, 0, time * .62f * Mathf.Rad2Deg);
        if (_balloon != null) _balloon.localPosition = _balloonHome + Vector3.up * (.07f * Mathf.Sin(time * 1.9f));
        if (_scope != null) _scope.localRotation = Quaternion.Euler(0, Mathf.Sin(time * 1.35f) * .92f * Mathf.Rad2Deg, 0);
        if (!HasBoss) return;

        if (Deployed)
        {
            // Same sweep as the HTML, keeping the shield out of the way of the strike.
            float Turn(float t) => Mathf.SmoothStep(0, .86f * Mathf.Rad2Deg, (t - 1f) / 3f);
            CameraTurn = Turn(_elapsed + dt) - Turn(_elapsed);
            _elapsed += dt;
        }
        float rise = Mathf.Clamp01(_elapsed / .46f);
        float jump = Mathf.Clamp01((_elapsed - .46f) / .46f);
        float run = Mathf.Max(0, _elapsed - .92f);
        const float speed = 2.55f, travel = 8.5f;
        float distance = Mathf.Min(travel, run * speed);
        float attack = run - travel / speed;
        float swing = attack > 0 ? 0 : Mathf.Sin(run * 14);
        float lunge = attack > 0 ? Mathf.Max(0, Mathf.Sin(attack * 6)) : 0;
        float y = .39f * rise - .4f * jump + 1.24f * jump * (1 - jump)
                  - .98f * Mathf.Clamp01(distance / 1.45f) + Mathf.Abs(swing) * .085f + .018f * Mathf.Sin(time * 3);
        _body.localPosition = _seat.localPosition + new Vector3(0, y, -.7f * jump - distance - .36f * lunge);
        float lean = .14f * (1 - rise) - .22f * jump - .34f * lunge;
        _body.localRotation = Tilt(lean);
        _head.localRotation = Quaternion.Euler(-lean * Mathf.Rad2Deg, Mathf.Sin(time * 1.65f) * (1 - rise) * .16f * Mathf.Rad2Deg, 0);
        float arms = -.95f * rise + 1.67f * lunge + .4f * Mathf.Sin(jump * Mathf.PI);
        _leftLeg.localRotation = Tilt(-1.48f * rise - .79f * swing);
        _rightLeg.localRotation = Tilt(-1.48f * rise + .79f * swing);
        _leftArm.localRotation = Tilt(arms + .86f * swing);
        _rightArm.localRotation = Tilt(arms - .86f * swing);
        if (_shield != null) _shield.localRotation = Tilt(-.21f * Mathf.Clamp01((lunge - .7f) / .3f));
    }

    static Quaternion Tilt(float radians) => Quaternion.AngleAxis(radians * Mathf.Rad2Deg, Vector3.right);
}
