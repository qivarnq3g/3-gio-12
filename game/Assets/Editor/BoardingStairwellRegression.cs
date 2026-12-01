using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BoardingStairwellRegression
{
    public static void Run()
    {
        int code = 1;
        try
        {
            AssetDatabase.ImportAsset("Assets/Art/Models/Environment/env_boarding_house.fbx", ImportAssetOptions.ForceUpdate);
            EditorSceneManager.OpenScene(NightOneRealisticSetup.ScenePath);
            var r = GameObject.Find("env_boarding_house").GetComponent<MeshRenderer>();
            var mesh = r.GetComponent<MeshFilter>().sharedMesh; var mats = r.sharedMaterials; var M = r.transform.localToWorldMatrix;
            var v = mesh.vertices;
            int wall = Array.FindIndex(mats, m => m != null && m.name == "M_WallPaintYellow"), steel = Array.FindIndex(mats, m => m != null && m.name == "M_SteelDark");
            Check(wall >= 0 && steel >= 0, "stairwell materials missing");
            // World: flights reach the corridor at x = -2.95; the divider must reach it too, on every storey.
            var divider = mesh.GetTriangles(wall).Select(i => M.MultiplyPoint3x4(v[i]))
                .Where(p => Mathf.Abs(p.x + 2.95f) < .01f && p.z > -39.26f && p.z < -39.14f).ToList();
            Check(divider.Count > 0 && divider.Min(p => p.y) < .05f && divider.Max(p => p.y) > 10.15f, "divider does not reach the corridor opening floor to floor");
            var rails = BoardingStairwell.Rails(mesh, steel);
            Check(rails.Count == 12, "expected 12 stair handrails, found " + rails.Count);
            var steelVerts = mesh.GetTriangles(steel).Distinct().Select(i => v[i]).ToList();
            foreach (var rail in rails)
                foreach (var end in new[] { rail.low, rail.high })
                    Check(steelVerts.Any(p => Mathf.Abs(p.x - end.x) < .03f && Mathf.Abs(p.z - end.z) < .03f && p.y < end.y - .5f),
                        "handrail end has no post at " + M.MultiplyPoint3x4(end).ToString("F2"));
            Debug.Log("BOARDING_STAIRWELL_PASSED");
            code = 0;
        }
        catch (Exception e) { Debug.LogException(e); }
        EditorApplication.Exit(code);
    }

    static void Check(bool ok, string detail) { if (!ok) throw new Exception("BOARDING STAIRWELL: " + detail); }
}
