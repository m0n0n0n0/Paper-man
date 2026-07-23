using UnityEngine;

public class PaperGoalUnlockDoor : MonoBehaviour
{
    [SerializeField] private Transform paperPlayer;
    [SerializeField] private HingedDoor doorToUnlock;
    [SerializeField] private float activationDistance = 0.18f;
    [SerializeField] private bool activated;

    private void Update()
    {
        if (activated || paperPlayer == null || doorToUnlock == null)
        {
            return;
        }

        if (Vector3.Distance(transform.position, paperPlayer.position) >
            activationDistance)
        {
            return;
        }

        activated = true;
        doorToUnlock.Unlock();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = activated ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, activationDistance);
    }
}
