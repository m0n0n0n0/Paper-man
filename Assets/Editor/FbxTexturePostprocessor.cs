using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>
/// Automatically assigns textures to materials when the FBX or textures are imported.
/// Triggers on both FBX import and texture additions to ensure materials stay updated.
/// </summary>
public class FbxTexturePostprocessor : AssetPostprocessor
{
    private static readonly Dictionary<string, (string albedo, string normal, string metallic)> MaterialMap = new()
    {
        {"binder_notebook", ("binder_notebook_diff_2k.png", "binder_notebook_nor_gl_2k.png", "binder_notebook_metal_2k.png")},
        {"cardboard_box_01", ("cardboard_box_01_diff_2k.png", "cardboard_box_01_nor_gl_2k.png", "cardboard_box_01_rough_2k.png")},
        {"cigarette_pack", ("cigarette_pack_diff_2k.png", "cigarette_pack_nor_gl_2k.png", "cigarette_pack_metal_2k.png")},
        {"classic_laptop", ("classic_laptop_diff_2k.png", "classic_laptop_nor_gl_2k.png", "classic_laptop_metal_2k.png")},
        {"classic_laptop_screen", ("08243909e1fb56d79ee455e09f1ed4b.png", null, null)},
        {"fishermans_hat", ("fishermans_hat_diff_2k.png", "fishermans_hat_nor_gl_2k.png", "fishermans_hat_metal_2k.png")},
        {"fishermans_hat.001", ("fishermans_hat_diff_2k.png", "fishermans_hat_nor_gl_2k.png", "fishermans_hat_metal_2k.png")},
        {"glass", (null, null, null)},
        {"long_life_food", ("long_life_food_diff_2k.png", "long_life_food_nor_gl_2k.png", "long_life_food_metal_2k.png")},
        {"mat_106.001", ("0000021A9EA3E440.png", null, null)},
        {"mat_11.009", ("000002C73176C4C0.png", null, null)},
        {"mat_111", ("e735be7212350f29f7723551f2399acb.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_111.001", ("33131c0e9eed2430f6a99e19cd1bda1c.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_111.002", ("f06e4d379d5fdc555b5f3e86ee1e77a.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_12.001", ("0000021AA31DA6D0.png", null, null)},
        {"mat_120.001", ("0000021A9B18E130.png", null, null)},
        {"mat_128", ("09b5b40030e3ca3d91c7de84601b6b04.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_128.001", ("8aae7185f88a41c9334b3ece4d69ad5d.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_128.002", ("669b0603c0e5849b66ae676f2778ab02.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_128.003", ("1bec5a76d48514916a4a2ceb343d5000.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_128.004", ("76650f52f55154da53a7c4ff450037db.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_129.001", ("0000021A5CC2B2A0.png", null, null)},
        {"mat_130", ("0000022FB389D2C0.png", null, null)},
        {"mat_15.004", ("00000219F0F55550.png", null, null)},
        {"mat_15.009", ("000002C6E4FD7C40.png", null, null)},
        {"mat_157.001", ("0000021A9F3F4A50.png", null, null)},
        {"mat_16.009", ("000002C6D8423390.png", null, null)},
        {"mat_169.002", ("0000026D9D880120.png", null, null)},
        {"mat_193", ("00000270F42A3AD0.png", null, null)},
        {"mat_23.009", ("000002C6E4FDC080.png", null, null)},
        {"mat_267", ("0000022FED5BDB20.png", null, null)},
        {"mat_27.002", ("0000021A9EDCFEF0.png", null, null)},
        {"mat_28.002", ("0000021A9B1983C0.png", null, null)},
        {"mat_3.001", ("000002C7159D82A0.png", null, null)},
        {"mat_3.008", ("000002C7159D82A0.png", null, null)},
        {"mat_36.005", ("0000021AA2BB32E0.png", null, null)},
        {"mat_37.003", ("0000021A9F2E5890.png", null, null)},
        {"mat_37.004", ("0000021A9F2E5890.png", null, null)},
        {"mat_38.004", ("0000021AA33B46D0.png", null, null)},
        {"mat_41.007", ("000002C731770D00.png", null, null)},
        {"mat_42.002", ("0000021A9EA31550.png", null, null)},
        {"mat_54", ("000002301D5FD4B0.png", null, null)},
        {"mat_55", ("879c694b1a404230016bb8dfc83fa750.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_56", ("97b456393b5a7354da5cab7e322f118b.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_56.001", ("437a6cabc5f593004f512ab460bce659.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_57", ("3c8f514d0aa184f72ce241c5121840c.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_58", ("cd258a6351037537871776b37b2d26f.jpg", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_58.001", ("f7874f7a39751a371e26ffc0579e972.jpg", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_58.002", ("0d97688f4fea293a2b7adf3722c0815.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_58.003", ("export_sm_243_003.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_58.004", ("export_sm_243_004.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_58.005", ("f87fc9819a78a77a3a37f3a9e386ac3.png", "flour_nor_gl_2k.exr", "flour_rough_2k.exr")},
        {"mat_60", ("6085f640db9cd6a867e75d89575b510.jpg", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_60.001", ("1e16b2ed62a2563e4db7ab8d4cb35631.jpg", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_60.002", ("62d9e6bd8f4fdbd00b2182a65c2543c9.jpg", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_60.003", ("42e2b09303502d5ef8454425d73ab98f.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_60.004", ("2f1baad66bac1f29bb95d117719bc675.jpg", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_60.005", ("1786ecd917785966bc7358750d8238fd.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_60.006", ("ada3aa09ef6add4119640d32c80000cf.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_62", ("c5d0252564316a784af4cb0d92e6e44b.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_63", ("0b4cf2a5961ede10c263cd0e623802d4.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"mat_63.002", ("0000027123DBDCD0.png", null, null)},
        {"mat_76.001", ("0000021A70AB4F50.png", null, null)},
        {"mat_9.009", ("000002C6E4FFF390.png", null, null)},
        {"mat_96.001", ("0000021A9EDCB6B0.png", null, null)},
        {"mat_96.002", ("0000021A9EDCB6B0.png", null, null)},
        {"mat_98.001", ("000001B146393CE0.png", null, null)},
        {"Material.011", ("gm_gbl_prop_Plastic_Tub_c.png", "gm_gbl_prop_Plastic_Tub_n.png", null)},
        {"No Name", ("curly_teddy_checkered_diff_2k.png", "curly_teddy_checkered_nor_gl_2k.png", "curly_teddy_checkered_metal_2k.png")},
        {"plastic trim.003", (null, null, null)},
        {"polished wood trim", ("miles_mo_polished_wood_trim_01_c.texture.png", "miles_mo_polished_wood_trim_01_n.texture.png", "miles_mo_polished_wood_trim_01_g.texture.png")},
        {"polished wood trim.001", ("miles_mo_polished_wood_trim_01_c.texture.png", "miles_mo_polished_wood_trim_01_n.texture.png", "miles_mo_polished_wood_trim_01_g.texture.png")},
        {"polished wood trim.003", ("miles_mo_polished_wood_trim_01_c.texture.png", "miles_mo_polished_wood_trim_01_n.texture.png", "miles_mo_polished_wood_trim_01_g.texture.png")},
        {"shiny metal trim.001", (null, null, null)},
        {"sm_619_white", (null, null, null)},
        {"sm_0.011", ("os_officechairs_01_c.texture copy.png", "os_officechairs_01_n.texture copy.png", null)},
        {"sm_13.001", ("mj_apt_calendar_c.png", null, null)},
        {"sm_21", ("os_chinese_takeout_01_c.png", "os_chinese_takeout_01_n.png", null)},
        {"sm_21.001", ("os_chinese_takeout_01_c.png", "os_chinese_takeout_01_n.png", null)},
        {"sm_250", (null, null, null)},
        {"sm_574", ("os_pizzaboxes_01_c.png", null, null)},
        {"sm_610", ("os_clothing_folded_c.png", "os_clothing_folded_n.png", null)},
        {"tape", ("jk_gbl_prop_tape_01_c.png", "jk_gbl_prop_tape_01_n.png", null)},
        {"wall_clock", ("wall_clock_diff_2k.jpg", "wall_clock_nor_gl_2k.exr", "wall_clock_metal_2k.exr")},
        {"wall_clock_glass", ("wall_clock_glass_alpha_2k.png", null, "wall_clock_glass_rough_2k.png")},
        // sm_619: Blender BSDF Base Color is solid dark gray, NOT linked to diffuse texture
        {"Material.008", (null, "os_desktopfan_01_n.texture copy.png", "os_desktopfan_01_g.texture copy.png")},
        {"wood trim chestnut", ("000001E2A787E0D0.png", null, null)},
        {"插画9", ("f78b0966bcf67632a33dd6d760b4ab2.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"木地板", ("laminate_floor_03_diff_2k.png", "laminate_floor_03_nor_gl_2k.png", "laminate_floor_03_rough_2k.png")},
        {"木柜板", ("oak_veneer_01_diff_2k.png", "oak_veneer_01_nor_gl_2k.png", "oak_veneer_01_rough_2k.png")},
        {"材质", ("73b87555d074f7549f5f9a7b0d75bb11.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"材质.001", ("gingham_check_diff_2k.png", "gingham_check_nor_gl_2k.png", "gingham_check_metal_2k.png")},
        {"材质.002", ("poly_wool_herringbone_diff_2k.png", "poly_wool_herringbone_nor_gl_2k.png", "poly_wool_herringbone_metal_2k.png")},
        {"材质.003", ("curly_teddy_checkered_diff_2k.png", "curly_teddy_checkered_nor_gl_2k.png", "curly_teddy_checkered_metal_2k.png")},
        {"材质.004", ("b24c825528c1fd67c5ab0f78272b10a8.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"材质.005", (null, "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"材质.006", ("e0c2e5570309fffffacdcf5b182c2f3f.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"材质.007", ("be6abb8e942e43594af39263a2825e4b.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"材质.008", ("hessian_380_diff_2k.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"材质.009", ("14e048e7b690dd7e412e830e6c5f6f4.png", "flour_nor_gl_2k.png", "flour_rough_2k.png")},
        {"材质.010", (null, null, null)},
        {"水泥墙", ("moon_01_diff_2k.png", "moon_01_nor_gl_2k.png", "moon_01_rough_2k.png")},
        {"灰色亚麻布", ("jogging_melange_diff_2k.png", "jogging_melange_nor_gl_2k.png", "jogging_melange_metal_2k.png")},
        {"铁杆1", ("concrete_floor_damaged_01_diff_2k.png", "concrete_floor_damaged_01_nor_gl_2k.png", "concrete_floor_damaged_01_rough_2k.png")},
        {"stationery_supplies", ("stationery_supplies_diff.png", null, null)},
        {"木柜板.002", ("oak_veneer_01_diff_2k.png", "oak_veneer_01_nor_gl_2k.png", "oak_veneer_01_rough_2k.png")},
        {"材质.011", ("interior_tiles_diff_2k.jpg", "interior_tiles_nor_gl_2k.exr", "interior_tiles_rough_2k.exr")},
        {"材质.012", (null, null, null)},
        // Male Employee character - Blender material "Material.001"
        {"Material.001", ("NPC_employee_low_BODY2_AlbedoTransparency.png", "NPC_employee_low_BODY2_Normal.jpg", "NPC_employee_low_BODY2_MetallicSmoothness.png")},
    };

    private const string TextureDir = "Assets/PaperScene/Dev/textures";
    private const string TargetFbx = "室内工作室公寓场景1blend.fbx";
    private const string TargetScene = "test";

    // Materials that need a non-white _BaseColor to match Blender appearance.
    // Blender FBX export bakes material colors, but our postprocessor resets to white.
    // Override here for materials where Blender uses a non-white base color.
    private static readonly Dictionary<string, Color> BaseColorOverrides = new()
    {
        // sm_619: Blender BSDF Base Color is solid dark gray (0.216, 0.216, 0.216)
        {"Material.008", new Color(0.216f, 0.216f, 0.216f, 1f)},
        // wall_clock: Blender HUE/SAT node with Value=0.22 darkens texture to ~22% brightness
        {"wall_clock", new Color(0.22f, 0.22f, 0.22f, 1f)},
        // wall_clock_glass: white base (1,1,1,0.08), alpha texture controls transparency
        {"wall_clock_glass", new Color(1f, 1f, 1f, 0.08f)},
        // sm_248: Blender BSDF Base Color is solid light gray (0.8,0.8,0.8), no BaseMap
        {"材质.005", new Color(0.8f, 0.8f, 0.8f, 1f)},
    };

    // Per-material property overrides applied after texture assignment.
    // Blender roughness maps store roughness in alpha, but Unity reads it as smoothness.
    // Set SmoothnessTextureChannel=1 to use _Smoothness float instead of metallic-map alpha.
    private static readonly Dictionary<string, (string prop, float value)[]> MaterialPropertyOverrides = new()
    {
        // wall_clock: matte finish clock body. Blender metal map alpha is roughness (inverted).
        {"wall_clock", new[] {
            ("_SmoothnessTextureChannel", 1f),
            ("_Smoothness", 0.15f),
            ("_Metallic", 0f),
        }},
        // wall_clock_glass: transparent glass cover. Blender: (1,1,1,0.4), Metallic=0.29, Smoothness=1
        {"wall_clock_glass", new[] {
            ("_SmoothnessTextureChannel", 1f),
            ("_Smoothness", 1f),
            ("_Metallic", 0.29f),
        }},
    };

    // Extensions to try when looking for textures (in order of preference)
    private static readonly string[] TextureExtensions = { ".png", ".jpg", ".jpeg", ".exr" };

    // Retry state for startup robustness: textures may not be imported yet when
    // the FBX postprocessor fires, so we retry over multiple editor updates.
    private static string _pendingFbxPath;
    private static int _retryCount;
    private const int MaxRetries = 60;

    /// <summary>
    /// Smart texture finder that tries multiple filename variants to match.
    /// Handles name changes from Blender conversion (stripped ".texture" / ".texture copy" suffixes, extension changes).
    /// Falls back to GUID-based search when direct path loading fails (handles broken imports).
    /// </summary>
    private static Texture2D FindTexture(string baseName)
    {
        if (string.IsNullOrEmpty(baseName)) return null;

        // Generate candidate names to try
        var candidates = new List<string>();

        string nameNoExt = Path.GetFileNameWithoutExtension(baseName);
        string ext = Path.GetExtension(baseName).ToLowerInvariant();

        // 1. Exact name in map
        candidates.Add(baseName);

        // 2. Same name but with each extension
        if (!string.IsNullOrEmpty(nameNoExt))
        {
            foreach (var tryExt in TextureExtensions)
            {
                candidates.Add(nameNoExt + tryExt);
            }
        }

        // 3. Strip ".texture copy" suffix and try
        string cleaned = nameNoExt.Replace(".texture copy", "").Replace(".texture", "");
        if (cleaned != nameNoExt)
        {
            foreach (var tryExt in TextureExtensions)
            {
                candidates.Add(cleaned + tryExt);
            }
        }

        // 4. Try ".png" version for ".webp" references (old Blender names)
        if (ext == ".webp")
        {
            foreach (var tryExt in TextureExtensions)
            {
                candidates.Add(nameNoExt + tryExt);
            }
        }

        // Phase 1: Try direct path loading in TextureDir
        foreach (var candidate in candidates)
        {
            var path = $"{TextureDir}/{candidate}";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;
        }

        // Phase 2: GUID-based fallback for files that fail to import correctly
        // (e.g., .png files that import as DefaultAsset due to naming conflicts)
        string searchName = cleaned; // use the cleaned name (no ".texture copy" / ".texture")
        var guids = AssetDatabase.FindAssets(searchName + " t:Texture2D");
        foreach (var guid in guids)
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            // Skip non-Project paths and the broken TextureDir copies we already tried
            if (!p.StartsWith("Assets/PaperScene/")) continue;
            // Prefer Dev/textures entries over Arts copies
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (tex != null)
            {
                // Normal maps: prefer .texture copy versions (loaded as Texture2D)
                // in the Dev/textures directory
                if (p.StartsWith(TextureDir + "/")) return tex;
            }
        }

        // Phase 3: Accept any working match under PaperScene
        foreach (var guid in guids)
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (!p.StartsWith("Assets/PaperScene/")) continue;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (tex != null) return tex;
        }

        return null;
    }

    private void OnPreprocessModel()
    {
        if (!assetPath.Contains(TargetFbx)) return;

        ModelImporter importer = (ModelImporter)assetImporter;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
    }

    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        bool shouldUpdate = false;

        foreach (string path in importedAssets)
        {
            if (path.Contains(TargetFbx))
            {
                shouldUpdate = true;
                break;
            }
            if (path.StartsWith(TextureDir) && (path.EndsWith(".png") || path.EndsWith(".jpg") || path.EndsWith(".exr")))
            {
                shouldUpdate = true;
                break;
            }
        }

        if (shouldUpdate)
        {
            string fbxPath = FindFbxPath();
            if (!string.IsNullOrEmpty(fbxPath))
            {
                ScheduleRetry(fbxPath);
            }
        }
    }

    private static void ScheduleRetry(string fbxPath)
    {
        _pendingFbxPath = fbxPath;
        _retryCount = 0;
        EditorApplication.update -= RetryAssign;
        EditorApplication.update += RetryAssign;
    }

    private static void RetryAssign()
    {
        if (string.IsNullOrEmpty(_pendingFbxPath))
        {
            EditorApplication.update -= RetryAssign;
            return;
        }

        _retryCount++;
        int assigned = AssignTexturesToFbxMaterials(_pendingFbxPath);

        // If all mapped materials got textures, or we exceeded retries, stop
        if (assigned >= MaterialMap.Count || _retryCount >= MaxRetries)
        {
            EditorApplication.update -= RetryAssign;
            _pendingFbxPath = null;
            Debug.Log($"[FbxTexturePostprocessor] Final: {assigned}/{MaterialMap.Count} after {_retryCount} retries");
            // Fix scene material instances (lost textures, non-white _BaseColor)
            FixSceneMaterialInstances();
        }
    }

    private static string FindFbxPath()
    {
        var guids = AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(TargetFbx));
        foreach (var guid in guids)
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.Contains(TargetFbx)) return p;
        }
        return null;
    }

    private static int AssignTexturesToFbxMaterials(string fbxPath)
    {
        try
        {
            var allAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            int assigned = 0;

            foreach (var asset in allAssets)
            {
                var mat = asset as Material;
                if (mat == null) continue;

                if (MaterialMap.TryGetValue(mat.name, out var tex))
                {
                    bool anyAssigned = false;
                    // Count null-entry materials as "handled" to avoid
                    // unnecessary retries.
                    if (string.IsNullOrEmpty(tex.albedo) && string.IsNullOrEmpty(tex.normal) && string.IsNullOrEmpty(tex.metallic))
                    {
                        assigned++;
                        continue;
                    }
                    if (!string.IsNullOrEmpty(tex.albedo))
                    {
                        var t = FindTexture(tex.albedo);
                        if (t != null) { mat.SetTexture("_BaseMap", t); mat.SetTexture("_MainTex", t); anyAssigned = true; }
                    }
                    if (!string.IsNullOrEmpty(tex.normal))
                    {
                        var t = FindTexture(tex.normal);
                        if (t != null) { mat.SetTexture("_BumpMap", t); mat.EnableKeyword("_NORMALMAP"); anyAssigned = true; }
                    }
                    if (!string.IsNullOrEmpty(tex.metallic))
                    {
                        var t = FindTexture(tex.metallic);
                        if (t != null) { mat.SetTexture("_MetallicGlossMap", t); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); anyAssigned = true; }
                    }
                    if (anyAssigned)
                    {
                        // Set _BaseColor: use override if defined, otherwise default to white
                        // to avoid FBX-exported color tints (e.g., fishermans_hat.001 had blue _BaseColor)
                        Color baseColor = BaseColorOverrides.TryGetValue(mat.name, out var c) ? c : Color.white;
                        mat.SetColor("_BaseColor", baseColor);
                        // Apply per-material property overrides (smoothness, metallic, etc.)
                        ApplyPropertyOverrides(mat);
                        EditorUtility.SetDirty(mat);
                        assigned++;
                    }
                }
            }

            // NOTE: SaveAssets is NOT called here because embedded FBX materials
            // are regenerated on every import. Textures are assigned fresh each time
            // via the retry mechanism in RetryAssign, which runs on editor update.
            return assigned;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FbxTexturePostprocessor] Error: {e.Message}");
            return 0;
        }
    }

    [MenuItem("Paper Man/FBX TEST/Report Material Coverage")]
    private static void ReportMaterialCoverage()
    {
        string fbxPath = FindFbxPath();
        if (string.IsNullOrEmpty(fbxPath))
        {
            Debug.LogError($"[FbxTexturePostprocessor] Could not find target FBX: {TargetFbx}");
            return;
        }

        var presentMappedNames = new HashSet<string>();
        var unmappedFbxMaterials = new List<string>();
        var missingTextures = new List<string>();
        int fbxMaterialCount = 0;

        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (!(asset is Material material))
                continue;

            fbxMaterialCount++;
            if (!MaterialMap.TryGetValue(material.name, out var textureSet))
            {
                unmappedFbxMaterials.Add(material.name);
                continue;
            }

            presentMappedNames.Add(material.name);
            CheckTexture(material.name, "BaseMap", textureSet.albedo, missingTextures);
            CheckTexture(material.name, "Normal", textureSet.normal, missingTextures);
            CheckTexture(material.name, "Metallic/Roughness", textureSet.metallic, missingTextures);
        }

        var mappedNamesAbsentFromFbx = new List<string>();
        foreach (var mappedName in MaterialMap.Keys)
        {
            if (!presentMappedNames.Contains(mappedName))
                mappedNamesAbsentFromFbx.Add(mappedName);
        }

        unmappedFbxMaterials.Sort();
        missingTextures.Sort();
        mappedNamesAbsentFromFbx.Sort();

        var report = new StringBuilder();
        report.AppendLine("[FbxTexturePostprocessor] Material coverage report");
        report.AppendLine($"FBX materials: {fbxMaterialCount}");
        report.AppendLine($"Mapped materials present in FBX: {presentMappedNames.Count}/{MaterialMap.Count}");
        report.AppendLine($"FBX materials without a mapping: {unmappedFbxMaterials.Count}");
        AppendList(report, unmappedFbxMaterials);
        report.AppendLine($"Referenced texture files not found: {missingTextures.Count}");
        AppendList(report, missingTextures);
        report.AppendLine(
            $"Mapping entries not present in this FBX (not necessarily an error): {mappedNamesAbsentFromFbx.Count}");
        AppendList(report, mappedNamesAbsentFromFbx);

        Debug.Log(report.ToString());
    }

    private static void CheckTexture(
        string materialName,
        string channel,
        string textureName,
        List<string> missingTextures)
    {
        if (!string.IsNullOrEmpty(textureName) && FindTexture(textureName) == null)
            missingTextures.Add($"{materialName} | {channel} | {textureName}");
    }

    private static void AppendList(StringBuilder report, List<string> entries)
    {
        foreach (var entry in entries)
            report.AppendLine($"  - {entry}");
    }

    /// <summary>
    /// Fix material instances in the active scene that have lost texture references
    /// or inherited non-white _BaseColor from FBX. Called on editor startup.
    /// </summary>
    private static void FixSceneMaterialInstances()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!scene.isLoaded || (scene.name != "test" && scene.name != "workplace")) return;

        int fixedCount = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var renderer in root.GetComponentsInChildren<UnityEngine.Renderer>(true))
            {
                foreach (var mat in renderer.sharedMaterials)
                {
                    if (mat == null) continue;
                    // Strip "(Instance)" suffixes from scene material instance names
                    string cleanName = mat.name.Replace(" (Instance)", "");
                    if (!MaterialMap.TryGetValue(cleanName, out var tex)) continue;

                    // Skip null-entry materials
                    if (string.IsNullOrEmpty(tex.albedo) && string.IsNullOrEmpty(tex.normal) && string.IsNullOrEmpty(tex.metallic))
                        continue;

                    bool changed = false;

                    // Always ensure textures match the MaterialMap (replace stale baked textures)
                    if (!string.IsNullOrEmpty(tex.albedo))
                    {
                        var curTex = mat.GetTexture("_BaseMap");
                        string texNameNoExt = System.IO.Path.GetFileNameWithoutExtension(tex.albedo);
                        if (curTex == null || curTex.name != texNameNoExt)
                        {
                            var t = FindTexture(tex.albedo);
                            if (t != null) { mat.SetTexture("_BaseMap", t); mat.SetTexture("_MainTex", t); changed = true; }
                        }
                    }
                    if (!string.IsNullOrEmpty(tex.normal))
                    {
                        var curTex = mat.GetTexture("_BumpMap");
                        string texNameNoExt = System.IO.Path.GetFileNameWithoutExtension(tex.normal);
                        if (curTex == null || curTex.name != texNameNoExt)
                        {
                            var t = FindTexture(tex.normal);
                            if (t != null) { mat.SetTexture("_BumpMap", t); mat.EnableKeyword("_NORMALMAP"); changed = true; }
                        }
                    }
                    if (!string.IsNullOrEmpty(tex.metallic))
                    {
                        var curTex = mat.GetTexture("_MetallicGlossMap");
                        string texNameNoExt = System.IO.Path.GetFileNameWithoutExtension(tex.metallic);
                        if (curTex == null || curTex.name != texNameNoExt)
                        {
                            var t = FindTexture(tex.metallic);
                            if (t != null) { mat.SetTexture("_MetallicGlossMap", t); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); changed = true; }
                        }
                    }

                    // Set _BaseColor: use override if defined, otherwise default to white
                    Color targetColor = BaseColorOverrides.TryGetValue(cleanName, out var bc) ? bc : Color.white;
                    var color = mat.GetColor("_BaseColor");
                    if (Mathf.Abs(color.r - targetColor.r) > 0.001f || Mathf.Abs(color.g - targetColor.g) > 0.001f || Mathf.Abs(color.b - targetColor.b) > 0.001f || Mathf.Abs(color.a - targetColor.a) > 0.001f)
                    {
                        mat.SetColor("_BaseColor", targetColor);
                        changed = true;
                    }

                    // Apply per-material property overrides (smoothness, metallic, etc.)
                    if (ApplyPropertyOverrides(mat))
                        changed = true;

                    if (changed)
                    {
                        EditorUtility.SetDirty(mat);
                        fixedCount++;
                    }
                }
            }
        }

        if (fixedCount > 0)
            Debug.Log($"[FbxTexturePostprocessor] Fixed {fixedCount} scene material instances");
    }

    /// <summary>
    /// Apply per-material property overrides from MaterialPropertyOverrides.
    /// Used for fixing Blender→Unity material mismatches (e.g., roughness→smoothness inversion).
    /// Returns true if any property was changed.
    /// </summary>
    private static bool ApplyPropertyOverrides(Material mat)
    {
        string cleanName = mat.name.Replace(" (Instance)", "");
        if (!MaterialPropertyOverrides.TryGetValue(cleanName, out var overrides))
            return false;

        bool changed = false;
        foreach (var (prop, value) in overrides)
        {
            float current = mat.GetFloat(prop);
            if (Mathf.Abs(current - value) > 0.001f)
            {
                mat.SetFloat(prop, value);
                changed = true;
            }
        }
        return changed;
    }

    // Reassign textures on every editor startup / domain reload because FBX
    // embedded materials cannot persist texture references across restarts.
    // Also fix scene material instances whenever the scene is opened.
    [InitializeOnLoadMethod]
    private static void OnEditorStartup()
    {
        EditorApplication.delayCall += () =>
        {
            // Fix scene material instances on startup
            FixSceneMaterialInstances();

            string fbxPath = FindFbxPath();
            if (!string.IsNullOrEmpty(fbxPath))
            {
                Debug.Log("[FbxTexturePostprocessor] Editor startup: reassigning textures...");
                ScheduleRetry(fbxPath);
            }
        };

        // Also fix when any scene is opened (handles manual scene reload)
        UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += (scene, mode) =>
        {
            FixSceneMaterialInstances();
        };
    }
}
