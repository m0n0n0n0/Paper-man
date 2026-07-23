using System.Collections;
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
    [SerializeField] private Transform surveillanceAnchor;
    [SerializeField] private float transitionDuration = 1.5f;
    [SerializeField] private float initialLookDownAngle = 45f;
    [SerializeField] private float pitchTransitionDuration = 1f;

    [Header("Gameplay")]
    [SerializeField] private FirstPersonController3D fpsController;
    [SerializeField] private DoorInteractor worldInteractor;
    [SerializeField] private WorldLineDrawer worldLineDrawer;
    [SerializeField] private PaperPlaneMover paperMover;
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

    [Header("Audio")]
    [SerializeField] private AudioClip clickClip;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 1f;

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
    private AudioSource uiAudioSource;

    private void Start()
    {
        EnsureUiAudioSource();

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

        EnsureGameplayRefs();
        // 必须在 EnterMenuMode() 之前调用，因为 EnterMenuMode 会 detach 相机
        EnsureCameraRefs();

        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartButtonClicked);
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

    private void EnsureGameplayRefs()
    {
        if (fpsController == null)
            fpsController = FindFirstObjectByType<FirstPersonController3D>();
        if (worldInteractor == null)
            worldInteractor = FindFirstObjectByType<DoorInteractor>();
        if (worldLineDrawer == null)
            worldLineDrawer = FindFirstObjectByType<WorldLineDrawer>();
        if (paperMover == null)
            paperMover = FindFirstObjectByType<PaperPlaneMover>();
        if (dualWorldControl == null)
            dualWorldControl = FindFirstObjectByType<DualWorldControl>();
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
        }
        else if (playerCamera.transform.parent != null)
        {
            originalCameraParent = playerCamera.transform.parent;
        }

        if (originalCameraParent != null)
        {
            originalLocalPosition = playerCamera.transform.localPosition;
            originalLocalRotation = playerCamera.transform.localRotation;
        }
        else
        {
            Debug.LogError("MMC: Could not find originalCameraParent!");
        }
    }

    private void Update()
    {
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

    private void LateUpdate()
    {
        if (currentState == State.Game)
        {
            return;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // ==================== Start Screen ====================

    private void EnterStartScreen()
    {
        Debug.Log("MMC: EnterStartScreen()");
        currentState = State.StartScreen;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Time.timeScale = 0f;
        DisableGameplay(true);

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (playerCamera != null)
        {
            playerCamera.transform.SetParent(null, true);
            MoveCameraToSurveillanceAnchor();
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
            yield return new WaitForSecondsRealtime(5f);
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
        currentState = State.Menu;
        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        DisableGameplay(true);

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }
        
        if (playerCamera != null)
        {
            playerCamera.transform.SetParent(null, true);
            MoveCameraToSurveillanceAnchor();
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
        currentState = State.Menu;
        Time.timeScale = 0f;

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

        DisableGameplay(true);

        if (playerCamera == null) playerCamera = Camera.main;
        if (playerCamera == null) yield break;

        Vector3 startPos = playerCamera.transform.position;
        Quaternion startRot = playerCamera.transform.rotation;
        Vector3 targetMenuPosition = surveillanceAnchor != null
            ? surveillanceAnchor.position
            : startPos;
        Quaternion targetMenuRotation = surveillanceAnchor != null
            ? surveillanceAnchor.rotation
            : startRot;

        playerCamera.transform.SetParent(null, true);

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            float easedT = Mathf.SmoothStep(0f, 1f, t);

            playerCamera.transform.position = Vector3.Lerp(
                startPos,
                targetMenuPosition,
                easedT
            );
            playerCamera.transform.rotation = Quaternion.Slerp(
                startRot,
                targetMenuRotation,
                easedT
            );

            yield return null;
        }

        playerCamera.transform.position = targetMenuPosition;
        playerCamera.transform.rotation = targetMenuRotation;

        if (menuCanvas != null) menuCanvas.gameObject.SetActive(true);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void OnStartButtonClicked()
    {
        PlayClickSound();

        if (startButton != null)
            startButton.interactable = false;

        StartCoroutine(TransitionToGameplay());
    }

    private IEnumerator TransitionToGameplay()
    {
        currentState = State.Game;

        if (menuCanvas != null) menuCanvas.gameObject.SetActive(false);

        EnsureCameraRefs();

        if (playerCamera == null || originalCameraParent == null)
        {
            Debug.LogError($"Transition failed: playerCamera={playerCamera?.name}, originalCameraParent={originalCameraParent?.name}");
            yield break;
        }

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
            elapsed += Time.unscaledDeltaTime;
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
                pitchElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(pitchElapsed / pitchTransitionDuration);
                float easedT = Mathf.SmoothStep(0f, 1f, t);
                playerCamera.transform.localRotation = Quaternion.Slerp(fromPitch, toPitch, easedT);
                yield return null;
            }
            playerCamera.transform.localRotation = Quaternion.identity;
        }

        // 同步 cameraPitch，避免下一帧 FirstPersonController3D 重置俯仰角
        fpsController?.SyncPitchFromCamera();
        Time.timeScale = 1f;
        EnableGameplay();
    }

    // ==================== Pause ====================

    private void OpenPause()
    {
        currentState = State.Pause;
        Time.timeScale = 0f;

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

        Time.timeScale = 1f;
        EnableGameplay();
    }

    // ==================== Settings ====================

    public void OnSettingsButtonClicked()
    {
        PlayClickSound();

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
        PlayClickSound();
        StopAllCoroutines();
        StartCoroutine(TransitionToMenu());
    }

    // ==================== Helpers ====================

    private void EnsureUiAudioSource()
    {
        if (uiAudioSource != null)
        {
            return;
        }

        uiAudioSource = GetComponent<AudioSource>();
        if (uiAudioSource == null)
        {
            uiAudioSource = gameObject.AddComponent<AudioSource>();
        }

        uiAudioSource.playOnAwake = false;
        uiAudioSource.loop = false;
        uiAudioSource.spatialBlend = 0f;
    }

    private void PlayClickSound()
    {
        if (clickClip == null)
        {
            return;
        }

        EnsureUiAudioSource();
        uiAudioSource.PlayOneShot(clickClip, clickVolume);
    }

    private void MoveCameraToSurveillanceAnchor()
    {
        if (playerCamera == null || surveillanceAnchor == null)
        {
            return;
        }

        playerCamera.transform.SetPositionAndRotation(
            surveillanceAnchor.position,
            surveillanceAnchor.rotation
        );
    }

    private void DisableGameplay(bool forceWorldMode = false)
    {
        if (forceWorldMode && dualWorldControl != null)
            dualWorldControl.SetControlPaper(false);

        if (worldInteractor != null) worldInteractor.enabled = false;
        if (worldLineDrawer != null) worldLineDrawer.enabled = false;
        if (fpsController != null) fpsController.enabled = false;
        if (paperMover != null) paperMover.SetInputEnabled(false);
        if (dualWorldControl != null) dualWorldControl.enabled = false;
    }

    private void EnableGameplay()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (worldInteractor != null) worldInteractor.enabled = true;
        if (worldLineDrawer != null) worldLineDrawer.enabled = true;
        if (fpsController != null) fpsController.enabled = true;
        if (dualWorldControl != null)
        {
            dualWorldControl.enabled = true;
            dualWorldControl.RefreshControlMode();
        }
    }

    private void OnDestroy()
    {
        if (Application.isPlaying)
            Time.timeScale = 1f;
    }
}
