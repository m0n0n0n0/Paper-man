using UnityEngine;

public class PaperDrawableSurface : MonoBehaviour
{
    [SerializeField] private Transform platformRoot;
    [SerializeField] private Vector2 halfExtents = new Vector2(1f, 1.3f);

    public Transform PlatformRoot => platformRoot;

    public bool TryConvertWorldPoint(Vector3 worldPoint, out Vector2 surfacePoint)
    {
        surfacePoint = Vector2.zero;

        if (platformRoot == null)
        {
            return false;
        }

        Vector3 localPoint = platformRoot.InverseTransformPoint(worldPoint);

        if (Mathf.Abs(localPoint.x) > halfExtents.x ||
            Mathf.Abs(localPoint.y) > halfExtents.y)
        {
            return false;
        }

        surfacePoint = new Vector2(localPoint.x, localPoint.y);
        return true;
    }
}
