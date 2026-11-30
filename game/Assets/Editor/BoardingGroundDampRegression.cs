using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BaGio12.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class BoardingGroundDampRegression
{
    const string NightScene = "Assets/Scenes/Night01/NightOneRealistic.unity";
    const string PreviewScene = "Assets/Scenes/RealisticPreview.unity";
    static readonly float[] Centers = { -46.5f, -43.5f, -40.5f, -37.5f };

    public static void Run() => Run(false);
    public static void CaptureEvidence() => Run(true);

    static void Run(bool capture)
    {
        int exitCode = 1;
        try
        {
            foreach (string path in new[] { NightScene, PreviewScene })
            {
                EditorSceneManager.OpenScene(path);
                var dressing = GameObject.Find("Alley dressing").transform;
                var decals = dressing.GetComponentsInChildren<DecalProjector>();
                var targets = decals.Where(d => d.name == "Decal D_DampBase"
                    && Mathf.Abs(d.transform.position.x + 1.75f) < .2f
                    && d.transform.position.z < -36.5f && d.transform.position.z > -48.5f)
                    .OrderBy(d => d.transform.position.z).ToArray();
                Require(targets.Length == Centers.Length, $"expected four projectors in {path}, found {targets.Length}");
                for (int i = 0; i < targets.Length; i++)
                {
                    var d = targets[i];
                    float z = Centers[i];
                    Require(d.isActiveAndEnabled && d.material && d.material.name == "Decal_D_DampBase",
                        $"wrong projector or material at z={z}");
                    Require(Mathf.Abs(d.transform.position.z - z) < .0001f, $"unexpected projector center at z={z}");
                    foreach (float y in new[] { 0f, .75f, 1f })
                    {
                        Require(Contains(d, new Vector3(-1.75f, y, z)), $"main facade outside box at y={y}, z={z}");
                        Require(Contains(d, new Vector3(-1.7575f, y, z)), $"exterior bevel outside box at y={y}, z={z}");
                        foreach (float shift in new[] { -1.5f, 0f, 1.5f })
                            Require(!Contains(d, new Vector3(-1.8f, y, z + shift)),
                                $"interior wall inside box at y={y}, z={z + shift}");
                    }
                    Require(!Contains(d, new Vector3(-1.75f, -.01f, z)), $"box extends below wall at z={z}");
                    Require(!Contains(d, new Vector3(-1.75f, 1.01f, z)), $"box extends above skirting at z={z}");
                }
                Require(Contains(targets[3], new Vector3(-1.7565f, .75f, -37.601f)),
                    "known textured bevel point is outside the box");
                CheckReapplication(dressing, decals, targets);
                if (capture) Capture(path);
                Debug.Log($"BOARDING_DAMP_CHECK scene={path} projectors={targets.Length} exterior_and_bevel=covered interior=excluded idempotent=true");
            }
            Debug.Log("[BoardingGroundDampRegression] PASS");
            exitCode = 0;
        }
        catch (Exception e) { Debug.LogException(e); }
        EditorApplication.Exit(exitCode);
    }

    static bool Contains(DecalProjector d, Vector3 point)
    {
        Vector3 local = Quaternion.Inverse(d.transform.rotation) * (point - d.transform.position);
        if (d.scaleMode == DecalScaleMode.InheritFromHierarchy)
        {
            var scale = d.transform.lossyScale;
            local = new Vector3(local.x / scale.x, local.y / scale.y, local.z / scale.z);
        }
        local -= d.pivot;
        return Mathf.Abs(local.x) <= d.size.x * .5f + .0001f
            && Mathf.Abs(local.y) <= d.size.y * .5f + .0001f
            && Mathf.Abs(local.z) <= d.size.z * .5f + .0001f;
    }

    static void CheckReapplication(Transform dressing, DecalProjector[] decals, DecalProjector[] targets)
    {
        var expected = decals.Select(d => (d.transform.position, d.size, d.pivot, d.transform.rotation)).ToArray();
        foreach (var d in targets)
        {
            var p = d.transform.position;
            d.transform.position = new Vector3(-1.75f, p.y, p.z);
            d.size = new Vector3(d.size.x, d.size.y, .1f);
            Require(Contains(d, new Vector3(-1.8f, .75f, p.z)), "old box should reach the interior wall");
        }
        var clamp = typeof(RealisticSceneBuilder).GetMethod("ClampBoardingDampDecals",
            BindingFlags.Static | BindingFlags.NonPublic);
        for (int pass = 0; pass < 2; pass++)
        {
            clamp.Invoke(null, new object[] { dressing });
            Require(decals.Select(d => (d.transform.position, d.size, d.pivot, d.transform.rotation))
                .SequenceEqual(expected), $"reapplying decal patch changed recorded state on pass {pass + 1}");
        }
    }

    static void Capture(string scene)
    {
        var camera = Camera.main;
        Require(camera != null, $"main camera missing in {scene}");
        string output = Path.GetFullPath(Path.Combine("Logs", "t2-shots-final", Path.GetFileNameWithoutExtension(scene)));
        Directory.CreateDirectory(output);
        float eye = PlayerGeometry.StandingEye;
        var shots = new[]
        {
            ("hall_exact", new Vector3(-5.44f, .01f + eye, -41.64f), 102f, 15f),
            ("hall_step_a", new Vector3(-5.25f, .01f + eye, -41.44f), 104f, 16f),
            ("hall_step_b", new Vector3(-5.05f, .01f + eye, -41.24f), 108f, 17f),
            ("hall_diagonal", new Vector3(-4.70f, .01f + eye, -41.00f), 120f, 20f),
            ("alley_bevel", new Vector3(.50f, 1f, -37.5f), 270f, 9f),
            ("alley_facade", new Vector3(.50f, 1f, -39.5f), 270f, 9f),
        };
        var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        try
        {
            camera.targetTexture = target;
            foreach (var (name, position, yaw, pitch) in shots)
            {
                camera.transform.SetPositionAndRotation(position, Quaternion.Euler(pitch, yaw, 0));
                for (int i = 0; i < 4; i++) camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            }
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(target);
        }
        Debug.Log($"BOARDING_DAMP_SHOTS count={shots.Length} path={output}");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
