using UnityEditor;

public class ModelImportRules : AssetPostprocessor
{
    public const string ModelsRoot = "Assets/Art/Models/";
    public const string TexturesRoot = "Assets/Art/Textures/";
    public const string FpsArmsModel = ModelsRoot + "Characters/char_fps_arms.fbx";
    public const string RaincoatArmsModel = ModelsRoot + "Characters/char_fps_raincoat.fbx";
    public const string LienModel = ModelsRoot + "Characters/char_landlady_lien.fbx";
    public const string TexturesPBRRoot = "Assets/Art/TexturesPBR/";

    public static bool IsTiling(string path) => System.IO.Path.GetFileName(path).StartsWith("T_Tile");

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(TexturesRoot) && !assetPath.StartsWith(TexturesPBRRoot)) return;
        var importer = (TextureImporter)assetImporter;
        var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        if (assetPath.StartsWith(TexturesPBRRoot))
        {
            if (name.EndsWith("_normal")) { importer.textureType = TextureImporterType.NormalMap; importer.sRGBTexture = false; }
            if (name.EndsWith("_mask")) importer.sRGBTexture = false;
            return;
        }
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = true;
        importer.filterMode = UnityEngine.FilterMode.Trilinear;
        importer.anisoLevel = 8;
        importer.wrapMode = IsTiling(assetPath) ? UnityEngine.TextureWrapMode.Repeat : UnityEngine.TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 1024;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        // Poly Haven sets are named T_XNormal / T_XMask (no underscore); both hold data, not color.
        if (name.EndsWith("Normal")) { importer.textureType = TextureImporterType.NormalMap; importer.sRGBTexture = false; }
        if (name.EndsWith("Mask") || name.EndsWith("_MetallicSmoothness")) importer.sRGBTexture = false;
        if (name.EndsWith("Leaves")) { importer.alphaIsTransparency = true; importer.mipMapsPreserveCoverage = true; importer.alphaTestReferenceValue = .4f; }
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(ModelsRoot)) return;
        var importer = (ModelImporter)assetImporter;
        bool hasCharacterRemaps = assetPath == ModelsRoot + "Characters/Hung/char_hung_final.fbx" ||
            assetPath == ModelsRoot + "Characters/WomanDishwasher/Woman.fbx" ||
            assetPath == ModelsRoot + "Characters/WomanDishwasher/DishwashingProps.fbx";
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.bakeAxisConversion = false;
        // The first-person model carries the reference transform for pickup camera motion.
        importer.importCameras = assetPath == FpsArmsModel;
        importer.importLights = false;
        importer.importVisibility = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        // Preserve explicit material remaps on these animated rigs.
        if (assetPath == FpsArmsModel || assetPath == RaincoatArmsModel || assetPath == LienModel || hasCharacterRemaps) return;
        importer.materialLocation = ModelImporterMaterialLocation.External;
        importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
        importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
        if (assetPath.StartsWith(ModelsRoot + "Props/") || assetPath.StartsWith(ModelsRoot + "Environment/"))
        {
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
        }
    }
}
