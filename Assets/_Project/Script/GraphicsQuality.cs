using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VContainer.Unity;

// Puts the player's graphics setting (SettingsService.HighGraphics) into effect. Whatever high and low differ in goes
// into Apply; the pipeline asset itself is set up as high. Holds the game to its frame rate too.
public sealed class GraphicsQuality : IStartable, IDisposable
{
    const int FrameRate = 60;
    const int HighSamples = 4, LowSamples = 1;   // anti-aliasing

    static readonly int SeaPlainId = Shader.PropertyToID("_SeaPlain");

    readonly SettingsService _settings;

    public GraphicsQuality(SettingsService settings) => _settings = settings;

    static UniversalRenderPipelineAsset Pipeline => GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

    // For a texture a camera draws into: made with the same number as the screen.
    public static int Samples => Pipeline.msaaSampleCount;

    // The sea is plain blue: nothing under it is seen.
    public static bool PlainSea => Shader.GetGlobalFloat(SeaPlainId) > .5f;

    public void Start()
    {
#if !UNITY_WEBGL || UNITY_EDITOR   // a browser paces the frames itself, and more smoothly
        Application.targetFrameRate = FrameRate;
#endif
        _settings.Changed += Apply;
        Apply();
    }

    public void Dispose()
    {
        _settings.Changed -= Apply;
        Pipeline.msaaSampleCount = HighSamples;   // in the editor the asset would keep what was played with
    }

    void Apply()
    {
        Pipeline.msaaSampleCount = _settings.HighGraphics ? HighSamples : LowSamples;
        Shader.SetGlobalFloat(SeaPlainId, _settings.HighGraphics ? 0f : 1f);   // the sea plain blue, without its floor, foam and rays
    }
}
