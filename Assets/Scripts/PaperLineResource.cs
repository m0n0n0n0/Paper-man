using UnityEngine;

public class PaperLineResource : MonoBehaviour
{
    [SerializeField] private float maximumLength = 4.5f;
    [SerializeField] private float lineLengthMultiplier = 0.25f;
    [SerializeField] private float initialPlatformLengthMultiplier = 3f;
    [SerializeField] private int initialLineUnitCount = 1;
    [SerializeField] private int currentLineUnitCount;
    [SerializeField] private float consumedLineLength;
    [SerializeField] private int bodyStateIndex;
    [SerializeField] private int maximumBodyStateIndex = 3;
    [SerializeField] private bool ensureHud = true;
    [SerializeField] private PaperLinePlatform initialPlatform;
    [Tooltip("仅用于状态区间与 UI 显示的换算，不改变内部资源长度。")]
    [SerializeField] private float stateDisplayScale = 100f;
    [Tooltip("剩余显示资源达到此值时保持完整状态。")]
    [SerializeField] private float completeStateMinimumDisplay = 7.5f;
    [Tooltip("剩余显示资源达到此值时进入缺手状态。")]
    [SerializeField] private float armlessStateMinimumDisplay = 5f;
    [Tooltip("剩余显示资源达到此值时进入缺一腿状态。")]
    [SerializeField] private float weakLegsStateMinimumDisplay = 2.5f;
    private bool lengthPreviewActive;
    private float previewBaseConsumedLength;

    public float MaximumLength => maximumLength;
    public float MaximumAvailableLength => MaximumLineUnitCount * LineUnitLength;
    public float CurrentLength => Mathf.Max(
        0f,
        MaximumAvailableLength - consumedLineLength
    );
    public int CurrentLineUnitCount => Mathf.CeilToInt(
        CurrentLength / Mathf.Max(0.0001f, LineUnitLength)
    );
    public int MaximumLineUnitCount => initialLineUnitCount + maximumBodyStateIndex;
    public int UnlockedLineUnitCount => Mathf.Min(
        MaximumLineUnitCount,
        initialLineUnitCount + bodyStateIndex
    );
    public float LineUnitLength => ResolveStageLength();
    public int BodyStateIndex => bodyStateIndex;
    public bool CanDraw => bodyStateIndex < maximumBodyStateIndex &&
        CurrentLength > 0.0001f;
    public float StateDisplayScale => Mathf.Max(0.0001f, stateDisplayScale);
    public float CompleteStateMinimumDisplay => completeStateMinimumDisplay;
    public float ArmlessStateMinimumDisplay => armlessStateMinimumDisplay;
    public float WeakLegsStateMinimumDisplay => weakLegsStateMinimumDisplay;
    public string BodyStateLabel => ((char)('A' + bodyStateIndex)).ToString();
    public event System.Action<float> LengthChanged;
    public event System.Action<int> BodyStateChanged;

    private void Awake()
    {
        ResolveInitialPlatform();
        Refill();
    }

    private float ResolveStageLength()
    {
        if (initialPlatform != null &&
            initialPlatform.AuthoredPathLength > 0.0001f)
        {
            return initialPlatform.AuthoredPathLength *
                Mathf.Max(0.01f, initialPlatformLengthMultiplier);
        }

        return maximumLength * lineLengthMultiplier /
            Mathf.Max(1, MaximumLineUnitCount);
    }

    private void ResolveInitialPlatform()
    {
        if (initialPlatform != null)
        {
            return;
        }

        PaperLinePlatform[] platforms =
            FindObjectsByType<PaperLinePlatform>(FindObjectsSortMode.None);
        PaperLinePlatform longestAuthoredPlatform = null;
        foreach (PaperLinePlatform platform in platforms)
        {
            if (platform == null)
            {
                continue;
            }

            if (platform.name.Contains("StaticPlatform"))
            {
                initialPlatform = platform;
                return;
            }

            if (!platform.IsRuntimePath &&
                (longestAuthoredPlatform == null ||
                 platform.AuthoredPathLength >
                     longestAuthoredPlatform.AuthoredPathLength))
            {
                longestAuthoredPlatform = platform;
            }
        }

        if (longestAuthoredPlatform != null)
        {
            initialPlatform = longestAuthoredPlatform;
        }
    }

    private void Start()
    {
        EnsureHud();
    }

    public bool TryConsumeLineUnit()
    {
        return TryConsumeLength(LineUnitLength);
    }

    public bool BeginLengthPreview()
    {
        if (!CanDraw)
        {
            return false;
        }

        lengthPreviewActive = true;
        previewBaseConsumedLength = consumedLineLength;
        return true;
    }

    public bool PreviewConsumeLength(float length)
    {
        if (!lengthPreviewActive || length < 0f ||
            previewBaseConsumedLength + length >
                MaximumAvailableLength + 0.0001f)
        {
            return false;
        }

        consumedLineLength = previewBaseConsumedLength + length;
        UpdateProgression();
        LengthChanged?.Invoke(CurrentLength);
        return true;
    }

    public void CancelLengthPreview()
    {
        if (!lengthPreviewActive)
        {
            return;
        }

        consumedLineLength = previewBaseConsumedLength;
        lengthPreviewActive = false;
        UpdateProgression();
        LengthChanged?.Invoke(CurrentLength);
    }

    public void CommitLengthPreview()
    {
        if (!lengthPreviewActive)
        {
            return;
        }

        lengthPreviewActive = false;
        UpdateProgression();
        LengthChanged?.Invoke(CurrentLength);
    }

    public bool TryConsumeLength(float length)
    {
        if (!CanDraw || length <= 0f || length > CurrentLength + 0.0001f)
        {
            return false;
        }

        consumedLineLength += length;
        UpdateProgression();
        LengthChanged?.Invoke(CurrentLength);
        return true;
    }

    public void RestoreLineUnit()
    {
        consumedLineLength = Mathf.Max(
            0f,
            consumedLineLength - LineUnitLength
        );
        UpdateProgression();
        LengthChanged?.Invoke(CurrentLength);
    }

    private void UpdateProgression()
    {
        float remainingDisplay = CurrentLength * StateDisplayScale;
        int nextBodyStateIndex;
        if (remainingDisplay >= CompleteStateMinimumDisplay)
        {
            nextBodyStateIndex = 0;
        }
        else if (remainingDisplay >= ArmlessStateMinimumDisplay)
        {
            nextBodyStateIndex = 1;
        }
        else if (remainingDisplay >= WeakLegsStateMinimumDisplay)
        {
            nextBodyStateIndex = 2;
        }
        else
        {
            nextBodyStateIndex = 3;
        }

        nextBodyStateIndex = Mathf.Clamp(
            nextBodyStateIndex,
            0,
            maximumBodyStateIndex
        );

        bool stateChanged = nextBodyStateIndex != bodyStateIndex;
        bodyStateIndex = nextBodyStateIndex;
        if (stateChanged)
        {
            BodyStateChanged?.Invoke(bodyStateIndex);
        }
    }

    public void Refill()
    {
        bodyStateIndex = 0;
        consumedLineLength = 0f;
        UpdateProgression();
        BodyStateChanged?.Invoke(bodyStateIndex);
        LengthChanged?.Invoke(CurrentLength);
    }

    private void EnsureHud()
    {
        if (!ensureHud || FindFirstObjectByType<PaperResourceHUD>() != null)
        {
            return;
        }

        PaperResourceHUD hud = gameObject.AddComponent<PaperResourceHUD>();
        hud.SetLineResource(this);
    }
}
