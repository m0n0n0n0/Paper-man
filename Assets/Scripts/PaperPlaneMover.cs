using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class PaperPlaneMover : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 1.2f;
    [SerializeField] private float jumpVelocity = 2f;
    [SerializeField] private float gravity = -5f;
    [SerializeField] private float maximumFallSpeed = -6f;
    [SerializeField] private float footOffset = 0.22f;
    [SerializeField] private float headOffset = 0.22f;
    [SerializeField] private float collisionHalfWidth = 0.08f;
    [SerializeField] private float maximumStepHeight = 0.12f;
    [SerializeField] private float groundSnapDistance = 0.08f;
    [SerializeField] private float maximumWalkableSlopeAngle = 35f;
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
    private float lastHorizontalInput;

    public bool InputEnabled => inputEnabled && !transitionLocked && !resourceLocked;
    public float HorizontalLimit => movementHalfExtents.x;
    public float VerticalLimit => movementHalfExtents.y;
    public float SurfaceDepth => surfaceDepth;
    public bool IsGrounded => isGrounded;
    public bool IsMoving => InputEnabled && Mathf.Abs(lastHorizontalInput) > 0.01f;
    public Vector2 LocalFootPosition => new Vector2(
        transform.localPosition.x,
        transform.localPosition.y - footOffset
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
        float currentFootHeight = currentPosition.y - footOffset;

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
            float previousHeadHeight = currentPosition.y + headOffset;
            float nextHeadHeight = nextCenterHeight + headOffset;

            if (verticalVelocity > 0f && TryFindCeiling(
                    currentPosition.x,
                    previousHeadHeight,
                    nextHeadHeight,
                    out float ceilingHeight))
            {
                currentPosition.y = ceilingHeight - headOffset;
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
        PaperLinePlatform[] platforms =
            transform.parent.GetComponentsInChildren<PaperLinePlatform>();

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
        PaperLinePlatform[] platforms =
            transform.parent.GetComponentsInChildren<PaperLinePlatform>();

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

    private void TryAccumulateSupport(
        PaperLinePlatform platform,
        float localX,
        float minimumHeight,
        float maximumHeight,
        ref float supportHeight)
    {
        if (!platform.TryGetSupportAtX(
                localX,
                out float candidateHeight,
                out float slopeAngle,
                out _) ||
            slopeAngle > maximumWalkableSlopeAngle ||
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
        if (!platform.TryGetSupportAtX(
                localX,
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
