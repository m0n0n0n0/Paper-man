using UnityEngine;

public class WallWalker : MonoBehaviour
{
    public float gravity = 10f;
    public float moveSpeed = 4f;
    public float jumpForce = 7f;

    public float fallThresholdY = 0f;
    public float spawnY = 10f;

    public static bool isActive = false;

    private float velocity = 0f;
    private float radius;

    void Start()
    {
        Vector3 pos = transform.position;
        pos.z = 7.9f;
        transform.position = pos;

        SphereCollider sc = GetComponent<SphereCollider>();
        radius = sc != null ? sc.radius : 0.2f;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
            isActive = !isActive;

        if (isActive)
        {
            // 左右
            float h = 0;
            if (Input.GetKey(KeyCode.A)) h = -1;
            if (Input.GetKey(KeyCode.D)) h = 1;
            transform.position += Vector3.right * h * moveSpeed * Time.deltaTime;

            // 跳跃（只在按下的瞬间触发一次，用 GetKeyDown）
            if (Input.GetKeyDown(KeyCode.W) && IsGrounded())
                velocity = jumpForce;

            // S 踩空
            if (Input.GetKeyDown(KeyCode.S))
            {
                transform.position += Vector3.down * 0.3f;
                velocity = -1f;
            }

            // 重力（始终作用）
            velocity -= gravity * Time.deltaTime;
            transform.position += Vector3.up * velocity * Time.deltaTime;

            // 落地吸附——只在向下落时执行
            if (velocity <= 0)
                SnapToPlatform();
        }
        else
        {
            if (IsGrounded())
                velocity = 0f;
            else
            {
                velocity -= gravity * Time.deltaTime;
                transform.position += Vector3.up * velocity * Time.deltaTime;
            }
        }

        if (transform.position.y <= fallThresholdY)
            Respawn();
    }

    void Respawn()
    {
        GameObject wall = GameObject.Find("Wall");
        Transform parent = wall != null ? wall.transform : null;

        GameObject newWalker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        newWalker.name = "WallWalker";
        newWalker.transform.position = new Vector3(0, spawnY, 7.9f);
        newWalker.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
        DestroyImmediate(newWalker.GetComponent<Collider>());
        SphereCollider sc = newWalker.AddComponent<SphereCollider>();
        sc.radius = 0.2f;
        newWalker.AddComponent<WallWalker>();

        Renderer r = newWalker.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = Color.red;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.red * 1.5f);
            r.material = mat;
        }

        if (parent != null)
            newWalker.transform.SetParent(parent, true);

        isActive = true;
        DestroyImmediate(gameObject);
    }

    bool IsGrounded()
    {
        Ray ray = new Ray(transform.position, Vector3.down);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, radius + 0.3f))
        {
            if (hit.collider.gameObject.name.StartsWith("Path_"))
            {
                Vector3 pos = transform.position;
                pos.y = hit.point.y + radius;
                transform.position = pos;
                return true;
            }
        }
        return false;
    }

    void SnapToPlatform()
    {
        Ray ray = new Ray(transform.position, Vector3.down);
        RaycastHit hit;
        float dist = radius + 0.5f;
        if (Physics.Raycast(ray, out hit, dist) &&
            hit.collider.gameObject.name.StartsWith("Path_"))
        {
            Vector3 pos = transform.position;
            pos.y = hit.point.y + radius;
            transform.position = pos;
            velocity = Mathf.Max(velocity, 0f);
        }
    }
}
