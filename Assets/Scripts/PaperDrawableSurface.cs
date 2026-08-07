using UnityEngine;
using System.Collections.Generic;

public class PaperDrawableSurface : MonoBehaviour
{
    [SerializeField] private Transform platformRoot;
    [SerializeField, Tooltip("Optional flat visual collider used as the real paper hit surface.")]
    private Collider surfaceCollider;
    [SerializeField] private Vector2 halfExtents = new Vector2(1f, 1.3f);
    [SerializeField, Tooltip("Coplanar visual papers that share continuous movement and drawing.")]
    private PaperDrawableSurface[] continuousSurfaces;

    public Transform PlatformRoot => platformRoot;
    public Transform SurfaceFrame => platformRoot != null ? platformRoot : transform;
    public Collider SurfaceCollider => surfaceCollider;
    public bool UsesPhysicalSurface => surfaceCollider != null && surfaceCollider.enabled;
    public Vector2 HalfExtents => halfExtents;

    public void CollectContinuousSurfaces(
        List<PaperDrawableSurface> result)
    {
        if (result == null)
        {
            return;
        }

        AddUnique(result, this);
        if (continuousSurfaces == null)
        {
            return;
        }

        foreach (PaperDrawableSurface surface in continuousSurfaces)
        {
            AddUnique(result, surface);
        }
    }

    public bool ContainsWorldProjection(Vector3 worldPoint)
    {
        Transform frame = SurfaceFrame;
        if (frame == null)
        {
            return false;
        }

        Vector3 localPoint = frame.InverseTransformPoint(worldPoint);
        return Mathf.Abs(localPoint.x) <= halfExtents.x &&
               Mathf.Abs(localPoint.z) <= halfExtents.y;
    }

    public Vector3 ClampWorldPointToContinuousGroup(Vector3 worldPoint)
    {
        Transform frame = SurfaceFrame;
        if (frame == null)
        {
            return worldPoint;
        }

        List<PaperDrawableSurface> surfaces =
            new List<PaperDrawableSurface>();
        CollectContinuousSurfaces(surfaces);
        Vector3 localPoint = frame.InverseTransformPoint(worldPoint);
        float minimumX = float.PositiveInfinity;
        float maximumX = float.NegativeInfinity;
        float minimumZ = float.PositiveInfinity;
        float maximumZ = float.NegativeInfinity;

        foreach (PaperDrawableSurface surface in surfaces)
        {
            if (surface == null || surface.SurfaceFrame == null)
            {
                continue;
            }

            Vector2 extents = surface.HalfExtents;
            AccumulateCorner(surface, frame, -extents.x, -extents.y,
                ref minimumX, ref maximumX, ref minimumZ, ref maximumZ);
            AccumulateCorner(surface, frame, -extents.x, extents.y,
                ref minimumX, ref maximumX, ref minimumZ, ref maximumZ);
            AccumulateCorner(surface, frame, extents.x, -extents.y,
                ref minimumX, ref maximumX, ref minimumZ, ref maximumZ);
            AccumulateCorner(surface, frame, extents.x, extents.y,
                ref minimumX, ref maximumX, ref minimumZ, ref maximumZ);
        }

        if (float.IsInfinity(minimumX) || float.IsInfinity(minimumZ))
        {
            return ClampWorldPoint(worldPoint);
        }

        localPoint.x = Mathf.Clamp(localPoint.x, minimumX, maximumX);
        localPoint.z = Mathf.Clamp(localPoint.z, minimumZ, maximumZ);
        return frame.TransformPoint(localPoint);
    }

    public bool TryRaycastContinuousSurface(
        Ray ray,
        float maxDistance,
        out Vector3 worldPoint,
        out PaperDrawableSurface hitSurface)
    {
        worldPoint = Vector3.zero;
        hitSurface = null;
        float closestDistance = float.PositiveInfinity;
        List<PaperDrawableSurface> surfaces =
            new List<PaperDrawableSurface>();
        CollectContinuousSurfaces(surfaces);

        foreach (PaperDrawableSurface surface in surfaces)
        {
            if (surface == null ||
                !surface.TryRaycastSurface(
                    ray, maxDistance, out Vector3 candidatePoint))
            {
                continue;
            }

            float candidateDistance = Vector3.Distance(
                ray.origin,
                candidatePoint
            );
            if (candidateDistance >= closestDistance)
            {
                continue;
            }

            closestDistance = candidateDistance;
            worldPoint = candidatePoint;
            hitSurface = surface;
        }

        return hitSurface != null;
    }

