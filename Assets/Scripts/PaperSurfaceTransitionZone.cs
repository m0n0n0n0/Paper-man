using UnityEngine;

public class PaperSurfaceTransitionZone : MonoBehaviour
{
    [SerializeField] private Vector2 zoneSize = new Vector2(0.08f, 0.08f);
    [SerializeField] private PaperSurfaceTransitionZone pairedZone;

    public PaperSurfaceTransitionZone PairedZone => pairedZone;
    public Transform Surface => transform.parent;

    public bool Contains(Vector3 worldPosition)
    {
        Transform surface = transform.parent;
        if (surface == null)
        {
            return false;
        }

        Vector3 localPosition = surface.InverseTransformPoint(worldPosition);
        Vector3 localCenter = surface.InverseTransformPoint(transform.position);
        Vector2 halfSize = zoneSize * 0.5f;

        return Mathf.Abs(localPosition.x - localCenter.x) <= halfSize.x &&
               Mathf.Abs(localPosition.z - localCenter.z) <= halfSize.y;
    }

    private void OnDrawGizmos()
    {
        Transform surface = transform.parent;
        if (surface == null)
        {
            return;
        }

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;

        Gizmos.matrix = surface.localToWorldMatrix;
        Gizmos.color = name.StartsWith("SurfaceEntry_")
            ? new Color(0.2f, 0.8f, 1f, 0.9f)
            : new Color(1f, 0.65f, 0.2f, 0.9f);
        Gizmos.DrawWireCube(
            surface.InverseTransformPoint(transform.position),
            new Vector3(zoneSize.x, 0.002f, zoneSize.y)
        );

        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
}
