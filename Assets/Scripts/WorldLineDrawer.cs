using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WorldLineDrawer : MonoBehaviour
{
    [SerializeField] private FirstPersonController3D worldController;
    [SerializeField] private PaperLineResource lineResource;
    [SerializeField] private Camera drawingCamera;
    [SerializeField] private float drawingDistance = 3f;
    [SerializeField] private float minimumSegmentLength = 0.04f;
    [SerializeField] private float lineDepth = -0.03f;
    [SerializeField] private LayerMask drawingMask = ~0;
    [SerializeField] private bool allowDebugReset = true;
    [SerializeField] private int createdSegmentCount;

    private readonly List<GameObject> drawnSegments = new List<GameObject>();
    private PaperDrawableSurface drawingSurface;
    private Vector2 lastPoint;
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
        if (worldController == null || !worldController.enabled ||
            Mouse.current == null)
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
        if (!TryGetCurrentSurfacePoint(out drawingSurface, out lastPoint))
        {
            CancelDrawing();
            return;
        }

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
        CreatePlatformSegment(
            drawingSurface.PlatformRoot,
            lastPoint,
            endPoint
        );
        lastPoint = endPoint;

        if (consumedLength < requestedLength)
        {
            CancelDrawing();
        }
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

    private void CreatePlatformSegment(
        Transform platformRoot,
        Vector2 startPoint,
        Vector2 endPoint)
    {
        if (platformRoot == null)
        {
            return;
        }

        GameObject segmentObject = new GameObject(
            $"DrawnLine_{createdSegmentCount:000}"
        );
        createdSegmentCount++;

        segmentObject.transform.SetParent(platformRoot, false);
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