    public static PaperDrawableSurface ResolveFromObject(
        GameObject selectedObject)
    {
        if (selectedObject == null)
        {
            return null;
        }

        PaperDrawableSurface direct =
            selectedObject.GetComponent<PaperDrawableSurface>();
        if (direct != null)
        {
            return direct;
        }

        PaperDrawableSurface parent =
            selectedObject.GetComponentInParent<PaperDrawableSurface>();
        if (parent != null)
        {
            return parent;
        }

        Collider[] selectedColliders =
            selectedObject.GetComponentsInChildren<Collider>(true);
        if (selectedColliders.Length == 0)
        {
            return null;
        }

        PaperDrawableSurface resolved = null;
        PaperDrawableSurface[] surfaces =
            FindObjectsByType<PaperDrawableSurface>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
        foreach (PaperDrawableSurface surface in surfaces)
        {
            if (surface == null || surface.surfaceCollider == null ||
                !ContainsCollider(
                    selectedColliders,
                    surface.surfaceCollider))
            {
                continue;
            }

            if (resolved != null && resolved != surface)
            {
                return null;
            }

            resolved = surface;
        }

        return resolved;
    }

    private static bool ContainsCollider(
        Collider[] colliders,
        Collider target)
    {
        foreach (Collider collider in colliders)
        {
            if (collider == target)
            {
                return true;
            }
        }

        return false;
    }

    private static void AddUnique(
        List<PaperDrawableSurface> surfaces,
        PaperDrawableSurface surface)
    {
        if (surface != null && !surfaces.Contains(surface))
        {
            surfaces.Add(surface);
        }
    }

    private static void AccumulateCorner(
        PaperDrawableSurface surface,
        Transform targetFrame,
        float x,
        float z,
        ref float minimumX,
        ref float maximumX,
        ref float minimumZ,
        ref float maximumZ)
    {
        Vector3 worldCorner = surface.SurfaceFrame.TransformPoint(
            new Vector3(x, 0f, z)
        );
        Vector3 targetPoint = targetFrame.InverseTransformPoint(worldCorner);
        minimumX = Mathf.Min(minimumX, targetPoint.x);
        maximumX = Mathf.Max(maximumX, targetPoint.x);
        minimumZ = Mathf.Min(minimumZ, targetPoint.z);
        maximumZ = Mathf.Max(maximumZ, targetPoint.z);
    }

    public Vector3 ClampWorldPoint(Vector3 worldPoint)
    {
        Transform frame = SurfaceFrame;
        Vector3 localPoint = frame.InverseTransformPoint(worldPoint);
        localPoint.x = Mathf.Clamp(localPoint.x, -halfExtents.x, halfExtents.x);
        localPoint.z = Mathf.Clamp(localPoint.z, -halfExtents.y, halfExtents.y);
        return frame.TransformPoint(localPoint);
    }

    public bool TryRaycastSurface(
        Ray ray,
        float maxDistance,
        out Vector3 worldPoint)
    {
        worldPoint = Vector3.zero;

        if (UsesPhysicalSurface)
        {
            if (!surfaceCollider.Raycast(ray, out RaycastHit hit, maxDistance))
            {
                return false;
            }

            worldPoint = hit.point;
            return TryConvertWorldPoint(worldPoint, out _);
        }

        Transform frame = SurfaceFrame;
        Plane plane = new Plane(frame.up, frame.position);
        if (!plane.Raycast(ray, out float distance) ||
            distance < 0f || distance > maxDistance)
        {
            return false;
        }

        worldPoint = ray.GetPoint(distance);
        return TryConvertWorldPoint(worldPoint, out _);
    }

    public bool TryConvertWorldPoint(Vector3 worldPoint, out Vector2 surfacePoint)
    {
        surfacePoint = Vector2.zero;

        Transform frame = SurfaceFrame;
        if (frame == null)
        {
            return false;
        }

        Vector3 localPoint = frame.InverseTransformPoint(worldPoint);
        if (Mathf.Abs(localPoint.x) > halfExtents.x ||
            Mathf.Abs(localPoint.z) > halfExtents.y)
        {
            return false;
        }

        surfacePoint = new Vector2(localPoint.x, localPoint.z);
        return true;
    }
}
