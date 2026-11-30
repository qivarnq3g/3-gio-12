using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tầng 1 nhà trọ, phòng 1 (mặt hẻm x=-1.80, cửa phòng z=-41.65).
public class BoardingFloor1Fix : AssetPostprocessor
{
    const string DressModel = "Assets/Art/Models/Environment/env_boarding_dress.fbx";
    const string AlleyModel = "Assets/Art/Models/Environment/env_alley.fbx";
    const string GlassAsset = "Assets/Art/MeshesPBR/Alley_Glass_clamped.asset";
    const string FacadeAsset = "Assets/Art/MeshesPBR/61050_460502545.asset";
    const string NightScene = "Assets/Scenes/Night01/NightOneRealistic.unity";
    const float FacadeX = -1.80f;

    // Cửa thật đã mở dọc x=-2.37 và có tay nắm riêng trong env_boarding_house.
    // BH_Dress còn giữ tay nắm và bốn thanh gỗ của trạng thái cửa đóng cũ.
    static readonly Bounds StrayHandle = Box(-3.143f, 4.349f, -41.601f, -3.034f, 4.491f, -41.543f);
    static readonly Bounds StrayWood = Box(-3.031f, 3.579f, -41.599f, -2.529f, 3.704f, -41.587f);
    static readonly Bounds Room1WindowFacade = Box(-1.99f, 3.449f, -43.201f, -1.70f, 5.651f, -41.799f);

    public override uint GetVersion() => 1;

    static Bounds Box(float x0, float y0, float z0, float x1, float y1, float z1)
    {
        var box = new Bounds();
        box.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
        return box;
    }

    void OnPostprocessModel(GameObject root)
    {
        if (assetPath != DressModel) return;
        int handles = 0, wood = 0;
        foreach (var f in root.GetComponentsInChildren<MeshFilter>())
        {
            if (f.name != "BH_Dress" || f.sharedMesh == null) continue;
            var renderer = f.GetComponent<MeshRenderer>();
            if (renderer == null) continue;
            var materials = renderer.sharedMaterials;
            for (int s = 0; s < f.sharedMesh.subMeshCount && s < materials.Length; s++)
            {
                if (materials[s] == null) continue;
                if (materials[s].name == "M_MetalHandle")
                    handles += RemoveInside(f.sharedMesh, s, f.transform.localToWorldMatrix, StrayHandle);
                else if (materials[s].name == "M_DoorWoodDark")
                    wood += RemoveInside(f.sharedMesh, s, f.transform.localToWorldMatrix, StrayWood);
            }
        }
        // MeshCollider dùng chung mesh này (nếu có) cũng không còn các tam giác đã bỏ.
        Debug.Log($"BOARDING_DRESS_ROOM1_DOOR handle_triangles_removed={handles} wood_triangles_removed={wood}");
    }

    static int RemoveInside(Mesh mesh, int submesh, Matrix4x4 toWorld, Bounds box)
    {
        var w = mesh.vertices.Select(v => toWorld.MultiplyPoint3x4(v)).ToArray();
        var triangles = mesh.GetTriangles(submesh);
        var keep = new System.Collections.Generic.List<int>(triangles.Length);
        for (int i = 0; i < triangles.Length; i += 3)
        {
            if (box.Contains(w[triangles[i]]) && box.Contains(w[triangles[i + 1]]) && box.Contains(w[triangles[i + 2]])) continue;
            keep.Add(triangles[i]); keep.Add(triangles[i + 1]); keep.Add(triangles[i + 2]);
        }
        if (keep.Count != triangles.Length) mesh.SetTriangles(keep, submesh);
        return (triangles.Length - keep.Count) / 3;
    }

    // Khảo sát phương án phục hồi, không ghi mesh hoặc scene.
    public static void SurveyFacade()
    {
        int code = 1;
        try
        {
            EditorSceneManager.OpenScene(NightScene);
            RestoreFacade(false);
            code = 0;
        }
        catch (System.Exception e) { Debug.LogException(e); }
        EditorApplication.Exit(code);
    }

