using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class PaperPlaneMover : MonoBehaviour
{
    public event System.Action Jumped;

    [Tooltip("纸人基础水平移动速度；在此处或场景实例 Inspector 中调整。")]
    [SerializeField] private float moveSpeed = 1.8f;
    [SerializeField] private float jumpVelocity = 2f;
    [SerializeField] private float gravity = -5f;
    [SerializeField] private float maximumFallSpeed = -6f;
    [SerializeField] private float footOffset = 0.22f;
    [SerializeField] private float headOffset = 0.22f;
    [SerializeField, Tooltip("找不到 Visual_LimbModel 时使用的纸面水平碰撞中心偏移。")]
    private float collisionCenterOffset;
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
    private Transform movementSpace;
    private Transform respawnParent;
    private Transform activeSurfaceParent;
    private PaperSurfaceArea activeSurfaceArea;
    private Transform collisionVisualRoot;
    private float lastHorizontalInput;
    private Quaternion initialSurfaceLocalRotation;

    public bool InputEnabled => inputEnabled && !transitionLocked && !resourceLocked;
    public float HorizontalLimit => movementHalfExtents.x;
    public float VerticalLimit => movementHalfExtents.y;
    public float SurfaceDepth => surfaceDepth;
    public bool IsGrounded => isGrounded;
    public bool IsMoving => InputEnabled && Mathf.Abs(lastHorizontalInput) > 0.01f;
    public Transform ActiveSurface => activeSurfaceParent;
    public Transform MovementSpace => movementSpace;
    public Vector2 LocalFootPosition
    {
        get
        {
            Vector3 localPosition = ToMovementSpace(transform.position);
            return new Vector2(
                localPosition.x,
                localPosition.z - footOffset
            );
        }
    }

    private void Awake()
    {
        initialSurfaceLocalRotation = transform.localRotation;
        collisionVisualRoot = FindChildRecursive(
            transform,
            "Visual_LimbModel"
        );
        movementSpace = transform.parent;
        activeSurfaceParent = ResolveSurfaceTransform(movementSpace);
        respawnParent = movementSpace;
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
        surfaceDepth = ToMovementSpace(transform.position).y;
    }

    private void Start()
    {
        SnapToSupportAtCurrentPosition();
    }

    private void Update()
    {
        if (movementSpace == null)
        {
            return;
        }

        RefreshActiveSurfaceArea();
        Vector3 currentPosition = ToMovementSpace(transform.position);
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
            Jumped?.Invoke();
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
        transform.position = movementSpace.TransformPoint(currentPosition);
        RefreshContinuousSurfaceAtWorldPosition();

        bool hasAuthoredDeathZone = activeSurfaceArea != null &&
            activeSurfaceArea.HasDeathZone;
        if (hasAuthoredDeathZone &&
            activeSurfaceArea.IsInsideDeathZone(transform.position))
        {
            Respawn();
        }
        else if (!hasAuthoredDeathZone && currentPosition.z < fallResetY)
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
        respawnParent = movementSpace;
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
        Transform currentParent = transform.parent;
        if (currentParent != null && currentParent != movementSpace)
        {
            movementSpace = currentParent;
            activeSurfaceParent = ResolveSurfaceTransform(currentParent);
            activeSurfaceArea = null;
        }

        RefreshActiveSurfaceArea(true);
        if (activeSurfaceArea == null ||
            activeSurfaceArea.SpawnPoint == null)
        {
            respawnParent = movementSpace;
            respawnLocalPosition = ToMovementSpace(transform.position);
        }

        surfaceDepth = ToMovementSpace(transform.position).y;
        verticalVelocity = 0f;
        isGrounded = false;
        SnapToSupportAtCurrentPosition();
    }

    public void EnterSurface(
        Transform surface,
        Vector3 worldPosition,
        bool alignToSurface = false,
        Vector3 targetLocalEulerAngles = default)
    {
        PaperDrawableSurface drawableSurface = ResolveSurface(surface);
        if (drawableSurface == null || drawableSurface.SurfaceFrame == null)
        {
            return;
        }

        movementSpace = drawableSurface.SurfaceFrame;
        activeSurfaceParent = drawableSurface.transform;
        transform.SetParent(movementSpace, true);
        transform.position = worldPosition;
        if (alignToSurface)
        {
            transform.localRotation = Quaternion.Euler(
                targetLocalEulerAngles
            ) * initialSurfaceLocalRotation;
        }
        activeSurfaceArea = null;
        surfaceDepth = ToMovementSpace(worldPosition).y;
        verticalVelocity = 0f;
        isGrounded = false;
        lastHorizontalInput = 0f;

        RefreshActiveSurfaceArea(true);
        if (activeSurfaceArea == null || activeSurfaceArea.SpawnPoint == null)
        {
            respawnParent = movementSpace;
            respawnLocalPosition = ToMovementSpace(worldPosition);
        }

        SnapToSupportAtCurrentPosition();
    }

    public void SetActiveSurface(Transform surface)
    {
        PaperDrawableSurface drawableSurface = ResolveSurface(surface);
        Transform resolvedSurface = drawableSurface != null
            ? drawableSurface.transform
            : surface;
        if (resolvedSurface == null || resolvedSurface == activeSurfaceParent)
        {
            return;
        }

        activeSurfaceParent = resolvedSurface;
        activeSurfaceArea = null;
        RefreshActiveSurfaceArea(true);
    }

    private void RefreshActiveSurfaceArea(bool force = false)
    {
        if (activeSurfaceParent == null)
        {
            activeSurfaceParent = ResolveSurfaceTransform(transform.parent);
        }

        PaperSurfaceArea resolvedArea = activeSurfaceParent != null
            ? activeSurfaceParent.GetComponent<PaperSurfaceArea>()
            : null;
        if (!force && resolvedArea == activeSurfaceArea)
        {
            return;
        }

        activeSurfaceArea = resolvedArea;

        if (activeSurfaceArea == null ||
            activeSurfaceArea.SpawnPoint == null ||
            movementSpace == null)
        {
            return;
        }

        respawnParent = movementSpace;
        respawnLocalPosition = movementSpace.InverseTransformPoint(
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
        float collisionCenterX = ResolveCollisionCenterX(localX);
        PaperLinePlatform[] platforms = GetSupportPlatforms();

        foreach (PaperLinePlatform platform in platforms)
        {
            TryAccumulateSupport(
                platform,
                collisionCenterX - collisionHalfWidth,
                minimumHeight,
                maximumHeight,
                ref supportHeight
            );
            TryAccumulateSupport(
                platform,
                collisionCenterX,
                minimumHeight,
                maximumHeight,
                ref supportHeight
            );
            TryAccumulateSupport(
                platform,
                collisionCenterX + collisionHalfWidth,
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
        float collisionCenterX = ResolveCollisionCenterX(localX);
        PaperLinePlatform[] platforms = GetSupportPlatforms();

        foreach (PaperLinePlatform platform in platforms)
        {
            TryAccumulateCeiling(
                platform,
                collisionCenterX - collisionHalfWidth,
                minimumHeight,
                maximumHeight,
                ref ceilingHeight
            );
            TryAccumulateCeiling(
                platform,
                collisionCenterX,
                minimumHeight,
                maximumHeight,
                ref ceilingHeight
            );
            TryAccumulateCeiling(
                platform,
                collisionCenterX + collisionHalfWidth,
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
        float collisionCenterX = ResolveCollisionCenterX(localX);
        PaperLinePlatform[] platforms = GetSupportPlatforms();

        foreach (PaperLinePlatform platform in platforms)
        {
            TryAccumulateSteepSupport(
                platform,
                collisionCenterX - collisionHalfWidth,
                minimumHeight,
                maximumHeight,
                ref steepSupportHeight,
                ref downhillDirection
            );
            TryAccumulateSteepSupport(
                platform,
                collisionCenterX,
                minimumHeight,
                maximumHeight,
                ref steepSupportHeight,
                ref downhillDirection
            );
            TryAccumulateSteepSupport(
                platform,
                collisionCenterX + collisionHalfWidth,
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
        if (activeSurfaceParent == null || movementSpace == null)
        {
            return new PaperLinePlatform[0];
        }

        List<PaperLinePlatform> result = new List<PaperLinePlatform>();
        PaperDrawableSurface activeSurface =
            activeSurfaceParent.GetComponent<PaperDrawableSurface>();
        List<PaperDrawableSurface> surfaces =
            new List<PaperDrawableSurface>();
        if (activeSurface != null)
        {
            activeSurface.CollectContinuousSurfaces(surfaces);
        }

        if (surfaces.Count == 0)
        {
            PaperLinePlatform[] fallbackPlatforms =
                activeSurfaceParent.GetComponentsInChildren<PaperLinePlatform>(
                    true
                );
            AddSupportPlatforms(fallbackPlatforms, result);
            return result.ToArray();
        }

        foreach (PaperDrawableSurface surface in surfaces)
        {
            PaperLinePlatform[] localPlatforms =
                surface.GetComponentsInChildren<PaperLinePlatform>(true);
            AddSupportPlatforms(localPlatforms, result);
        }

        return result.ToArray();
    }

    private void ClampToDrawableSurface(ref Vector3 localPosition)
    {
        if (activeSurfaceParent == null || movementSpace == null)
        {
            return;
        }

        PaperDrawableSurface surface =
            activeSurfaceParent.GetComponent<PaperDrawableSurface>();
        if (surface == null)
        {
            return;
        }

        Vector3 worldPoint = movementSpace.TransformPoint(localPosition);
        Vector3 clampedWorldPoint =
            surface.ClampWorldPointToContinuousGroup(worldPoint);
        localPosition = movementSpace.InverseTransformPoint(clampedWorldPoint);
    }

    private void AddSupportPlatforms(
        PaperLinePlatform[] platforms,
        List<PaperLinePlatform> result)
    {
        foreach (PaperLinePlatform platform in platforms)
        {
            if (platform == null || result.Contains(platform))
            {
                continue;
            }

            platform.SetSupportSpace(movementSpace);
            result.Add(platform);
        }
    }

    private void RefreshContinuousSurfaceAtWorldPosition()
    {
        if (activeSurfaceParent == null)
        {
            return;
        }

        PaperDrawableSurface activeSurface =
            activeSurfaceParent.GetComponent<PaperDrawableSurface>();
        if (activeSurface == null ||
            activeSurface.ContainsWorldProjection(transform.position))
        {
            return;
        }

        List<PaperDrawableSurface> surfaces =
            new List<PaperDrawableSurface>();
        activeSurface.CollectContinuousSurfaces(surfaces);
        foreach (PaperDrawableSurface surface in surfaces)
        {
            if (surface == null || surface == activeSurface ||
                surface.SurfaceFrame == null ||
                !surface.ContainsWorldProjection(transform.position))
            {
                continue;
            }

            Vector3 worldPosition = transform.position;
            movementSpace = surface.SurfaceFrame;
            activeSurfaceParent = surface.transform;
            transform.SetParent(movementSpace, true);
            transform.position = worldPosition;
            surfaceDepth = ToMovementSpace(worldPosition).y;
            activeSurfaceArea = null;
            RefreshActiveSurfaceArea(true);
            return;
        }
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
            (!platform.UsesFreeDrawnSupport &&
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
        if (platform.UsesFreeDrawnSupport ||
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
        if (respawnParent != null)
        {
            transform.position = respawnParent.TransformPoint(
                respawnLocalPosition
            );
        }
        surfaceDepth = respawnLocalPosition.y;
        verticalVelocity = 0f;
        isGrounded = false;
        lastHorizontalInput = 0f;
        SnapToSupportAtCurrentPosition();
    }

    private void SnapToSupportAtCurrentPosition()
    {
        if (movementSpace == null)
        {
            return;
        }

        Vector3 currentPosition = ToMovementSpace(transform.position);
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
        transform.position = movementSpace.TransformPoint(currentPosition);
        verticalVelocity = 0f;
        isGrounded = true;
    }

    private void OnDrawGizmosSelected()
    {
        Transform gizmoSpace = movementSpace != null
            ? movementSpace
            : transform.parent;
        if (gizmoSpace == null)
        {
            return;
        }

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(
            gizmoSpace.TransformPoint(respawnLocalPosition),
            0.06f
        );
    }

    private Vector3 ToMovementSpace(Vector3 worldPosition)
    {
        return movementSpace != null
            ? movementSpace.InverseTransformPoint(worldPosition)
            : transform.localPosition;
    }

    private float ResolveCollisionCenterX(float requestedRootX)
    {
        if (collisionVisualRoot == null || movementSpace == null)
        {
            return requestedRootX + collisionCenterOffset;
        }

        float currentRootX = ToMovementSpace(transform.position).x;
        float currentVisualX = ToMovementSpace(collisionVisualRoot.position).x;
        return requestedRootX + currentVisualX - currentRootX;
    }

    private static Transform FindChildRecursive(
        Transform parent,
        string childName)
    {
        Transform[] children = parent.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child != null && child.name == childName)
            {
                return child;
            }
        }

        return null;
    }

    private static Transform ResolveSurfaceTransform(Transform candidate)
    {
        PaperDrawableSurface surface = ResolveSurface(candidate);
        return surface != null ? surface.transform : candidate;
    }

    private static PaperDrawableSurface ResolveSurface(Transform candidate)
    {
        if (candidate == null)
        {
            return null;
        }

        PaperDrawableSurface direct =
            candidate.GetComponent<PaperDrawableSurface>();
        return direct != null
            ? direct
            : candidate.GetComponentInParent<PaperDrawableSurface>();
    }

}
