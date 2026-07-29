using UnityEngine;

public class HingedDoor : MonoBehaviour
{
    [SerializeField] private Vector3 closedRotation = Vector3.zero;
    [SerializeField] private Vector3 openRotation = new Vector3(0f, -90f, 0f);
    [SerializeField] private bool isOpen = true;
    [SerializeField] private bool isLocked;
    [SerializeField] private float rotationSpeed = 120f;

    public bool IsLocked => isLocked;

    private void Update()
    {
        Vector3 targetEuler = isOpen ? openRotation : closedRotation;
        Quaternion targetRotation = Quaternion.Euler(targetEuler);

        transform.localRotation = Quaternion.RotateTowards(
            transform.localRotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    public void Toggle()
    {
        if (isLocked)
        {
            return;
        }

        isOpen = !isOpen;
    }

    public void Open()
    {
        if (!isLocked)
        {
            isOpen = true;
        }
    }

    public void Close()
    {
        isOpen = false;
    }

    public void Lock()
    {
        isLocked = true;
    }

    public void Unlock()
    {
        isLocked = false;
    }
}
