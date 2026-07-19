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
    [SerializeField] private bool allowDebugReset = true;
    [SerializeField] private int createdSegmentCount;

    private readonly List<GameObject> drawnSegments = new List<GameObject>();
    private Transform drawingSurface;
    private Vector2 lastPoint;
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
        if (paperMover == null || !paperMover.InputEnabled || Mouse.current == null)
        {
            CancelDrawing();
            return;
        }

        if (allowDebugReset && Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            ClearDrawnLinesAndRefill();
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
            !TryGetSurfacePoint(drawingSurface, out lastPoint))
        {
            CancelDrawing();
            return;
        }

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

        Vector2 delta = currentPoint - lastPoint;
        float requestedLength = delta.magnitude;

        if (requestedLength < minimumSegmentLength)
        {
            return;
        }

        float consumedLength = lineResource.ConsumeUpTo(requestedLength);

        if (consumedLength <= 0f)
        {
            CancelDrawing();
            return;
        }

        Vector2 endPoint = lastPoint + delta.normalized * consumedLength;
        CreatePlatformSegment(drawingSurface, lastPoint, endPoint);
        lastPoint = endPoint;

        if (consumedLength < requestedLength)
        {
            CancelDrawing();
        }
    }

    private bool TryGetSurfacePoint(Transform surface, out Vector2 surfacePoint)
    {
        surfacePoint = Vector2.zero;

        if (drawingCamera == null)
        {
            return false;
        }

        Ray ray = drawingCamera.ScreenPointToRay(
            Mouse.current.position.ReadValue()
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

    private void CreatePlatformSegment(
        Transform surface,
        Vector2 startPoint,
        Vector2 endPoint)
    {
        GameObject segmentObject = new GameObject(
            $"DrawnLine_{createdSegmentCount:000}"
        );
        createdSegmentCount++;

        segmentObject.transform.SetParent(surface, false);
        segmentObject.transform.localPosition = new Vector3(0f, 0f, lineDepth);
        segmentObject.transform.localRotation = Quaternion.identity;
        segmentObject.transform.localScale = Vector3.one;

        PaperLinePlatform platform =
            segmentObject.AddComponent<PaperLinePlatform>();
        platform.Configure(startPoint, endPoint);
        drawnSegments.Add(segmentObject);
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

        if (lineResource != null)
        {
            lineResource.Refill();
        }

        CancelDrawing();
    }

    private void CancelDrawing()
    {
        isDrawing = false;
        drawingSurface = null;
    }
}
