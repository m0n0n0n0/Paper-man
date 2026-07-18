using UnityEngine;
using UnityEngine.InputSystem;

public class PaperPlaneMover : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 1.2f;
    [SerializeField] private Vector2 movementHalfExtents = new Vector2(0.9f, 1.2f);
    [SerializeField] private bool inputEnabled;

    private float surfaceDepth;
    private bool movementLocked;

    public bool InputEnabled => inputEnabled && !movementLocked;
    public float HorizontalLimit => movementHalfExtents.x;
    public float VerticalLimit => movementHalfExtents.y;
    public float SurfaceDepth => surfaceDepth;

    private void Awake()
    {
        surfaceDepth = transform.localPosition.z;
    }

    private void Update()
    {
        if (!InputEnabled || Keyboard.current == null)
        {
            return;
        }

        float horizontal = 0f;
        float vertical = 0f;

        if (Keyboard.current.aKey.isPressed) horizontal -= 1f;
        if (Keyboard.current.dKey.isPressed) horizontal += 1f;
        if (Keyboard.current.sKey.isPressed) vertical -= 1f;
        if (Keyboard.current.wKey.isPressed) vertical += 1f;

        Vector2 input = Vector2.ClampMagnitude(
            new Vector2(horizontal, vertical),
            1f
        );

        Vector3 nextLocalPosition = transform.localPosition;
        nextLocalPosition.x += input.x * moveSpeed * Time.deltaTime;
        nextLocalPosition.y += input.y * moveSpeed * Time.deltaTime;

        nextLocalPosition.x = Mathf.Clamp(
            nextLocalPosition.x,
            -movementHalfExtents.x,
            movementHalfExtents.x
        );

        nextLocalPosition.y = Mathf.Clamp(
            nextLocalPosition.y,
            -movementHalfExtents.y,
            movementHalfExtents.y
        );

        nextLocalPosition.z = surfaceDepth;
        transform.localPosition = nextLocalPosition;
    }

    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
    }

    public void SetMovementLocked(bool locked)
    {
        movementLocked = locked;
    }
}
