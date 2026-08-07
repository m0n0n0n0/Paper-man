using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PaperSurfaceTransition : MonoBehaviour
{
    private enum SurfaceSide
    {
        Left,
        Right
    }

    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private PaperSurfaceConnection connection;
    [SerializeField] private Transform leftSurface;
    [SerializeField] private Transform rightSurface;
    [SerializeField] private float crossingThreshold = 0.84f;
    [SerializeField] private float crossingHalfHeight = 0.25f;
    [SerializeField] private float landingInset = 0.02f;
    [SerializeField] private float transitionDuration = 0.18f;
    [SerializeField] private SurfaceSide currentSurface = SurfaceSide.Left;
    [SerializeField, TextArea] private string automaticTransferStatus =
        "No automatic transfer attempt yet.";

    private bool isTransitioning;
    private PaperSurfaceTransitionZone lockedSeamZone;
    private Vector3 previousWorldPosition;

    private void Awake()
    {
        if (paperMover == null)
        {
            paperMover = GetComponent<PaperPlaneMover>();
        }

        SynchronizeCurrentSurfaceFromParent();
        previousWorldPosition = transform.position;
    }

    private void SynchronizeCurrentSurfaceFromParent()
    {
        Transform activeSurface = paperMover != null
            ? paperMover.ActiveSurface
            : transform.parent;
        if (activeSurface == rightSurface)
        {
            currentSurface = SurfaceSide.Right;
        }
        else if (activeSurface == leftSurface)
        {
            currentSurface = SurfaceSide.Left;
        }
    }

    private void Update()
    {
        if (!isTransitioning)
        {
            SynchronizeCurrentSurfaceFromParent();
        }

        if (isTransitioning ||
            paperMover == null ||
            !paperMover.InputEnabled ||
            Keyboard.current == null)
        {
            return;
        }

        if (HasConfiguredSeamOnActiveSurface())
        {
            return;
        }

        if (connection == null || !connection.IsAvailable)
        {
            return;
        }

        Vector3 localPosition = transform.localPosition;

        if (Mathf.Abs(localPosition.z) > crossingHalfHeight)
        {
            return;
        }

        if (currentSurface == SurfaceSide.Left &&
            Keyboard.current.dKey.isPressed &&
            localPosition.x >= crossingThreshold)
        {
            BeginTransfer(
                rightSurface,
                SurfaceSide.Right,
                -paperMover.HorizontalLimit + landingInset
            );
        }
        else if (currentSurface == SurfaceSide.Right &&
                 Keyboard.current.aKey.isPressed &&
                 localPosition.x <= -crossingThreshold)
        {
            BeginTransfer(
                leftSurface,
                SurfaceSide.Left,
                paperMover.HorizontalLimit - landingInset
            );
        }
    }

    private bool HasConfiguredSeamOnActiveSurface()
    {
        Transform activeSurface = paperMover != null
            ? paperMover.ActiveSurface
            : null;
        if (activeSurface == null)
        {
            return false;
        }

        PaperSurfaceTransitionZone[] zones =
            activeSurface.GetComponentsInChildren<PaperSurfaceTransitionZone>(
                true
            );
        foreach (PaperSurfaceTransitionZone zone in zones)
        {
            if (zone != null && zone.PairedZone != null)
            {
                return true;
            }
        }

        return false;
    }

    private void LateUpdate()
    {
        Vector3 currentWorldPosition = transform.position;
        if (paperMover == null ||
            !paperMover.InputEnabled ||
            isTransitioning)
        {
            previousWorldPosition = currentWorldPosition;
            return;
        }

        if (lockedSeamZone != null)
        {
            PaperSurfaceTransitionZone pairedZone =
                lockedSeamZone.PairedZone;
            bool stillInsideSource =
                lockedSeamZone.Contains(currentWorldPosition);
            bool stillInsideTarget =
                pairedZone != null && pairedZone.Contains(currentWorldPosition);
            if (!stillInsideSource && !stillInsideTarget)
            {
                lockedSeamZone = null;
            }

            previousWorldPosition = currentWorldPosition;
            return;
        }

        if (Vector3.SqrMagnitude(
                currentWorldPosition - previousWorldPosition) <= 0.00000001f)
        {
            previousWorldPosition = currentWorldPosition;
            return;
        }

        Transform activeSurface = paperMover.ActiveSurface;
        if (activeSurface != null)
        {
            PaperSurfaceTransitionZone[] zones =
                activeSurface.GetComponentsInChildren<PaperSurfaceTransitionZone>(
                    true
                );
            foreach (PaperSurfaceTransitionZone zone in zones)
            {
                if (zone == null ||
                    zone.PairedZone == null ||
                    zone.PairedZone.Surface == null ||
                    zone.PairedZone.Surface == activeSurface)
                {
                    continue;
                }

                bool wasInside = zone.Contains(previousWorldPosition);
                bool isInside = zone.Contains(currentWorldPosition);
                Transform targetSurface = zone.PairedZone.Surface;
                bool usesPhysicalPair = IsPhysicalSurfacePair(
                    activeSurface,
                    targetSurface
                );
                bool crossedZone = usesPhysicalPair
                    ? zone.IntersectsMovement(
                        previousWorldPosition,
                        currentWorldPosition)
                    : isInside;
                if (wasInside || !crossedZone)
                {
                    continue;
                }

                if (usesPhysicalPair &&
                    zone.TryGetPairedLandingPoint(
                        currentWorldPosition,
                        out Vector3 targetWorldPosition))
                {
                    lockedSeamZone = zone;
                    StartCoroutine(
                        TransferThroughPairedZoneRoutine(
                            activeSurface,
                            targetSurface,
                            targetWorldPosition
                        )
                    );
                    break;
                }

                paperMover.SetActiveSurface(targetSurface);
                lockedSeamZone = zone;
                automaticTransferStatus =
                    $"Seam crossed: {activeSurface.name} -> " +
                    $"{targetSurface.name}. Position and rotation preserved.";
                break;
            }
        }

        previousWorldPosition = currentWorldPosition;
    }

    private static bool IsPhysicalSurfacePair(
        Transform sourceSurface,
        Transform targetSurface)
    {
        PaperDrawableSurface source = sourceSurface != null
            ? sourceSurface.GetComponent<PaperDrawableSurface>()
            : null;
        PaperDrawableSurface target = targetSurface != null
            ? targetSurface.GetComponent<PaperDrawableSurface>()
            : null;
        return source != null && source.UsesPhysicalSurface &&
               target != null && target.UsesPhysicalSurface;
    }

    private IEnumerator TransferThroughPairedZoneRoutine(
        Transform sourceSurface,
        Transform targetSurface,
        Vector3 targetWorldPosition)
    {
        isTransitioning = true;
        paperMover.SetMovementLocked(true);

        Vector3 startWorldPosition = transform.position;
        Quaternion startWorldRotation = transform.rotation;
        PaperSurfaceArea targetArea =
            targetSurface.GetComponent<PaperSurfaceArea>();
        bool rotateOnEnter =
            targetArea != null && targetArea.RotatePaperOnEnter;
        Transform targetFrame = ResolveSurfaceFrame(targetSurface);
        Quaternion targetWorldRotation = rotateOnEnter
            ? targetFrame.rotation
            : startWorldRotation;
        transform.SetParent(null, true);

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, transitionDuration);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(elapsed / duration);
            float easedTime = Mathf.SmoothStep(0f, 1f, normalizedTime);
            transform.position = Vector3.Lerp(
                startWorldPosition,
                targetWorldPosition,
                easedTime
            );
            transform.rotation = Quaternion.Slerp(
                startWorldRotation,
                targetWorldRotation,
                easedTime
            );
            yield return null;
        }

        paperMover.EnterSurface(targetSurface, targetWorldPosition);
        if (rotateOnEnter)
        {
            transform.localRotation = Quaternion.identity;
        }
        else
        {
            transform.rotation = startWorldRotation;
        }

        SynchronizeCurrentSurfaceFromParent();
        paperMover.SetMovementLocked(false);
        isTransitioning = false;
        previousWorldPosition = transform.position;
        automaticTransferStatus =
            $"Physical seam crossed: {sourceSurface.name} -> " +
            $"{targetSurface.name}. Movement space and landing updated.";
    }

    private void BeginTransfer(
        Transform targetSurface,
        SurfaceSide targetSide,
        float arrivalX)
    {
        if (targetSurface == null)
        {
            return;
        }

        float arrivalHeight = Mathf.Clamp(
            transform.localPosition.z,
            -paperMover.VerticalLimit,
            paperMover.VerticalLimit
        );

        Vector3 targetLocalPosition = new Vector3(
            arrivalX,
            paperMover.SurfaceDepth,
            arrivalHeight
        );

        StartCoroutine(
            TransferRoutine(targetSurface, targetSide, targetLocalPosition)
        );
    }

    private IEnumerator TransferRoutine(
        Transform targetSurface,
        SurfaceSide targetSide,
        Vector3 targetLocalPosition)
    {
        isTransitioning = true;
        paperMover.SetMovementLocked(true);

        Vector3 startWorldPosition = transform.position;
        Quaternion startWorldRotation = transform.rotation;
        Transform targetFrame = ResolveSurfaceFrame(targetSurface);
        Vector3 targetWorldPosition = targetFrame.TransformPoint(
            targetLocalPosition
        );
        PaperSurfaceArea targetArea =
            targetSurface.GetComponent<PaperSurfaceArea>();
        bool rotateOnEnter =
            targetArea != null && targetArea.RotatePaperOnEnter;
        Quaternion targetWorldRotation = rotateOnEnter
            ? targetFrame.rotation
            : startWorldRotation;

        transform.SetParent(null, true);

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, transitionDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(elapsed / duration);
            float easedTime = Mathf.SmoothStep(0f, 1f, normalizedTime);

            transform.position = Vector3.Lerp(
                startWorldPosition,
                targetWorldPosition,
                easedTime
            );
            transform.rotation = Quaternion.Slerp(
                startWorldRotation,
                targetWorldRotation,
                easedTime
            );

            yield return null;
        }

        paperMover.EnterSurface(targetSurface, targetWorldPosition);
        if (rotateOnEnter)
        {
            transform.localRotation = Quaternion.identity;
        }
        else
        {
            transform.rotation = startWorldRotation;
        }
        currentSurface = targetSide;

        paperMover.SetMovementLocked(false);
        isTransitioning = false;
        automaticTransferStatus =
            $"Completed: PaperPlayer parent is {targetSurface.name}.";
    }

    private static Transform ResolveSurfaceFrame(Transform surfaceTransform)
    {
        PaperDrawableSurface surface = surfaceTransform != null
            ? surfaceTransform.GetComponent<PaperDrawableSurface>()
            : null;
        return surface != null && surface.SurfaceFrame != null
            ? surface.SurfaceFrame
            : surfaceTransform;
    }
}