    // RecedeBoardingFacade giữ thứ tự tam giác của hai vật liệu này nhưng ép x.
    // Ghép từng góc tam giác vì BoxUV đã tách/đánh lại chỉ số đỉnh và đổi UV.
    static int RestoreFacade(bool save)
    {
        var filter = GameObject.Find("Alley_Facades").GetComponent<MeshFilter>();
        var mesh = filter.sharedMesh;
        if (AssetDatabase.GetAssetPath(mesh) != FacadeAsset)
            throw new System.Exception("Alley_Facades không dùng " + FacadeAsset);
        var sourceRoot = AssetDatabase.LoadAssetAtPath<GameObject>(AlleyModel);
        var sourceFilter = sourceRoot.GetComponentsInChildren<MeshFilter>().Single(f => f.name == "Alley_Facades");
        var source = sourceFilter.sharedMesh;
        var sourceMaterials = sourceFilter.GetComponent<MeshRenderer>().sharedMaterials;
        var materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
        var sv = source.vertices; var sn = source.normals;
        var vertices = mesh.vertices; var normals = mesh.normals;
        var restoreX = new Dictionary<int, float>();
        foreach (int s in new[] { 12, 13 })
        {
            string material = s == 12 ? "M_AluminumFrame" : "M_SteelPaintedBlue";
            if (sourceMaterials[s].name != material || materials[s].name != material)
                throw new System.Exception("Slot vật liệu facade đã đổi: " + s);
            var src = FacadeTriangles(sv, source.GetTriangles(s));
            var dst = FacadeTriangles(vertices, mesh.GetTriangles(s));
            if (src.Count == 0 || src.Count != dst.Count)
                throw new System.Exception("Số tam giác facade nguồn/đích không khớp: " + material);
            int before = restoreX.Count;
            for (int k = 0; k < src.Count; k++)
            {
                int a = src[k], b = dst[k];
                if (Mathf.Abs(sv[a].y - vertices[b].y) > .00001f || Mathf.Abs(sv[a].z - vertices[b].z) > .00001f
                    || (sn[a] - normals[b]).sqrMagnitude > 1e-8f)
                    throw new System.Exception("Thứ tự góc tam giác facade đã đổi: " + material + " corner=" + k);
                if (restoreX.TryGetValue(b, out float x) && Mathf.Abs(x - sv[a].x) > .00001f)
                    throw new System.Exception("Đỉnh facade ghép tới hai tọa độ x khác nhau: " + b);
                restoreX[b] = sv[a].x;
            }
            Debug.Log($"T1_FACADE_PLAN material={material} triangles={src.Count / 3} vertices={restoreX.Count - before} source_x=[{src.Min(i => sv[i].x):F4},{src.Max(i => sv[i].x):F4}] source_y=[{src.Min(i => sv[i].y):F4},{src.Max(i => sv[i].y):F4}] source_z=[{src.Min(i => sv[i].z):F4},{src.Max(i => sv[i].z):F4}]");
        }
        // Không cho phép đỉnh được phục hồi dùng chung với cấu phần ngoài hai submesh.
        for (int s = 0; s < mesh.subMeshCount; s++)
            if (s != 12 && s != 13 && mesh.GetTriangles(s).Any(restoreX.ContainsKey))
                throw new System.Exception("Đỉnh facade dùng chung với submesh khác: " + s);
        int moved = 0;
        foreach (var pair in restoreX)
        {
            if (Mathf.Abs(vertices[pair.Key].x - pair.Value) < .000001f) continue;
            vertices[pair.Key].x = pair.Value;
            moved++;
        }
        if (save && moved > 0)
        {
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            var collider = filter.GetComponent<MeshCollider>();
            if (collider && collider.sharedMesh == mesh) { collider.sharedMesh = null; collider.sharedMesh = mesh; }
        }
        Debug.Log($"T1_FACADE_RESTORE save={save} vertices_to_restore={moved} selected_vertices={restoreX.Count} mesh={FacadeAsset}");
        return moved;
    }

    static List<int> FacadeTriangles(Vector3[] vertices, int[] triangles)
    {
        var local = new List<int>();
        for (int k = 0; k < triangles.Length; k += 3)
        {
            int inside = 0;
            for (int j = 0; j < 3; j++) if (Room1WindowFacade.Contains(vertices[triangles[k + j]])) inside++;
            if (inside == 0) continue;
            if (inside != 3) throw new System.Exception("Tam giác facade đi qua biên vùng sửa; dừng để tránh kéo lệch mặt ngoài T1");
            local.Add(triangles[k]); local.Add(triangles[k + 1]); local.Add(triangles[k + 2]);
        }
        return local;
    }

    // ClampBoardingGlass/SyncAlleyGlass ép cả hai mặt kính về x=-1.80.
    // Khôi phục độ dày và vị trí x gốc, chỉ ở tầng 1; không dịch một tấm kính đã bị ép phẳng.
    // Khi tái sinh scene bằng hai công cụ trên, chạy lại Patch sau bước sinh scene.
    public static void Patch()
    {
        int code = 1;
        try
        {
            AssetDatabase.ImportAsset(DressModel, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            EditorSceneManager.OpenScene(NightScene);
            var go = GameObject.Find("Alley_Glass");
            if (go == null) throw new System.Exception("Không tìm thấy Alley_Glass trong scene Đêm 1");
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            if (AssetDatabase.GetAssetPath(mesh) != GlassAsset) throw new System.Exception("Alley_Glass không dùng " + GlassAsset);
            var source = AssetDatabase.LoadAllAssetsAtPath(AlleyModel).OfType<Mesh>().Single(m => m.name == "Alley_Glass");
            if (source.vertexCount != mesh.vertexCount || source.subMeshCount != mesh.subMeshCount)
                throw new System.Exception("Cấu trúc kính nguồn đã đổi; không thể ghép đỉnh an toàn");
            for (int s = 0; s < mesh.subMeshCount; s++)
                if (!source.GetTriangles(s).SequenceEqual(mesh.GetTriangles(s)))
                    throw new System.Exception("Thứ tự tam giác kính nguồn đã đổi");
            var original = source.vertices;
            var tr = go.transform; var v = mesh.vertices; int moved = 0;
            for (int i = 0; i < v.Length; i++)
            {
                var src = tr.TransformPoint(original[i]);
                if (src.x <= -1.98f || src.x >= FacadeX || src.y < 3.3f || src.y > 6.7f || src.z < -48.1f || src.z > -37.9f) continue;
                var p = tr.TransformPoint(v[i]);
                if (Mathf.Abs(p.y - src.y) > .001f || Mathf.Abs(p.z - src.z) > .001f)
                    throw new System.Exception("Thứ tự đỉnh kính nguồn đã đổi tại đỉnh " + i);
                if (Mathf.Abs(p.x - src.x) < .00001f) continue;
                p.x = src.x; v[i] = tr.InverseTransformPoint(p); moved++;
            }
            if (moved > 0)
            {
                mesh.vertices = v; mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
                var mc = go.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == mesh) { mc.sharedMesh = null; mc.sharedMesh = mesh; }
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
            int facade = RestoreFacade(true);
            Debug.Log($"BOARDING_FLOOR1_FIX_APPLIED glass_vertices_restored={moved} facade_vertices_restored={facade} mesh={GlassAsset} dress_model_reimported={DressModel}");
            code = 0;
        }
        catch (System.Exception e) { Debug.LogException(e); }
        EditorApplication.Exit(code);
    }
}
