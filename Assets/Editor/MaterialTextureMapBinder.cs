using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MaterialTextureMapBinder
{
    private const string CsvPath =
        "Assets/PaperScene/Arts/Pictures/texture/material_texture_map.csv";
    private const string TextureRoot =
        "Assets/PaperScene/Arts/Pictures/texture/textures";
    private const string MaterialOutputRoot =
        "Assets/PaperScene/Arts/Materials/StudioGenerated";

    [MenuItem("Tools/Paper Man/Materials/1 Generate Materials From Blender CSV")]
    public static void GenerateMaterialsFromCsv()
    {
        Dictionary<string, TextureEntry> entries = LoadBestBaseMapEntries();

        if (entries.Count == 0)
        {
            Debug.LogWarning("No usable material texture entries found.");
            return;
        }

        EnsureFolder(MaterialOutputRoot);
        Dictionary<string, Texture2D> texturesByName = LoadTexturesByFileName();
        Shader shader = FindLitShader();
        int createdOrUpdated = 0;
        int missingTextures = 0;

        foreach (KeyValuePair<string, TextureEntry> pair in entries)
        {
            if (!TryFindTextureForEntry(
                    texturesByName,
                    pair.Value.TextureFileName,
                    out Texture2D texture))
            {
                missingTextures++;
                Debug.LogWarning(
                    $"Texture not found for material {pair.Key}: " +
                    pair.Value.TextureFileName
                );
                continue;
            }

            string materialPath = GetMaterialPath(pair.Key);
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(materialPath);

            if (material == null)
            {
                material = new Material(shader);
                material.name = pair.Key;
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            SetBaseMap(material, texture);
            EditorUtility.SetDirty(material);
            createdOrUpdated++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"Generated/updated {createdOrUpdated} materials from " +
            $"{CsvPath}. Missing textures: {missingTextures}."
        );
    }

    [MenuItem("Tools/Paper Man/Materials/2 Replace Open Scene Materials By Name")]
    public static void ReplaceOpenSceneMaterialsByName()
    {
        Dictionary<string, Material> generatedMaterials =
            LoadGeneratedMaterialsByName();

        if (generatedMaterials.Count == 0)
        {
            Debug.LogWarning(
                "No generated materials found. Run menu item 1 first."
            );
            return;
        }

        int replaced = 0;

        for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
        {
            Scene scene = SceneManager.GetSceneAt(sceneIndex);

            if (!scene.isLoaded)
            {
                continue;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Renderer[] renderers =
                    root.GetComponentsInChildren<Renderer>(true);

                foreach (Renderer renderer in renderers)
                {
                    Material[] materials = renderer.sharedMaterials;
                    bool changed = false;

                    for (int i = 0; i < materials.Length; i++)
                    {
                        Material current = materials[i];

                        if (current == null)
                        {
                            continue;
                        }

                        string currentName = StripInstanceSuffix(current.name);

                        if (!generatedMaterials.TryGetValue(
                                currentName,
                                out Material replacement))
                        {
                            continue;
                        }

                        materials[i] = replacement;
                        changed = true;
                        replaced++;
                    }

                    if (changed)
                    {
                        Undo.RecordObject(renderer, "Replace studio material");
                        renderer.sharedMaterials = materials;
                        EditorUtility.SetDirty(renderer);
                        EditorSceneManager.MarkSceneDirty(scene);
                    }
                }
            }
        }

        Debug.Log($"Replaced {replaced} open-scene material slots by name.");
    }

    private static Dictionary<string, TextureEntry> LoadBestBaseMapEntries()
    {
        Dictionary<string, TextureEntry> result =
            new Dictionary<string, TextureEntry>();

        if (!File.Exists(CsvPath))
        {
            Debug.LogError($"CSV not found: {CsvPath}");
            return result;
        }

        string[] lines = File.ReadAllLines(CsvPath, Encoding.UTF8);

        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i];

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            List<string> columns = ParseCsvLine(line);

            if (columns.Count < 4)
            {
                continue;
            }

            string materialName = columns[0].Trim();
            string textureFileName = columns[1].Trim();
            string usage = columns[3].Trim();

            if (string.IsNullOrWhiteSpace(materialName) ||
                string.IsNullOrWhiteSpace(textureFileName) ||
                usage == "NO_IMAGE")
            {
                continue;
            }

            TextureEntry candidate =
                new TextureEntry(textureFileName, usage, GetEntryPriority(
                    textureFileName,
                    usage
                ));

            if (candidate.Priority < 0)
            {
                continue;
            }

            if (!result.TryGetValue(materialName, out TextureEntry current) ||
                candidate.Priority > current.Priority)
            {
                result[materialName] = candidate;
            }
        }

        return result;
    }

    private static int GetEntryPriority(string textureFileName, string usage)
    {
        string lower = textureFileName.ToLowerInvariant();

        if (lower.EndsWith(".exr", StringComparison.Ordinal))
        {
            return -1;
        }

        if (usage == "BASE_MAP")
        {
            return GetSupportedColorTexturePriority(lower, 100);
        }

        if (usage != "UNKNOWN")
        {
            return -1;
        }

        string[] rejected =
        {
            "rough",
            "nor",
            "normal",
            "metal",
            "ao",
            "disp",
            "spec",
            "_n.",
            "_g.",
            "_r.",
            "_m."
        };

        foreach (string token in rejected)
        {
            if (lower.Contains(token))
            {
                return -1;
            }
        }

        return GetSupportedColorTexturePriority(lower, 50);
    }

    private static int GetSupportedColorTexturePriority(
        string lowerFileName,
        int basePriority)
    {
        if (lowerFileName.EndsWith(".png", StringComparison.Ordinal) ||
            lowerFileName.EndsWith(".jpg", StringComparison.Ordinal) ||
            lowerFileName.EndsWith(".jpeg", StringComparison.Ordinal) ||
            lowerFileName.EndsWith(".tga", StringComparison.Ordinal))
        {
            return basePriority;
        }

        if (lowerFileName.EndsWith(".webp", StringComparison.Ordinal))
        {
            return basePriority - 40;
        }

        return -1;
    }

    private static Dictionary<string, Texture2D> LoadTexturesByFileName()
    {
        Dictionary<string, Texture2D> textures =
            new Dictionary<string, Texture2D>();
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[]
        {
            TextureRoot
        });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string fileName = Path.GetFileName(path);
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

            if (texture != null && !textures.ContainsKey(fileName))
            {
                textures[fileName] = texture;
            }
        }

        return textures;
    }

    private static bool TryFindTextureForEntry(
        Dictionary<string, Texture2D> texturesByName,
        string textureFileName,
        out Texture2D texture)
    {
        if (texturesByName.TryGetValue(textureFileName, out texture))
        {
            return true;
        }

        string extension = Path.GetExtension(textureFileName);

        if (!extension.Equals(".webp", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string withoutExtension = Path.GetFileNameWithoutExtension(textureFileName);
        string pngFallback = $"{withoutExtension}.png";

        if (texturesByName.TryGetValue(pngFallback, out texture))
        {
            return true;
        }

        string jpgFallback = $"{withoutExtension}.jpg";

        if (texturesByName.TryGetValue(jpgFallback, out texture))
        {
            return true;
        }

        string jpegFallback = $"{withoutExtension}.jpeg";

        return texturesByName.TryGetValue(jpegFallback, out texture);
    }

    private static Dictionary<string, Material> LoadGeneratedMaterialsByName()
    {
        Dictionary<string, Material> materials =
            new Dictionary<string, Material>();
        string[] guids = AssetDatabase.FindAssets("t:Material", new[]
        {
            MaterialOutputRoot
        });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material != null && !materials.ContainsKey(material.name))
            {
                materials[material.name] = material;
            }
        }

        return materials;
    }

    private static void SetBaseMap(Material material, Texture2D texture)
    {
        if (material.HasProperty("_BaseMap"))
        {
            material.SetTexture("_BaseMap", texture);
        }

        if (material.HasProperty("_MainTex"))
        {
            material.SetTexture("_MainTex", texture);
        }

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", Color.white);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", Color.white);
        }
    }

    private static Shader FindLitShader()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader != null)
        {
            return shader;
        }

        shader = Shader.Find("Standard");

        if (shader != null)
        {
            return shader;
        }

        return Shader.Find("Sprites/Default");
    }

    private static string GetMaterialPath(string materialName)
    {
        string safeName = materialName;

        foreach (char invalid in Path.GetInvalidFileNameChars())
        {
            safeName = safeName.Replace(invalid, '_');
        }

        return $"{MaterialOutputRoot}/{safeName}.mat";
    }

    private static string StripInstanceSuffix(string name)
    {
        const string instanceSuffix = " (Instance)";

        if (name.EndsWith(instanceSuffix, StringComparison.Ordinal))
        {
            return name.Substring(0, name.Length - instanceSuffix.Length);
        }

        return name;
    }

    private static void EnsureFolder(string assetFolderPath)
    {
        string[] parts = assetFolderPath.Split('/');
        string current = parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";

            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }

    private static List<string> ParseCsvLine(string line)
    {
        List<string> result = new List<string>();
        StringBuilder builder = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                if (inQuotes &&
                    i + 1 < line.Length &&
                    line[i + 1] == '"')
                {
                    builder.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }

                continue;
            }

            if (c == ',' && !inQuotes)
            {
                result.Add(builder.ToString());
                builder.Clear();
                continue;
            }

            builder.Append(c);
        }

        result.Add(builder.ToString());
        return result;
    }

    private readonly struct TextureEntry
    {
        public TextureEntry(string textureFileName, string usage, int priority)
        {
            TextureFileName = textureFileName;
            Usage = usage;
            Priority = priority;
        }

        public string TextureFileName { get; }
        public string Usage { get; }
        public int Priority { get; }
    }
}
