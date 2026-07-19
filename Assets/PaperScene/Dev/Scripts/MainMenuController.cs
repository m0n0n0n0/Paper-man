using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主菜单控制器：监控视角背景 + 开始按钮，平滑过渡到第一人称。
/// 不新建 Camera，直接移动 Camera3D 到监控位置再过渡回来。
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private FirstPersonController3D fpsController;
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private Canvas menuCanvas;
    [SerializeField] private Button startButton;
    [SerializeField] private float transitionDuration = 1.5f;
    [SerializeField] private Vector3 surveillancePosition = new Vector3(3.5f, 4.5f, -3.5f);
    [SerializeField] private Vector3 surveillanceEuler = new Vector3(22f, -68f, 0f);

    private Transform originalCameraParent;
    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;

    private void Start()
    {
        if (playerCamera != null)
        {
            originalCameraParent = playerCamera.transform.parent;
            originalLocalPosition = playerCamera.transform.localPosition;
            originalLocalRotation = playerCamera.transform.localRotation;
        }

        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartButtonClicked);
        }

        EnterMenuMode();
    }

    private void EnterMenuMode()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (fpsController != null) fpsController.enabled = false;
        if (paperMover != null) paperMover.enabled = false;

        // 将 Camera3D 脱离柜门，移动到监控位置
        if (playerCamera != null)
        {
            playerCamera.transform.SetParent(null, true);
            playerCamera.transform.position = surveillancePosition;
            playerCamera.transform.rotation = Quaternion.Euler(surveillanceEuler);
        }

        if (menuCanvas != null) menuCanvas.gameObject.SetActive(true);
    }

    public void OnStartButtonClicked()
    {
        if (startButton != null)
            startButton.interactable = false;

        StartCoroutine(TransitionToGameplay());
    }

    private IEnumerator TransitionToGameplay()
    {
        if (menuCanvas != null) menuCanvas.gameObject.SetActive(false);

        if (playerCamera == null || originalCameraParent == null)
            yield break;

        Vector3 targetPos = originalCameraParent.TransformPoint(originalLocalPosition);
        Quaternion targetRot = originalCameraParent.rotation * originalLocalRotation;

        Vector3 startPos = playerCamera.transform.position;
        Quaternion startRot = playerCamera.transform.rotation;

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            float easedT = Mathf.SmoothStep(0f, 1f, t);

            playerCamera.transform.position = Vector3.Lerp(startPos, targetPos, easedT);
            playerCamera.transform.rotation = Quaternion.Slerp(startRot, targetRot, easedT);

            yield return null;
        }

        playerCamera.transform.position = targetPos;
        playerCamera.transform.rotation = targetRot;

        playerCamera.transform.SetParent(originalCameraParent, true);
        playerCamera.transform.localPosition = originalLocalPosition;
        playerCamera.transform.localRotation = originalLocalRotation;

        if (fpsController != null) fpsController.enabled = true;
        if (paperMover != null) paperMover.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}