using System;
using UnityEngine;
using Object = UnityEngine.Object;

// A little stage of its own, far under the world, whose camera films what stands on it into a picture with nothing
// behind it, under the UI's own light (StudioLight): 3D things shown inside the UI. Null picture where the device cannot make one.
public sealed class ModelStudio : IDisposable
{
    public Transform Stage { get; }
    public Camera Camera { get; }
    public RenderTexture Picture { get; private set; }

    public static bool Supported => SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32);

    // depth: how far down, each kind of studio at its own, so none films another's.
    public ModelStudio(string name, float depth, int width, int height)
    {
        Stage = new GameObject(name) { layer = BattleVisual.Layer }.transform;
        Stage.position = Vector3.down * depth;
        Picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = GraphicsQuality.Samples };
        Camera = new GameObject("Camera").AddComponent<Camera>();
        Camera.transform.SetParent(Stage, false);
        Camera.nearClipPlane = .1f;
        Camera.farClipPlane = 16f;
        Camera.clearFlags = CameraClearFlags.SolidColor;
        Camera.backgroundColor = Color.clear;
        Camera.cullingMask = 1 << BattleVisual.Layer;
        Camera.targetTexture = Picture;
        Camera.allowHDR = false;
        Camera.gameObject.AddComponent<StudioLight>();
    }

    public void Dispose()
    {
        if (Stage != null)
        {
            Stage.gameObject.SetActive(false);
            Camera.targetTexture = null;
            Object.Destroy(Stage.gameObject);
        }
        if (Picture == null) return;
        Picture.Release();
        Object.Destroy(Picture);
        Picture = null;
    }
}
