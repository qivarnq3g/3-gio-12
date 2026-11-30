using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Room 7 has its own shell and PBR mesh copy, separate from the boarding house.
public sealed class Room7ZFight : AssetPostprocessor
{
    const string ModelPath = "Assets/Art/Models/Environment/env_room7.fbx";
    const string PreviewScene = "Assets/Scenes/RealisticPreview.unity";
    const string NightScene = "Assets/Scenes/Night01/NightOneRealistic.unity";

    // Run after BoardingHouseZFight has closed the existing floor gaps.
    public override int GetPostprocessOrder() => 1;

    void OnPostprocessModel(GameObject root)
    {
        if (assetPath != ModelPath) return;
        int moved = 0;
        foreach (var f in root.GetComponentsInChildren<MeshFilter>())
            if (f.name == "env_room7" && f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null)
                moved += RecedeWalls(f) + TrimDoorFrameHeader(f);
        Debug.Log($"ROOM7_SURFACES_IMPORT wall_vertices={moved}");
    }

    public static int RecedeWalls(MeshFilter f)
    {
        // Jamb faces coincide with the wood frame. The window wall's top
        // coincides with the stone sill at y=11. Keep the trim in both cases.
        var mesh = f.sharedMesh;
        var before = mesh.vertices;
        int moved = FacadeZFight.RecedeLosers(f,
            m => m.Contains("WallPaintOffWhite") ? 0 : 1, BoardingHouseZFight.Depth, 4,
            o => (o.matA.Contains("WallPaintOffWhite") && Trim(o.matB)) ||
                 (o.matB.Contains("WallPaintOffWhite") && Trim(o.matA)));
        if (moved == 0) return 0;

        // Carry the displacement across FBX hard edges and UV seams to keep
        // adjoining white-wall faces joined to the recessed jamb/sill face.
        var after = mesh.vertices;
        var offsets = new Dictionary<Vector3Int, Vector3>();
        for (int i = 0; i < before.Length; i++)
            if ((after[i] - before[i]).sqrMagnitude > 1e-12f)
                offsets[Vector3Int.RoundToInt(before[i] * 10000)] = after[i] - before[i];
        var wallVerts = new HashSet<int>();
        var mats = f.GetComponent<MeshRenderer>().sharedMaterials;
        for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
            if (mats[s] != null && mats[s].name.Contains("WallPaintOffWhite"))
                foreach (var i in mesh.GetTriangles(s)) wallVerts.Add(i);
        int total = 0;
        foreach (var i in wallVerts)
            if (offsets.TryGetValue(Vector3Int.RoundToInt(before[i] * 10000), out var offset))
            {
                after[i] = before[i] + offset;
                total++;
            }
        mesh.vertices = after;
        mesh.RecalculateBounds();
        return total;
    }

    static bool Trim(string material) =>
        material.Contains("DoorWoodDark") || material.Contains("WallPlinthGray");

