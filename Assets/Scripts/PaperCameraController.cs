using UnityEngine;
using UnityEngine.InputSystem;

public class PaperCameraController : MonoBehaviour
{
    [SerializeField] private float lookSensitivity = 0.08f;
    [SerializeField] private float pitchLimit = 35f;

    private Quaternion initialRotation;
    private float yaw;
    private float pitch;

    private void Awake()
    {
        initialRotation = transform.localRotation;
        Vector3 euler = initialRotation.eulerAngles;
        yaw = NormalizeAngle(euler.y);
        pitch = NormalizeAngle(euler.x);
    }

    private void OnEnable()
    {
        if (initialRotation == Quaternion.identity)
        {
            initialRotation = transform.localRotation;
        }
    }

    private void Update()
    {
        if (Mouse.current == null)
        {
            return;
        }

        Vector2 delta = Mouse.current.delta.ReadValue();
        yaw += delta.x * lookSensitivity;
        pitch = Mathf.Clamp(pitch - delta.y * lookSensitivity,
            -pitchLimit, pitchLimit);
        transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;
        return angle > 180f ? angle - 360f : angle;
    }
}
