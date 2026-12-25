using System;
using UnityEditor;
using UnityEngine;

// Dev tool, during a match: the battle's camera angles, each looked at, moved until it is right and saved into the
// config. The numbers shown are the camera's as it stands, however it was moved.
public class CameraCheatWindow : EditorWindow
{
    static readonly string[] Names = { "Opening", "Drawing up", "Fight", "Enemy base falls" };   // in the order of BattleView

    BattleView _view = BattleView.Forming;
    CardBattleMatch _match;
    MatchState _state;
    float _scaleBefore = 1f;
    bool _still;

    [MenuItem("DogvsCat/Cheats/Camera")]
    static void Open() => GetWindow<CameraCheatWindow>("Camera");

    void OnInspectorUpdate() => Repaint();

    void OnDisable()
    {
        Still(false);
        if (_match != null) _match.DebugTurning = false;
    }

    void Still(bool on)
    {
        if (on == _still) return;
        _still = on;
        if (!EditorApplication.isPlaying) return;
        if (on) _scaleBefore = Time.timeScale;
        Time.timeScale = on ? 0f : _scaleBefore;
    }

    void OnGUI()
    {
        var hud = EditorApplication.isPlaying ? FindFirstObjectByType<CardBattleHUD>() : null;
        _match = hud != null ? hud.Match : null;
        if (_match == null || !_match.CameraFree)
        {
            Still(false);
            EditorGUILayout.HelpBox("Play a match, and wait for the ship to be in, to use this.", MessageType.Info);
            return;
        }
        _match.DebugTurning = true;
        if (_state != _match.State)
        {
            // The part of the battle that is on is the one being looked at.
            _state = _match.State;
            _view = _match.Formation ? _state == MatchState.Forming ? BattleView.Forming : BattleView.Fight : BattleView.Opening;
        }
        var config = hud.Config;

        EditorGUILayout.LabelField("Angle (press to go to the saved one)", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        int picked = GUILayout.SelectionGrid((int)_view, Names, 2, GUILayout.Height(84));
        if (EditorGUI.EndChangeCheck())
        {
            _view = (BattleView)picked;
            _match.DebugSetView(_view, config.ViewOf(_view));
        }
        EditorGUILayout.HelpBox("While drawing up, press the angle first to free the camera. In the Game view: left drag moves, wheel zooms, right drag turns.", MessageType.None);
        Still(EditorGUILayout.Toggle("Hold the fight still", _still));

        EditorGUILayout.Space();
        var now = _match.DebugView(_view);
        EditorGUI.BeginChangeCheck();
        now.pitch = EditorGUILayout.Slider("Tilt down", now.pitch, 5f, 89f);
        now.yaw = EditorGUILayout.Slider("Turn", now.yaw, -180f, 180f);
        now.distance = EditorGUILayout.Slider("Distance", now.distance, 5f, 45f);
        now.look.x = EditorGUILayout.Slider("Look to the right", now.look.x, -15f, 15f);
        now.look.y = EditorGUILayout.Slider("Look ahead", now.look.y, -15f, 15f);
        if (EditorGUI.EndChangeCheck()) _match.DebugSetView(_view, now);

        var saved = config.ViewOf(_view);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Saved", Line(saved));
        if (Line(Rounded(now)) != Line(saved))
            EditorGUILayout.HelpBox("The camera is not where the saved angle is: Save keeps it as it stands now.", MessageType.Warning);
        if (GUILayout.Button($"Save as \"{Names[(int)_view]}\"", GUILayout.Height(32)))
        {
            // Whatever was changed in the file since it was read (Unity reads nothing while playing) is kept.
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(config), ImportAssetOptions.ForceUpdate);
            Undo.RecordObject(config, "Battle camera angle");
            config.SetView(_view, Rounded(now));
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(config);
            ShowNotification(new GUIContent($"Saved: {Names[(int)_view]}"));
        }
        if (GUILayout.Button("Back to the saved one", GUILayout.Height(24))) _match.DebugSetView(_view, saved);
        if (GUILayout.Button("Copy the numbers: as it stands now, and all the saved", GUILayout.Height(24)))
        {
            string all = $"Now, for {Names[(int)_view]}: {Line(now)}\nSaved:\n";
            foreach (BattleView view in Enum.GetValues(typeof(BattleView))) all += $"{Names[(int)view]}: {Line(config.ViewOf(view))}\n";
            EditorGUIUtility.systemCopyBuffer = all;
        }
    }

    static string Line(CameraView v) => FormattableString.Invariant(
        $"tilt {v.pitch:0.##}, turn {v.yaw:0.##}, distance {v.distance:0.##}, right {v.look.x:0.##}, ahead {v.look.y:0.##}");

    static CameraView Rounded(CameraView v)
    {
        static float Two(float f) => Mathf.Round(f * 100f) / 100f;
        return new CameraView { pitch = Two(v.pitch), yaw = Two(v.yaw), distance = Two(v.distance), look = new Vector2(Two(v.look.x), Two(v.look.y)) };
    }
}
