using UnityEngine;

public class PaperSurfaceTransitionZone : MonoBehaviour
{
    [SerializeField] private Vector2 zoneSize = new Vector2(0.08f, 0.08f);
    [SerializeField] private PaperSurfaceTransitionZone pairedZone;

    public PaperSurfaceTransitionZone PairedZone => pairedZone;
    public Transform Surface
    {
        get
        {
            PaperDrawableSurface surface =
                GetComponentInParent<PaperDrawableSurface>();
            return surface != null ? surface.transform : transform.parent;
        }
    }

    public bool Contains(Vector3 worldPosition)
    {
        Transform frame = GetSurfaceFrame();
        if (frame == null)
        {
            return false;
        }

        Vector3 localPosition = frame.InverseTransformPoint(worldPosition);
        Vector3 localCenter = frame.InverseTransformPoint(transform.position);
        Vector2 halfSize = zoneSize * 0.5f;

        return Mathf.Abs(localPosition.x - localCenter.x) <= halfSize.x &&
               Mathf.Abs(localPosition.z - localCenter.z) <= halfSize.y;
    }

    public bool IntersectsMovement(
        Vector3 previousWorldPosition,
        Vector3 currentWorldPosition)
    {
        Transform frame = GetSurfaceFrame();
        if (frame == null)
        {
            return false;
        }

        Vector3 previousLocal = frame.InverseTransformPoint(
            previousWorldPosition
        );
        Vector3 currentLocal = frame.InverseTransformPoint(
            currentWorldPosition
        );
        Vector3 localCenter = frame.InverseTransformPoint(transform.position);
        Vector2 halfSize = zoneSize * 0.5f;
        Vector2 start = new Vector2(previousLocal.x, previousLocal.z);
        Vector2 delta = new Vector2(
            currentLocal.x - previousLocal.x,
            currentLocal.z - previousLocal.z
        );
        float minimumTime = 0f;
        float maximumTime = 1f;

        return ClipAxis(
                   start.x,
                   delta.x,
                   localCenter.x - halfSize.x,
                   localCenter.x + halfSize.x,
                   ref minimumTime,
                   ref maximumTime) &&
               ClipAxis(
                   start.y,
                   delta.y,
                   localCenter.z - halfSize.y,
                   localCenter.z + halfSize.y,
                   ref minimumTime,
                   ref maximumTime);
    }

    public bool TryGetPairedLandingPoint(
        Vector3 sourceWorldPosition,
        out Vector3 targetWorldPosition)
    {
        targetWorldPosition = Vector3.zero;
        Transform sourceFrame = GetSurfaceFrame();
        Transform targetFrame = pairedZone != null
            ? pairedZone.GetSurfaceFrame()
            : null;
        if (sourceFrame == null || targetFrame == null)
        {
            return false;
        }

        Vector3 sourceLocal = sourceFrame.InverseTransformPoint(
            sourceWorldPosition
        );
        Vector3 sourceCenter = sourceFrame.InverseTransformPoint(
            transform.position
        );
        Vector3 targetCenter = targetFrame.InverseTransformPoint(
            pairedZone.transform.position
        );
        Vector2 sourceHalfSize = zoneSize * 0.5f;
        Vector2 targetHalfSize = pairedZone.zoneSize * 0.5f;
        float normalizedX = Mathf.Clamp(
            (sourceLocal.x - sourceCenter.x) /
            Mathf.Max(sourceHalfSize.x, 0.0001f),
            -1f,
            1f
        );
        float normalizedZ = Mathf.Clamp(
            (sourceLocal.z - sourceCenter.z) /
            Mathf.Max(sourceHalfSize.y, 0.0001f),
            -1f,
            1f
        );

        Vector3 targetLocal = targetCenter;
        targetLocal.x += normalizedX * targetHalfSize.x;
        targetLocal.z += normalizedZ * targetHalfSize.y;
        targetWorldPosition = targetFrame.TransformPoint(targetLocal);
        return true;
    }

    private Transform GetSurfaceFrame()
    {
        Transform surfaceTransform = Surface;
        PaperDrawableSurface surface = surfaceTransform != null
            ? surfaceTransform.GetComponent<PaperDrawableSurface>()
            : null;
        return surface != null && surface.SurfaceFrame != null
            ? surface.SurfaceFrame
            : transform.parent;
    }

    private static bool ClipAxis(
        float start,
        float delta,
        float minimum,
        float maximum,
        ref float minimumTime,
        ref float maximumTime)
    {
        if (Mathf.Abs(delta) < 0.000001f)
        {
            return start >= minimum && start <= maximum;
        }

        float firstTime = (minimum - start) / delta;
        float secondTime = (maximum - start) / delta;
        if (firstTime > secondTime)
        {
            (firstTime, secondTime) = (secondTime, firstTime);
        }

        minimumTime = Mathf.Max(minimumTime, firstTime);
        maximumTime = Mathf.Min(maximumTime, secondTime);
        return minimumTime <= maximumTime;
    }

    private void OnDrawGizmos()
    {
        Transform frame = GetSurfaceFrame();
        if (frame == null)
        {
            return;
        }

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;

        Gizmos.matrix = frame.localToWorldMatrix;
        Gizmos.color = name.StartsWith("SurfaceEntry_")
            ? new Color(0.2f, 0.8f, 1f, 0.9f)
            : new Color(1f, 0.65f, 0.2f, 0.9f);
        Gizmos.DrawWireCube(
            frame.InverseTransformPoint(transform.position),
            new Vector3(zoneSize.x, 0.002f, zoneSize.y)
        );

        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
}
