using UnityEngine;
using UnityEngine.InputSystem;

public class PaperPlaneMover : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 1.2f;
    [SerializeField] private float gravity = -5f;
    [SerializeField] private float maximumFallSpeed = -6f;
    [SerializeField] private float footOffset = 0.22f;
    [SerializeField] private float maximumStepHeight = 0.12f;
    [SerializeField] private float groundSnapDistance = 0.08f;
    [SerializeField] private float fallResetY = -1.6f;
    [SerializeField] private Vector3 respawnLocalPosition =
        new Vector3(-0.7f, -0.9f, -0.04f);
    [SerializeField] private Vector2 movementHalfExtents =
        new Vector2(0.88f, 1.1f);
    [SerializeField] private bool inputEnabled;
    [SerializeField] private bool isGrounded;

    private float surfaceDepth;
    private float verticalVelocity;
    private bool movementLocked;
    private Transform respawnParent;

    public bool InputEnabled => inputEnabled && !movementLocked;
    public float HorizontalLimit => movementHalfExtents.x;
    public float VerticalLimit => movementHalfExtents.y;
    public float SurfaceDepth => surfaceDepth;
    public bool IsGrounded => isGrounded;

    private void Awake()
    {
        respawnParent = transform.parent;
        surfaceDepth = transform.localPosition.z;
    }

    private void Update()
    {
        if (transform.parent == null)
        {
            return;
        }

        Vector3 currentPosition = transform.localPosition;
        float horizontalInput = ReadHorizontalInput();
        float targetX = currentPosition.x +
            horizontalInput * moveSpeed * Time.deltaTime;
        float currentFootHeight = currentPosition.y - footOffset;

        if (isGrounded && TryFindSupport(
                targetX,
                currentFootHeight - groundSnapDistance,
                currentFootHeight + maximumStepHeight,
                out float walkingSupportHeight))
        {
            currentPosition.x = targetX;
            currentPosition.y = walkingSupportHeight + footOffset;
            currentPosition.z = surfaceDepth;
            verticalVelocity = 0f;
        }
        else
        {
            isGrounded = false;
            currentPosition.x = targetX;

            float previousFootHeight = currentPosition.y - footOffset;
            verticalVelocity = Mathf.Max(
                verticalVelocity + gravity * Time.deltaTime,
                maximumFallSpeed
            );

            float nextCenterHeight = currentPosition.y +
                verticalVelocity * Time.deltaTime;
            float nextFootHeight = nextCenterHeight - footOffset;

            if (verticalVelocity <= 0f && TryFindSupport(
                    currentPosition.x,
                    nextFootHeight - groundSnapDistance,
                    previousFootHeight + groundSnapDistance,
                    out float fallingSupportHeight))
            {
                currentPosition.y = fallingSupportHeight + footOffset;
                verticalVelocity = 0f;
                isGrounded = true;
            }
            else
            {
                currentPosition.y = nextCenterHeight;
            }

            currentPosition.z = surfaceDepth;
        }

        transform.localPosition = currentPosition;

        if (transform.localPosition.y < fallResetY)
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
        movementLocked = locked;
    }

    public void SetCheckpoint(Vector3 localPosition)
    {
        respawnParent = transform.parent;
        respawnLocalPosition = localPosition;
    }

    private float ReadHorizontalInput()
    {
        if (!InputEnabled || Keyboard.current == null)
        {
            return 0f;
        }

        float horizontal = 0f;

        if (Keyboard.current.aKey.isPressed) horizontal -= 1f;
        if (Keyboard.current.dKey.isPressed) horizontal += 1f;

        return horizontal;
    }

    private bool TryFindSupport(
        float localX,
        float minimumHeight,
        float maximumHeight,
        out float supportHeight)
    {
        supportHeight = float.NegativeInfinity;
        PaperLinePlatform[] platforms =
            transform.parent.GetComponentsInChildren<PaperLinePlatform>();

        foreach (PaperLinePlatform platform in platforms)
        {
            if (!platform.TryGetHeightAtX(localX, out float candidateHeight))
            {
                continue;
            }

            if (candidateHeight < minimumHeight ||
                candidateHeight > maximumHeight)
            {
                continue;
            }

            supportHeight = Mathf.Max(supportHeight, candidateHeight);
        }

        return !float.IsNegativeInfinity(supportHeight);
    }

    private void Respawn()
    {
        if (respawnParent != null && transform.parent != respawnParent)
        {
            transform.SetParent(respawnParent, false);
        }

        transform.localPosition = respawnLocalPosition;
        surfaceDepth = respawnLocalPosition.z;
        verticalVelocity = 0f;
        isGrounded = false;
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
