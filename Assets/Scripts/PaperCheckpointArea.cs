using UnityEngine;

public sealed class PaperCheckpointArea : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Vector3 halfExtents =
        new Vector3(0.08f, 0.03f, 0.08f);
    [SerializeField] private bool activateOnce = true;

    private PaperPlaneMover paperMover;
    private bool activated;

    private void Awake()
    {
        paperMover = FindFirstObjectByType<PaperPlaneMover>();
    }

    private void Update()
    {
        if ((activateOnce && activated) || paperMover == null ||
            paperMover.MovementSpace == null)
        {
            return;
        }

        Vector3 localPoint = transform.InverseTransformPoint(
            paperMover.transform.position
        );
        if (Mathf.Abs(localPoint.x) > halfExtents.x ||
            Mathf.Abs(localPoint.y) > halfExtents.y ||
            Mathf.Abs(localPoint.z) > halfExtents.z)
        {
            return;
        }

        Vector3 checkpointWorldPosition = spawnPoint != null
            ? spawnPoint.position
            : transform.position;
        Vector3 checkpointLocalPosition =
            paperMover.MovementSpace.InverseTransformPoint(
                checkpointWorldPosition
            );
        paperMover.SetCheckpoint(checkpointLocalPosition);
        activated = true;
    }

    private void OnValidate()
    {
        halfExtents = new Vector3(
            Mathf.Max(0.001f, Mathf.Abs(halfExtents.x)),
            Mathf.Max(0.001f, Mathf.Abs(halfExtents.y)),
            Mathf.Max(0.001f, Mathf.Abs(halfExtents.z))
        );
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, halfExtents * 2f);
        Gizmos.matrix = previousMatrix;
    }
}
