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
    [SerializeField] private PaperSurfaceLink[] surfaceLinks;
    [SerializeField] private SurfaceSide currentSurface = SurfaceSide.Left;

    private bool isTransitioning;

    private void Awake()
    {
        if (paperMover == null)
        {
            paperMover = GetComponent<PaperPlaneMover>();
        }

        SynchronizeCurrentSurfaceFromParent();
    }

    private void SynchronizeCurrentSurfaceFromParent()
    {
        if (transform.parent == rightSurface)
        {
            currentSurface = SurfaceSide.Right;
        }
        else if (transform.parent == leftSurface)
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

        if (TryBeginLinkedTransfer())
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

    private bool TryBeginLinkedTransfer()
    {
        if (surfaceLinks == null || Keyboard.current == null)
        {
            return false;
        }

        float input = 0f;
        if (Keyboard.current.aKey.isPressed) input -= 1f;
        if (Keyboard.current.dKey.isPressed) input += 1f;

        if (Mathf.Approximately(input, 0f))
        {
            return false;
        }

        foreach (PaperSurfaceLink link in surfaceLinks)
        {
            if (link == null || !link.TryGetTarget(
                    transform.parent,
                    transform.position,
                    input,
                    out Transform targetSurface,
                    out Vector3 targetLocalPosition))
            {
                continue;
            }

            StartCoroutine(
                TransferRoutine(targetSurface, currentSurface, targetLocalPosition)
            );
            return true;
        }

        return false;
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
        Vector3 targetWorldPosition = targetSurface.TransformPoint(
            targetLocalPosition
        );
        Quaternion targetWorldRotation = targetSurface.rotation;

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

        transform.SetParent(targetSurface, false);
        transform.localPosition = targetLocalPosition;
        transform.localRotation = Quaternion.identity;
        currentSurface = targetSide;

        paperMover.SnapToCurrentSurface();
        paperMover.SetMovementLocked(false);
        isTransitioning = false;
    }
}
