using UnityEngine;
using UnityEngine.InputSystem;

public class DualWorldControl : MonoBehaviour
{
    [SerializeField] private FirstPersonController3D worldController;
    [SerializeField] private DoorInteractor worldInteractor;
    [SerializeField] private PaperPlaneMover paperController;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private Camera paperCamera;
    [SerializeField] private bool ensureCenterReticle = true;
    [SerializeField] private bool ensurePaperResourceHud = true;
    [SerializeField] private bool controlPaper;

    private void Start()
    {
        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        EnsureCenterReticle();
        EnsurePaperResourceHud();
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

        // 单相机模式：共享相机始终保持激活
        if (worldCamera == paperCamera && worldCamera != null)
        {
            worldCamera.gameObject.SetActive(true);
        }
        else
        {
            if (worldCamera != null)
            {
                worldCamera.gameObject.SetActive(!controlPaper);
            }

            if (paperCamera != null)
            {
                paperCamera.gameObject.SetActive(controlPaper);
            }
        }

        Cursor.lockState = controlPaper
            ? CursorLockMode.None
            : CursorLockMode.Locked;
        Cursor.visible = controlPaper;
    }

    public void SetControlPaper(bool enabled)
    {
        controlPaper = enabled;
        ApplyControlMode();
    }

    public void RefreshControlMode()
    {
        ApplyControlMode();
    }

    private void EnsureCenterReticle()
    {
        if (!ensureCenterReticle || worldCamera == null ||
            worldCamera.GetComponent<CenterScreenReticle>() != null)
        {
            return;
        }

        worldCamera.gameObject.AddComponent<CenterScreenReticle>();
    }

    private void EnsurePaperResourceHud()
    {
        if (!ensurePaperResourceHud || worldCamera == null ||
            worldCamera.GetComponent<PaperResourceHUD>() != null)
        {
            return;
        }

        worldCamera.gameObject.AddComponent<PaperResourceHUD>();
    }
}
