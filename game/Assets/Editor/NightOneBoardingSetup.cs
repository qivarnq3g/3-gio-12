using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class NightOneBoardingSetup
{
    internal const string StairAsset = "Assets/Art/MeshesPBR/NightOneBoardingWideStairs.asset";
    const string DoorAsset = "Assets/Art/MeshesPBR/NightOneBoardingDoorFinish.asset";
    const string GroundAsset = "Assets/Art/MeshesPBR/NightOneAlleyGroundWithoutBlueBlock.asset";
    const string Finishes = "Boarding stair finishes";

    internal static void RequireAssets()
    {
        foreach (var path in new[] { StairAsset, DoorAsset, GroundAsset })
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) == null)
                throw new InvalidOperationException($"Missing boarding house mesh: {path}");
    }

    static float WideZ(float z) => z + .2f * Mathf.Clamp(z + 40.2f, 0f, 2f);

    internal static void Apply(Scene scene)
    {
        var objects = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        GameObject Find(string name) => objects.Single(t => t.name == name).gameObject;
        if (objects.Any(t => t.name == Finishes)) return;

        var stairAssets = AssetDatabase.LoadAllAssetsAtPath(StairAsset);
        T StairPart<T>(string name) where T : Object => stairAssets.OfType<T>().Single(asset => asset.name == name);
        SetMesh(Find("env_boarding_house"), AssetDatabase.LoadAssetAtPath<Mesh>(StairAsset));
        foreach (var name in new[] { "Alley_Facades", "BH_Dress", "BH_Dress_Props" })
            SetMesh(Find(name), StairPart<Mesh>(name));

        // Start with the unchanged blockout meshes and widen their colliders to match the authored stair mesh.
        foreach (var transform in objects)
        {
            if (!transform.name.StartsWith("BH_", StringComparison.Ordinal) ||
                !transform.TryGetComponent<MeshCollider>(out var collider) || !collider.enabled ||
                !transform.gameObject.activeInHierarchy || collider.sharedMesh == null)
                continue;

            var bounds = collider.sharedMesh.bounds;
            var low = transform.TransformPoint(bounds.min);
            var high = transform.TransformPoint(bounds.max);
            if (high.z <= -40.199f || high.z - low.z < .001f) continue;
            var near = WideZ(low.z);
            var far = WideZ(high.z);
            if (Mathf.Abs(near - low.z) + Mathf.Abs(far - high.z) < .0001f) continue;

            if (transform.name.EndsWith("_Divider", StringComparison.Ordinal))
            {
                high.x = -2.95f;
                low.z = near;
                high.z = far;
                Object.DestroyImmediate(collider);
                var divider = transform.gameObject.AddComponent<BoxCollider>();
                divider.center = transform.InverseTransformPoint((low + high) * .5f);
                divider.size = transform.InverseTransformVector(high - low);
                continue;
            }

            var factor = (far - near) / (high.z - low.z);
            var position = transform.position;
            var scale = transform.localScale;
            scale.z *= factor;
            transform.localScale = scale;
            position.z = near + (position.z - low.z) * factor;
            transform.position = position;
        }

        foreach (var transform in objects)
        {
            if (!transform.name.StartsWith("Boarding ", StringComparison.Ordinal) ||
                !transform.TryGetComponent<Light>(out var light)) continue;
            var position = transform.position;
            position.z = WideZ(position.z);
            transform.position = position;
            if (transform.name.StartsWith("Boarding landing lamp ", StringComparison.Ordinal)) light.intensity = 3.5f;
        }

        var room7 = Find("env_room7_door");
        var doorAssets = AssetDatabase.LoadAllAssetsAtPath(DoorAsset);
        var doorMesh = doorAssets.OfType<Mesh>().Single();
        var doorMaterials = new[]
        {
            doorAssets.OfType<Material>().Single(m => m.name == "Boarding door - matte walnut"),
            doorAssets.OfType<Material>().Single(m => m.name == "Boarding door - matte walnut trim"),
            room7.GetComponent<MeshRenderer>().sharedMaterials.Single(m => m.name == "M_MetalHandle")
        };
        // Keep the moving leaf collider on the same mesh and hinge as the rendered door.
        room7.GetComponent<MeshFilter>().sharedMesh = doorMesh;
        room7.GetComponent<MeshCollider>().sharedMesh = doorMesh;
        room7.GetComponent<MeshRenderer>().sharedMaterials = doorMaterials;
        foreach (int room in new[] { 1, 2, 3, 4, 5, 6, 8, 9 })
        {
            int floor = 1 + (room - 1) / 3;
            var leaf = Find($"BH_F{floor}_Room{room}_Door");
            Object.DestroyImmediate(leaf.GetComponent<Collider>());
            leaf.transform.SetPositionAndRotation(new Vector3(-2.375f - 3.8f * ((room - 1) % 3), floor * 3.4f, -41.65f), Quaternion.identity);
            leaf.GetComponent<MeshFilter>().sharedMesh = doorMesh;
            var renderer = leaf.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = doorMaterials;
            renderer.enabled = true;
            var seal = leaf.AddComponent<BoxCollider>();
            seal.center = new Vector3(-.425f, 1.05f, 0f);
            seal.size = new Vector3(.9f, 2.1f, .06f);
        }

        var ground = Find("Alley_Ground");
        var groundMesh = AssetDatabase.LoadAssetAtPath<Mesh>(GroundAsset);
        SetMesh(ground, groundMesh);
        var groundRenderer = ground.GetComponent<MeshRenderer>();
        groundRenderer.sharedMaterials = groundRenderer.sharedMaterials.Where(m => m.name != "M_PlasticBlue").ToArray();

        var finishes = new GameObject(Finishes);
        SceneManager.MoveGameObjectToScene(finishes, scene);
        var steel = StairPart<Material>("Stair handrail - graphite enamel");
        var fittings = new[] { steel, StairPart<Material>("Stair nosing - charcoal grip"), StairPart<Material>("Stair nosing - muted silver edge") };
        for (int floor = 0; floor < 3; floor++)
        {
            var pair = AddFittings(finishes.transform, $"Flight pair {floor + 1}", StairPart<Mesh>($"Stair finishes {floor + 1}"), fittings);
            var guard = new GameObject($"Boarding landing guard {floor}");
            guard.transform.SetParent(pair, false);
            var box = guard.AddComponent<BoxCollider>();
            box.center = new Vector3(-6.617f, floor * 3.4f + 2.2f, -39f);
            box.size = new Vector3(.055f, 1f, 2.39f);

            var lamp = new GameObject($"Stair tread fill {floor + 1}");
            lamp.transform.SetParent(finishes.transform, false);
            lamp.transform.SetPositionAndRotation(new Vector3(-3.02f, floor * 3.4f + 2.43f, -38.4f), Quaternion.LookRotation(new Vector3(-1f, -.83f, 0f)));
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = new Color(1f, .84f, .64f);
            light.range = 4f;
            light.intensity = 1.7f;
            light.spotAngle = 66f;
            light.innerSpotAngle = 39f;
            lamp.AddComponent<UniversalAdditionalLightData>();
        }
        const string supports = "Inner handrail tread supports";
        AddFittings(finishes.transform, supports, StairPart<Mesh>(supports), new[] { steel });
    }

    static void SetMesh(GameObject target, Mesh mesh)
    {
        target.GetComponent<MeshFilter>().sharedMesh = mesh;
        if (target.TryGetComponent<MeshCollider>(out var collider)) collider.sharedMesh = mesh;
    }

    static Transform AddFittings(Transform parent, string name, Mesh mesh, Material[] materials)
    {
        var fittings = new GameObject(name);
        fittings.transform.SetParent(parent, false);
        fittings.AddComponent<MeshFilter>().sharedMesh = mesh;
        fittings.AddComponent<MeshRenderer>().sharedMaterials = materials;
        return fittings.transform;
    }
}
