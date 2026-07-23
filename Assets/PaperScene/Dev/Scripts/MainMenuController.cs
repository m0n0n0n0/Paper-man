using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 管理 StartScreen / Menu / Game / Pause / Settings 五种状态。
/// StartScreen: 游戏启动时的开始界面，按任意键进入主菜单
/// Menu: 监控视角 + 标题 + Start + Settings
/// Game: 正常游玩
/// Pause: ESC 呼出，暂停菜单（无标题，Settings + Return to Main Menu）
/// Settings: Settings 按钮进入，有标题"Settings"，ESC 返回游戏
/// </summary>
public class MainMenuController : MonoBehaviour
{
    private enum State { StartScreen, Menu, Game, Pause, Settings }

    [Header("Camera")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float transitionDuration = 1.5f;
    [SerializeField] private Vector3 surveillancePosition = new Vector3(2.0f, 2.73f, 5.5f);
    [SerializeField] private Vector3 surveillanceEuler = new Vector3(20f, 210f, 0f);
    [SerializeField] private float initialLookDownAngle = 45f;
    [SerializeField] private float pitchTransitionDuration = 1f;

    [Header("Gameplay")]
    [SerializeField] private FirstPersonController3D fpsController;
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private PaperCameraController paperCameraController;
    [SerializeField] private DualWorldControl dualWorldControl;

    [Header("UI - Main Menu")]
    [SerializeField] private Canvas menuCanvas;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private Button startButton;
    [SerializeField] private Button settingsButton;

    [Header("UI - Pause Menu")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button pauseSettingsButton;
    [SerializeField] private Button returnToMenuButton;

    [Header("UI - Start Screen")]
    [SerializeField] private GameObject startScreenPanel;
    [SerializeField] private Image startScreenImage;
    [SerializeField] private Sprite[] startScreenSprites;

    [Header("UI - Settings Menu")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Text volumeValueText;

    private State currentState = State.Menu;
    private State previousState = State.Menu;

    private Transform originalCameraParent;
    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;

    private Vector3 savedCameraPosition;
    private Quaternion savedCameraRotation;
    private bool hasSavedCameraState;

    private Coroutine startScreenRotation;
    private Sprite[] loadedStartSprites;

    private void Start()
    {
        Debug.Log("MainMenuController.Start() running");

        // 初始化音量
        float savedVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        AudioListener.volume = savedVolume;

        // 设置音量滑块
        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0;
            volumeSlider.maxValue = 10;
            volumeSlider.wholeNumbers = true;
            volumeSlider.value = Mathf.RoundToInt(savedVolume * 10);
            volumeSlider.onValueChanged.AddListener(OnVolumeSliderChanged);

            // 更新初始显示
            if (volumeValueText != null)
                volumeValueText.text = volumeSlider.value.ToString();
        }

        // 必须在 EnterMenuMode() 之前调用，因为 EnterMenuMode 会 detach 相机
        EnsureCameraRefs();

        Debug.Log($"MMC: playerCamera={playerCamera?.name}, originalCameraParent={originalCameraParent?.name}");

        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartButtonClicked);
            Debug.Log("MMC: startButton listener added");
        }
        else
        {
            Debug.LogError("MMC: startButton is NULL!");
        }

        if (settingsButton != null)
            settingsButton.onClick.AddListener(OnSettingsButtonClicked);

        if (pauseSettingsButton != null)
            pauseSettingsButton.onClick.AddListener(OnSettingsButtonClicked);

        if (returnToMenuButton != null)
            returnToMenuButton.onClick.AddListener(ReturnToMainMenu);

        EnterMenuMode();
    }

    private void EnsureCameraRefs()
    {
        if (originalCameraParent != null) return;
        
        if (playerCamera == null) playerCamera = Camera.main;
        if (playerCamera == null) return;

        var player3d = GameObject.Find("Player3d");
        if (player3d != null)
        {
            originalCameraParent = player3d.transform;
            Debug.Log($"MMC: Found Player3d directly={originalCameraParent.name}");
        }
        else if (playerCamera.transform.parent != null)
        {
            originalCameraParent = playerCamera.transform.parent;
            Debug.Log($"MMC: Using camera parent={originalCameraParent.name}");
        }

        if (originalCameraParent != null)
        {
            originalLocalPosition = new Vector3(0, 1.65f, 0);
            originalLocalRotation = Quaternion.identity;
            Debug.Log($"MMC: originalLocalPosition={originalLocalPosition}");
        }
        else
        {
            Debug.LogError("MMC: Could not find originalCameraParent!");
        }
    }

    private void Update()
    {
        // 在 Menu 状态下每 60 帧打印一次相机位置，用于确认相机是否被覆盖
        if (currentState == State.Menu && Time.frameCount % 60 == 0 && playerCamera != null)
        {
            Debug.Log($"MMC Frame {Time.frameCount}: camera at {playerCamera.transform.position}");
        }

        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        switch (currentState)
        {
            case State.Game:
                OpenPause();
                break;
            case State.Pause:
                ClosePause();
                break;
            case State.Settings:
                CloseSettings();
                break;
        }
    }

