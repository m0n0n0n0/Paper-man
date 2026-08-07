using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Scene View authoring tool for persistent paper platforms.
/// This is intentionally editor-only: it does not consume runtime line resources
/// and does not alter PaperLineDrawer or the paper-person controller.
/// </summary>
[InitializeOnLoad]
public static class PaperScenePlatformPainter
{
    private const string MenuPath = "Tools/Paper Man/Scene Platform Painter";
    private const string TemplatePath =
        "Assets/PaperScene/Arts/Prefab/PaperPlatform_Template.prefab";
    private const float RayDistance = 10000f;
    private const string SampleSpacingKey =
        "PaperMan.ScenePlatformPainter.SampleSpacing";
    private const string SmoothingIterationsKey =
        "PaperMan.ScenePlatformPainter.SmoothingIterations";
    private const string SmoothingStrengthKey =
        "PaperMan.ScenePlatformPainter.SmoothingStrength";

    private static bool enabled;
    private static PaperDrawableSurface activeSurface;
    private static GameObject activeObject;
    private static PaperLinePlatform activePlatform;
    private static readonly List<Vector2> points = new List<Vector2>();

    private static float SampleSpacing => EditorPrefs.GetFloat(
        SampleSpacingKey, 0.0025f);
    private static int SmoothingIterations => EditorPrefs.GetInt(
        SmoothingIterationsKey, 2);
    private static float SmoothingStrength => EditorPrefs.GetFloat(
        SmoothingStrengthKey, 0.65f);

