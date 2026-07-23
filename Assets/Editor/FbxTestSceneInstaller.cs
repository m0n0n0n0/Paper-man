using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class FbxTestSceneInstaller
{
    private const string ScenePath = "Assets/PaperScene/Scene/FBX_TEST.unity";
    private const string FbxPath = "Assets/PaperScene/Arts/Models/室内工作室公寓场景1blend(3).fbx";
    private const string InstalledRootName = "FBX_TEST_Room";

    [MenuItem("Paper Man/FBX TEST/Install or Refresh Room")]
    private static void InstallFromMenu()
    {
        Install();
    }

    private static void Install()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            Debug.LogWarning(
                "[FbxTestSceneInstaller] Unity is still compiling or importing. Run the menu command again when it finishes.");
            return;
        }

        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (sceneAsset == null || fbxAsset == null)
        {
            Debug.LogError(
                $"[FbxTestSceneInstaller] Missing scene or FBX. Scene: {ScenePath}; FBX: {FbxPath}");
            return;
        }

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasAlreadyLoaded = scene.IsValid() && scene.isLoaded;

        try
        {
            if (!wasAlreadyLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            GameObject roomRoot = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == InstalledRootName)
                {
                    roomRoot = root;
                    break;
                }
            }

            if (roomRoot == null)
            {
                roomRoot = PrefabUtility.InstantiatePrefab(fbxAsset, scene) as GameObject;
                if (roomRoot == null)
                    throw new InvalidOperationException($"Could not instantiate FBX: {FbxPath}");

                roomRoot.name = InstalledRootName;
            }

            Undo.RecordObject(roomRoot.transform, "Normalize FBX TEST room transform");
            roomRoot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            roomRoot.transform.localScale = Vector3.one;
            EditorUtility.SetDirty(roomRoot);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Could not save scene: {ScenePath}");

            Debug.Log(
                $"[FbxTestSceneInstaller] Installed {FbxPath} in {ScenePath} as {InstalledRootName}.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            if (!wasAlreadyLoaded && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
