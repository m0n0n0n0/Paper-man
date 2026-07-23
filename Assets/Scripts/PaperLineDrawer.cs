using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PaperLineDrawer : MonoBehaviour
{
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private PaperLineResource lineResource;
    [SerializeField] private Camera drawingCamera;
    [SerializeField] private Vector2 surfaceHalfExtents = new Vector2(1f, 1.3f);
    [SerializeField] private float minimumSegmentLength = 0.04f;
    [SerializeField] private float lineDepth = -0.03f;
    [SerializeField] private Color drawnLineColor = Color.white;
    [SerializeField] private bool allowDebugReset = true;
    [SerializeField] private int createdSegmentCount;

    private readonly List<GameObject> drawnSegments = new List<GameObject>();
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
        drawingSurface = transform.parent;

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
            !TryGetSurfacePoint(drawingSurface, out Vector2 currentPoint))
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

    private bool TryGetSurfacePoint(Transform surface, out Vector2 surfacePoint)
    {
        surfacePoint = Vector2.zero;

        if (drawingCamera == null)
        {
            return false;
        }

        Ray ray = drawingCamera.ScreenPointToRay(
            GetDrawScreenPosition()
        );
        Plane surfacePlane = new Plane(surface.forward, surface.position);

        if (!surfacePlane.Raycast(ray, out float distance))
        {
            return false;
        }

        Vector3 localPoint = surface.InverseTransformPoint(ray.GetPoint(distance));

        if (Mathf.Abs(localPoint.x) > surfaceHalfExtents.x ||
            Mathf.Abs(localPoint.y) > surfaceHalfExtents.y)
        {
            return false;
        }

        surfacePoint = new Vector2(localPoint.x, localPoint.y);
        return true;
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