    static PaperScenePlatformPainter()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        Selection.selectionChanged += Repaint;
        AssemblyReloadEvents.beforeAssemblyReload += CancelDrawing;
    }

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        enabled = !enabled;
        if (!enabled)
        {
            CancelDrawing();
        }
        else
        {
            PaperSceneDeathZonePainter.Disable();
            AlignScenePlatformsToSurface();
        }

        Menu.SetChecked(MenuPath, enabled);
        Repaint();
    }

    internal static void Disable()
    {
        if (!enabled)
        {
            return;
        }

        enabled = false;
        CancelDrawing();
        Menu.SetChecked(MenuPath, false);
        Repaint();
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, enabled);
        return true;
    }

    [MenuItem("Tools/Paper Man/Align Scene Platforms to Surface")]
    private static void AlignScenePlatformsToSurface()
    {
        PaperDrawableSurface[] surfaces = Object.FindObjectsByType<
            PaperDrawableSurface>(FindObjectsSortMode.None);
        int alignedCount = 0;
        foreach (PaperDrawableSurface surface in surfaces)
        {
            if (surface == null || surface.SurfaceFrame == null)
            {
                continue;
            }

            float depth = ResolveSurfaceDepth(surface, 0f);

            PaperLinePlatform[] platforms = surface.SurfaceFrame
                .GetComponentsInChildren<PaperLinePlatform>(true);
            foreach (PaperLinePlatform platform in platforms)
            {
                if (platform == null ||
                    !platform.name.StartsWith("DrawnPlatform_"))
                {
                    continue;
                }

                Undo.RecordObject(platform.transform,
                    "Align drawn platform to paper surface");
                Vector3 localPosition = platform.transform.localPosition;
                localPosition.y = depth;
                platform.transform.localPosition = localPosition;
                EditorUtility.SetDirty(platform.transform);
                alignedCount++;
            }
        }

        if (alignedCount > 0)
        {
            Debug.Log($"Aligned {alignedCount} drawn platforms to their paper surfaces.");
        }

        SceneView.RepaintAll();
    }

    [MenuItem("Tools/Paper Man/Scene Platform Painter Settings")]
    private static void OpenSettings()
    {
        PaperScenePlatformPainterSettings window =
            EditorWindow.GetWindow<PaperScenePlatformPainterSettings>(
                "Paper Platform Painter");
        window.minSize = new Vector2(300f, 150f);
        window.Show();
    }

    [MenuItem("Tools/Paper Man/Reassign Selected Platforms to Active Surface")]
    private static void ReassignSelectedPlatformsToActiveSurface()
    {
        GameObject activeObject = Selection.activeGameObject;
        PaperDrawableSurface targetSurface = activeObject != null
            ? activeObject.GetComponent<PaperDrawableSurface>()
            : null;
        if (targetSurface == null || targetSurface.SurfaceFrame == null)
        {
            Debug.LogWarning(
                "Reassign cancelled: make the target Surface root the active " +
                "selected object."
            );
            return;
        }

        List<PaperLinePlatform> selectedPlatforms =
            new List<PaperLinePlatform>();
        foreach (GameObject selectedObject in Selection.gameObjects)
        {
            if (selectedObject == null || selectedObject == activeObject)
            {
                continue;
            }

            PaperLinePlatform platform =
                selectedObject.GetComponent<PaperLinePlatform>();
            if (platform != null)
            {
                selectedPlatforms.Add(platform);
            }
        }

        if (selectedPlatforms.Count == 0)
        {
            Debug.LogWarning(
                "Reassign cancelled: also select at least one platform."
            );
            return;
        }

        Transform targetFrame = targetSurface.SurfaceFrame;
        float targetDepth = ResolveSurfaceDepth(targetSurface, 0f);
        Undo.SetCurrentGroupName("Reassign paper platforms");
        int undoGroup = Undo.GetCurrentGroup();

        foreach (PaperLinePlatform platform in selectedPlatforms)
        {
            List<Vector3> worldPoints = GetPlatformWorldPoints(platform);
            if (worldPoints.Count < 2)
            {
                continue;
            }

            List<Vector2> targetPoints =
                new List<Vector2>(worldPoints.Count);
            foreach (Vector3 worldPoint in worldPoints)
            {
                Vector3 localPoint =
                    targetFrame.InverseTransformPoint(worldPoint);
                targetPoints.Add(new Vector2(localPoint.x, localPoint.z));
            }

            Undo.SetTransformParent(
                platform.transform,
                targetFrame,
                "Reassign paper platform"
            );
            Undo.RecordObject(platform.transform, "Align paper platform");
            platform.transform.localPosition =
                new Vector3(0f, targetDepth, 0f);
            platform.transform.localRotation = Quaternion.identity;
            platform.transform.localScale = Vector3.one;

            WritePlatformRoute(platform, targetPoints);
            EditorUtility.SetDirty(platform);
            EditorUtility.SetDirty(platform.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(platform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(
                platform.transform
            );
        }

        Undo.CollapseUndoOperations(undoGroup);
        SceneView.RepaintAll();
        Debug.Log(
            $"Reassigned {selectedPlatforms.Count} platform(s) to " +
            $"{targetSurface.name}."
        );
    }

    [MenuItem(
        "Tools/Paper Man/Reassign Selected Platforms to Active Surface",
        true)]
    private static bool ReassignSelectedPlatformsToActiveSurfaceValidate()
    {
        GameObject activeObject = Selection.activeGameObject;
        return activeObject != null &&
            activeObject.GetComponent<PaperDrawableSurface>() != null;
    }

    private static void OnSceneGUI(SceneView sceneView)
    {
        if (!enabled || EditorApplication.isPlaying || sceneView == null)
        {
            return;
        }

        Event current = Event.current;
        if (current.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(
                FocusType.Passive));
            return;
        }

        if (current.type == EventType.MouseDown && current.button == 1)
        {
            CancelDrawing();
            current.Use();
            return;
        }

        if (current.type == EventType.MouseDown && current.button == 0)
        {
            BeginDrawing(sceneView, current.mousePosition);
            current.Use();
            return;
        }

        if (current.type == EventType.MouseDrag && current.button == 0 &&
            activeObject != null)
        {
            AppendPoint(sceneView, current.mousePosition);
            current.Use();
            return;
        }

        if (current.type == EventType.MouseUp && current.button == 0 &&
            activeObject != null)
        {
            AppendPoint(sceneView, current.mousePosition);
            FinishDrawing();
            current.Use();
        }
    }

    private static void BeginDrawing(SceneView sceneView, Vector2 guiPosition)
    {
        CancelDrawing();
        if (!TryGetSurface(sceneView, guiPosition, out activeSurface,
                out Vector2 surfacePoint))
        {
            return;
        }

        GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>(
            TemplatePath);
        float fallbackDepth = template != null
            ? template.transform.localPosition.y
            : 0f;
        float templateDepth = ResolveSurfaceDepth(
            activeSurface,
            fallbackDepth
        );
        activeObject = template != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(template)
            : CreateFallbackObject();
        if (activeObject == null)
        {
            activeSurface = null;
            return;
        }

        activeObject.name = "DrawnPlatform_Editing";
        Transform frame = activeSurface.SurfaceFrame;
        activeObject.transform.SetParent(frame, false);
        activeObject.transform.localPosition = new Vector3(0f, templateDepth, 0f);
        activeObject.transform.localRotation = Quaternion.identity;
        activeObject.transform.localScale = Vector3.one;

        activePlatform = activeObject.GetComponent<PaperLinePlatform>();
        if (activePlatform == null)
        {
            activePlatform = activeObject.AddComponent<PaperLinePlatform>();
        }

        activePlatform.SetFreeDrawnPath(true);
        activePlatform.SetSupportSpace(frame);
        points.Add(surfacePoint);
        RefreshPreview();
        SceneView.RepaintAll();
    }

    private static void AppendPoint(SceneView sceneView, Vector2 guiPosition)
    {
        if (!TryGetSurface(sceneView, guiPosition, out PaperDrawableSurface surface,
                out Vector2 surfacePoint) || surface != activeSurface)
        {
            return;
        }

        if (points.Count == 0 ||
            Vector2.Distance(points[points.Count - 1], surfacePoint) >=
            SampleSpacing)
        {
            points.Add(surfacePoint);
            RefreshPreview();
            SceneView.RepaintAll();
        }
    }

    private static void FinishDrawing()
    {
        if (activeObject == null || activePlatform == null || points.Count < 2)
        {
            CancelDrawing();
            return;
        }

        PersistAuthoredRoute(activePlatform);
        Undo.RegisterCreatedObjectUndo(activeObject, "Create paper platform");
        activeObject.name = GetNextPlatformName(activeSurface);
        EditorUtility.SetDirty(activePlatform);
        EditorUtility.SetDirty(activeObject);
        PrefabUtility.RecordPrefabInstancePropertyModifications(activePlatform);
        if (activeSurface.PlatformRoot != null)
        {
            EditorUtility.SetDirty(activeSurface.PlatformRoot);
        }

        activeObject = null;
        activePlatform = null;
        activeSurface = null;
        points.Clear();
        SceneView.RepaintAll();
    }

    private static void CancelDrawing()
    {
        if (activeObject != null)
        {
            Object.DestroyImmediate(activeObject);
        }

        activeObject = null;
        activePlatform = null;
        activeSurface = null;
        points.Clear();
        SceneView.RepaintAll();
    }

    private static void RefreshPreview()
    {
        if (activePlatform == null || points.Count < 2)
        {
            return;
        }

        activePlatform.Configure(GetSmoothedPoints());
        EditorUtility.SetDirty(activePlatform);
    }

    private static void PersistAuthoredRoute(PaperLinePlatform platform)
    {
        SerializedObject serializedPlatform = new SerializedObject(platform);
        SerializedProperty route = serializedPlatform.FindProperty("routePoints");
        SerializedProperty start = serializedPlatform.FindProperty("startPoint");
        SerializedProperty end = serializedPlatform.FindProperty("endPoint");
        if (route == null || start == null || end == null)
        {
            return;
        }

        List<Vector2> authoredPoints = GetSmoothedPoints();
        route.arraySize = authoredPoints.Count;
        for (int index = 0; index < authoredPoints.Count; index++)
        {
            route.GetArrayElementAtIndex(index).vector2Value = authoredPoints[index];
        }

        start.vector2Value = authoredPoints[0];
        end.vector2Value = authoredPoints[authoredPoints.Count - 1];
        serializedPlatform.ApplyModifiedPropertiesWithoutUndo();
    }

    private static List<Vector2> GetSmoothedPoints()
    {
        List<Vector2> smoothed = new List<Vector2>(points);
        int iterations = Mathf.Clamp(SmoothingIterations, 0, 8);
        float strength = Mathf.Clamp01(SmoothingStrength);
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            if (smoothed.Count < 3)
            {
                break;
            }

            List<Vector2> next = new List<Vector2>(smoothed);
            for (int index = 1; index < smoothed.Count - 1; index++)
            {
                Vector2 neighborAverage =
                    (smoothed[index - 1] + smoothed[index + 1]) * 0.5f;
                next[index] = Vector2.Lerp(
                    smoothed[index], neighborAverage, strength);
            }

            smoothed = next;
        }

        return smoothed;
    }

    private static bool TryGetSurface(
        SceneView sceneView,
        Vector2 guiPosition,
        out PaperDrawableSurface surface,
        out Vector2 surfacePoint)
    {
        surface = null;
        surfacePoint = Vector2.zero;
        Ray ray = HandleUtility.GUIPointToWorldRay(guiPosition);
        PaperDrawableSurface selectedSurface = GetSelectedSurface();
        if (selectedSurface == null)
        {
            return false;
        }

        if (selectedSurface.TryRaycastSurface(
                ray, RayDistance, out Vector3 selectedHitPoint) &&
            selectedSurface.TryConvertWorldPoint(
                selectedHitPoint, out surfacePoint))
        {
            surface = selectedSurface;
            return true;
        }

        return false;
    }

    private static PaperDrawableSurface GetSelectedSurface()
    {
        return PaperDrawableSurface.ResolveFromObject(
            Selection.activeGameObject
        );
    }

    private static List<Vector3> GetPlatformWorldPoints(
        PaperLinePlatform platform)
    {
        List<Vector3> worldPoints = new List<Vector3>();
        SerializedObject serializedPlatform = new SerializedObject(platform);
        SerializedProperty route =
            serializedPlatform.FindProperty("routePoints");
        SerializedProperty start =
            serializedPlatform.FindProperty("startPoint");
        SerializedProperty end =
            serializedPlatform.FindProperty("endPoint");

        if (route != null && route.arraySize >= 2)
        {
            for (int index = 0; index < route.arraySize; index++)
            {
                Vector2 point =
                    route.GetArrayElementAtIndex(index).vector2Value;
                worldPoints.Add(platform.transform.TransformPoint(
                    new Vector3(point.x, 0f, point.y)
                ));
            }
            return worldPoints;
        }

        if (start != null && end != null)
        {
            Vector2 startPoint = start.vector2Value;
            Vector2 endPoint = end.vector2Value;
            worldPoints.Add(platform.transform.TransformPoint(
                new Vector3(startPoint.x, 0f, startPoint.y)
            ));
            worldPoints.Add(platform.transform.TransformPoint(
                new Vector3(endPoint.x, 0f, endPoint.y)
            ));
        }

        return worldPoints;
    }

    private static void WritePlatformRoute(
        PaperLinePlatform platform,
        IList<Vector2> routePoints)
    {
        SerializedObject serializedPlatform = new SerializedObject(platform);
        SerializedProperty route =
            serializedPlatform.FindProperty("routePoints");
        SerializedProperty start =
            serializedPlatform.FindProperty("startPoint");
        SerializedProperty end =
            serializedPlatform.FindProperty("endPoint");
        if (route == null || start == null || end == null ||
            routePoints == null || routePoints.Count < 2)
        {
            return;
        }

        Undo.RecordObject(platform, "Convert paper platform route");
        route.arraySize = routePoints.Count;
        for (int index = 0; index < routePoints.Count; index++)
        {
            route.GetArrayElementAtIndex(index).vector2Value =
                routePoints[index];
        }

        start.vector2Value = routePoints[0];
        end.vector2Value = routePoints[routePoints.Count - 1];
        serializedPlatform.ApplyModifiedProperties();
    }

    private static GameObject CreateFallbackObject()
    {
        GameObject result = new GameObject("DrawnPlatform_Editing");
        LineRenderer renderer = result.AddComponent<LineRenderer>();
        renderer.useWorldSpace = false;
        renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        renderer.startColor = Color.black;
        renderer.endColor = Color.black;
        renderer.startWidth = 0.004f;
        renderer.endWidth = 0.004f;
        return result;
    }

    private static string GetNextPlatformName(PaperDrawableSurface surface)
    {
        int index = 0;
        Transform parent = surface != null ? surface.SurfaceFrame : null;
        while (parent != null && parent.Find($"DrawnPlatform_{index:000}") != null)
        {
            index++;
        }

        return $"DrawnPlatform_{index:000}";
    }

    private static void Repaint()
    {
        SceneView.RepaintAll();
    }

    private static float ResolveSurfaceDepth(
        PaperDrawableSurface surface,
        float fallback)
    {
        if (surface == null || surface.SurfaceFrame == null)
        {
            return fallback;
        }

        PaperLinePlatform[] platforms = surface.SurfaceFrame
            .GetComponentsInChildren<PaperLinePlatform>(true);
        PaperLinePlatform fallbackPlatform = null;
        foreach (PaperLinePlatform platform in platforms)
        {
            if (platform == null ||
                platform.transform.parent != surface.SurfaceFrame)
            {
                continue;
            }

            if (platform.name == "DrawnPlatform_First")
            {
                return platform.transform.localPosition.y;
            }

            if (fallbackPlatform == null)
            {
                fallbackPlatform = platform;
            }
        }

        if (fallbackPlatform != null)
        {
            return fallbackPlatform.transform.localPosition.y;
        }

        return fallback;
    }
}

