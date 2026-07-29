using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class RoomExitTrigger : MonoBehaviour
{
    [SerializeField] private bool roomCompleted;

    public bool RoomCompleted => roomCompleted;

    private void Reset()
    {
        BoxCollider trigger = GetComponent<BoxCollider>();
        trigger.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (roomCompleted)
        {
            return;
        }

        FirstPersonController3D player =
            other.GetComponentInParent<FirstPersonController3D>();

        if (player == null)
        {
            return;
        }

        roomCompleted = true;
        Debug.Log("Prototype room completed: the 3D character crossed the exit.");
    }

    private void OnDrawGizmos()
    {
        BoxCollider trigger = GetComponent<BoxCollider>();

        if (trigger == null)
        {
            return;
        }

        Gizmos.color = roomCompleted ? Color.green : Color.cyan;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(trigger.center, trigger.size);
    }
}
