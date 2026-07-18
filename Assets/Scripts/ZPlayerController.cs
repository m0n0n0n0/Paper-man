using UnityEngine;

public class ZPlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float jumpForce = 7f;
    public float gravity = 20f;

    private CharacterController controller;
    private float verticalVelocity;
    private Vector3 moveDir;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        if (controller == null)
            controller = gameObject.AddComponent<CharacterController>();
    }

    void Update()
    {
        // Tab 时冻结玩家
        if (WallWalker.isActive) return;

        float h = 0, v = 0;
        if (Input.GetKey(KeyCode.A)) h = -1;
        if (Input.GetKey(KeyCode.D)) h = 1;
        if (Input.GetKey(KeyCode.W)) v = 1;
        if (Input.GetKey(KeyCode.S)) v = -1;

        moveDir = new Vector3(h, 0, v).normalized;

        if (moveDir.magnitude > 0.1f)
            transform.rotation = Quaternion.LookRotation(moveDir);

        if (Input.GetKeyDown(KeyCode.Space) && controller.isGrounded)
            verticalVelocity = jumpForce;

        verticalVelocity -= gravity * Time.deltaTime;
        if (controller.isGrounded && verticalVelocity < 0)
            verticalVelocity = -1f;

        Vector3 motion = moveDir * moveSpeed + Vector3.up * verticalVelocity;
        controller.Move(motion * Time.deltaTime);
    }
}
