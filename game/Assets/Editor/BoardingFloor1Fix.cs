using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tầng 1 nhà trọ, phòng 1 (mặt hẻm x=-1.80, cửa phòng z=-41.65).
public class BoardingFloor1Fix : AssetPostprocessor
{
    const string DressModel = "Assets/Art/Models/Environment/env_boarding_dress.fbx";
    const string AlleyModel = "Assets/Art/Models/Environment/env_alley.fbx";
    const string GlassAsset = "Assets/Art/MeshesPBR/Alley_Glass_clamped.asset";
    const string NightScene = "Assets/Scenes/Night01/NightOneRealistic.unity";
    const float FacadeX = -1.80f;

    // Cửa thật đã mở dọc x=-2.37 và có tay nắm riêng trong env_boarding_house.
    // BH_Dress còn giữ tay nắm và bốn thanh gỗ của trạng thái cửa đóng cũ.
    static readonly Bounds StrayHandle = Box(-3.143f, 4.349f, -41.601f, -3.034f, 4.491f, -41.543f);
    static readonly Bounds StrayWood = Box(-3.031f, 3.579f, -41.599f, -2.529f, 3.704f, -41.587f);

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
                var mc = go.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = mesh; }
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
            Debug.Log($"BOARDING_FLOOR1_FIX_APPLIED glass_vertices_restored={moved} mesh={GlassAsset} dress_model_reimported={DressModel}");
            code = 0;
        }
        catch (System.Exception e) { Debug.LogException(e); }
        EditorApplication.Exit(code);
    }
}
