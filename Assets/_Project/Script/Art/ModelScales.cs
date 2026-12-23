using System;
using System.Collections.Generic;
using UnityEngine;

// The standard scale of every character's model (Resources/Models/ModelScales), in the battle's world: what its model is
// multiplied by to stand at its right size among the others. Models are made at whatever size suits the making; this is
// where they are brought to one measure, and nowhere else. A place with a scale of its own (a stage, the home island)
// scales the place, so everyone in it stays in proportion.
public sealed class ModelScales : ScriptableObject
{
    [Serializable]
    sealed class Entry
    {
        [Tooltip("The model's id: a TroopFigure's name, Admiral<Who>, or a crew member's name.")]
        public string model;
        [Min(.01f)] public float scale = 1f;
    }

    [SerializeField] Entry[] models = Array.Empty<Entry>();

    static ModelScales _asset;
    static readonly HashSet<string> Missing = new();

    public static float Of(TroopFigure figure) => Of(figure.ToString());

    public static float Of(string model)
    {
        if (_asset == null) _asset = AssetService.Get<ModelScales>("Models/ModelScales");
        if (_asset != null)
            foreach (var entry in _asset.models)
                if (entry.model == model) return entry.scale;
        if (Missing.Add(model)) Debug.LogError($"[{nameof(ModelScales)}] '{model}' has no standard scale in Resources/Models/ModelScales.");
        return 1f;
    }
}
