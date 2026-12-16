using System.Collections.Generic;
using UnityEngine;

// A card's picture, shot from its own model: the troop a troop card puts out, built alone far below the world, lit
// as in battle, and rendered once into a texture the menus and the hand bar show. Cards with no model of their
// own have none yet (null).
public static class CardPortrait
{
    const int Size = 256;
    const float Height = 1f;                                  // the figure's height while it sits for the shot
    static readonly Vector3 Studio = new Vector3(0f, -500f, 0f);   // out of sight of the battle camera
    static readonly Dictionary<string, Texture2D> Shots = new Dictionary<string, Texture2D>();

    public static Texture2D For(CardDef card)
    {
        if (card == null || card.kind != CardKind.Troop || card.troop.playerFigure == TroopFigure.Capsule) return null;
        if (Shots.TryGetValue(card.id, out var shot) && shot != null) return shot;
        shot = Shoot(card.troop.playerFigure);
        Shots[card.id] = shot;
        return shot;
    }

    // A figure's picture on its own, for whatever shows a character (a tutorial's speaker).
    public static Texture2D Of(TroopFigure figure)
    {
        string key = "figure:" + figure;
        if (Shots.TryGetValue(key, out var shot) && shot != null) return shot;
        shot = Shoot(figure);
        Shots[key] = shot;
        return shot;
    }

    static Texture2D Shoot(TroopFigure kind)
    {
        var stage = new GameObject("PortraitStudio");
        stage.transform.position = Studio;
        // Turned three-quarters to the camera, the way a card shows its unit.
        stage.transform.rotation = Quaternion.Euler(0f, 210f, 0f);
        BlockFigure.Create(kind, stage.transform, Height);

        // Framed on the model as built, not a set height: a tall one (the greyhound) keeps its head in the picture.
        var renderers = stage.GetComponentsInChildren<Renderer>();
        var bounds = new Bounds(Studio + Vector3.up * Height * 0.5f, Vector3.zero);
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        const float Fov = 30f;
        float fit = Mathf.Max(bounds.extents.y, Mathf.Max(bounds.extents.x, bounds.extents.z)) * 1.15f;
        float distance = fit / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);

        var cam = new GameObject("PortraitCamera").AddComponent<Camera>();
        cam.transform.position = bounds.center + new Vector3(0f, 0.25f, -2.6f).normalized * distance;
        cam.transform.LookAt(bounds.center);
        cam.fieldOfView = Fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = distance * 3f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.cullingMask = 1 << BattleVisual.Layer;
        cam.enabled = false;

        var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();

        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var shot = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "CardPortrait" };
        shot.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        shot.Apply();
        RenderTexture.active = previous;

        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        // Gone now, not at the frame's end: the next card shot in the same frame would have this model in its picture.
        Object.DestroyImmediate(cam.gameObject);
        Object.DestroyImmediate(stage);
        return shot;
    }
}
