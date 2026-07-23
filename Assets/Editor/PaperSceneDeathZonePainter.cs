using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class PaperSceneDeathZonePainter
{
    private const string MenuPath =
        "Tools/Paper Man/Scene Death Zone Painter";
    private const float RayDistance = 10000f;
    private const string SampleSpacingKey =
        "PaperMan.ScenePlatformPainter.SampleSpacing";
    private const string SmoothingIterationsKey =
        "PaperMan.ScenePlatformPainter.SmoothingIterations";
    private const string SmoothingStrengthKey =
        "PaperMan.ScenePlatformPainter.SmoothingStrength";

    private static readonly List<Vector2> points = new List<Vector2>();
    private static bool enabled;
    private static PaperDrawableSurface activeSurface;

    private static float SampleSpacing => EditorPrefs.GetFloat(
        SampleSpacingKey, 0.0025f);
    private static int SmoothingIterations => EditorPrefs.GetInt(
        SmoothingIterationsKey, 2);
    private static float SmoothingStrength => EditorPrefs.GetFloat(
        SmoothingStrengthKey, 0.65f);

    static PaperSceneDeathZonePainter()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        Selection.selectionChanged += Repaint;
        AssemblyReloadEvents.beforeAssemblyReload += CancelDrawing;
    }

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        enabled = !enabled;
        if (enabled)
        {
            PaperScenePlatformPainter.Disable();
        }
        else
        {
            CancelDrawing();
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

    private static void OnSceneGUI(SceneView sceneView)
    {
        DrawSavedZones();
        DrawPreview();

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
            activeSurface != null)
        {
            AppendPoint(sceneView, current.mousePosition);
            current.Use();
            return;
        }

        if (current.type == EventType.MouseUp && current.button == 0 &&
            activeSurface != null)
        {
            AppendPoint(sceneView, current.mousePosition);
            FinishDrawing();
            current.Use();
        }
    }

    private static void BeginDrawing(
        SceneView sceneView,
        Vector2 guiPosition)
    {
        CancelDrawing();
        PaperDrawableSurface selectedSurface = GetSelectedSurface();
        if (selectedSurface == null ||
            !TryGetPoint(selectedSurface, guiPosition, out Vector2 point))
        {
            return;
        }

        activeSurface = selectedSurface;
        points.Add(point);
        sceneView.Repaint();
    }

    private static void AppendPoint(
        SceneView sceneView,
        Vector2 guiPosition)
    {
        if (activeSurface == null ||
            !TryGetPoint(activeSurface, guiPosition, out Vector2 point))
        {
            return;
        }

        if (points.Count == 0 ||
            Vector2.Distance(points[points.Count - 1], point) >=
            SampleSpacing)
        {
            points.Add(point);
            sceneView.Repaint();
        }
    }

    private static bool TryGetPoint(
        PaperDrawableSurface surface,
        Vector2 guiPosition,
        out Vector2 point)
    {
        point = Vector2.zero;
        Ray ray = HandleUtility.GUIPointToWorldRay(guiPosition);
        return surface != null &&
               surface.TryRaycastSurface(
                   ray, RayDistance, out Vector3 worldPoint) &&
               surface.TryConvertWorldPoint(worldPoint, out point);
    }

    private static void FinishDrawing()
    {
        if (activeSurface == null || points.Count < 3)
        {
            CancelDrawing();
            return;
        }

        List<Vector2> authoredPoints = GetSmoothedPoints();
        Transform frame = activeSurface.SurfaceFrame;
        Transform root = frame.Find("PaperDeathZones");
        if (root == null)
        {
            GameObject rootObject = new GameObject("PaperDeathZones");
            Undo.RegisterCreatedObjectUndo(
                rootObject, "Create paper death-zone root");
            rootObject.transform.SetParent(frame, false);
            rootObject.transform.localPosition = Vector3.zero;
            rootObject.transform.localRotation = Quaternion.identity;
            rootObject.transform.localScale = Vector3.one;
            root = rootObject.transform;
        }

        PaperSurfaceArea area =
            activeSurface.GetComponent<PaperSurfaceArea>();
        if (area == null)
        {
            area = Undo.AddComponent<PaperSurfaceArea>(
                activeSurface.gameObject);
        }

        GameObject zoneObject = new GameObject(GetNextZoneName(root));
        Undo.RegisterCreatedObjectUndo(
            zoneObject, "Create paper death zone");
        zoneObject.transform.SetParent(root, false);
        zoneObject.transform.localPosition = Vector3.zero;
        zoneObject.transform.localRotation = Quaternion.identity;
        zoneObject.transform.localScale = Vector3.one;

        PaperDeathZone zone = zoneObject.AddComponent<PaperDeathZone>();
        zone.Configure(authoredPoints);
        EditorUtility.SetDirty(zone);
        EditorUtility.SetDirty(area);
        EditorSceneManager.MarkSceneDirty(
            activeSurface.gameObject.scene);

        activeSurface = null;
        points.Clear();
        Repaint();
    }

    private static void CancelDrawing()
    {
        activeSurface = null;
        points.Clear();
        Repaint();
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
            for (int index = 0; index < smoothed.Count; index++)
            {
                int previous = (index - 1 + smoothed.Count) %
                               smoothed.Count;
                int following = (index + 1) % smoothed.Count;
                Vector2 neighborAverage =
                    (smoothed[previous] + smoothed[following]) * 0.5f;
                next[index] = Vector2.Lerp(
                    smoothed[index], neighborAverage, strength);
            }

            smoothed = next;
        }

        return smoothed;
    }

    private static void DrawSavedZones()
    {
        PaperDeathZone[] zones = Object.FindObjectsByType<PaperDeathZone>(
            FindObjectsSortMode.None);
        foreach (PaperDeathZone zone in zones)
        {
            if (zone == null || zone.Points == null ||
                zone.Points.Count < 3)
            {
                continue;
            }

            PaperDrawableSurface surface =
                zone.GetComponentInParent<PaperDrawableSurface>();
            if (surface == null || surface.SurfaceFrame == null)
            {
                continue;
            }

            DrawClosedLine(
                surface.SurfaceFrame, zone.Points, new Color(1f, 0.1f, 0.1f));
        }
    }

    private static void DrawPreview()
    {
        if (activeSurface == null || activeSurface.SurfaceFrame == null ||
            points.Count < 2)
        {
            return;
        }

        DrawClosedLine(
            activeSurface.SurfaceFrame,
            GetSmoothedPoints(),
            new Color(1f, 0.45f, 0.1f));
    }

    private static void DrawClosedLine(
        Transform frame,
        IReadOnlyList<Vector2> source,
        Color color)
    {
        Vector3[] worldPoints = new Vector3[source.Count + 1];
        for (int index = 0; index < source.Count; index++)
        {
            worldPoints[index] = frame.TransformPoint(
                new Vector3(source[index].x, 0f, source[index].y));
        }

        worldPoints[source.Count] = worldPoints[0];
        Handles.color = color;
        Handles.DrawAAPolyLine(4f, worldPoints);
    }

    private static PaperDrawableSurface GetSelectedSurface()
    {
        GameObject selectedObject = Selection.activeGameObject;
        if (selectedObject == null)
        {
            return null;
        }

        PaperDrawableSurface direct =
            selectedObject.GetComponent<PaperDrawableSurface>();
        return direct != null
            ? direct
            : selectedObject.GetComponentInParent<PaperDrawableSurface>();
    }

    private static string GetNextZoneName(Transform root)
    {
        int index = 0;
        while (root.Find($"DeathZone_{index:000}") != null)
        {
            index++;
        }

        return $"DeathZone_{index:000}";
    }

    private static void Repaint()
    {
        SceneView.RepaintAll();
    }
}
