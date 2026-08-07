using UnityEngine;

[RequireComponent(typeof(Camera))]
public class PaperCameraController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private Transform followTarget;

    [Header("2D Framing")]
    [SerializeField] private bool forceOrthographic = true;
    [SerializeField, Min(0.01f)] private float orthographicSize = 0.3f;
    [SerializeField, Min(0.01f)] private float surfaceDistance = 0.8f;
    [SerializeField] private Vector2 framingOffset;
    [SerializeField, Range(-1f, 1f)] private float surfaceNormalDirection = 1f;

    [Header("Follow And Surface Turn")]
    [SerializeField, Min(0f)] private float positionSmoothTime = 0.12f;
    [SerializeField, Min(0f)] private float rotationSharpness = 10f;
    [SerializeField] private bool snapWhenEnabled = true;
    [SerializeField, Tooltip("Optional scene anchor that overrides normal surface-follow framing. Move and rotate it in the Hierarchy to tune a corner camera pose.")]
    private Transform poseAnchor;

    private Camera controlledCamera;
    private Vector3 followVelocity;
    private Transform currentSurfaceFrame;

    public void SetPoseAnchor(Transform anchor)
    {
        poseAnchor = anchor;
        followVelocity = Vector3.zero;
    }

    private void Awake()
    {
        controlledCamera = GetComponent<Camera>();
        ResolveReferences();
        ApplyProjection();
    }

    private void OnEnable()
    {
        ResolveReferences();
        ApplyProjection();

        if (snapWhenEnabled)
        {
            UpdateCameraPose(true);
        }
    }

    private void LateUpdate()
    {
        UpdateCameraPose(false);
    }

    private void ResolveReferences()
    {
        if (paperMover == null)
        {
            paperMover = FindFirstObjectByType<PaperPlaneMover>();
        }

        if (followTarget == null && paperMover != null)
        {
            followTarget = paperMover.transform;
        }
    }

    private void ApplyProjection()
    {
        if (controlledCamera == null)
        {
            controlledCamera = GetComponent<Camera>();
        }

        if (controlledCamera == null)
        {
            return;
        }

        if (forceOrthographic)
        {
            controlledCamera.orthographic = true;
        }

        if (controlledCamera.orthographic)
        {
            controlledCamera.orthographicSize = orthographicSize;
        }
    }

    private void UpdateCameraPose(bool snap)
    {
        if (paperMover == null || followTarget == null)
        {
            ResolveReferences();
        }

        Transform surfaceFrame = ResolveSurfaceFrame();
        if (surfaceFrame == null || followTarget == null)
        {
            return;
        }

        ApplyProjection();

        if (poseAnchor != null)
        {
            ApplyPose(poseAnchor.position, poseAnchor.rotation, snap);
            return;
        }

        Vector3 surfaceRight = surfaceFrame.TransformDirection(Vector3.right);
        Vector3 surfaceUp = surfaceFrame.TransformDirection(Vector3.forward);
        Vector3 surfaceNormal = surfaceFrame.TransformDirection(Vector3.up);

        surfaceRight.Normalize();
        surfaceUp.Normalize();
        surfaceNormal.Normalize();

        float normalSign = surfaceNormalDirection < 0f ? -1f : 1f;
        Vector3 focusPoint = followTarget.position +
            surfaceRight * framingOffset.x +
            surfaceUp * framingOffset.y;
        Vector3 desiredPosition = focusPoint +
            surfaceNormal * normalSign * surfaceDistance;
        Quaternion desiredRotation = Quaternion.LookRotation(
            -surfaceNormal * normalSign,
            surfaceUp
        );

        bool surfaceChanged = currentSurfaceFrame != surfaceFrame;
        currentSurfaceFrame = surfaceFrame;
        if (surfaceChanged)
        {
            followVelocity = Vector3.zero;
        }

        ApplyPose(desiredPosition, desiredRotation, snap);
    }

    private void ApplyPose(
        Vector3 desiredPosition,
        Quaternion desiredRotation,
        bool snap)
    {
        if (snap)
        {
            transform.SetPositionAndRotation(desiredPosition, desiredRotation);
            followVelocity = Vector3.zero;
            return;
        }

        transform.position = positionSmoothTime <= 0f
            ? desiredPosition
            : Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref followVelocity,
                positionSmoothTime
            );

        if (rotationSharpness <= 0f)
        {
            transform.rotation = desiredRotation;
        }
        else
        {
            float rotationBlend = 1f -
                Mathf.Exp(-rotationSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                desiredRotation,
                rotationBlend
            );
        }
    }

    private Transform ResolveSurfaceFrame()
    {
        Transform activeSurface = paperMover != null
            ? paperMover.ActiveSurface
            : null;
        if (activeSurface == null)
        {
            return null;
        }

        PaperDrawableSurface drawableSurface =
            activeSurface.GetComponent<PaperDrawableSurface>();
        return drawableSurface != null && drawableSurface.SurfaceFrame != null
            ? drawableSurface.SurfaceFrame
            : activeSurface;
    }
}
