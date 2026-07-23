using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Paper-mode drawing only:
/// press to start, hold to preview, release to commit one line unit.
/// </summary>
public class PaperLineDrawer : MonoBehaviour
{
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private PaperLineResource lineResource;
    [SerializeField] private PaperLinePlatform brushTemplate;
    [SerializeField] private Camera drawingCamera;
    [SerializeField] private float lineDepth = -0.03f;
    [SerializeField] private Color drawnLineColor = Color.white;
    [SerializeField] private bool allowDebugReset = true;

    private readonly List<GameObject> drawnSegments = new List<GameObject>();
    private readonly List<Vector2> strokePoints = new List<Vector2>();
    private Transform drawingSurface;
    private GameObject activeSegmentObject;
    private PaperLinePlatform activePlatform;
    private Vector2 strokeStartPoint;
    private Vector2 strokeDirection = Vector2.right;
    private float strokeLength;
    private bool activeSegmentConsumedLineUnit;
    private bool isDrawing;

    private void Awake()
    {
        if (paperMover == null)
        {
            paperMover = GetComponent<PaperPlaneMover>();
        }

        if (lineResource == null)
        {
            lineResource = GetComponent<PaperLineResource>();
        }
    }

    private void Update()
    {
        if (allowDebugReset && Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            ClearDrawnLinesAndRefill();
        }

        if (paperMover == null || !paperMover.InputEnabled || Mouse.current == null)
        {
            CancelDrawing();
            return;
        }

        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
        {
            lineResource?.CutNextBodyPart();
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            BeginDrawing();
        }

        if (drawing && Mouse.current.leftButton.isPressed)
        {
            UpdatePreview();
        }

        if (drawing && Mouse.current.leftButton.wasReleasedThisFrame)
        {
            CommitDrawing();
        }
    }

    private void BeginDrawing()
    {
        drawableSurface = transform.parent != null
            ? transform.parent.GetComponent<PaperDrawableSurface>()
            : null;
        drawingSurface = drawableSurface != null
            ? drawableSurface.SurfaceFrame
            : null;
        if (drawingSurface == null ||
            !TryGetSurfacePoint(drawingSurface, out Vector2 drawPoint))
        {
            CancelDrawing();
            return;
        }

        strokeStartPoint = drawPoint;
        strokeDirection = Vector2.right;
        strokeLength = 0f;
        activeSegmentObject = null;
        activePlatform = null;
        activeSegmentConsumedLineUnit = false;
        isDrawing = true;
    }

    private void ContinueDrawing()
    {
        if (drawingSurface == null || transform.parent != drawingSurface ||
            lineResource == null ||
            !lineResource.CanDraw ||
            !TryGetSurfacePoint(out startPoint))
        {
            CancelDrawing();
            return;
        }

        Vector2 delta = currentPoint - strokeStartPoint;
        float targetLength = Mathf.Min(delta.magnitude, lineResource.LineUnitLength);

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
        UpdateActiveSegment();
    }

    private void UpdatePreview()
    {
        if (!drawing || activePlatform == null ||
            !TryGetSurfacePoint(out currentPoint))
        {
            return;
        }

        Ray ray = drawingCamera.ScreenPointToRay(
            GetDrawScreenPosition()
        );
        float acceptedDistance = Mathf.Min(distance, remainingLength);
        if (acceptedDistance <= 0f)
        {
            return;
        }

        Vector2 acceptedPoint = lastSamplePoint +
            delta.normalized * acceptedDistance;
        strokePoints.Add(acceptedPoint);
        lastSamplePoint = acceptedPoint;
        strokeLength += acceptedDistance;
        currentPoint = acceptedPoint;
        activePlatform.Configure(strokePoints);
        lineResource.PreviewConsumeLength(strokeLength);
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
        activePlatform.Configure(strokeStartPoint, endPoint);
        activePlatform.SetLineColor(drawnLineColor);
    }

    private bool CreateActiveSegment()
    {
        if (drawingSurface == null || lineResource == null ||
            !lineResource.TryConsumeLineUnit())
        {
            return false;
        }

        GameObject segmentObject = new GameObject(
            $"DrawnLine_{createdSegmentCount:000}"
        );
        createdSegmentCount++;

        segmentObject.transform.SetParent(drawingSurface, false);
        segmentObject.transform.localPosition = new Vector3(0f, 0f, lineDepth);
        segmentObject.transform.localRotation = Quaternion.identity;
        segmentObject.transform.localScale = Vector3.one;

        PaperLinePlatform platform =
            segmentObject.AddComponent<PaperLinePlatform>();
        platform.SetLineColor(drawnLineColor);
        drawnSegments.Add(segmentObject);

        activeSegmentObject = segmentObject;
        activePlatform = platform;
        activeSegmentConsumedLineUnit = true;
        return true;
    }

