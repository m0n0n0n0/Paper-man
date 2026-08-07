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
    [SerializeField] private float lineWidth = 0.04f;
    [SerializeField] private bool allowDebugReset = true;

    [Header("Audio")]
    [SerializeField] private AudioClip drawingLoopClip;
    [SerializeField, Range(0f, 1f)] private float drawingVolume = 1f;

    private readonly List<GameObject> drawnSegments = new List<GameObject>();
    private readonly List<Vector2> strokePoints = new List<Vector2>();
    private Transform drawingSurface;
    private PaperDrawableSurface drawableSurface;
    private GameObject activeObject;
    private PaperLinePlatform activePlatform;
    private Vector2 startPoint;
    private Vector2 currentPoint;
    private Vector2 lastSamplePoint;
    private float strokeLength;
    private float strokeMaximumLength;
    private bool drawing;
    private AudioSource drawingAudioSource;

    private void Awake()
    {
        drawingAudioSource = gameObject.AddComponent<AudioSource>();
        drawingAudioSource.playOnAwake = false;
        drawingAudioSource.loop = true;
        drawingAudioSource.spatialBlend = 0f;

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
            ClearAndRefill();
        }

        if (paperMover == null || Mouse.current == null ||
            !paperMover.InputEnabled)
        {
            CancelDrawing();
            return;
        }

        ResolveCamera();

        if (drawing && Mouse.current.rightButton.wasPressedThisFrame)
        {
            CancelDrawing();
            return;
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
        Transform activeSurface = paperMover != null
            ? paperMover.ActiveSurface
            : null;
        drawableSurface = activeSurface != null
            ? activeSurface.GetComponent<PaperDrawableSurface>()
            : null;
        drawingSurface = drawableSurface != null
            ? drawableSurface.SurfaceFrame
            : null;
        if (drawingSurface == null ||
            lineResource == null ||
            !lineResource.CanDraw ||
            !TryGetSurfacePoint(out startPoint))
        {
            CancelDrawing();
            return;
        }

        currentPoint = startPoint;
        lastSamplePoint = startPoint;
        strokeLength = 0f;
        strokeMaximumLength = lineResource.CurrentLength;
        strokePoints.Clear();
        strokePoints.Add(startPoint);
        drawing = lineResource.BeginLengthPreview();
        if (!drawing)
        {
            CancelDrawing();
            return;
        }

        CreatePreviewObject();
        UpdatePreview();
        StartDrawingAudio();
    }

    private void UpdatePreview()
    {
        if (!drawing || activePlatform == null ||
            !TryGetSurfacePoint(out currentPoint))
        {
            return;
        }

        Vector2 delta = currentPoint - lastSamplePoint;
        float distance = delta.magnitude;
        if (distance < 0.0001f)
        {
            return;
        }

        float remainingLength = Mathf.Max(
            0f,
            strokeMaximumLength - strokeLength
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

    private void CommitDrawing()
    {
        if (activePlatform == null || strokeLength <= 0.0001f ||
            lineResource == null)
        {
            CancelDrawing();
            return;
        }

        lineResource.CommitLengthPreview();
        drawing = false;
        drawingSurface = null;
        activeObject = null;
        activePlatform = null;
        StopDrawingAudio();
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

        float resolvedLineWidth = brushTemplate != null
            ? brushTemplate.LineWidth
            : lineWidth;
        activePlatform.SetLineWidth(resolvedLineWidth);

        if (drawableSurface != null)
        {
            activePlatform.SetSupportSpace(drawingSurface);
        }

        LineRenderer renderer = activeObject.GetComponent<LineRenderer>();
        if (renderer != null)
        {
            renderer.enabled = true;
            renderer.useWorldSpace = false;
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

        if (drawableSurface == null ||
            !drawableSurface.TryRaycastContinuousSurface(
                ray,
                drawingCamera.farClipPlane,
                out Vector3 worldPoint,
                out _))
        {
            return false;
        }

        Vector3 localPoint = drawingSurface.InverseTransformPoint(worldPoint);
        point = new Vector2(localPoint.x, localPoint.z);
        return true;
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
        PaperLinePlatform fallback = null;
        foreach (PaperLinePlatform platform in platforms)
        {
            if (platform == null || platform.IsRuntimePath)
            {
                continue;
            }

            if (platform.name == "DrawnPlatform_First")
            {
                brushTemplate = platform;
                return;
            }

            if (fallback == null)
            {
                fallback = platform;
            }
        }

        if (fallback != null)
        {
            brushTemplate = fallback;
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
        StopDrawingAudio();
    }

    private void StartDrawingAudio()
    {
        if (drawingLoopClip == null)
        {
            return;
        }

        drawingAudioSource.clip = drawingLoopClip;
        drawingAudioSource.volume = drawingVolume;
        if (!drawingAudioSource.isPlaying)
        {
            drawingAudioSource.Play();
        }
    }

    private void StopDrawingAudio()
    {
        if (drawingAudioSource != null && drawingAudioSource.isPlaying)
        {
            drawingAudioSource.Stop();
        }
    }

    private void OnDisable()
    {
        CancelDrawing();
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
        CancelDrawing();
        lineResource?.Refill();
        paperMover?.ResetToCheckpoint();
    }
}
