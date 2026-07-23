using UnityEngine;
using UnityEngine.InputSystem;

public class DoorInteractor : MonoBehaviour
{
    [SerializeField] private Camera interactionCamera;
    [SerializeField] private float interactionDistance = 2.5f;
    [SerializeField] private LayerMask interactionMask = ~0;
    [SerializeField] private InteractionFeedback feedback;

    private void Awake()
    {
        if (interactionCamera == null)
        {
            interactionCamera = Camera.main;
        }
    }

    private void Update()
    {
        if (Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame ||
            interactionCamera == null)
        {
            return;
        }

        Ray ray = interactionCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                interactionDistance,
                interactionMask,
                QueryTriggerInteraction.Ignore))
        {
            return;
        }

        HingedDoor door = hit.collider.GetComponentInParent<HingedDoor>();

        if (door == null)
        {
            return;
        }

        if (door.IsLocked)
        {
            if (feedback != null)
            {
                feedback.Show("Door is locked");
            }

            return;
        }

        door.Toggle();
    }
}
