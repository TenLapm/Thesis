using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Daylight for the game scenes (2026-12-11, the student: the board was too dark, and too little
// glows for dusk to work; Docs/superpowers/specs/2026-12-11-daylight-ground-ui-design.md §1).
// The light is set by this menu item rather than by hand in three scenes, so the three stay the
// same and the numbers live in one readable place. Re-run it after changing a number.
public static class DaylightSetup
{
    private static readonly string[] GameScenes =
    {
        "Assets/Scenes/StaticTest.unity",
        "Assets/Scenes/DirectorTest.unity",
        "Assets/Scenes/FullDirectorTest.unity",
    };

    // A warm sun about 50 degrees up, from the upper left behind the camera (the camera looks
    // north, +Z): the faces the camera sees are lit and shadows fall down and to the right.
    private static readonly Color SunColor = Hex("#FFF1D6");
    private const float SunIntensity = 1.3f;
    private static readonly Vector3 SunRotation = new Vector3(50f, 35f, 0f);

    // Sky ambient, so shadows are a cool blue-grey and never black.
    private static readonly Color AmbientSky = Hex("#A9C8E8");
    private static readonly Color AmbientHorizon = Hex("#C9C2B0");
    private static readonly Color AmbientGround = Hex("#6B6050");

    // What the camera sees past the world beyond the board: a light haze.
    private static readonly Color Haze = Hex("#C9D6DE");

    // The flat ground under the board: the fallback when the tile models are missing.
    private static readonly Color FallbackGround = Hex("#7FA05A");

    private const string ProfilePath = "Assets/Settings/SampleSceneProfile.asset";
    private const string GroundMaterialPath = "Assets/Materials/Neon/NeonGround.mat";

    [MenuItem("Thesis/Art/Apply Daylight")]
    public static void ApplyToGameScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string before = EditorSceneManager.GetActiveScene().path;
        foreach (string path in GameScenes)
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            ApplyToOpenScene();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }
        ApplyToSharedAssets();
        if (!string.IsNullOrEmpty(before)) EditorSceneManager.OpenScene(before, OpenSceneMode.Single);
    }

    public static void ApplyToOpenScene()
    {
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type != LightType.Directional) continue;
            light.color = SunColor;
            light.intensity = SunIntensity;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.75f;
            light.transform.rotation = Quaternion.Euler(SunRotation);
            EditorUtility.SetDirty(light);
            EditorUtility.SetDirty(light.transform);
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = AmbientSky;
        RenderSettings.ambientEquatorColor = AmbientHorizon;
        RenderSettings.ambientGroundColor = AmbientGround;

        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (cam.clearFlags != CameraClearFlags.SolidColor) continue;
            cam.backgroundColor = Haze;
            EditorUtility.SetDirty(cam);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    // The volume profile and the ground material are shared by the three scenes.
    public static void ApplyToSharedAssets()
    {
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile != null)
        {
            // Bloom down, so daylight does not wash out, with a threshold the glowing pieces
            // (emission above 1) still cross.
            Bloom bloom = Get<Bloom>(profile);
            bloom.intensity.Override(0.3f);
            bloom.threshold.Override(1.1f);
            Get<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            Get<ColorAdjustments>(profile).saturation.Override(10f);
            EditorUtility.SetDirty(profile);
        }

        var ground = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
        if (ground != null)
        {
            ground.SetColor("_BaseColor", FallbackGround);
            EditorUtility.SetDirty(ground);
        }
        AssetDatabase.SaveAssets();
    }

    private static T Get<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (!profile.TryGet(out T component)) component = profile.Add<T>(true);
        component.active = true;
        return component;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}
