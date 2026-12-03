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
    const string GlassColliderAsset = "Assets/Art/MeshesPBR/60522_1043893792.asset";
    const string FacadeAsset = "Assets/Art/MeshesPBR/61050_460502545.asset";
    const string NightScene = "Assets/Scenes/Night01/NightOneRealistic.unity";
    // Mép tường đã dịch so với FBX. Dịch cả cụm 4 cm; vành khung ăn vào
    // tường 1 cm theo Y/Z để kín cả góc bevel 7,5 mm, không chỉ giữa cạnh.
    const float LargeWindowOffsetX = .040f;
    const float FrameRimOverlap = .010f;

    // Cửa thật đã mở dọc x=-2.37 và có tay nắm riêng trong env_boarding_house.
    // BH_Dress còn giữ tay nắm và bốn thanh gỗ của trạng thái cửa đóng cũ.
    static readonly Bounds StrayHandle = Box(-3.143f, 4.349f, -41.601f, -3.034f, 4.491f, -41.543f);
    static readonly Bounds StrayWood = Box(-3.031f, 3.579f, -41.599f, -2.529f, 3.704f, -41.587f);
    // Two ground-floor windows and two openings per residential floor.
    static readonly Bounds BoardingWindows = Box(-2.00f, .8f, -48.1f, -1.65f, 12.6f, -38.0f);
    const float RearFrameX = -1.735f; // Housing wall spans x=-1.80 to -1.75; bury the rim past both faces.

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
            var removed = RemoveRoomOneDoor(f);
            handles += removed.handles;
            wood += removed.wood;
        }
        // MeshCollider dùng chung mesh này (nếu có) cũng không còn các tam giác đã bỏ.
        Debug.Log($"BOARDING_DRESS_ROOM1_DOOR handle_triangles_removed={handles} wood_triangles_removed={wood}");
    }

    static (int handles, int wood) RemoveRoomOneDoor(MeshFilter filter)
    {
        var renderer = filter.GetComponent<MeshRenderer>();
        if (renderer == null) return (0, 0);

        var mesh = filter.sharedMesh;
        var materials = renderer.sharedMaterials;
        var toWorld = filter.transform.localToWorldMatrix;
        int handles = 0, wood = 0;
        for (int s = 0; s < mesh.subMeshCount && s < materials.Length; s++)
        {
            switch (materials[s]?.name)
            {
                case "M_MetalHandle":
                    handles += RemoveInside(mesh, s, toWorld, StrayHandle);
                    break;
                case "M_DoorWoodDark":
                    wood += RemoveInside(mesh, s, toWorld, StrayWood);
                    break;
            }
        }
        return (handles, wood);
    }

    static void PatchNightDress()
    {
        var filter = GameObject.Find("BH_Dress")?.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null)
            throw new System.Exception("Không tìm thấy mesh BH_Dress trong cảnh Đêm 1");

        var mesh = filter.sharedMesh;
        var path = AssetDatabase.GetAssetPath(mesh);
        if (path == DressModel || path == NightOneBoardingSetup.StairAsset) return;
        if (path != NightOneRealisticSetup.DressNoBedMesh)
            throw new System.Exception("BH_Dress dùng asset chưa được hỗ trợ: " + path);

        // The generated scene uses a saved copy, so reimporting the FBX cannot update it.
        var removed = RemoveRoomOneDoor(filter);
        if (removed.handles + removed.wood > 0)
        {
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            var collider = filter.GetComponent<MeshCollider>();
            if (collider != null && collider.sharedMesh == mesh)
            {
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
            }
        }
        Debug.Log($"BOARDING_NIGHT_DRESS_ROOM1_DOOR handle_triangles_removed={removed.handles} wood_triangles_removed={removed.wood}");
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
            AlignGlass(false);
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
        // Hộp chọn và mục tiêu gắn với tọa độ model; từ chối instance bị dời/xoay.
        if (filter.transform.localToWorldMatrix != Matrix4x4.identity || sourceFilter.transform.localToWorldMatrix != Matrix4x4.identity)
            throw new System.Exception("Facade cần transform identity để áp dụng tọa độ phòng 1");
        var sourceMaterials = sourceFilter.GetComponent<MeshRenderer>().sharedMaterials;
        var materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
        var sv = source.vertices; var sn = source.normals;
        var vertices = mesh.vertices; var normals = mesh.normals;
        var positions = new Dictionary<int, Vector3>();
        foreach (int s in new[] { 12, 13 })
        {
            string material = s == 12 ? "M_AluminumFrame" : "M_SteelPaintedBlue";
            if (sourceMaterials[s].name != material || materials[s].name != material)
                throw new System.Exception("Slot vật liệu facade đã đổi: " + s);
            var src = FacadeTriangles(sv, source.GetTriangles(s), BoardingWindows);
            var dst = FacadeTriangles(vertices, mesh.GetTriangles(s), BoardingWindows);
            if (src.Count == 0 || src.Count != dst.Count)
                throw new System.Exception("Số tam giác facade nguồn/đích không khớp: " + material);
            int before = positions.Count;
            for (int k = 0; k < src.Count; k++)
            {
                int a = src[k], b = dst[k];
                var target = FacadeTarget(sv[a], s == 12);
                bool originalYZ = Mathf.Abs(sv[a].y - vertices[b].y) <= .00001f && Mathf.Abs(sv[a].z - vertices[b].z) <= .00001f;
                bool targetYZ = Mathf.Abs(target.y - vertices[b].y) <= .00001f && Mathf.Abs(target.z - vertices[b].z) <= .00001f;
                if ((!originalYZ && !targetYZ)
                    || (sn[a] - normals[b]).sqrMagnitude > 1e-8f)
                    throw new System.Exception("Thứ tự góc tam giác facade đã đổi: " + material + " corner=" + k);
                if (positions.TryGetValue(b, out var previous) && (previous - target).sqrMagnitude > 1e-10f)
                    throw new System.Exception("Đỉnh facade ghép tới hai mục tiêu khác nhau: " + b);
                positions[b] = target;
            }
            Debug.Log($"T1_FACADE_PLAN material={material} triangles={src.Count / 3} vertices={positions.Count - before} offset_x={LargeWindowOffsetX:F4} rim_overlap={(s == 12 ? FrameRimOverlap : 0):F4} source_x=[{src.Min(i => sv[i].x):F4},{src.Max(i => sv[i].x):F4}] source_y=[{src.Min(i => sv[i].y):F4},{src.Max(i => sv[i].y):F4}] source_z=[{src.Min(i => sv[i].z):F4},{src.Max(i => sv[i].z):F4}]");
        }
        // Không cho phép đỉnh được phục hồi dùng chung với cấu phần ngoài hai submesh.
        for (int s = 0; s < mesh.subMeshCount; s++)
            if (s != 12 && s != 13 && mesh.GetTriangles(s).Any(positions.ContainsKey))
                throw new System.Exception("Đỉnh facade dùng chung với submesh khác: " + s);
        int moved = 0;
        foreach (var pair in positions)
        {
            if ((vertices[pair.Key] - pair.Value).sqrMagnitude < 1e-12f) continue;
            vertices[pair.Key] = pair.Value;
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
        Debug.Log($"T1_FACADE_RESTORE save={save} vertices_to_restore={moved} selected_vertices={positions.Count} mesh={FacadeAsset}");
        return moved;
    }

    static Vector3 FacadeTarget(Vector3 source, bool frame)
    {
        bool large = source.y > 3f && source.z > -43.3f && source.z < -41.7f;
        var target = source;
        if (large) target.x += LargeWindowOffsetX;
        if (!frame) return target;

        // Keep the visible face and bevel. Extend the rear part into the wall so
        // grazing views along the corridor cannot see daylight behind the frame.
        float rear = large ? -1.83f : -1.85f;
        float depth = Mathf.InverseLerp(-1.89f, rear, source.x);
        target.x = Mathf.Lerp(large ? -1.89f + LargeWindowOffsetX : -1.89f, RearFrameX, depth);
        if (large)
        {
            float height = source.y - Mathf.FloorToInt(source.y / BoardingStairwell.Storey) * BoardingStairwell.Storey;
            if (height < .06f) target.y -= FrameRimOverlap;
            else if (height > 2.24f) target.y += FrameRimOverlap;
            if (source.z < -43.19f) target.z -= FrameRimOverlap;
            else if (source.z > -41.81f) target.z += FrameRimOverlap;
        }
        return target;
    }

    static List<int> FacadeTriangles(Vector3[] vertices, int[] triangles, Bounds area)
    {
        var local = new List<int>();
        for (int k = 0; k < triangles.Length; k += 3)
        {
            int inside = 0;
            for (int j = 0; j < 3; j++) if (area.Contains(vertices[triangles[k + j]])) inside++;
            if (inside == 0) continue;
            if (inside != 3) throw new System.Exception("Tam giác facade đi qua biên vùng sửa; dừng để tránh kéo lệch mặt ngoài T1");
            local.Add(triangles[k]); local.Add(triangles[k + 1]); local.Add(triangles[k + 2]);
        }
        return local;
    }

    static (int render, int collider) AlignGlass(bool save)
    {
        var go = GameObject.Find("Alley_Glass");
        if (go == null) throw new System.Exception("Không tìm thấy Alley_Glass trong scene Đêm 1");
        if (go.transform.localToWorldMatrix != Matrix4x4.identity)
            throw new System.Exception("Kính cần transform identity để áp dụng tọa độ phòng 1");
        var mesh = go.GetComponent<MeshFilter>().sharedMesh;
        var mc = go.GetComponent<MeshCollider>();
        if (AssetDatabase.GetAssetPath(mesh) != GlassAsset) throw new System.Exception("Alley_Glass không dùng " + GlassAsset);
        if (!mc || AssetDatabase.GetAssetPath(mc.sharedMesh) != GlassColliderAsset)
            throw new System.Exception("Collider kính không dùng asset riêng " + GlassColliderAsset);
        var source = AssetDatabase.LoadAllAssetsAtPath(AlleyModel).OfType<Mesh>().Single(m => m.name == "Alley_Glass");
        int render = AlignGlassMesh(mesh, source, save);
        int collider = AlignGlassMesh(mc.sharedMesh, source, save);
        // Giữ nguyên tham chiếu collider riêng; không thay bằng toàn bộ mesh render.
        if (save && collider > 0) { var ownMesh = mc.sharedMesh; mc.sharedMesh = null; mc.sharedMesh = ownMesh; }
        return (render, collider);
    }

    static int AlignGlassMesh(Mesh mesh, Mesh source, bool save)
    {
        if (source.vertexCount != mesh.vertexCount || source.subMeshCount != mesh.subMeshCount)
            throw new System.Exception("Cấu trúc kính nguồn đã đổi; không thể ghép đỉnh an toàn");
        for (int s = 0; s < mesh.subMeshCount; s++)
            if (!source.GetTriangles(s).SequenceEqual(mesh.GetTriangles(s)))
                throw new System.Exception("Thứ tự tam giác kính nguồn đã đổi");
        var original = source.vertices;
        var v = mesh.vertices; int moved = 0, selected = 0;
        for (int i = 0; i < v.Length; i++)
        {
            var src = original[i];
            if (!BoardingWindows.Contains(src)) continue;
            bool largeWindow = src.y > 3f && src.z > -43.3f && src.z < -41.7f;
            selected++;
            var p = v[i];
            if (Mathf.Abs(p.y - src.y) > .001f || Mathf.Abs(p.z - src.z) > .001f)
                throw new System.Exception("Thứ tự đỉnh kính nguồn đã đổi tại đỉnh " + i);
            // Mục tiêu cố định từ nguồn, không cộng dồn vào asset đã dịch.
            float x = src.x + (largeWindow ? LargeWindowOffsetX : 0);
            if (Mathf.Abs(p.x - x) < .000001f) continue;
            p.x = x; v[i] = p; moved++;
        }
        if (save && moved > 0)
        {
            mesh.vertices = v; mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
        }
        Debug.Log($"T1_GLASS_ALIGN save={save} mesh={AssetDatabase.GetAssetPath(mesh)} selected_vertices={selected} moved_vertices={moved} large_window_offset_x={LargeWindowOffsetX:F4}");
        return moved;
    }

    // Khi tái sinh scene bằng generator dùng chung, chạy lại Patch sau bước sinh.
    internal static void FitWindows()
    {
        var glass = AlignGlass(true);
        int facade = RestoreFacade(true);
        Debug.Log($"BOARDING_WINDOWS_FITTED glass={glass.render} collider={glass.collider} frame={facade}");
    }

    public static void Patch()
    {
        int code = 1;
        try
        {
            AssetDatabase.ImportAsset(DressModel, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            EditorSceneManager.OpenScene(NightScene);
            PatchNightDress();
            FitWindows();
            code = 0;
        }
        catch (System.Exception e) { Debug.LogException(e); }
        EditorApplication.Exit(code);
    }
}
