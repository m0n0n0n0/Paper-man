using UnityEngine;
using UnityEngine.InputSystem;

public class DualWorldControl : MonoBehaviour
{
    [SerializeField] private FirstPersonController3D worldController;
    [SerializeField] private DoorInteractor worldInteractor;
    [SerializeField] private PaperPlaneMover paperController;
    [SerializeField] private bool controlPaper;

    private void Start()
    {
        ApplyControlMode();
    }

    private void Update()
    {
        if (Keyboard.current == null ||
            !Keyboard.current.tabKey.wasPressedThisFrame)
        {
            return;
        }

        controlPaper = !controlPaper;
        ApplyControlMode();
    }

    private void ApplyControlMode()
    {
        if (worldController != null)
        {
            worldController.enabled = !controlPaper;
        }

        if (worldInteractor != null)
        {
            worldInteractor.enabled = !controlPaper;
        }

        if (paperController != null)
        {
            paperController.SetInputEnabled(controlPaper);
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