    private void ShrinkStrokeTo(float targetLength)
    {
        if (targetLength >= strokeLength)
        {
            return;
        }

        strokeLength = Mathf.Max(0f, targetLength);

        if (strokeLength < minimumSegmentLength)
        {
            DestroyActiveSegment(true);
            return;
        }

        UpdateActiveSegment();
    }

    private void CreatePreviewObject()
    {
        ResolveBrushTemplate();
        activeObject = brushTemplate != null
            ? Instantiate(brushTemplate.gameObject, drawingSurface)
            : new GameObject("DrawnLine_Preview");

        activeObject.name = $"DrawnLine_{drawnSegments.Count:000}";
        activeObject.transform.SetParent(drawingSurface, false);
        activeObject.transform.localRotation = Quaternion.identity;
        activeObject.transform.localScale = Vector3.one;

        float platformDepth = brushTemplate != null
            ? brushTemplate.transform.localPosition.y
            : Mathf.Abs(lineDepth);
        if (brushTemplate != null)
        {
            platformDepth = brushTemplate.transform.localPosition.y;
        }

        activeObject.transform.localPosition = new Vector3(
            0f,
            platformDepth,
            0f
        );

        activePlatform = activeObject.GetComponent<PaperLinePlatform>();
        if (activePlatform == null)
        {
            activePlatform = activeObject.AddComponent<PaperLinePlatform>();
        }

        if (drawableSurface != null)
        {
            activePlatform.SetSupportSpace(drawableSurface.transform);
        }

        LineRenderer renderer = activeObject.GetComponent<LineRenderer>();
        if (renderer != null)
        {
            renderer.enabled = true;
            renderer.useWorldSpace = false;
            renderer.startWidth = lineWidth;
            renderer.endWidth = lineWidth;
            renderer.sortingOrder = 100;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        drawnSegments.Add(activeObject);
    }

    private bool TryGetSurfacePoint(out Vector2 point)
    {
        point = Vector2.zero;
        if (drawingCamera == null || drawingSurface == null)
        {
            return false;
        }

        Vector2 screenPoint = Cursor.lockState == CursorLockMode.Locked
            ? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
            : Mouse.current.position.ReadValue();
        Ray ray = drawingCamera.ScreenPointToRay(screenPoint);
        Plane plane = new Plane(drawingSurface.up, drawingSurface.position);

        if (!plane.Raycast(ray, out float distance) || distance < 0f)
        {
            return false;
        }

        return drawableSurface != null &&
               drawableSurface.TryConvertWorldPoint(ray.GetPoint(distance), out point);
    }

    private void ResolveCamera()
    {
        if (drawingCamera != null && drawingCamera.enabled)
        {
            return;
        }

        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        foreach (Camera candidate in cameras)
        {
            if (candidate != null && candidate.enabled &&
                candidate.name.ToLowerInvariant().Contains("paper"))
            {
                drawingCamera = candidate;
                return;
            }
        }
    }

    private void ResolveBrushTemplate()
    {
        if (brushTemplate != null)
        {
            return;
        }

        PaperLinePlatform[] platforms =
            FindObjectsByType<PaperLinePlatform>(FindObjectsSortMode.None);
        foreach (PaperLinePlatform platform in platforms)
        {
            if (platform != null && platform.name.Contains("StaticPlatform"))
            {
                brushTemplate = platform;
                return;
            }
        }
    }

    private void CancelDrawing()
    {
        lineResource?.CancelLengthPreview();
        if (activeObject != null)
        {
            drawnSegments.Remove(activeObject);
            Destroy(activeObject);
        }

        activeObject = null;
        activePlatform = null;
        drawingSurface = null;
        drawableSurface = null;
        drawing = false;
    }

    private void ClearAndRefill()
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
        activeSegmentConsumedLineUnit = false;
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
        activeSegmentConsumedLineUnit = false;
        strokeLength = 0f;
    }

    private Vector2 GetDrawScreenPosition()
    {
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        return Mouse.current.position.ReadValue();
    }

    private void DestroyActiveSegment(bool restoreLineUnit)
    {
        if (activeSegmentObject == null)
        {
            return;
        }

        if (restoreLineUnit && activeSegmentConsumedLineUnit &&
            lineResource != null)
        {
            lineResource.RestoreLineUnit();
        }

        drawnSegments.Remove(activeSegmentObject);
        Destroy(activeSegmentObject);
        activeSegmentObject = null;
        activePlatform = null;
        activeSegmentConsumedLineUnit = false;
    }
}