    // ==================== Start Screen ====================

    private void EnterStartScreen()
    {
        Debug.Log("MMC: EnterStartScreen()");
        currentState = State.StartScreen;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        DisableGameplay();

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (playerCamera != null)
        {
            playerCamera.transform.SetParent(null, true);
            playerCamera.transform.position = surveillancePosition;
            playerCamera.transform.rotation = Quaternion.Euler(surveillanceEuler);
        }

        // 设置开始界面图片：完整显示
        if (startScreenImage != null)
        {
            startScreenImage.preserveAspect = true;
        }

        // 收集可用 Sprite
        var sprites = new System.Collections.Generic.List<Sprite>();
        if (startScreenSprites != null && startScreenSprites.Length > 0)
        {
            sprites.AddRange(startScreenSprites);
        }
        else
        {
            LoadStartScreenSpritesFallback();
            sprites.AddRange(loadedStartSprites ?? new Sprite[0]);
        }

        if (sprites.Count > 0)
        {
            loadedStartSprites = sprites.ToArray();
            // 初始随机选一张
            PickRandomStartSprite();
            // 启动每 5 秒轮换协程
            if (startScreenRotation != null) StopCoroutine(startScreenRotation);
            startScreenRotation = StartCoroutine(RotateStartScreenCoroutine());
        }

        if (menuCanvas != null) menuCanvas.gameObject.SetActive(true);
        if (startScreenPanel != null) startScreenPanel.SetActive(true);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void PickRandomStartSprite()
    {
        if (loadedStartSprites == null || loadedStartSprites.Length == 0) return;
        if (startScreenImage == null) return;

        int randomIndex = Random.Range(0, loadedStartSprites.Length);
        startScreenImage.sprite = loadedStartSprites[randomIndex];
        Debug.Log("MMC: Start screen sprite index=" + randomIndex);
    }

    private IEnumerator RotateStartScreenCoroutine()
    {
        while (currentState == State.StartScreen)
        {
            yield return new WaitForSeconds(5f);
            if (currentState == State.StartScreen)
            {
                PickRandomStartSprite();
            }
        }
    }

    private void LoadStartScreenSpritesFallback()
    {
#if UNITY_EDITOR
        var paths = new string[] {
            "Assets/PaperScene/Dev/textures/Start Menu1.jpg",
            "Assets/PaperScene/Dev/textures/Start Menu2.jpg",
            "Assets/PaperScene/Dev/textures/Start Menu3.jpg"
        };

        var sprites = new System.Collections.Generic.List<Sprite>();
        foreach (var path in paths)
        {
            var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null)
            {
                var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                sprites.Add(sprite);
            }
        }

        if (sprites.Count > 0)
        {
            loadedStartSprites = sprites.ToArray();
            Debug.Log("MMC: Fallback loaded " + loadedStartSprites.Length + " start screen sprites");
        }
#endif
    }

    // ==================== Volume ====================

    private void OnVolumeSliderChanged(float value)
    {
        int intValue = Mathf.RoundToInt(value);
        AudioListener.volume = intValue / 10f;
        PlayerPrefs.SetFloat("MasterVolume", AudioListener.volume);
        PlayerPrefs.Save();

        if (volumeValueText != null)
            volumeValueText.text = intValue.ToString();
    }

    // ==================== Menu ====================

    private void EnterMenuMode()
    {
        Debug.Log("MMC: EnterMenuMode()");
        currentState = State.Menu;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        DisableGameplay();

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
            Debug.Log($"MMC: playerCamera was null, now set to {playerCamera?.name}");
        }
        
        if (playerCamera != null)
        {
            Debug.Log($"MMC: Moving camera from {playerCamera.transform.position} to {surveillancePosition}");
            playerCamera.transform.SetParent(null, true);
            playerCamera.transform.position = surveillancePosition;
            playerCamera.transform.rotation = Quaternion.Euler(surveillanceEuler);
            Debug.Log($"MMC: Camera moved to {playerCamera.transform.position}, rot={playerCamera.transform.rotation.eulerAngles}");
        }
        else
        {
            Debug.LogError("MMC: playerCamera is still null!");
        }

        if (menuCanvas != null) menuCanvas.gameObject.SetActive(true);
        if (startScreenPanel != null) startScreenPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private IEnumerator TransitionToMenu()
    {
        Debug.Log("TransitionToMenu started");
        currentState = State.Menu;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (startScreenPanel != null) startScreenPanel.SetActive(false);
        if (startButton != null) startButton.interactable = true;

        // 保存当前相机视角，返回游戏时恢复
        if (playerCamera != null)
        {
            savedCameraPosition = playerCamera.transform.position;
            savedCameraRotation = playerCamera.transform.rotation;
            hasSavedCameraState = true;
        }

        DisableGameplay();

        if (playerCamera == null) playerCamera = Camera.main;
        if (playerCamera == null) yield break;

        Vector3 startPos = playerCamera.transform.position;
        Quaternion startRot = playerCamera.transform.rotation;

        playerCamera.transform.SetParent(null, true);

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            float easedT = Mathf.SmoothStep(0f, 1f, t);

            playerCamera.transform.position = Vector3.Lerp(startPos, surveillancePosition, easedT);
            playerCamera.transform.rotation = Quaternion.Slerp(startRot, Quaternion.Euler(surveillanceEuler), easedT);

            yield return null;
        }

