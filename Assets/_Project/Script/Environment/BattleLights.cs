using System;
using UnityEngine;

// The light of a battle for each scene of the stage map but the day, which is the home island's noon (BattleIsland.Light). A chapter
// names its scene (ChapterDef.scene); one battle keeps it from start to end. First set by eye in Docs/ui-mockups/battle-light.js.
[CreateAssetMenu(menuName = "Environment/Battle Lights")]
public sealed class BattleLights : ScriptableObject
{
    [Serializable]
    public sealed class Look
    {
        [Tooltip("The scene's name, as the stage map has it: night, fullMoon, rain, rainNight, snow, snowNight.")]
        public string scene;
        [Tooltip("It is night there: what some troops' passives go by.")]
        public bool night;
        [Header("The sun or the moon")]
        public Color sun = new Color32(0xff, 0xf3, 0xd8, 255);
        public float sunPower = 0.5f;
        [Header("What fills the shadows")]
        public Color sky = Color.white;
        public Color ground = Color.gray;
        public float fill = 0.35f;
        [Header("Far away: what things fade into, and the sky")]
        public Color fog = Color.white;
        public float fogStart = 40f;
        public float fogEnd = 100f;
        public Color zenith = Color.blue;
        [Tooltip("The sun or moon in the sky; see-through for none.")]
        public Color disc = Color.white;
        [Header("The sea")]
        [Tooltip("What falls on it.")]
        public Color sea = new Color32(0xf4, 0xff, 0xff, 255);
        [Tooltip("The sun or moon caught on its ripples.")]
        public float glint = 1.4f;
        [Tooltip("Light playing on the sea's floor.")]
        public float ripple = 1f;
        [Tooltip("The deep water's own tint.")]
        public Color deep = new Color32(0xee, 0xfc, 0xff, 255);
        public Color foam = Color.white;
        [Tooltip("How well the floor shows through the water.")]
        [Range(0f, 1f)] public float clear = 1f;
        [Tooltip("The sun's rays over it; 0 for none.")]
        [Range(0f, 1f)] public float rays = .22f;
        [Header("What falls from the sky")]
        [Range(0f, 1f)] public float rain;
        [Range(0f, 1f)] public float snow;
        [Header("The island's own trees and soil here, by their names in the island kit; empty: as the island has them")]
        public string trees;
        public string soil;
    }

    public Look[] looks = new Look[0];

#if UNITY_EDITOR
    // DogvsCat/Cheats/Stages: every battle in this scene, whatever its chapter's; empty for none.
    const string Wish = "BattleLights.Wish";
    public static string Wished
    {
        get => UnityEditor.SessionState.GetString(Wish, "");
        set => UnityEditor.SessionState.SetString(Wish, value);
    }
#endif

    public static BattleLights All => AssetService.Get<BattleLights>("DayLights/BattleLights");

    // Null: by day.
    public static Look Of(string scene)
    {
#if UNITY_EDITOR
        if (Wished != "") scene = Wished;
#endif
        return Array.Find(All.looks, look => look.scene == scene);
    }
}
