using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 在 Play 模式 Awake 时重置场景中所有 Renderer 的材质贴图和颜色。
/// 解决 FBX 嵌入材质在 Play 模式域名重载后丢失贴图/BaseColor 的问题。
/// </summary>
public class SceneMaterialFixer : MonoBehaviour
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
        {"polished wood trim", ("miles_mo_polished_wood_trim_01_c.texture.png", "miles_mo_polished_wood_trim_01_n.texture.png", "miles_mo_polished_wood_trim_01_g.texture.png")},
        {"polished wood trim.001", ("miles_mo_polished_wood_trim_01_c.texture.png", "miles_mo_polished_wood_trim_01_n.texture.png", "miles_mo_polished_wood_trim_01_g.texture.png")},
        {"polished wood trim.003", ("miles_mo_polished_wood_trim_01_c.texture.png", "miles_mo_polished_wood_trim_01_n.texture.png", "miles_mo_polished_wood_trim_01_g.texture.png")},
        {"sm_0.011", ("os_officechairs_01_c.texture copy.png", "os_officechairs_01_n.texture copy.png", null)},
        {"sm_13.001", ("mj_apt_calendar_c.png", null, null)},
        {"sm_21", ("os_chinese_takeout_01_c.png", "os_chinese_takeout_01_n.png", null)},
        {"sm_21.001", ("os_chinese_takeout_01_c.png", "os_chinese_takeout_01_n.png", null)},
        {"sm_574", ("os_pizzaboxes_01_c.png", null, null)},
        {"sm_610", ("os_clothing_folded_c.png", "os_clothing_folded_n.png", null)},
        {"tape", ("jk_gbl_prop_tape_01_c.png", "jk_gbl_prop_tape_01_n.png", null)},
        {"wall_clock", ("wall_clock_diff_2k.jpg", "wall_clock_nor_gl_2k.exr", "wall_clock_metal_2k.exr")},
        {"wall_clock_glass", ("wall_clock_glass_alpha_2k.png", null, "wall_clock_glass_rough_2k.png")},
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
        {"水泥墙", ("moon_01_diff_2k.png", "moon_01_nor_gl_2k.png", "moon_01_rough_2k.png")},
        {"灰色亚麻布", ("jogging_melange_diff_2k.png", "jogging_melange_nor_gl_2k.png", "jogging_melange_metal_2k.png")},
        {"铁杆1", ("concrete_floor_damaged_01_diff_2k.png", "concrete_floor_damaged_01_nor_gl_2k.png", "concrete_floor_damaged_01_rough_2k.png")},
        {"stationery_supplies", ("stationery_supplies_diff.png", null, null)},
        {"木柜板.002", ("oak_veneer_01_diff_2k.png", "oak_veneer_01_nor_gl_2k.png", "oak_veneer_01_rough_2k.png")},
        {"材质.011", ("interior_tiles_diff_2k.jpg", "interior_tiles_nor_gl_2k.exr", "interior_tiles_rough_2k.exr")},
        {"Material.001", ("NPC_employee_low_BODY2_AlbedoTransparency.png", "NPC_employee_low_BODY2_Normal.jpg", "NPC_employee_low_BODY2_MetallicSmoothness.png")},
    };

    private static readonly Dictionary<string, Color> BaseColorOverrides = new()
    {
        {"Material.008", new Color(0.216f, 0.216f, 0.216f, 1f)},
        {"wall_clock", new Color(0.22f, 0.22f, 0.22f, 1f)},
        {"wall_clock_glass", new Color(1f, 1f, 1f, 0.08f)},
        {"材质.005", new Color(0.8f, 0.8f, 0.8f, 1f)},
    };

    private static readonly Dictionary<string, (string prop, float value)[]> MaterialPropertyOverrides = new()
    {
        {"wall_clock", new[] { ("_SmoothnessTextureChannel", 1f), ("_Smoothness", 0.15f), ("_Metallic", 0f) }},
        {"wall_clock_glass", new[] { ("_SmoothnessTextureChannel", 1f), ("_Smoothness", 1f), ("_Metallic", 0.29f) }},
    };

    private const string TextureDir = "Assets/PaperScene/Dev/textures";

    private void Awake()
    {
        FixAllSceneMaterials();
    }

    private void FixAllSceneMaterials()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!scene.isLoaded) return;

        int fixedCount = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var mat in renderer.sharedMaterials)
                {
                    if (mat == null) continue;
                    string cleanName = mat.name.Replace(" (Instance)", "");
                    if (!MaterialMap.TryGetValue(cleanName, out var tex)) continue;

                    if (string.IsNullOrEmpty(tex.albedo) && string.IsNullOrEmpty(tex.normal) && string.IsNullOrEmpty(tex.metallic))
                        continue;

                    bool changed = false;

                    if (!string.IsNullOrEmpty(tex.albedo))
                    {
                        var curTex = mat.GetTexture("_BaseMap");
                        if (curTex == null)
                        {
                            var t = Resources.Load<Texture2D>(tex.albedo);
                            if (t == null) t = LoadTextureFromDisk(tex.albedo);
                            if (t != null) { mat.SetTexture("_BaseMap", t); mat.SetTexture("_MainTex", t); changed = true; }
                        }
                    }
                    if (!string.IsNullOrEmpty(tex.normal))
                    {
                        var curTex = mat.GetTexture("_BumpMap");
                        if (curTex == null)
                        {
                            var t = LoadTextureFromDisk(tex.normal);
                            if (t != null) { mat.SetTexture("_BumpMap", t); mat.EnableKeyword("_NORMALMAP"); changed = true; }
                        }
                    }
                    if (!string.IsNullOrEmpty(tex.metallic))
                    {
                        var curTex = mat.GetTexture("_MetallicGlossMap");
                        if (curTex == null)
                        {
                            var t = LoadTextureFromDisk(tex.metallic);
                            if (t != null) { mat.SetTexture("_MetallicGlossMap", t); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); changed = true; }
                        }
                    }

                    Color targetColor = BaseColorOverrides.TryGetValue(cleanName, out var bc) ? bc : Color.white;
                    mat.SetColor("_BaseColor", targetColor);

                    if (MaterialPropertyOverrides.TryGetValue(cleanName, out var overrides))
                    {
                        foreach (var (prop, value) in overrides)
                        {
                            mat.SetFloat(prop, value);
                        }
                    }

                    if (changed) fixedCount++;
                }
            }
        }

        if (fixedCount > 0)
            Debug.Log($"[SceneMaterialFixer] Fixed {fixedCount} scene material instances at runtime");
    }

    private static Texture2D LoadTextureFromDisk(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return null;

        string nameNoExt = Path.GetFileNameWithoutExtension(fileName);
        string[] extensions = { ".png", ".jpg", ".jpeg", ".exr" };

        // Try full path in Dev/textures
        foreach (var ext in extensions)
        {
            string fullPath = System.IO.Path.Combine(Application.dataPath, "PaperScene/Dev/textures", nameNoExt + ext);
            if (File.Exists(fullPath))
            {
                byte[] data = File.ReadAllBytes(fullPath);
                var tex = new Texture2D(2, 2);
                tex.LoadImage(data);
                return tex;
            }
        }

        // Try exact filename
        foreach (var ext in extensions)
        {
            string fullPath = System.IO.Path.Combine(Application.dataPath, "PaperScene/Dev/textures", fileName);
            if (File.Exists(fullPath))
            {
                byte[] data = File.ReadAllBytes(fullPath);
                var tex = new Texture2D(2, 2);
                tex.LoadImage(data);
                return tex;
            }
        }

        return null;
    }
}
