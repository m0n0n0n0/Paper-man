using UnityEngine;

public class PaperSurfaceLink : MonoBehaviour
{
    [SerializeField] private Transform firstSurface;
    [SerializeField] private Transform secondSurface;
    [SerializeField] private Transform firstAnchor;
    [SerializeField] private Transform secondAnchor;
    [SerializeField] private float activationDistance = 0.04f;

    public bool TryGetTarget(
        Transform currentSurface,
        Vector3 paperWorldPosition,
        float horizontalInput,
        out Transform targetSurface,
        out Vector3 targetLocalPosition
    )
    {
        targetSurface = null;
        targetLocalPosition = Vector3.zero;

        if (horizontalInput > 0f && currentSurface == firstSurface &&
            IsAtAnchor(firstAnchor, paperWorldPosition))
        {
            return TryGetAnchorPosition(secondSurface, secondAnchor,
                out targetSurface, out targetLocalPosition);
        }

        if (horizontalInput < 0f && currentSurface == secondSurface &&
            IsAtAnchor(secondAnchor, paperWorldPosition))
        {
            return TryGetAnchorPosition(firstSurface, firstAnchor,
                out targetSurface, out targetLocalPosition);
        }

        return false;
    }

    private bool IsAtAnchor(Transform anchor, Vector3 paperWorldPosition)
    {
        return anchor != null && Vector3.Distance(
            anchor.position,
            paperWorldPosition
        ) <= activationDistance;
    }

    private static bool TryGetAnchorPosition(
        Transform surface,
        Transform anchor,
        out Transform targetSurface,
        out Vector3 targetLocalPosition
    )
    {
        targetSurface = surface;
        targetLocalPosition = Vector3.zero;

        if (surface == null || anchor == null)
        {
            return false;
        }

        targetLocalPosition = surface.InverseTransformPoint(anchor.position);
        return true;
    }
}
