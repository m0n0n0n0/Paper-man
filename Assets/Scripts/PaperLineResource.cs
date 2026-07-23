using UnityEngine;

public class PaperLineResource : MonoBehaviour
{
    [SerializeField] private float maximumLength = 4.5f;
    [SerializeField] private float lineLengthMultiplier = 0.25f;
    [SerializeField] private int initialLineUnitCount = 1;
    [SerializeField] private int currentLineUnitCount;
    [SerializeField] private int bodyStateIndex;
    [SerializeField] private int maximumBodyStateIndex = 3;
    [SerializeField] private bool ensureHud = true;

    public float MaximumLength => maximumLength;
    public float CurrentLength => currentLineUnitCount * LineUnitLength;
    public int CurrentLineUnitCount => currentLineUnitCount;
    public int MaximumLineUnitCount =>
        initialLineUnitCount + maximumBodyStateIndex;
    public int UnlockedLineUnitCount => Mathf.Min(
        MaximumLineUnitCount,
        initialLineUnitCount + bodyStateIndex
    );
    public float LineUnitLength =>
        maximumLength * lineLengthMultiplier /
        Mathf.Max(1, MaximumLineUnitCount);
    public int BodyStateIndex => bodyStateIndex;
    public string BodyStateLabel => ((char)('A' + bodyStateIndex)).ToString();
    public event System.Action<float> LengthChanged;
    public event System.Action<int> BodyStateChanged;

    private void Awake()
    {
        ResolveInitialPlatform();
        Refill();
    }

    private void Start()
    {
        EnsureHud();
    }

    public bool TryConsumeLineUnit()
    {
        if (currentLineUnitCount <= 0)
        {
            return false;
        }

        currentLineUnitCount--;
        LengthChanged?.Invoke(CurrentLength);
        return true;
    }

    public void RestoreLineUnit()
    {
        if (currentLineUnitCount >= UnlockedLineUnitCount)
        {
            return;
        }

        currentLineUnitCount = Mathf.Min(
            UnlockedLineUnitCount,
            currentLineUnitCount + 1
        );
        LengthChanged?.Invoke(CurrentLength);
    }

    public bool CutNextBodyPart()
    {
        if (bodyStateIndex >= maximumBodyStateIndex)
        {
            return false;
        }

        bodyStateIndex++;
        currentLineUnitCount = Mathf.Min(
            MaximumLineUnitCount,
            currentLineUnitCount + 1
        );
        BodyStateChanged?.Invoke(bodyStateIndex);
        LengthChanged?.Invoke(CurrentLength);
        return true;
    }

    public void Refill()
    {
        bodyStateIndex = 0;
        currentLineUnitCount = Mathf.Min(
            MaximumLineUnitCount,
            initialLineUnitCount
        );
        BodyStateChanged?.Invoke(bodyStateIndex);
        LengthChanged?.Invoke(CurrentLength);
    }

    private void EnsureHud()
    {
        if (!ensureHud ||
            FindFirstObjectByType<PaperResourceHUD>() != null)
        {
            return;
        }

        PaperResourceHUD hud = gameObject.AddComponent<PaperResourceHUD>();
        hud.SetLineResource(this);
    }
}
