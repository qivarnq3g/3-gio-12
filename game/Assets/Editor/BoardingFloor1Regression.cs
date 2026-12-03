using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BaGio12.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BoardingFloor1Regression
{
    const string NightScene = "Assets/Scenes/Night01/NightOneRealistic.unity";
    const int ProbeLayer = 31;

    static readonly Bounds T1Area = MinMax(-7.0f, 3.2f, -48.2f, -1.7f, 6.8f, -37.8f);
    static readonly Bounds Room1DoorAndInterior = MinMax(-5.6f, 3.35f, -47.8f, -2.0f, 5.6f, -40.5f);
    static readonly Bounds DoorThresholdLower = MinMax(-3.4f, 3.35f, -42.2f, -2.2f, 4.2f, -41.2f);
    static readonly Bounds DoorThresholdFloor = MinMax(-3.4f, 3.35f, -41.8f, -2.2f, 3.85f, -41.3f);

    static Bounds MinMax(float x0, float y0, float z0, float x1, float y1, float z1)
    {
        var b = new Bounds();
        b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
        return b;
    }

    static void Require(bool cond, string msg)
    {
        if (!cond) throw new Exception("BoardingFloor1Regression: " + msg);
    }

    public static void Run()
    {
        int code = 1;
        try
        {
            EditorSceneManager.OpenScene(NightScene);
            var checks = new List<string>();
            var failures = new List<string>();

            RunCheck(() => CheckVisibleAndFacadeZFight(checks), failures);
            RunCheck(() => CheckGlassGeometryAndRaycasts(checks), failures);
            RunCheck(() => CheckDressAndRealDoor(checks), failures);
            RunCheck(() => CheckFloorAndDoorwayColliders(checks), failures);

            if (failures.Count > 0)
            {
                Debug.LogError("[BoardingFloor1Regression] FAIL\n" + string.Join("\n", checks) + "\nFAILURES:\n" + string.Join("\n", failures));
            }
            else
            {
                Debug.Log("[BoardingFloor1Regression] PASS\n" + string.Join("\n", checks));
                code = 0;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[BoardingFloor1Regression] FAIL");
            Debug.LogException(e);
        }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    static void RunCheck(Action action, List<string> failures)
    {
        try { action(); }
        catch (Exception e) { failures.Add(e.Message); }
    }

    static void CheckVisibleAndFacadeZFight(List<string> log)
    {
        var visible = VisibleZFight.Collect(out int eyes);
        var t1Visible = visible.Where(h => T1Area.Contains(h.at)).ToList();
        var otherVisible = visible.Where(h => !T1Area.Contains(h.at)).ToList();
        log.Add($"visible_zfight eyes={eyes} t1_hits={t1Visible.Count} outside_t1_hits={otherVisible.Count}");
        foreach (var h in t1Visible)
            Debug.LogError($"T1_VISIBLE_ZFIGHT {h.filter.name} {h.overlap.matA}|{h.overlap.matB} at={h.at:F3} eye={h.eye:F2}");
        foreach (var h in otherVisible.Take(10))
            Debug.Log($"OUTSIDE_T1_VISIBLE_ZFIGHT {h.filter.name} {h.overlap.matA}|{h.overlap.matB} at={h.at:F3}");

        var glassGo = GameObject.Find("Alley_Glass");
        Require(glassGo != null, "Alley_Glass missing");
        var glassFilter = glassGo.GetComponent<MeshFilter>();
        var glassOverlaps = FacadeZFight.Find(glassFilter)
            .Where(o => o.area > .002f && o.where.center.y >= 3.3f && o.where.center.y <= 6.7f && o.where.center.z >= -48.1f && o.where.center.z <= -37.9f)
            .ToList();

        var facadesGo = GameObject.Find("Alley_Facades");
        Require(facadesGo != null, "Alley_Facades missing");
        var facadesFilter = facadesGo.GetComponent<MeshFilter>();
        var facadeOverlaps = FacadeZFight.Find(facadesFilter)
            .Where(o => o.area > .002f && o.matA != o.matB && o.normal.x < -.9f && T1Area.Contains(o.where.center))
            .ToList();
        foreach (var o in facadeOverlaps)
            Debug.LogError($"T1_FACADE_OVERLAP {o.matA}|{o.matB} n={o.normal:F2} area={o.area:F3} center={o.where.center:F3} min={o.where.min:F3} max={o.where.max:F3}");

        log.Add($"glass_facade_overlaps_floor1={glassOverlaps.Count} facades_t1_distinct_mat_overlaps={facadeOverlaps.Count}");
        Require(eyes > 50, $"too few reachable eyes ({eyes})");
        Require(t1Visible.Count == 0, $"found {t1Visible.Count} visible z-fight overlaps in T1");
        Require(glassOverlaps.Count == 0, $"Alley_Glass has {glassOverlaps.Count} coplanar self-overlaps on Floor 1");
        Require(facadeOverlaps.Count == 0, $"Alley_Facades has {facadeOverlaps.Count} distinct-material coplanar overlaps facing Room 1 in T1");
    }

    static void CheckGlassGeometryAndRaycasts(List<string> log)
    {
        var glassGo = GameObject.Find("Alley_Glass");
        var mf = glassGo.GetComponent<MeshFilter>();
        var tr = glassGo.transform;
        var floor1Verts = mf.sharedMesh.vertices
            .Select(tr.TransformPoint)
            .Where(p => p.x < -1.70f && p.x > -2.05f && p.y >= 3.3f && p.y <= 6.7f && p.z >= -48.1f && p.z <= -37.9f)
            .ToList();
        Require(floor1Verts.Count == 96, $"expected 96 Floor 1 glass vertices, got {floor1Verts.Count}");
        var collider = glassGo.GetComponent<MeshCollider>();
        Require(collider != null && collider.enabled && collider.sharedMesh != null,
            "Alley_Glass collider missing or disabled");
        var colliderVertices = collider.sharedMesh.vertices;
        var renderVertices = mf.sharedMesh.vertices;
        Require(colliderVertices.Length == renderVertices.Length, "glass collider vertex count changed");
        var largeWindow = MinMax(-2f, 4.34f, -43.15f, -1.7f, 5.60f, -41.85f);
        var windowIndices = Enumerable.Range(0, renderVertices.Length)
            .Where(i => largeWindow.Contains(tr.TransformPoint(renderVertices[i]))).ToArray();
        Require(windowIndices.Length == 48, $"expected 48 large window vertices, got {windowIndices.Length}");
        float colliderGap = windowIndices.Max(i => Vector3.Distance(renderVertices[i], colliderVertices[i]));
        Require(colliderGap < .0001f, $"large window collider is offset by {colliderGap:F4} m");
        log.Add($"large_window_collider_vertices={windowIndices.Length} max_gap={colliderGap:F6}");
        int onFacadePlane = floor1Verts.Count(p => Mathf.Abs(p.x - (-1.80f)) < .005f);
        float minX = floor1Verts.Min(p => p.x), maxX = floor1Verts.Max(p => p.x);
        log.Add($"glass_verts_floor1={floor1Verts.Count} on_facade_plane={onFacadePlane} x=[{minX:F3},{maxX:F3}]");

        var facade = GameObject.Find("Alley_Facades").GetComponent<MeshFilter>().sharedMesh;
        var frameVertices = facade.vertices;
        var frameIndices = facade.GetTriangles(12).Distinct().ToArray();
        void CheckWindow(float y, float z)
        {
            bool Inside(Vector3 p) => p.x > -2f && p.x < -1.69f && Mathf.Abs(p.y - y) < 1.2f && Mathf.Abs(p.z - z) < .75f;
            var pane = Enumerable.Range(0, renderVertices.Length).Where(i => Inside(renderVertices[i])).ToArray();
            Require(pane.Length == 48 && pane.All(i => Vector3.Distance(renderVertices[i], colliderVertices[i]) < .0001f),
                $"pane or collision mismatch at y={y} z={z}");
            var rim = frameIndices.Select(i => frameVertices[i]).Where(Inside).ToArray();
            Require(rim.Length > 0 && rim.Min(p => p.x) < -1.84f && rim.Max(p => p.x) > -1.75f,
                $"frame does not bridge the wall at y={y} z={z}");
        }
        CheckWindow(1.6f, -46.5f);
        CheckWindow(1.6f, -39.5f);
        for (int floor = 1; floor <= 3; floor++)
        {
            CheckWindow(floor * 3.4f + 1.15f, -42.5f);
            CheckWindow(floor * 3.4f + 1.55f, -44.05f);
        }
        log.Add("window frames and matching glass colliders verified at all eight openings");

        var probes = new List<GameObject>();
        var map = new Dictionary<Collider, MeshRenderer>();
        foreach (var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
            .Where(f => f.sharedMesh != null && f.gameObject.activeInHierarchy && f.TryGetComponent<MeshRenderer>(out var r) && r.enabled))
        {
            var g = new GameObject("T1RayProbe") { layer = ProbeLayer, hideFlags = HideFlags.DontSave };
            g.transform.SetParent(f.transform, false);
            var mc = g.AddComponent<MeshCollider>();
            mc.sharedMesh = f.sharedMesh;
            probes.Add(g);
            map[mc] = f.GetComponent<MeshRenderer>();
        }
        Physics.SyncTransforms();
        bool prevBackfaces = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        int glassRays = 0, nearCoplanar = 0;
        var sampleHits = new List<string>();
        try
        {
            var eyes = new[]
            {
                new Vector3(-4.31f, 3.39f + PlayerGeometry.StandingEye, -45.74f),
                new Vector3(-4.21f, 3.39f + PlayerGeometry.StandingEye, -45.64f),
            };
            foreach (var eye in eyes)
            {
                for (int pitch = -15; pitch <= 15; pitch += 2)
                {
                    for (int yaw = 20; yaw <= 75; yaw += 2)
                    {
                        var dir = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
                        var hits = Physics.RaycastAll(eye, dir, 12f, 1 << ProbeLayer, QueryTriggerInteraction.Ignore)
                            .OrderBy(h => h.distance).ToArray();
                        if (hits.Length == 0) continue;
                        var r0 = map[hits[0].collider];
                        if (r0.name == "Alley_Glass") glassRays++;
                        if (Vector3.Dot(hits[0].normal, dir) >= 0) continue;
                        string m0 = MaterialAt(r0, hits[0].triangleIndex);
                        for (int k = 1; k < hits.Length && hits[k].distance - hits[0].distance < .005f; k++)
                        {
                            if (Vector3.Dot(hits[k].normal, dir) >= 0 || Vector3.Dot(hits[0].normal, hits[k].normal) < .995f) continue;
                            var rk = map[hits[k].collider];
                            string mk = MaterialAt(rk, hits[k].triangleIndex);
                            if (m0 == mk) continue;
                            nearCoplanar++;
                            if (sampleHits.Count < 10)
                                sampleHits.Add($"eye={eye:F2} y={yaw} p={pitch} {r0.name}[{m0}]@{hits[0].distance:F4} vs {rk.name}[{mk}]@{hits[k].distance:F4} pt={hits[0].point:F3}");
                            break;
                        }
                    }
                }
            }
        }
        finally
        {
            Physics.queriesHitBackfaces = prevBackfaces;
            foreach (var g in probes) UnityEngine.Object.DestroyImmediate(g);
        }
        foreach (var s in sampleHits) Debug.LogError("T1_RAY_COPLANAR " + s);
        log.Add($"photo1_glass_rays={glassRays} near_coplanar_hits={nearCoplanar}");
        Require(onFacadePlane == 0, $"{onFacadePlane} Floor 1 glass vertices still collapsed on x=-1.80");
        Require(minX <= -1.89f && maxX >= -1.83f && (maxX - minX) >= .05f, $"Floor 1 glass lacks thickness x=[{minX:F3},{maxX:F3}]");
        Require(glassRays > 20, $"Photo 1 ray sweep hit too few Alley_Glass rays ({glassRays})");
        Require(nearCoplanar == 0, $"found {nearCoplanar} Photo 1 rays hitting distinct coplanar materials within 5mm");
    }

    static string MaterialAt(MeshRenderer r, int triangleIndex)
    {
        var mf = r.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null || triangleIndex < 0) return "?";
        var mesh = mf.sharedMesh;
        int t = triangleIndex * 3;
        var mats = r.sharedMaterials;
        for (int s = 0; s < mesh.subMeshCount; s++)
            if (t >= mesh.GetIndexStart(s) && t < mesh.GetIndexStart(s) + mesh.GetIndexCount(s))
                return s < mats.Length && mats[s] != null ? mats[s].name : "?";
        return "?";
    }

    static void CheckDressAndRealDoor(List<string> log)
    {
        var dressGo = GameObject.Find("BH_Dress");
        Require(dressGo != null, "BH_Dress missing");
        int strayHandles = CountTrisInBox(dressGo, Room1DoorAndInterior, "M_MetalHandle");
        int strayWoodLower = CountTrisInBox(dressGo, DoorThresholdLower, "M_DoorWoodDark");
        int strayFloorAny = CountTrisInBox(dressGo, DoorThresholdFloor, null);
        log.Add($"dress_stray_handles={strayHandles} dress_wood_lower={strayWoodLower} dress_threshold_any={strayFloorAny}");
        Require(strayHandles == 0, $"BH_Dress still has {strayHandles} handle triangles in Room 1");
        Require(strayWoodLower == 0, $"BH_Dress still has {strayWoodLower} dark wood triangles in lower doorway");
        Require(strayFloorAny == 0, $"BH_Dress still has {strayFloorAny} triangles near floor threshold");

        var upperHandle = Room1DoorAndInterior;
        var upperThreshold = DoorThresholdLower;
        upperHandle.center += Vector3.up * 3.4f;
        upperThreshold.center += Vector3.up * 3.4f;
        Require(CountTrisInBox(dressGo, upperHandle, "M_MetalHandle") == 0, "Floating handle at room 4");
        Require(CountTrisInBox(dressGo, upperThreshold, "M_DoorWoodDark") == 0, "Stray trim at room 4");

        foreach (int room in new[] { 1, 2, 3, 4, 5, 6, 8, 9 })
        {
            int floor = 1 + (room - 1) / 3;
            var leaf = GameObject.Find($"BH_F{floor}_Room{room}_Door");
            Require(leaf != null && leaf.TryGetComponent<MeshRenderer>(out var visible) && visible.enabled,
                $"Room {room} has no visible door");
            var renderer = leaf.GetComponent<MeshRenderer>();
            Require(CountTrisInBox(leaf, renderer.bounds, "M_MetalHandle") > 0, $"Room {room} is missing its door handle");
            Require(leaf.TryGetComponent<BoxCollider>(out var seal) && seal.enabled && !seal.isTrigger &&
                Mathf.Abs(seal.bounds.center.z + 41.65f) < .02f && seal.bounds.size.x > .88f,
                $"Room {room} has no solid closed doorway");
        }
    }

    static int CountTrisInBox(GameObject go, Bounds box, string materialFilter)
    {
        var mf = go.GetComponent<MeshFilter>();
        var mr = go.GetComponent<MeshRenderer>();
        var mesh = mf.sharedMesh;
        var world = mesh.vertices.Select(go.transform.TransformPoint).ToArray();
        var mats = mr.sharedMaterials;
        int count = 0;
        for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
        {
            string matName = mats[s] != null ? mats[s].name : "";
            if (materialFilter != null && matName != materialFilter) continue;
            var tris = mesh.GetTriangles(s);
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = world[tris[i]], b = world[tris[i + 1]], c = world[tris[i + 2]];
                if (box.Contains(a) || box.Contains(b) || box.Contains(c)) count++;
            }
        }
        return count;
    }

    static void CheckFloorAndDoorwayColliders(List<string> log)
    {
        Physics.SyncTransforms();
        var woodObstacle = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
            .Where(c => c.enabled && !c.isTrigger && c.bounds.Intersects(DoorThresholdFloor) &&
                        c.bounds.size.x < 1.5f && c.bounds.size.y < 1.5f && c.bounds.size.z < 1.5f)
            .ToList();
        foreach (var c in woodObstacle)
            Debug.LogError($"THRESHOLD_OBSTACLE_COLLIDER {c.name} bounds={c.bounds.center:F3}/{c.bounds.size:F3}");
        Require(woodObstacle.Count == 0, $"found {woodObstacle.Count} localized obstacle colliders at Room 1 doorway threshold");

        foreach (var pt in new[] { new Vector3(-4.31f, 4.5f, -45.74f), new Vector3(-2.39f, 4.5f, -40.26f), new Vector3(-2.80f, 4.5f, -41.59f) })
        {
            Require(Physics.Raycast(pt, Vector3.down, out var hit, 2.0f, PlayerGeometry.WorldMask, QueryTriggerInteraction.Ignore),
                $"no floor collider under {pt:F2}");
            Require(hit.point.y >= 3.25f && hit.point.y <= 3.45f, $"unexpected floor height {hit.point.y:F3} under {pt:F2} ({hit.collider.name})");
        }

        var floorCollider = GameObject.Find("BH_Floor_1_A")?.GetComponent<Collider>();
        Require(floorCollider != null && floorCollider.enabled, "BH_Floor_1_A collider missing or disabled");

        var doorCollider = GameObject.Find("BH_F1_Room1_Door")?.GetComponent<Collider>();
        Require(doorCollider != null && doorCollider.enabled, "BH_F1_Room1_Door collider missing or disabled");

        float r = PlayerGeometry.Radius - .02f;
        float lift = PlayerGeometry.StepOffset + r + .02f;
        float top = PlayerGeometry.StandingHeight - r;
        Vector3 p0 = new Vector3(-2.80f, 3.37f, -40.60f);
        Vector3 p1 = new Vector3(-2.80f, 3.37f, -42.60f);
        bool blocked = Physics.CapsuleCast(p0 + Vector3.up * lift, p0 + Vector3.up * top, r, (p1 - p0).normalized, out var blockHit, (p1 - p0).magnitude, PlayerGeometry.WorldMask, QueryTriggerInteraction.Ignore);
        log.Add($"doorway_capsule_blocked={blocked}" + (blocked ? $"({blockHit.collider.name}@{blockHit.point:F2})" : ""));
        Require(blocked && blockHit.collider == doorCollider, "closed Room 1 door does not block passage");
    }

    public static void CaptureEvidence()
    {
        int code = 1;
        try
        {
            EditorSceneManager.OpenScene(NightScene);
            var outDir = Path.GetFullPath("Logs/t1-shots-4");
            Directory.CreateDirectory(outDir);

            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonPlayer>();
            Require(player != null && player.eyes != null, "FirstPersonPlayer/eyes missing");
            var cam = player.eyes;
            cam.enabled = true;

            var shots = new[]
            {
                ("reported_ground.png", new Vector3(-4.62f, .01f + PlayerGeometry.CrouchedEye, -39.88f), 298f, 16f),
                ("reported_floor1.png", new Vector3(-2.15f, 3.42f + PlayerGeometry.StandingEye, -38.88f), 174f, -2f),
                ("reported_floor2.png", new Vector3(-2.17f, 6.82f + PlayerGeometry.StandingEye, -39.55f), 173f, 2f),
                ("equivalent_floor3.png", new Vector3(-2.17f, 10.22f + PlayerGeometry.StandingEye, -39.55f), 173f, 2f),
                ("photo1_exact.png", new Vector3(-4.31f, 3.39f + PlayerGeometry.StandingEye, -45.74f), 49f, 4f),
                ("photo1_shiftA.png", new Vector3(-4.21f, 3.39f + PlayerGeometry.StandingEye, -45.64f), 51f, 3f),
                ("photo1_shiftB.png", new Vector3(-4.41f, 3.39f + PlayerGeometry.StandingEye, -45.84f), 47f, 5f),
                ("window_inside.png", new Vector3(-3.8f, 4.55f, -42.5f), 90f, 0f),
                ("window_outside.png", new Vector3(0.35f, 4.55f, -42.5f), 270f, 0f),
                ("photo2_exact.png", new Vector3(-2.39f, 3.41f + PlayerGeometry.StandingEye, -40.26f), 200f, 20f),
                ("room4_threshold.png", new Vector3(-2.39f, 6.81f + PlayerGeometry.StandingEye, -40.26f), 200f, 20f),
                ("photo2_shift.png", new Vector3(-2.45f, 3.41f + PlayerGeometry.StandingEye, -40.36f), 198f, 22f),
            };

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                foreach (var (file, eyePos, yaw, pitch) in shots)
                {
                    cam.transform.SetPositionAndRotation(eyePos, Quaternion.Euler(pitch, yaw, 0f));
                    cam.targetTexture = rt;
                    for (int k = 0; k < 4; k++) cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(outDir, file), tex.EncodeToPNG());
                }
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }

            Debug.Log($"BOARDING_FLOOR1_SHOTS_CAPTURED count={shots.Length} dir={outDir}");
            code = 0;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        EditorApplication.Exit(code);
    }
}
