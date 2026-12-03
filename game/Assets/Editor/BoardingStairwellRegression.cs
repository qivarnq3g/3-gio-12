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
            EditorSceneManager.OpenScene(NightOneRealisticSetup.ScenePath);
            var r = GameObject.Find("env_boarding_house").GetComponent<MeshRenderer>();
            var mesh = r.GetComponent<MeshFilter>().sharedMesh; var mats = r.sharedMaterials; var M = r.transform.localToWorldMatrix;
            var v = mesh.vertices;
            int wall = Array.FindIndex(mats, m => m != null && m.name == "M_WallPaintYellow"), steel = Array.FindIndex(mats, m => m != null && m.name == "M_SteelDark");
            Check(wall >= 0 && steel >= 0, "stairwell materials missing");
            // World: flights reach the corridor at x = -2.95; the divider must reach it too, on every storey.
            var divider = mesh.GetTriangles(wall).Select(i => M.MultiplyPoint3x4(v[i]))
                .Where(p => Mathf.Abs(p.x + 2.95f) < .01f && p.z > -39.07f && p.z < -38.93f).ToList();
            Check(divider.Count > 0 && divider.Min(p => p.y) < .05f && divider.Max(p => p.y) > 10.15f, "divider does not reach the corridor opening floor to floor");
            // Ground floor: the passage under the second flight stays open from the corridor but ends at the landing column.
            var under = mesh.GetTriangles(wall).Select(i => M.MultiplyPoint3x4(v[i]))
                .Where(p => Mathf.Abs(p.x + 5.66f) < .01f && p.z < -39.0f && p.z > -40.3f).ToList();
            Check(under.Count > 0 && under.Min(p => p.y) < .05f && under.Max(p => p.y) > 1.45f, "no wall closes the passage under the ground-floor flight at the landing");
            Check(under.Min(p => p.z) < -40.21f && under.Max(p => p.z) > -39.04f, "wall does not reach both sides of the under-stair passage");
            Physics.SyncTransforms();
            for (int floor = 0; floor < 3; floor++)
            {
                var collider = GameObject.Find($"BH_Stair_{floor}_Divider").GetComponent<Collider>();
                var approach = new Ray(new Vector3(-3.08f, floor * BoardingStairwell.Storey + .7f, -38.9f), Vector3.back);
                Check(collider.Raycast(approach, out _, .6f), $"divider collision stops short of the corridor on stair {floor}");
                foreach (var (part, width) in new[] { ("A00", 1.2f), ("B00", 1.2f), ("Landing", 2.4f) })
                {
                    var bounds = GameObject.Find($"BH_Stair_{floor}_{part}").GetComponent<Collider>().bounds;
                    Check(Mathf.Abs(bounds.size.z - width) < .01f, $"stair {floor} {part} has incorrect width");
                }
                var landing = GameObject.Find($"BH_Stair_{floor}_Landing").GetComponent<Collider>().bounds;
                var guard = GameObject.Find($"Boarding landing guard {floor}").GetComponent<BoxCollider>();
                var towardEdge = new Ray(new Vector3(landing.center.x, landing.max.y + .5f, landing.center.z), Vector3.left);
                Check(guard.Raycast(towardEdge, out var stop, .55f) && Mathf.Abs(stop.point.x - landing.min.x) < .08f,
                    $"landing {floor} guard does not protect the open edge");
                Check(guard.bounds.size.z >= landing.size.z - .03f, $"landing {floor} guard leaves an open end");

                var finishes = guard.transform.parent.GetComponent<MeshFilter>().sharedMesh;
                Check(finishes.subMeshCount == 3 && finishes.GetIndexCount(1) == 20 * 36 && finishes.GetIndexCount(2) == 20 * 36,
                    $"stair {floor} is missing nosings or grip strips");
            }
            Check(Physics.Raycast(new Vector3(-2.2f, .9f, -39.7f), Vector3.left, out var hit, 5f) && hit.point.x < -5.5f && hit.point.x > -5.8f,
                "passage under the ground-floor flight is not open from the corridor and closed at the landing (hit x=" + hit.point.x + ")");
            foreach (float y in new[] { .9f, 2.5f, 4.3f, 5.9f, 7.7f, 9.3f, 11.1f, 12.7f })
            foreach (float z in new[] { -40.1f, -39.7f, -39.3f, -38.9f, -38.3f })
            {
                var origin = new Vector3(-5.9f, y, z);
                Check(Physics.Raycast(origin, Vector3.left, out var rear, 1f) && rear.point.x > -6.8f,
                    "open rear wall at " + origin);
            }
            Check(Physics.Raycast(new Vector3(-4f, 12f, -39f), Vector3.up, 1.6f), "open stairwell roof");
            // Added walls must tile the paint like the exported walls: 1 UV unit per metre along the face.
            var uv = mesh.uv; var nrm = mesh.normals;
            foreach (var i in mesh.GetTriangles(wall).Distinct())
            {
                var p = M.MultiplyPoint3x4(v[i]);
                bool added = (p.x > -3.26f && p.x < -2.94f && p.z > -39.07f && p.z < -38.93f) || (p.x > -5.77f && p.x < -5.65f && p.z > -40.2f && p.z < -39.05f);
                if (!added) continue;
                var q = v[i]; var n = nrm[i];
                var expect = Mathf.Abs(n.z) > .5f ? new Vector2(q.x, q.y) : Mathf.Abs(n.x) > .5f ? new Vector2(q.y, q.z) : new Vector2(q.x, q.z);
                Check((uv[i] - expect).magnitude < .01f, "added wall paint is stretched at " + p.ToString("F2") + " uv=" + uv[i] + " expected " + expect);
            }
            var rails = BoardingStairwell.Rails(mesh, steel, Rect.MinMaxRect(-6.2f, -40.25f, -2.4f, -37.85f));
            Check(rails.Count == 0, "legacy handrails overlap the new stair fittings");
            Debug.Log("BOARDING_STAIRWELL_PASSED");
            code = 0;
        }
        catch (Exception e) { Debug.LogException(e); }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    static void Check(bool ok, string detail) { if (!ok) throw new Exception("BOARDING STAIRWELL: " + detail); }
}
