using UnityEngine;

/// <summary>
/// A paper-plane gate that blocks crossing without relying on Unity physics.
/// Entering the configured unlock zone once permanently opens the gate.
/// This component does not change PaperPlaneMover or Surface transitions.
/// </summary>
[DisallowMultipleComponent]
public sealed class PaperSeamGate : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform paperRoot;
    [SerializeField] private Transform surfaceFrame;
    [SerializeField] private Transform unlockZoneCenter;

    [Header("Air Wall")]
    [SerializeField] private Vector2 wallSize = new Vector2(0.02f, 0.4f);
    [SerializeField] private float blockingInset = 0.001f;

    [Header("Unlock Zone")]
    [SerializeField] private Vector2 unlockZoneSize =
        new Vector2(0.05f, 0.05f);
    [SerializeField] private Vector2 paperProbeHalfSize =
        new Vector2(0.004f, 0.008f);
    [SerializeField] private bool startsLocked = true;
    [SerializeField] private bool isLocked;

    [Header("Unlock Zone Audio")]
    [SerializeField] private AudioClip zoneEnteredClip;
    [SerializeField, Range(0f, 1f)] private float zoneEnteredVolume = 1f;

    private Vector3 previousPaperWorldPosition;
    private bool hasPreviousPosition;
    private AudioSource zoneAudioSource;
    private bool hasPlayedZoneEnteredAudio;

    public bool IsLocked => isLocked;

    private void Awake()
    {
        isLocked = startsLocked;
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

        Vector3 currentWorldPosition = paperRoot.position;
        bool isInsideUnlockZone = ContainsUnlockZone(currentWorldPosition);
        if (isLocked && isInsideUnlockZone)
        {
            PlayZoneEnteredAudioOnce();
            Unlock();
        }

        if (isLocked &&
            hasPreviousPosition &&
            TryBlockCrossing(
                previousPaperWorldPosition,
                currentWorldPosition,
                out Vector3 correctedWorldPosition))
        {
            paperRoot.position = correctedWorldPosition;
            currentWorldPosition = correctedWorldPosition;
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

        previousPaperWorldPosition = paperRoot.position;
    }

    private bool TryBlockCrossing(
        Vector3 previousWorldPosition,
        Vector3 currentWorldPosition,
        out Vector3 correctedWorldPosition)
    {
        correctedWorldPosition = currentWorldPosition;

        Vector3 wallCenter = surfaceFrame.InverseTransformPoint(
            transform.position
        );
        Vector3 previous = surfaceFrame.InverseTransformPoint(
            previousWorldPosition
        );
        Vector3 current = surfaceFrame.InverseTransformPoint(
            currentWorldPosition
        );

        float previousSide = previous.x - wallCenter.x;
        float currentSide = current.x - wallCenter.x;
        float horizontalTravel = current.x - previous.x;
        if (Mathf.Abs(horizontalTravel) <= 0.000001f ||
            previousSide * currentSide > 0f)
        {
            return false;
        }

        float crossingTime = Mathf.Clamp01(
            (wallCenter.x - previous.x) / horizontalTravel
        );
        float crossingHeight = Mathf.Lerp(
            previous.z,
            current.z,
            crossingTime
        );
        float halfHeight = Mathf.Max(0f, wallSize.y) * 0.5f;
        if (Mathf.Abs(crossingHeight - wallCenter.z) > halfHeight)
        {
            return false;
        }

        float previousDirection = Mathf.Approximately(previousSide, 0f)
            ? -Mathf.Sign(horizontalTravel)
            : Mathf.Sign(previousSide);
        float halfThickness = Mathf.Max(0f, wallSize.x) * 0.5f;
        current.x = wallCenter.x +
            previousDirection * (halfThickness + blockingInset);
        correctedWorldPosition = surfaceFrame.TransformPoint(current);
        return true;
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

        Vector3 wallCenter = frame.InverseTransformPoint(transform.position);
        Gizmos.color = isLocked
            ? new Color(1f, 0.2f, 0.2f, 0.95f)
            : new Color(0.2f, 1f, 0.4f, 0.6f);
        Gizmos.DrawWireCube(
            wallCenter,
            new Vector3(wallSize.x, 0.002f, wallSize.y)
        );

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

        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
}
