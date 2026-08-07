using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WorldLineDrawer : MonoBehaviour
{
    [SerializeField] private FirstPersonController3D worldController;
    [SerializeField] private PaperLineResource lineResource;
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private PaperLinePlatform brushTemplate;
    [SerializeField] private Camera drawingCamera;
    [SerializeField] private float drawingDistance = 3f;
    [SerializeField] private float minimumSegmentLength = 3f;
    [SerializeField] private float lineDepth = -0.03f;
    [SerializeField] private LayerMask drawingMask = ~0;
    [SerializeField] private bool allowDebugReset = true;
    [SerializeField] private int createdSegmentCount;

    private readonly List<GameObject> drawnSegments = new List<GameObject>();
    private readonly List<Vector2> strokePoints = new List<Vector2>();
    private PaperDrawableSurface drawingSurface;
    private GameObject activeSegmentObject;
    private PaperLinePlatform activePlatform;
    private Vector2 strokeStartPoint;
    private Vector2 strokeDirection = Vector2.right;
    private float strokeLength;
    private float activeSegmentConsumedLength;
    private Vector2 lastValidPoint;
    private bool hasLastValidPoint;
    private bool isDrawing;

    private void Awake()
    {
        if (worldController == null)
        {
            worldController = GetComponent<FirstPersonController3D>();
        }

        if (drawingCamera == null)
        {
            drawingCamera = Camera.main;
        }

        // Player3d is a reusable prefab and cannot serialize references to
        // the scene's PaperPlayer. Resolve the active paper systems at runtime
        // so artist-mode drawing is not cancelled by null references.
        if (lineResource == null)
        {
            lineResource = FindFirstObjectByType<PaperLineResource>();
        }

        if (paperMover == null)
        {
            paperMover = FindFirstObjectByType<PaperPlaneMover>();
        }
    }

    private void Update()
    {
        if (allowDebugReset && Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            ClearDrawnLinesAndRefill();
        }

        if (worldController == null || !worldController.enabled ||
            Mouse.current == null)
        {
            CancelDrawing();
            return;
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (isDrawing)
            {
                ConfirmDrawing();
            }
            else
            {
                BeginDrawing();
            }
        }

        if (isDrawing)
        {
            ContinueDrawing();
        }
    }

    private void BeginDrawing()
    {
        if (lineResource == null || !lineResource.CanDraw)
        {
            CancelDrawing();
            return;
        }

        if (!TryGetCurrentSurfacePoint(out drawingSurface, out Vector2 drawPoint))
        {
            CancelDrawing();
            return;
        }

        strokeStartPoint = drawPoint;
        lastValidPoint = drawPoint;
        hasLastValidPoint = true;
        strokeDirection = Vector2.right;
        strokePoints.Clear();
        strokePoints.Add(drawPoint);
        strokeLength = 0f;
        activeSegmentObject = null;
        activePlatform = null;
        activeSegmentConsumedLength = 0f;
        isDrawing = true;
    }

    private void ContinueDrawing()
    {
        if (drawingSurface == null || lineResource == null)
        {
            CancelDrawing();
            return;
        }

        bool foundCurrentPoint = TryGetCurrentSurfacePoint(
            out PaperDrawableSurface currentSurface,
            out Vector2 currentPoint);
        if (foundCurrentPoint && currentSurface == drawingSurface)
        {
            lastValidPoint = currentPoint;
            hasLastValidPoint = true;
        }
        else if (!hasLastValidPoint)
        {
            CancelDrawing();
            return;
        }
        else
        {
            currentPoint = lastValidPoint;
        }

        Vector2 delta = currentPoint - strokeStartPoint;
        float targetLength = Mathf.Min(
            delta.magnitude,
            lineResource.LineUnitLength
        );

        if (targetLength <= 0.0001f)
        {
            ShrinkStrokeTo(0f);
            return;
        }

        strokeDirection = delta.normalized;

        if (targetLength < strokeLength)
        {
            ShrinkStrokeTo(targetLength);
            return;
        }

        strokeLength = targetLength;
        Vector2 endPoint = strokeStartPoint + strokeDirection * strokeLength;
        if (strokePoints.Count == 0 ||
            Vector2.Distance(strokePoints[strokePoints.Count - 1], endPoint) > 0.01f)
        {
            strokePoints.Add(endPoint);
        }
        UpdateActiveSegment();
    }

    private bool TryGetCurrentSurfacePoint(
        out PaperDrawableSurface surface,
        out Vector2 surfacePoint)
    {
        surface = null;
        surfacePoint = Vector2.zero;

        if (drawingCamera == null)
        {
            return false;
        }

        Ray ray = drawingCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                drawingDistance,
                drawingMask,
                QueryTriggerInteraction.Ignore))
        {
            surface = hit.collider.GetComponentInParent<PaperDrawableSurface>();
            if (surface != null &&
                surface.TryConvertWorldPoint(hit.point, out surfacePoint))
            {
                return true;
            }
        }

        PaperDrawableSurface[] surfaces =
            FindObjectsByType<PaperDrawableSurface>(FindObjectsSortMode.None);
        foreach (PaperDrawableSurface candidate in surfaces)
        {
            if (candidate != null && candidate.TryRaycastSurface(
                    ray,
                    drawingDistance,
                    out Vector3 fallbackPoint) &&
                candidate.TryConvertWorldPoint(fallbackPoint, out surfacePoint))
            {
                surface = candidate;
                return true;
            }
        }

        return false;
    }

    private void UpdateActiveSegment()
    {
        if (strokeLength < minimumSegmentLength)
        {
            return;
        }

        if (activePlatform == null)
        {
            if (!CreateActiveSegment())
            {
                return;
            }
        }

        Vector2 endPoint = strokeStartPoint + strokeDirection * strokeLength;
        activePlatform.Configure(strokePoints.Count >= 2
            ? strokePoints
            : new List<Vector2> { strokeStartPoint, endPoint });
    }

    private bool CreateActiveSegment()
    {
        if (drawingSurface == null || drawingSurface.PlatformRoot == null ||
            lineResource == null || !lineResource.TryConsumeLineUnit())
        {
            return false;
        }

        ResolveBrushTemplate();
        GameObject segmentObject = brushTemplate != null
            ? Instantiate(brushTemplate.gameObject, drawingSurface.PlatformRoot)
            : new GameObject();
        segmentObject.name = $"DrawnLine_{createdSegmentCount:000}";
        createdSegmentCount++;

        segmentObject.transform.SetParent(drawingSurface.PlatformRoot, false);
        float depthSign = 1f;
        if (drawingCamera != null)
        {
            Transform surfaceFrame = drawingSurface.SurfaceFrame;
            Vector3 toCamera = drawingCamera.transform.position -
                surfaceFrame.position;
            depthSign = Vector3.Dot(
                toCamera,
                surfaceFrame.up
            ) >= 0f ? 1f : -1f;
        }
        segmentObject.transform.localPosition = new Vector3(
            0f,
            Mathf.Abs(lineDepth) * depthSign,
            0f
        );
        segmentObject.transform.localRotation = Quaternion.identity;
        segmentObject.transform.localScale = Vector3.one;

        PaperLinePlatform platform =
            segmentObject.GetComponent<PaperLinePlatform>();
        if (platform == null)
        {
            platform = segmentObject.AddComponent<PaperLinePlatform>();
        }
        platform.SetLineWidth(
            brushTemplate != null ? brushTemplate.LineWidth : 0.004f
        );
        platform.SetSupportSpace(drawingSurface.SurfaceFrame);
        drawnSegments.Add(segmentObject);

        activeSegmentObject = segmentObject;
        activePlatform = platform;
        activeSegmentConsumedLength = lineResource.LineUnitLength;
        return true;
    }

    private void ResolveBrushTemplate()
    {
        if (brushTemplate != null)
        {
            return;
        }

        PaperLinePlatform[] platforms =
            FindObjectsByType<PaperLinePlatform>(FindObjectsSortMode.None);
        PaperLinePlatform fallback = null;
        foreach (PaperLinePlatform candidate in platforms)
        {
            if (candidate == null || candidate.IsRuntimePath)
            {
                continue;
            }

            if (candidate.name == "DrawnPlatform_First")
            {
                brushTemplate = candidate;
                return;
            }

            if (fallback == null)
            {
                fallback = candidate;
            }
        }

        if (fallback != null)
        {
            brushTemplate = fallback;
        }
    }

    private void ShrinkStrokeTo(float targetLength)
    {
        if (targetLength >= strokeLength)
        {
            return;
        }

        strokeLength = Mathf.Max(0f, targetLength);
        strokePoints.Clear();
        strokePoints.Add(strokeStartPoint);
        strokePoints.Add(strokeStartPoint + strokeDirection * strokeLength);

        if (strokeLength < minimumSegmentLength)
        {
            DestroyActiveSegment(true);
            return;
        }

        UpdateActiveSegment();
    }

    private void ClearDrawnLinesAndRefill()
    {
        foreach (GameObject segment in drawnSegments)
        {
            if (segment != null)
            {
                Destroy(segment);
            }
        }

        drawnSegments.Clear();
        createdSegmentCount = 0;
        activeSegmentObject = null;
        activePlatform = null;
        activeSegmentConsumedLength = 0f;
        strokeLength = 0f;

        if (lineResource != null)
        {
            lineResource.Refill();
        }

        if (paperMover != null)
        {
            paperMover.ResetToCheckpoint();
        }

        CancelDrawing();
    }

    private void ConfirmDrawing()
    {
        if (strokeLength < minimumSegmentLength)
        {
            DestroyActiveSegment(true);
        }

        isDrawing = false;
        drawingSurface = null;
        activeSegmentObject = null;
        activePlatform = null;
        activeSegmentConsumedLength = 0f;
        strokeLength = 0f;
    }

    private void CancelDrawing()
    {
        if (strokeLength < minimumSegmentLength)
        {
            DestroyActiveSegment(true);
        }

        isDrawing = false;
        drawingSurface = null;
        activeSegmentObject = null;
        activePlatform = null;
        activeSegmentConsumedLength = 0f;
        strokeLength = 0f;
    }

    private void DestroyActiveSegment(bool restoreLineUnit)
    {
        if (activeSegmentObject == null)
        {
            return;
        }

        if (restoreLineUnit && activeSegmentConsumedLength > 0f &&
            lineResource != null)
        {
            lineResource.RestoreLineUnit();
        }

        drawnSegments.Remove(activeSegmentObject);
        Destroy(activeSegmentObject);
        activeSegmentObject = null;
        activePlatform = null;
        activeSegmentConsumedLength = 0f;
    }
}
