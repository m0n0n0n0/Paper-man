using UnityEngine;

/// <summary>
/// Unlocks a seam and transfers the paper player between separate physical papers.
/// </summary>
[DisallowMultipleComponent]
public sealed class PaperSeamGate : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform paperRoot;
    [SerializeField] private Transform surfaceFrame;
    [SerializeField] private Transform unlockZoneCenter;
    [SerializeField, Tooltip("A reachable point inside the source paper that starts the transfer after unlock.")]
    private Transform unlockedTransferEntry;
    [SerializeField, Tooltip("Optional one-way landing point used after this seam unlocks.")]
    private Transform unlockedTransferExit;
    [SerializeField, Tooltip("Align the paper root to the target surface frame. Enable for a 90-degree corner transfer.")]
    private bool alignPaperToTargetSurface;
    [SerializeField, Tooltip("Target-surface-local Euler offset added before the paper model's original flat-on-surface rotation. Y rotates around the paper normal; adjust this only on the corner gate that should turn the model.")]
    private Vector3 paperTurnLocalEulerAngles;
    [SerializeField, Tooltip("Optional camera pose used after this transfer. Leave empty to keep normal surface-follow camera behavior.")]
    private Transform cameraPoseAnchor;

    [Header("Unlock Zone")]
    [SerializeField] private Vector2 unlockZoneSize =
        new Vector2(0.05f, 0.05f);
    [SerializeField] private Vector2 paperProbeHalfSize =
        new Vector2(0.004f, 0.008f);
    [SerializeField] private bool startsLocked = true;
    [SerializeField] private bool isLocked;

    [Header("Unlocked Transfer Entry")]
    [SerializeField] private Vector2 transferEntrySize =
        new Vector2(0.05f, 0.05f);

    [Header("Unlock Zone Audio")]
    [SerializeField] private AudioClip zoneEnteredClip;
    [SerializeField, Range(0f, 1f)] private float zoneEnteredVolume = 1f;

    private Vector3 previousPaperWorldPosition;
    private bool hasPreviousPosition;
    private AudioSource zoneAudioSource;
    private bool hasPlayedZoneEnteredAudio;
    private Transform paperProbe;
    private PaperPlaneMover paperMover;

    public bool IsLocked => isLocked;

    private void Awake()
    {
        isLocked = startsLocked;
        ResolvePaperProbe();
        zoneAudioSource = gameObject.AddComponent<AudioSource>();
        zoneAudioSource.playOnAwake = false;
        zoneAudioSource.loop = false;
        zoneAudioSource.spatialBlend = 0f;
        InitializeTracking();
    }

    private void OnEnable()
    {
        InitializeTracking();
    }

    private void LateUpdate()
    {
        if (paperRoot == null || surfaceFrame == null)
        {
            return;
        }

        Vector3 currentWorldPosition = GetPaperProbeWorldPosition();
        bool isInsideUnlockZone = ContainsUnlockZone(currentWorldPosition);
        if (isLocked && isInsideUnlockZone)
        {
            PlayZoneEnteredAudioOnce();
            Unlock();
        }

        if (!isLocked &&
                 hasPreviousPosition &&
                 TryTransferThroughUnlockedSeam(
                     previousPaperWorldPosition,
                     currentWorldPosition))
        {
            currentWorldPosition = GetPaperProbeWorldPosition();
        }

        previousPaperWorldPosition = currentWorldPosition;
        hasPreviousPosition = true;
    }

    public void Unlock()
    {
        isLocked = false;
    }

    public void ResetGate()
    {
        isLocked = startsLocked;
        InitializeTracking();
    }

    private void PlayZoneEnteredAudioOnce()
    {
        if (hasPlayedZoneEnteredAudio || zoneEnteredClip == null)
        {
            return;
        }

        hasPlayedZoneEnteredAudio = true;
        zoneAudioSource.PlayOneShot(
            zoneEnteredClip,
            zoneEnteredVolume
        );
    }

    private void InitializeTracking()
    {
        hasPreviousPosition = paperRoot != null;
        if (paperRoot == null)
        {
            return;
        }

        previousPaperWorldPosition = GetPaperProbeWorldPosition();
    }

    private Vector3 GetPaperProbeWorldPosition()
    {
        if (paperProbe == null)
        {
            ResolvePaperProbe();
        }

        return paperProbe != null ? paperProbe.position : paperRoot.position;
    }

    private void ResolvePaperProbe()
    {
        paperProbe = null;
        if (paperRoot == null)
        {
            return;
        }

        foreach (Transform child in paperRoot.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Visual_LimbModel")
            {
                paperProbe = child;
                return;
            }
        }
    }

    private bool TryTransferThroughUnlockedSeam(
        Vector3 previousWorldPosition,
        Vector3 currentWorldPosition)
    {
        if (unlockedTransferEntry == null || unlockedTransferExit == null ||
            paperRoot == null)
        {
            return false;
        }

        if (paperMover == null)
        {
            paperMover = paperRoot.GetComponent<PaperPlaneMover>();
        }

        PaperDrawableSurface sourceSurface = surfaceFrame != null
            ? surfaceFrame.GetComponentInParent<PaperDrawableSurface>()
            : null;
        PaperDrawableSurface targetSurface = unlockedTransferExit
            .GetComponentInParent<PaperDrawableSurface>();
        if (paperMover == null || sourceSurface == null ||
            targetSurface == null || paperMover.ActiveSurface != sourceSurface.transform)
        {
            return false;
        }

        if (!IntersectsTransferEntry(
                previousWorldPosition,
                currentWorldPosition))
        {
            return false;
        }

        paperMover.SetMovementLocked(true);
        paperMover.EnterSurface(
            targetSurface.transform,
            unlockedTransferExit.position,
            alignPaperToTargetSurface,
            paperTurnLocalEulerAngles
        );
        PaperCameraController cameraController =
            FindFirstObjectByType<PaperCameraController>();
        if (cameraController != null)
        {
            cameraController.SetPoseAnchor(cameraPoseAnchor);
        }
        paperMover.SetMovementLocked(false);
        return true;
    }

    private bool IntersectsTransferEntry(
        Vector3 previousWorldPosition,
        Vector3 currentWorldPosition)
    {
        if (surfaceFrame == null || unlockedTransferEntry == null)
        {
            return false;
        }

        Vector3 previous = surfaceFrame.InverseTransformPoint(
            previousWorldPosition
        );
        Vector3 current = surfaceFrame.InverseTransformPoint(
            currentWorldPosition
        );
        Vector3 center = surfaceFrame.InverseTransformPoint(
            unlockedTransferEntry.position
        );
        Vector2 halfSize = new Vector2(
            Mathf.Max(0f, transferEntrySize.x) * 0.5f +
                Mathf.Max(0f, paperProbeHalfSize.x),
            Mathf.Max(0f, transferEntrySize.y) * 0.5f +
                Mathf.Max(0f, paperProbeHalfSize.y)
        );
        Vector2 start = new Vector2(previous.x, previous.z);
        Vector2 delta = new Vector2(
            current.x - previous.x,
            current.z - previous.z
        );
        float minimumTime = 0f;
        float maximumTime = 1f;
        return ClipAxis(
                   start.x,
                   delta.x,
                   center.x - halfSize.x,
                   center.x + halfSize.x,
                   ref minimumTime,
                   ref maximumTime) &&
               ClipAxis(
                   start.y,
                   delta.y,
                   center.z - halfSize.y,
                   center.z + halfSize.y,
                   ref minimumTime,
                   ref maximumTime);
    }

    private static bool ClipAxis(
        float start,
        float delta,
        float minimum,
        float maximum,
        ref float minimumTime,
        ref float maximumTime)
    {
        if (Mathf.Abs(delta) < 0.000001f)
        {
            return start >= minimum && start <= maximum;
        }

        float firstTime = (minimum - start) / delta;
        float secondTime = (maximum - start) / delta;
        if (firstTime > secondTime)
        {
            (firstTime, secondTime) = (secondTime, firstTime);
        }

        minimumTime = Mathf.Max(minimumTime, firstTime);
        maximumTime = Mathf.Min(maximumTime, secondTime);
        return minimumTime <= maximumTime;
    }

    private bool ContainsUnlockZone(Vector3 worldPosition)
    {
        if (surfaceFrame == null || unlockZoneCenter == null)
        {
            return false;
        }

        Vector3 point = surfaceFrame.InverseTransformPoint(worldPosition);
        Vector3 center = surfaceFrame.InverseTransformPoint(
            unlockZoneCenter.position
        );
        Vector2 halfSize = new Vector2(
            Mathf.Max(0f, unlockZoneSize.x) * 0.5f +
                Mathf.Max(0f, paperProbeHalfSize.x),
            Mathf.Max(0f, unlockZoneSize.y) * 0.5f +
                Mathf.Max(0f, paperProbeHalfSize.y)
        );

        return Mathf.Abs(point.x - center.x) <= halfSize.x &&
               Mathf.Abs(point.z - center.z) <= halfSize.y;
    }

    private void OnDrawGizmos()
    {
        Transform frame = surfaceFrame != null
            ? surfaceFrame
            : transform.parent;
        if (frame == null)
        {
            return;
        }

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;
        Gizmos.matrix = frame.localToWorldMatrix;

        if (unlockZoneCenter != null)
        {
            Vector3 unlockCenter = frame.InverseTransformPoint(
                unlockZoneCenter.position
            );
            Gizmos.color = new Color(1f, 0.85f, 0.15f, 0.95f);
            Gizmos.DrawWireCube(
                unlockCenter,
                new Vector3(
                    unlockZoneSize.x,
                    0.002f,
                    unlockZoneSize.y
                )
            );
        }

        if (unlockedTransferEntry != null)
        {
            Vector3 entryCenter = frame.InverseTransformPoint(
                unlockedTransferEntry.position
            );
            Gizmos.color = isLocked
                ? new Color(0.45f, 0.45f, 0.45f, 0.6f)
                : new Color(0.2f, 0.8f, 1f, 0.95f);
            Gizmos.DrawWireCube(
                entryCenter,
                new Vector3(
                    transferEntrySize.x,
                    0.002f,
                    transferEntrySize.y
                )
            );
        }

        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
}