internal sealed class PaperScenePlatformPainterSettings : EditorWindow
{
    private void OnGUI()
    {
        EditorGUILayout.LabelField(
            "Scene Platform Painter", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "平滑只作用于 Painter 生成的平台，不影响运行时绘线。首尾点保持不变。",
            MessageType.Info);

        float spacing = EditorPrefs.GetFloat(
            "PaperMan.ScenePlatformPainter.SampleSpacing", 0.0025f);
        int iterations = EditorPrefs.GetInt(
            "PaperMan.ScenePlatformPainter.SmoothingIterations", 2);
        float strength = EditorPrefs.GetFloat(
            "PaperMan.ScenePlatformPainter.SmoothingStrength", 0.65f);

        EditorGUI.BeginChangeCheck();
        spacing = EditorGUILayout.Slider(
            "Sample Spacing", spacing, 0.0005f, 0.02f);
        iterations = EditorGUILayout.IntSlider(
            "Smoothing Iterations", iterations, 0, 8);
        strength = EditorGUILayout.Slider(
            "Smoothing Strength", strength, 0f, 1f);
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetFloat(
                "PaperMan.ScenePlatformPainter.SampleSpacing", spacing);
            EditorPrefs.SetInt(
                "PaperMan.ScenePlatformPainter.SmoothingIterations", iterations);
            EditorPrefs.SetFloat(
                "PaperMan.ScenePlatformPainter.SmoothingStrength", strength);
        }

        if (GUILayout.Button("Reset Defaults"))
        {
            EditorPrefs.SetFloat(
                "PaperMan.ScenePlatformPainter.SampleSpacing", 0.0025f);
            EditorPrefs.SetInt(
                "PaperMan.ScenePlatformPainter.SmoothingIterations", 2);
            EditorPrefs.SetFloat(
                "PaperMan.ScenePlatformPainter.SmoothingStrength", 0.65f);
        }
    }
}