        playerCamera.transform.position = surveillancePosition;
        playerCamera.transform.rotation = Quaternion.Euler(surveillanceEuler);

        if (menuCanvas != null) menuCanvas.gameObject.SetActive(true);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void OnStartButtonClicked()
    {
        Debug.Log("MainMenuController.OnStartButtonClicked()");

        if (startButton != null)
            startButton.interactable = false;

        StartCoroutine(TransitionToGameplay());
    }

    private IEnumerator TransitionToGameplay()
    {
        Debug.Log("TransitionToGameplay started");
        currentState = State.Game;

        if (menuCanvas != null) menuCanvas.gameObject.SetActive(false);

        EnsureCameraRefs();

        if (playerCamera == null || originalCameraParent == null)
        {
            Debug.LogError($"Transition failed: playerCamera={playerCamera?.name}, originalCameraParent={originalCameraParent?.name}");
            yield break;
        }

        Debug.Log($"Transition: moving from {playerCamera.transform.position} to game");

        Vector3 targetPos;
        Quaternion targetRot;
        bool doPitchTransition = !hasSavedCameraState; // 仅首次进入游戏时做俯视→平视过渡

        if (hasSavedCameraState)
        {
            targetPos = savedCameraPosition;
            targetRot = savedCameraRotation;
            hasSavedCameraState = false;
        }
        else
        {
            targetPos = originalCameraParent.TransformPoint(originalLocalPosition);
            // 第一段过渡目标：玩家位置 + 俯视45度
            targetRot = originalCameraParent.rotation * Quaternion.Euler(initialLookDownAngle, 0f, 0f);
        }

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

        if (doPitchTransition)
        {
            // 第二段过渡：从俯视45度平滑过渡到平视
            float pitchElapsed = 0f;
            Quaternion fromPitch = Quaternion.Euler(initialLookDownAngle, 0f, 0f);
            Quaternion toPitch = Quaternion.identity;
            while (pitchElapsed < pitchTransitionDuration)
            {
                pitchElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(pitchElapsed / pitchTransitionDuration);
                float easedT = Mathf.SmoothStep(0f, 1f, t);
                playerCamera.transform.localRotation = Quaternion.Slerp(fromPitch, toPitch, easedT);
                yield return null;
            }
            playerCamera.transform.localRotation = Quaternion.identity;
        }

        // 同步 cameraPitch，避免下一帧 FirstPersonController3D 重置俯仰角
        SyncCameraPitch();

        EnableGameplay();
    }

    // ==================== Pause ====================

    private void OpenPause()
    {
        currentState = State.Pause;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        DisableGameplay();

        if (menuCanvas != null) menuCanvas.gameObject.SetActive(true);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    private void ClosePause()
    {
        currentState = State.Game;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (menuCanvas != null) menuCanvas.gameObject.SetActive(false);

        EnableGameplay();
    }

    // ==================== Settings ====================

    public void OnSettingsButtonClicked()
    {
        previousState = currentState;

        if (currentState == State.Pause && pausePanel != null)
            pausePanel.SetActive(false);
        if (currentState == State.Menu && mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        if (menuCanvas != null) menuCanvas.gameObject.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(true);
        currentState = State.Settings;
    }

    private void CloseSettings()
    {
        currentState = previousState;

        if (settingsPanel != null) settingsPanel.SetActive(false);

        if (currentState == State.Game)
        {
            if (menuCanvas != null) menuCanvas.gameObject.SetActive(false);
            EnableGameplay();
        }
        else if (currentState == State.Menu)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        }
        else if (currentState == State.Pause)
        {
            if (pausePanel != null) pausePanel.SetActive(true);
        }
    }

    // ==================== Return to Main Menu ====================

    public void ReturnToMainMenu()
    {
        StopAllCoroutines();
        StartCoroutine(TransitionToMenu());
    }

    // ==================== Helpers ====================

    private void DisableGameplay()
    {
        if (fpsController != null) fpsController.enabled = false;
        if (paperMover != null) paperMover.SetInputEnabled(false);
        if (paperCameraController != null) paperCameraController.enabled = false;
        if (dualWorldControl != null) dualWorldControl.enabled = false;
    }

    private void EnableGameplay()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (dualWorldControl != null) dualWorldControl.enabled = true;
        if (paperCameraController != null) paperCameraController.enabled = true;
        if (fpsController != null) fpsController.enabled = true;
        // 纸人输入由 DualWorldControl 管理，不在此处强制启用
    }

    private void SyncCameraPitch()
    {
        if (fpsController == null || playerCamera == null) return;

        var pitchField = typeof(FirstPersonController3D).GetField(
            "cameraPitch",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        if (pitchField != null)
        {
            float pitch = playerCamera.transform.localRotation.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            pitchField.SetValue(fpsController, pitch);
        }
    }
}