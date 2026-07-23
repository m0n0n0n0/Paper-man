using UnityEngine;

public class PaperSurfacePortal : MonoBehaviour
{
    [SerializeField] private Transform targetSurface;
    [SerializeField] private KeyCode directionKey = KeyCode.D;
    [SerializeField] private float landingInset = 0.02f;

    public Transform TargetSurface => targetSurface;
    public KeyCode DirectionKey => directionKey;
    public float LandingInset => landingInset;

    public bool IsInsidePortal(Vector3 localPosition)
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col == null) return false;

        Vector3 localToPortal = localPosition - transform.localPosition;
        Vector3 halfSize = col.size * 0.5f;
        return Mathf.Abs(localToPortal.x) <= halfSize.x &&
               Mathf.Abs(localToPortal.y) <= halfSize.y &&
               Mathf.Abs(localToPortal.z) <= halfSize.z;
    }

    private void OnDrawGizmos()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col == null) return;

        Gizmos.color = new Color(0, 1, 0, 0.3f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(col.center, col.size);

        if (targetSurface != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, targetSurface.position);
        }
    }
}