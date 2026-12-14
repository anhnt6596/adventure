using UnityEditor;
using UnityEngine;

// Click the ground in the scene to put a pedestal there, click a pedestal to take it away.
[CustomEditor(typeof(BattlePedestals))]
public class BattlePedestalsEditor : Editor
{
    const float Radius = 0.55f;   // matches the pedestal's footprint, for drawing and picking
    bool _placing;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        _placing = GUILayout.Toggle(_placing, _placing ? "Placing pedestals (Esc to stop)" : "Place Pedestals",
            "Button", GUILayout.Height(28));
        if (_placing) EditorGUILayout.HelpBox("Left click the ground to add a pedestal, click one to remove it.", MessageType.None);
    }

    void OnDisable() => _placing = false;

    void OnSceneGUI()
    {
        var pedestals = (BattlePedestals)target;
        var t = pedestals.transform;

        Handles.color = new Color(1f, 0.85f, 0.2f, 0.9f);
        foreach (var p in pedestals.points) Handles.DrawWireDisc(t.TransformPoint(p) + Vector3.up * 0.05f, Vector3.up, Radius);

        if (!_placing) return;
        var e = Event.current;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { _placing = false; e.Use(); Repaint(); return; }
        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        if (e.type != EventType.MouseDown || e.button != 0 || e.alt) return;

        var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        if (!new Plane(Vector3.up, t.position).Raycast(ray, out float hit)) return;
        Vector3 local = t.InverseTransformPoint(ray.GetPoint(hit));
        local.y = 0f;

        Undo.RecordObject(pedestals, "Place Pedestal");
        int near = pedestals.points.FindIndex(p => (p - local).sqrMagnitude <= Radius * Radius);
        if (near >= 0) pedestals.points.RemoveAt(near);
        else pedestals.points.Add(local);
        EditorUtility.SetDirty(pedestals);
        e.Use();
    }
}