    static int TrimDoorFrameHeader(MeshFilter f)
    {
        var overlaps = FacadeZFight.Find(f).FindAll(o =>
            o.matA.Contains("DoorWoodDark") && o.matB.Contains("DoorWoodDark") &&
            Mathf.Abs(o.normal.z) > 0.9f);
        if (overlaps.Count == 0) return 0;

        var tr = f.transform;
        var mesh = f.sharedMesh;
        var verts = mesh.vertices;
        var world = new Vector3[verts.Length];
        for (int i = 0; i < verts.Length; i++) world[i] = tr.TransformPoint(verts[i]);

        // Identify the wide horizontal header triangles overlapping the vertical jamb posts.
        var r = f.GetComponent<MeshRenderer>();
        var mats = r.sharedMaterials;
        var woodTris = new List<int[]>();
        for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
            if (mats[s] != null && mats[s].name.Contains("DoorWoodDark"))
                woodTris.Add(mesh.GetTriangles(s));

        // Find the Y band of the overlapping horizontal header and the inner X bounds of the two vertical jambs.
        float headerMinY = float.MaxValue, headerMaxY = float.MinValue;
        float leftOuterMaxX = float.MaxValue, rightOuterMinX = float.MinValue;
        float midX = 0f;
        foreach (var o in overlaps) midX += o.where.center.x;
        midX /= overlaps.Count;

        foreach (var tris in woodTris)
        {
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = world[tris[i]], b = world[tris[i + 1]], c = world[tris[i + 2]];
                float minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
                float maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float minY = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                float maxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                float spanX = maxX - minX, spanY = maxY - minY;
                if (spanX > 0.5f && spanY > 0.02f && spanY < 0.2f &&
                    overlaps.Exists(o => o.where.center.y >= minY - 0.002f && o.where.center.y <= maxY + 0.002f))
                {
                    headerMinY = Mathf.Min(headerMinY, minY);
                    headerMaxY = Mathf.Max(headerMaxY, maxY);
                }
                else if (spanY > 1.5f && spanX > 0.02f && spanX < 0.2f)
                {
                    if (maxX < midX) leftOuterMaxX = Mathf.Min(leftOuterMaxX, maxX);
                    if (minX > midX) rightOuterMinX = Mathf.Max(rightOuterMinX, minX);
                }
            }
        }
        if (headerMinY > headerMaxY || leftOuterMaxX >= rightOuterMinX) return 0;

        var headerVerts = new HashSet<int>();
        foreach (var tris in woodTris)
        {
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = world[tris[i]], b = world[tris[i + 1]], c = world[tris[i + 2]];
                float minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
                float maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float minY = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                float maxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                float minZ = Mathf.Min(a.z, Mathf.Min(b.z, c.z));
                float maxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                if (minY >= headerMinY - 0.001f && maxY <= headerMaxY + 0.001f &&
                    (maxY - minY > 0.01f || maxX - minX > 0.5f) &&
                    overlaps.Exists(o => minZ <= o.where.max.z + 0.002f && maxZ >= o.where.min.z - 0.002f))
                {
                    headerVerts.Add(tris[i]);
                    headerVerts.Add(tris[i + 1]);
                    headerVerts.Add(tris[i + 2]);
                }
            }
        }

        int moved = 0;
        foreach (var v in headerVerts)
        {
            var w = world[v];
            if (w.x < leftOuterMaxX - 1e-4f) { w.x = leftOuterMaxX; verts[v] = tr.InverseTransformPoint(w); moved++; }
            else if (w.x > rightOuterMinX + 1e-4f) { w.x = rightOuterMinX; verts[v] = tr.InverseTransformPoint(w); moved++; }
        }
        if (moved == 0) return 0;
        mesh.vertices = verts;
        mesh.RecalculateBounds();
        return moved;
    }

    public static void Patch()
    {
        int code = 1;
        try
        {
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);
            var patched = new HashSet<Mesh>();
            int moved = 0;
            foreach (var scene in new[] { PreviewScene, NightScene })
            {
                EditorSceneManager.OpenScene(scene);
                foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                {
                    if (f.name != "env_room7" || f.sharedMesh == null ||
                        f.GetComponent<MeshRenderer>() == null ||
                        !AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith("Assets/Art/MeshesPBR/") ||
                        !patched.Add(f.sharedMesh)) continue;
                    int count = RecedeWalls(f) + TrimDoorFrameHeader(f);
                    if (count == 0) continue;
                    moved += count;
                    EditorUtility.SetDirty(f.sharedMesh);
                    var collider = f.GetComponent<MeshCollider>();
                    if (collider != null) { collider.sharedMesh = null; collider.sharedMesh = f.sharedMesh; }
                    Debug.Log($"ROOM7_SURFACES_PATCH mesh={AssetDatabase.GetAssetPath(f.sharedMesh)} vertices={count}");
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"ROOM7_SURFACES_SAVED meshes={patched.Count} vertices={moved}");
            code = 0;
        }
        catch (System.Exception e) { Debug.LogException(e); }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
