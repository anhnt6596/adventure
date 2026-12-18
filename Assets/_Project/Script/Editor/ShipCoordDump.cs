using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Writes where every named part of the ship in the running scene sits, in the ship's own frame (hold widths, bow
// toward -z), for the ship mockup (Docs/ui-mockups/ship.html) to lay over its own and list what differs.
static class ShipCoordDump
{
    const string OutPath = "Docs/ui-mockups/ship-unity-coords.js";

    [MenuItem("DogvsCat/Models/Dump ship coordinates")]
    static void Dump()
    {
        var ship = Object.FindFirstObjectByType<DogShip>();
        if (ship == null)
        {
            Debug.LogError("[ShipCoordDump] no DogShip in the scene: enter Play in the Gallery and pick the ship.");
            return;
        }
        var root = ship.transform;
        var seen = new HashSet<string>();
        var twice = new HashSet<string>();
        var at = new Dictionary<string, Vector3>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t == root) continue;
            if (!seen.Add(t.name)) { twice.Add(t.name); continue; }
            at[t.name] = root.InverseTransformPoint(t.position);
        }
        var sb = new StringBuilder();
        sb.Append("window.UnityShipCoords = { landed: ").Append(ship.Landed ? "true" : "false").Append(", parts: {\n");
        foreach (var kv in at)
        {
            if (twice.Contains(kv.Key)) continue;   // a name used more than once says nothing about where
            var p = kv.Value;
            sb.Append("  \"").Append(kv.Key.Replace("\"", "\\\"")).Append("\": [")
              .Append(F(p.x)).Append(", ").Append(F(p.y)).Append(", ").Append(F(p.z)).Append("],\n");
        }
        sb.Append("} };\n");
        File.WriteAllText(OutPath, sb.ToString());
        Debug.Log($"[ShipCoordDump] {at.Count - twice.Count} parts written to {OutPath}");
    }

    static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
}
