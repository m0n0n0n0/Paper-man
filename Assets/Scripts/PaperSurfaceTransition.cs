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
            connection == null ||
            !connection.IsAvailable ||
            Keyboard.current == null)
        {
            return;
        }

        Vector3 localPosition = transform.localPosition;

        if (Mathf.Abs(localPosition.y) > crossingHalfHeight)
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

    private void BeginTransfer(
        Transform targetSurface,
        SurfaceSide targetSide,
        float arrivalX)
    {
        if (targetSurface == null)
        {
            return;
        }

        float arrivalY = Mathf.Clamp(
            transform.localPosition.y,
            -paperMover.VerticalLimit,
            paperMover.VerticalLimit
        );

        Vector3 targetLocalPosition = new Vector3(
            arrivalX,
            arrivalY,
            paperMover.SurfaceDepth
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

        paperMover.SetMovementLocked(false);
        isTransitioning = false;
    }
}
