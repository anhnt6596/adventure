using UnityEditor;
using UnityEngine;

// Writes every code-built figure's boxes to Tools/Blender/blocks (see BlockBake), for Tools/Blender/build.py to make
// their models. In Play mode, in the gallery (DogvsCat/Gallery), which has what every figure needs: they are built the
// way the game builds them, then thrown away.
static class FigureDump
{
    [MenuItem("DogvsCat/Models/Dump figures")]
    static void Dump()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Dump figures", "Open DogvsCat/Gallery and press Play first, then dump.", "OK");
            return;
        }
        var stage = Stage("FigureDump");
        int count;
        BlockBake.StartDump();
        try
        {
            BuildAll(stage);
        }
        finally
        {
            count = BlockBake.StopDump();
            Object.Destroy(stage.gameObject);
        }
        Debug.Log($"[FigureDump] {count} figures written to Tools/Blender/blocks. Build their models: " +
                  "blender -b -P Tools/Blender/build.py -- blocks");
    }

    // Somewhere out of sight for building figures that are thrown away straight after.
    internal static Transform Stage(string name)
    {
        var stage = new GameObject(name) { layer = BattleVisual.Layer }.transform;
        stage.position = Vector3.down * 500f;
        return stage;
    }

    // Every code-built figure, each on a Spot of its own under stage, as the game builds them.
    internal static void BuildAll(Transform stage)
    {
            foreach (TroopFigure kind in System.Enum.GetValues(typeof(TroopFigure)))
                if (kind != TroopFigure.Capsule) BlockFigure.Create(kind, Spot(stage), 1f);
            Color dogs = BattleColors.PlayerStructure, cats = BattleColors.EnemyStructure;
            DogKeep.Build(BattleStructure.Stand(Spot(stage)), 1f, dogs, Vector3.forward, 0.3f);
            CatFort.Build(BattleStructure.Stand(Spot(stage)), 1f, cats, Vector3.back, 0.3f);
            GoldChest.Build(BattleStructure.Stand(Spot(stage)), 1f);
            ArcherHut.Build(BattleStructure.Stand(Spot(stage)), 0.5f, dogs);
            MortarPit.Build(BattleStructure.Stand(Spot(stage)), 0.5f, dogs);
            GatlingPost.Build(BattleStructure.Stand(Spot(stage)), 0.5f, dogs, 0.5f);
            var camp = Spot(stage);
            Kennel.Build(BattleStructure.Stand(camp), 1f, camp.position, 1.5f, dogs);
            DogShip.Create(Spot(stage), 3.6f, dogs, Vector3.back);   // its helmsman, admirals and fisher
    }

    static Transform Spot(Transform stage)
    {
        var t = new GameObject("Spot") { layer = stage.gameObject.layer }.transform;
        t.SetParent(stage, false);
        return t;
    }
}
