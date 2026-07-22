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
        "Assets/PaperScene/Arts/Prefab/StaticPlatform_Template.prefab";
    private const float SampleSpacing = 0.0025f;
    private const float RayDistance = 10000f;

    private static bool enabled;
    private static PaperDrawableSurface activeSurface;
    private static GameObject activeObject;
    private static PaperLinePlatform activePlatform;
    private static readonly List<Vector2> points = new List<Vector2>();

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
            AlignScenePlatformsToSurface();
        }

        Menu.SetChecked(MenuPath, enabled);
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

            float depth = ResolveSurfaceDepth(surface, float.NaN);
            if (float.IsNaN(depth))
            {
                continue;
            }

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
        float templateDepth = template != null
            ? template.transform.localPosition.y
            : -0.03f;
        templateDepth = ResolveSurfaceDepth(activeSurface, templateDepth);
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

        activePlatform.Configure(points);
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

        route.arraySize = points.Count;
        for (int index = 0; index < points.Count; index++)
        {
            route.GetArrayElementAtIndex(index).vector2Value = points[index];
        }

        start.vector2Value = points[0];
        end.vector2Value = points[points.Count - 1];
        serializedPlatform.ApplyModifiedPropertiesWithoutUndo();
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
        float nearestDistance = float.PositiveInfinity;
        PaperDrawableSurface[] surfaces = Object.FindObjectsByType<
            PaperDrawableSurface>(FindObjectsSortMode.None);
        foreach (PaperDrawableSurface candidate in surfaces)
        {
            if (candidate == null || !candidate.isActiveAndEnabled ||
                !candidate.TryRaycastSurface(ray, RayDistance,
                    out Vector3 hitPoint))
            {
                continue;
            }

            float distance = Vector3.Distance(ray.origin, hitPoint);
            if (distance < nearestDistance &&
                candidate.TryConvertWorldPoint(hitPoint, out Vector2 candidatePoint))
            {
                nearestDistance = distance;
                surface = candidate;
                surfacePoint = candidatePoint;
            }
        }

        return surface != null;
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
        foreach (PaperLinePlatform platform in platforms)
        {
            if (platform != null &&
                platform.transform.parent == surface.SurfaceFrame &&
                platform.name.Contains("StaticPlatform"))
            {
                return platform.transform.localPosition.y;
            }
        }

        return fallback;
    }
}
