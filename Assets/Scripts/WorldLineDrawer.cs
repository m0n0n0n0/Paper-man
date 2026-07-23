using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WorldLineDrawer : MonoBehaviour
{
    [SerializeField] private FirstPersonController3D worldController;
    [SerializeField] private PaperLineResource lineResource;
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private Camera drawingCamera;
    [SerializeField] private float drawingDistance = 3f;
    [SerializeField] private float minimumSegmentLength = 0.04f;
    [SerializeField] private float lineDepth = -0.03f;
    [SerializeField] private LayerMask drawingMask = ~0;
    [SerializeField] private bool allowDebugReset = true;
    [SerializeField] private int createdSegmentCount;

    private readonly List<GameObject> drawnSegments = new List<GameObject>();
    private PaperDrawableSurface drawingSurface;
    private GameObject activeSegmentObject;
    private PaperLinePlatform activePlatform;
    private Vector2 strokeStartPoint;
    private Vector2 strokeDirection = Vector2.right;
    private float strokeLength;
    private bool activeSegmentConsumedLineUnit;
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

        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
        {
            lineResource?.CutNextBodyPart();
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            BeginDrawing();
        }

        if (isDrawing && Mouse.current.leftButton.isPressed)
        {
            ContinueDrawing();
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            CancelDrawing();
        }
    }

    private void BeginDrawing()
    {
        if (!TryGetCurrentSurfacePoint(out drawingSurface, out Vector2 drawPoint))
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
        if (drawingSurface == null || lineResource == null ||
            !TryGetCurrentSurfacePoint(
                out PaperDrawableSurface currentSurface,
                out Vector2 currentPoint) ||
            currentSurface != drawingSurface)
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

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                drawingDistance,
                drawingMask,
                QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        surface = hit.collider.GetComponentInParent<PaperDrawableSurface>();

        return surface != null &&
            surface.TryConvertWorldPoint(hit.point, out surfacePoint);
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
    }

    private bool CreateActiveSegment()
    {
        if (drawingSurface == null || drawingSurface.PlatformRoot == null ||
            lineResource == null || !lineResource.TryConsumeLineUnit())
        {
            return false;
        }

        GameObject segmentObject = new GameObject(
            $"DrawnLine_{createdSegmentCount:000}"
        );
        createdSegmentCount++;

        segmentObject.transform.SetParent(drawingSurface.PlatformRoot, false);
        segmentObject.transform.localPosition = new Vector3(0f, 0f, lineDepth);
        segmentObject.transform.localRotation = Quaternion.identity;
        segmentObject.transform.localScale = Vector3.one;

        PaperLinePlatform platform =
            segmentObject.AddComponent<PaperLinePlatform>();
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
