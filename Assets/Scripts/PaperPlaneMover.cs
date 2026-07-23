using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class PaperPlaneMover : MonoBehaviour
{
    [Tooltip("纸人基础水平移动速度；在此处或场景实例 Inspector 中调整。")]
    [SerializeField] private float moveSpeed = 1.8f;
    [SerializeField] private float jumpVelocity = 2f;
    [SerializeField] private float gravity = -5f;
    [SerializeField] private float maximumFallSpeed = -6f;
    [SerializeField] private float footOffset = 0.22f;
    [SerializeField] private float headOffset = 0.22f;
    [SerializeField] private float collisionHalfWidth = 0.08f;
    [SerializeField] private float maximumStepHeight = 0.12f;
    [SerializeField] private float groundSnapDistance = 0.08f;
    [SerializeField, Tooltip("斜坡超过此角度时纸人会滑落；可在 PaperPlaneMover Inspector 中调整。")]
    private float maximumWalkableSlopeAngle = 45f;
    [SerializeField] private float steepSlopeSlideSpeed = 1.2f;
    [SerializeField] private float fallResetY = -1.6f;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool useInitialLocalPositionAsRespawn = true;
    [SerializeField] private Vector3 respawnLocalPosition =
        new Vector3(-0.7f, -0.9f, -0.04f);
    [SerializeField] private Vector2 movementHalfExtents =
        new Vector2(0.88f, 1.1f);
    [SerializeField] private bool inputEnabled;
    [SerializeField] private bool isGrounded;

    private float surfaceDepth;
    private float verticalVelocity;
    private float movementSpeedMultiplier = 1f;
    private float jumpMultiplier = 1f;
    private bool transitionLocked;
    private bool resourceLocked;
    private bool movementRequiresJump;
    private Transform respawnParent;
    private Transform activeSurfaceParent;
    private PaperSurfaceArea activeSurfaceArea;
    private float lastHorizontalInput;

    public bool InputEnabled => inputEnabled && !transitionLocked && !resourceLocked;
    public float HorizontalLimit => movementHalfExtents.x;
    public float VerticalLimit => movementHalfExtents.y;
    public float SurfaceDepth => surfaceDepth;
    public bool IsGrounded => isGrounded;
    public bool IsMoving => InputEnabled && Mathf.Abs(lastHorizontalInput) > 0.01f;
    public Vector2 LocalFootPosition => new Vector2(
        transform.localPosition.x,
        transform.localPosition.z - footOffset
    );

    private void Awake()
    {
        respawnParent = transform.parent;
        if (spawnPoint != null && respawnParent != null)
        {
            respawnLocalPosition = respawnParent.InverseTransformPoint(
                spawnPoint.position
            );
            transform.localPosition = respawnLocalPosition;
            useInitialLocalPositionAsRespawn = false;
        }
        else if (useInitialLocalPositionAsRespawn)
        {
            respawnLocalPosition = transform.localPosition;
        }

        RefreshActiveSurfaceArea(true);
        surfaceDepth = transform.localPosition.y;
    }

    private void Start()
    {
        SnapToSupportAtCurrentPosition();
    }

    private void Update()
    {
        if (transform.parent == null)
        {
            return;
        }

        RefreshActiveSurfaceArea();
        Vector3 currentPosition = transform.localPosition;
        float horizontalInput = ReadHorizontalInput();
        lastHorizontalInput = horizontalInput;
        float targetX = currentPosition.x +
            horizontalInput * moveSpeed * movementSpeedMultiplier *
            Time.deltaTime;
        float currentFootHeight = currentPosition.z - footOffset;

        if (isGrounded && ShouldJump())
        {
            verticalVelocity = jumpVelocity * jumpMultiplier;
            isGrounded = false;
        }

        if (isGrounded && TryFindSupport(
                targetX,
                currentFootHeight - groundSnapDistance,
                currentFootHeight + maximumStepHeight,
                out float walkingSupportHeight))
        {
            currentPosition.x = targetX;
            currentPosition.z = walkingSupportHeight + footOffset;
            currentPosition.y = surfaceDepth;
            verticalVelocity = 0f;
        }
        else
        {
            isGrounded = false;

            if (TryFindSteepSupport(
                    currentPosition.x,
                    currentFootHeight - groundSnapDistance,
                    currentFootHeight + maximumStepHeight,
                    out float downhillDirection))
            {
                targetX = currentPosition.x +
                    downhillDirection * steepSlopeSlideSpeed * Time.deltaTime;
            }

            currentPosition.x = targetX;

            float previousFootHeight = currentPosition.z - footOffset;
            verticalVelocity = Mathf.Max(
                verticalVelocity + gravity * Time.deltaTime,
                maximumFallSpeed
            );

            float nextCenterHeight = currentPosition.z +
                verticalVelocity * Time.deltaTime;
            float nextFootHeight = nextCenterHeight - footOffset;
            float previousHeadHeight = currentPosition.z + headOffset;
            float nextHeadHeight = nextCenterHeight + headOffset;

            if (verticalVelocity > 0f && TryFindCeiling(
                    currentPosition.x,
                    previousHeadHeight,
                    nextHeadHeight,
                    out float ceilingHeight))
            {
                currentPosition.z = ceilingHeight - headOffset;
                verticalVelocity = 0f;
            }
            else if (verticalVelocity <= 0f && TryFindSupport(
                    currentPosition.x,
                    nextFootHeight - groundSnapDistance,
                    previousFootHeight + groundSnapDistance,
                    out float fallingSupportHeight))
            {
                currentPosition.z = fallingSupportHeight + footOffset;
                verticalVelocity = 0f;
                isGrounded = true;
            }
            else
            {
                currentPosition.z = nextCenterHeight;
            }

            currentPosition.y = surfaceDepth;
        }

        ClampToDrawableSurface(ref currentPosition);
        transform.localPosition = currentPosition;

        if (activeSurfaceArea != null &&
            activeSurfaceArea.IsInsideDeathZone(transform.position))
        {
            Respawn();
        }
        else if ((activeSurfaceArea == null ||
                  !activeSurfaceArea.HasDeathZone) &&
                 transform.localPosition.z < fallResetY)
        {
            Respawn();
        }
    }

    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
    }

    public void SetMovementLocked(bool locked)
    {
        transitionLocked = locked;
    }

    public void SetResourceMovementLocked(bool locked)
    {
        resourceLocked = locked;
    }

    public void SetMovementRequiresJump(bool requiresJump)
    {
        movementRequiresJump = requiresJump;
    }

    public void SetMovementSpeedMultiplier(float multiplier)
    {
        movementSpeedMultiplier = Mathf.Max(0f, multiplier);
    }

    public void SetJumpMultiplier(float multiplier)
    {
        jumpMultiplier = Mathf.Max(0f, multiplier);
    }

    public void SetCheckpoint(Vector3 localPosition)
    {
        respawnParent = transform.parent;
        respawnLocalPosition = localPosition;
    }

    public void ResetToCheckpoint()
    {
        Respawn();
    }

    public void SnapToCurrentSurface()
    {
        SnapToSupportAtCurrentPosition();
    }

    public void RefreshSurfaceState()
    {
        RefreshActiveSurfaceArea(true);
        if (activeSurfaceArea == null ||
            activeSurfaceArea.SpawnPoint == null)
        {
            respawnParent = transform.parent;
            respawnLocalPosition = transform.localPosition;
        }

        surfaceDepth = transform.localPosition.y;
        verticalVelocity = 0f;
        isGrounded = false;
        SnapToSupportAtCurrentPosition();
    }

    private void RefreshActiveSurfaceArea(bool force = false)
    {
        Transform currentParent = transform.parent;
        if (!force && currentParent == activeSurfaceParent)
        {
            return;
        }

        activeSurfaceParent = currentParent;
        activeSurfaceArea = currentParent != null
            ? currentParent.GetComponent<PaperSurfaceArea>()
            : null;

        if (activeSurfaceArea == null ||
            activeSurfaceArea.SpawnPoint == null ||
            currentParent == null)
        {
            return;
        }

        respawnParent = currentParent;
        respawnLocalPosition = currentParent.InverseTransformPoint(
            activeSurfaceArea.SpawnPoint.position
        );
    }

    private float ReadHorizontalInput()
    {
        if (!InputEnabled || Keyboard.current == null)
        {
            return 0f;
        }

        if (movementRequiresJump && !Keyboard.current.spaceKey.isPressed)
        {
            return 0f;
        }

        float horizontal = 0f;

        if (Keyboard.current.aKey.isPressed) horizontal -= 1f;
        if (Keyboard.current.dKey.isPressed) horizontal += 1f;

        return horizontal;
    }

    private bool ShouldJump()
    {
        return InputEnabled && jumpMultiplier > 0f &&
               Keyboard.current != null &&
               Keyboard.current.spaceKey.wasPressedThisFrame;
    }

    private bool TryFindSupport(
        float localX,
        float minimumHeight,
        float maximumHeight,
        out float supportHeight)
    {
        supportHeight = float.NegativeInfinity;
        PaperLinePlatform[] platforms = GetSupportPlatforms();

        foreach (PaperLinePlatform platform in platforms)
        {
            TryAccumulateSupport(
                platform,
                localX - collisionHalfWidth,
                minimumHeight,
                maximumHeight,
                ref supportHeight
            );
            TryAccumulateSupport(
                platform,
                localX,
                minimumHeight,
                maximumHeight,
                ref supportHeight
            );
            TryAccumulateSupport(
                platform,
                localX + collisionHalfWidth,
                minimumHeight,
                maximumHeight,
                ref supportHeight
            );
        }

        return !float.IsNegativeInfinity(supportHeight);
    }

    private bool TryFindCeiling(
        float localX,
        float minimumHeight,
        float maximumHeight,
        out float ceilingHeight)
    {
        ceilingHeight = float.PositiveInfinity;
        PaperLinePlatform[] platforms = GetSupportPlatforms();

        foreach (PaperLinePlatform platform in platforms)
        {
            TryAccumulateCeiling(
                platform,
                localX - collisionHalfWidth,
                minimumHeight,
                maximumHeight,
                ref ceilingHeight
            );
            TryAccumulateCeiling(
                platform,
                localX,
                minimumHeight,
                maximumHeight,
                ref ceilingHeight
            );
            TryAccumulateCeiling(
                platform,
                localX + collisionHalfWidth,
                minimumHeight,
                maximumHeight,
                ref ceilingHeight
            );
        }

        return !float.IsPositiveInfinity(ceilingHeight);
    }

    private bool TryFindSteepSupport(
        float localX,
        float minimumHeight,
        float maximumHeight,
        out float downhillDirection)
    {
        downhillDirection = 0f;
        float steepSupportHeight = float.NegativeInfinity;
        PaperLinePlatform[] platforms = GetSupportPlatforms();

        foreach (PaperLinePlatform platform in platforms)
        {
            TryAccumulateSteepSupport(
                platform,
                localX - collisionHalfWidth,
                minimumHeight,
                maximumHeight,
                ref steepSupportHeight,
                ref downhillDirection
            );
            TryAccumulateSteepSupport(
                platform,
                localX,
                minimumHeight,
                maximumHeight,
                ref steepSupportHeight,
                ref downhillDirection
            );
            TryAccumulateSteepSupport(
                platform,
                localX + collisionHalfWidth,
                minimumHeight,
                maximumHeight,
                ref steepSupportHeight,
                ref downhillDirection
            );
        }

        return !float.IsNegativeInfinity(steepSupportHeight);
    }

    private PaperLinePlatform[] GetSupportPlatforms()
    {
        if (transform.parent == null)
        {
            return new PaperLinePlatform[0];
        }

        PaperLinePlatform[] localPlatforms =
            transform.parent.GetComponentsInChildren<PaperLinePlatform>(true);
        PaperLinePlatform[] allPlatforms =
            FindObjectsByType<PaperLinePlatform>(FindObjectsSortMode.None);

        List<PaperLinePlatform> result = new List<PaperLinePlatform>();
        foreach (PaperLinePlatform platform in localPlatforms)
        {
            if (platform != null && !result.Contains(platform))
            {
                result.Add(platform);
            }
        }

        foreach (PaperLinePlatform platform in allPlatforms)
        {
            if (platform != null &&
                platform.BelongsToSupportSpace(transform.parent) &&
                !result.Contains(platform))
            {
                result.Add(platform);
            }
        }

        return result.ToArray();
    }

    private void ClampToDrawableSurface(ref Vector3 localPosition)
    {
        if (transform.parent == null)
        {
            return;
        }

        PaperDrawableSurface surface =
            transform.parent.GetComponent<PaperDrawableSurface>();
        if (surface == null)
        {
            return;
        }

        Vector3 worldPoint = transform.parent.TransformPoint(localPosition);
        Vector3 clampedWorldPoint = surface.ClampWorldPoint(worldPoint);
        localPosition = transform.parent.InverseTransformPoint(clampedWorldPoint);
    }

    private void TryAccumulateSupport(
        PaperLinePlatform platform,
        float localX,
        float minimumHeight,
        float maximumHeight,
        ref float supportHeight)
    {
        if (!platform.TryGetSupportAtX(
                localX,
                (minimumHeight + maximumHeight) * 0.5f,
                out float candidateHeight,
                out float slopeAngle,
                out _) ||
            (!platform.IsRuntimePath &&
             slopeAngle > maximumWalkableSlopeAngle) ||
            candidateHeight < minimumHeight ||
            candidateHeight > maximumHeight)
        {
            return;
        }

        supportHeight = Mathf.Max(supportHeight, candidateHeight);
    }

    private void TryAccumulateSteepSupport(
        PaperLinePlatform platform,
        float localX,
        float minimumHeight,
        float maximumHeight,
        ref float steepSupportHeight,
        ref float downhillDirection)
    {
        if (platform.IsRuntimePath ||
            !platform.TryGetSupportAtX(
                localX,
                (minimumHeight + maximumHeight) * 0.5f,
                out float candidateHeight,
                out float slopeAngle,
                out float candidateDownhillDirection) ||
            slopeAngle <= maximumWalkableSlopeAngle ||
            candidateHeight < minimumHeight ||
            candidateHeight > maximumHeight ||
            candidateHeight < steepSupportHeight)
        {
            return;
        }

        steepSupportHeight = candidateHeight;
        downhillDirection = candidateDownhillDirection;
    }

    private void TryAccumulateCeiling(
        PaperLinePlatform platform,
        float localX,
        float minimumHeight,
        float maximumHeight,
        ref float ceilingHeight)
    {
        if (!platform.TryGetCeilingHeightAtX(localX, out float candidateHeight) ||
            candidateHeight < minimumHeight ||
            candidateHeight > maximumHeight)
        {
            return;
        }

        ceilingHeight = Mathf.Min(ceilingHeight, candidateHeight);
    }

    private void Respawn()
    {
        if (respawnParent != null && transform.parent != respawnParent)
        {
            transform.SetParent(respawnParent, false);
        }

        transform.localPosition = respawnLocalPosition;
        surfaceDepth = respawnLocalPosition.y;
        verticalVelocity = 0f;
        isGrounded = false;
        lastHorizontalInput = 0f;
        SnapToSupportAtCurrentPosition();
    }

    private void SnapToSupportAtCurrentPosition()
    {
        if (transform.parent == null)
        {
            return;
        }

        Vector3 currentPosition = transform.localPosition;
        float currentFootHeight = currentPosition.z - footOffset;
        // The authored PaperPlayer and A1 platform roots have a small
        // depth offset. Allow the initial snap to bridge that offset once;
        // normal movement still uses the serialized groundSnapDistance.
        float initialSnapDistance = Mathf.Max(groundSnapDistance, 0.012f);
        if (!TryFindSupport(
                currentPosition.x,
                currentFootHeight - initialSnapDistance,
                currentFootHeight + maximumStepHeight + initialSnapDistance,
                out float supportHeight))
        {
            return;
        }

        currentPosition.z = supportHeight + footOffset;
        currentPosition.y = surfaceDepth;
        transform.localPosition = currentPosition;
        verticalVelocity = 0f;
        isGrounded = true;
    }

    private void OnDrawGizmosSelected()
    {
        if (transform.parent == null)
        {
            return;
        }

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(
            transform.parent.TransformPoint(respawnLocalPosition),
            0.06f
        );
    }

}
