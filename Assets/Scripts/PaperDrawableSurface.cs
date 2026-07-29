using UnityEngine;

public class PaperDrawableSurface : MonoBehaviour
{
    [SerializeField] private Transform platformRoot;
    [SerializeField] private Vector2 halfExtents = new Vector2(1f, 1.3f);

    public Transform PlatformRoot => platformRoot;
    public Transform SurfaceFrame => platformRoot != null ? platformRoot : transform;
    public Vector2 HalfExtents => halfExtents;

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

        if (platformRoot == null)
        {
            return false;
        }

        Vector3 localPoint = platformRoot.InverseTransformPoint(worldPoint);
        if (Mathf.Abs(localPoint.x) > halfExtents.x ||
            Mathf.Abs(localPoint.z) > halfExtents.y)
        {
            return false;
        }

        surfacePoint = new Vector2(localPoint.x, localPoint.z);
        return true;
    }
}
