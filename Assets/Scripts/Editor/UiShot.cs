using System.Collections.Generic;
using UnityEngine;

// A check picture of the game with its HUD at any resolution, for the layout review
// (Docs/superpowers/plans/2026-12-11-daylight-ground-ui.md, Task 9 Step 6). Editor only, play mode:
// Begin(w, h) points the camera at a render texture of that size and moves the overlay canvases
// onto the camera, so their scalers lay them out for that size on the next frame; End(path) then
// renders, writes the PNG and puts everything back. Two calls, a frame apart, because the canvas
// scaler only reacts in its own update.
public static class UiShot
{
    private static RenderTexture target;
    private static readonly List<(Canvas canvas, RenderMode mode, Camera camera, float distance)> moved = new List<(Canvas, RenderMode, Camera, float)>();

    public static void Begin(int width, int height)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Restore();
        target = new RenderTexture(width, height, 24);
        cam.targetTexture = target;
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            moved.Add((c, c.renderMode, c.worldCamera, c.planeDistance));
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = cam.nearClipPlane + 0.5f;
        }
    }

    public static string End(string path)
    {
        Camera cam = Camera.main;
        if (cam == null || target == null) return "no shot begun";
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = target;
        var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.Destroy(tex);
        Restore();
        return path;
    }

    private static void Restore()
    {
        foreach (var m in moved)
        {
            if (m.canvas == null) continue;
            m.canvas.renderMode = m.mode;
            m.canvas.worldCamera = m.camera;
            m.canvas.planeDistance = m.distance;
        }
        moved.Clear();
        if (Camera.main != null) Camera.main.targetTexture = null;
        if (target != null) { target.Release(); Object.Destroy(target); target = null; }
    }
}
