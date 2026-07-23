using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class PaperSurfaceConnection : MonoBehaviour
{
    [SerializeField] private Transform requiredDoorPivot;
    [SerializeField] private Vector3 connectedDoorRotation = Vector3.zero;
    [SerializeField] private float angleTolerance = 1f;
    [SerializeField] private BoxCollider connectionZone;
    [SerializeField] private bool isAvailable;

    public bool IsAvailable => isAvailable;

    private void Reset()
    {
        connectionZone = GetComponent<BoxCollider>();
        connectionZone.isTrigger = true;
    }

    private void Awake()
    {
        if (connectionZone == null)
        {
            connectionZone = GetComponent<BoxCollider>();
        }

        RefreshAvailability();
    }

    private void Update()
    {
        RefreshAvailability();
    }

    private void RefreshAvailability()
    {
        isAvailable = requiredDoorPivot != null &&
            Quaternion.Angle(
                requiredDoorPivot.localRotation,
                Quaternion.Euler(connectedDoorRotation)
            ) <= angleTolerance;

        if (connectionZone != null && connectionZone.enabled != isAvailable)
        {
            connectionZone.enabled = isAvailable;
        }
    }

    private void OnDrawGizmos()
    {
        BoxCollider zone = connectionZone != null
            ? connectionZone
            : GetComponent<BoxCollider>();

        if (zone == null)
        {
            return;
        }

        bool previewAvailable = requiredDoorPivot != null &&
            Quaternion.Angle(
                requiredDoorPivot.localRotation,
                Quaternion.Euler(connectedDoorRotation)
            ) <= angleTolerance;

        Gizmos.color = previewAvailable ? Color.green : Color.red;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(zone.center, zone.size);
    }
}
