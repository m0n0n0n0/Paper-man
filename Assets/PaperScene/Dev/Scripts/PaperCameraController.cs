using System.Collections;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Tab 切换时的镜头过渡动画 + 纸人模式边缘修正镜头。
/// 切换时只旋转不放大，纸人模式下镜头不跟随，
/// 仅当纸人接近屏幕边缘时才缓慢修正以纸人为中心。
/// </summary>
public class PaperCameraController : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private Transform paperPerson;
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private FirstPersonController3D fpsController;
    [SerializeField] private float transitionDuration = 0.8f;
    [SerializeField, Range(0.1f, 0.45f)] private float edgeThreshold = 0.25f;
    [SerializeField] private float correctionSpeed = 2f;

    private bool wasPaperMode;
    private bool isTransitioning;

    private void Start()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (paperMover == null) paperMover = FindObjectOfType<PaperPlaneMover>();
        if (paperPerson == null && paperMover != null) paperPerson = paperMover.transform;
        if (fpsController == null) fpsController = FindObjectOfType<FirstPersonController3D>();
    }

    private void OnEnable()
    {
        // 重新启用时同步状态，避免误触发镜头过渡
        if (paperMover != null)
            wasPaperMode = paperMover.InputEnabled;
    }

    private void LateUpdate()
    {
        if (paperMover == null) return;

        bool isPaperMode = paperMover.InputEnabled;

        if (isPaperMode != wasPaperMode && !isTransitioning)
        {
            if (isPaperMode)
                StartCoroutine(TransitionToPaper());
            else
                StartCoroutine(TransitionToArtist());
        }

        wasPaperMode = isPaperMode;

        if (isPaperMode && !isTransitioning)
        {
            HandlePaperView();
        }
    }

    /// <summary>
    /// 切换至纸人：只旋转镜头对准纸人，不移动位置（不放大）。
    /// </summary>
    private IEnumerator TransitionToPaper()
    {
        isTransitioning = true;

        if (fpsController != null)
            fpsController.enabled = false;

        Quaternion startRot = targetCamera.transform.rotation;
        Quaternion targetRot = Quaternion.LookRotation(paperPerson.position - targetCamera.transform.position);

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            float easedT = Mathf.SmoothStep(0f, 1f, t);

            targetCamera.transform.rotation = Quaternion.Slerp(startRot, targetRot, easedT);
            yield return null;
        }

        targetCamera.transform.rotation = targetRot;
        isTransitioning = false;
    }

    /// <summary>
    /// 切换回艺术家：同步相机状态后重新启用 FPS 控制器，镜头不跳变。
    /// </summary>
    private IEnumerator TransitionToArtist()
    {
        isTransitioning = true;

        if (fpsController != null)
        {
            SyncCameraState();
            fpsController.enabled = true;
        }

        yield return null;
        isTransitioning = false;
    }

    /// <summary>
    /// 纸人模式：镜头不主动跟随。
    /// 仅当纸人接近屏幕边缘时，缓慢旋转镜头以纸人为中心。
    /// </summary>
    private void HandlePaperView()
    {
        if (paperPerson == null || targetCamera == null) return;

        Vector3 viewportPoint = targetCamera.WorldToViewportPoint(paperPerson.position);
        bool behindCamera = viewportPoint.z <= 0f;
        bool nearEdge = viewportPoint.x < edgeThreshold
                     || viewportPoint.x > 1f - edgeThreshold
                     || viewportPoint.y < edgeThreshold
                     || viewportPoint.y > 1f - edgeThreshold;

        if (behindCamera || nearEdge)
        {
            Quaternion targetRot = Quaternion.LookRotation(paperPerson.position - targetCamera.transform.position);
            targetCamera.transform.rotation = Quaternion.Slerp(
                targetCamera.transform.rotation,
                targetRot,
                Time.deltaTime * correctionSpeed
            );
        }
    }

    /// <summary>
    /// 同步相机状态到 FPS 控制器：先对齐玩家身体 yaw，再对齐相机 pitch。
    /// 避免切换回艺术家时镜头跳变。
    /// </summary>
    private void SyncCameraState()
    {
        if (targetCamera == null || fpsController == null) return;

        // 1. 对齐玩家身体水平旋转：让玩家面向相机当前看向的方向
        Vector3 cameraForward = targetCamera.transform.forward;
        cameraForward.y = 0f;
        if (cameraForward.sqrMagnitude > 0.001f)
        {
            fpsController.transform.rotation = Quaternion.LookRotation(cameraForward);
        }

        // 2. 对齐相机俯仰角
        FieldInfo pitchField = typeof(FirstPersonController3D).GetField(
            "cameraPitch",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        if (pitchField != null)
        {
            float currentPitch = targetCamera.transform.localRotation.eulerAngles.x;
            if (currentPitch > 180f) currentPitch -= 360f;
            pitchField.SetValue(fpsController, currentPitch);
        }
    }
}