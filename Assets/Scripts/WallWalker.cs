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
    private float halfWall = 5.5f;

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
            float h = 0;
            if (Input.GetKey(KeyCode.A)) h = -1;
            if (Input.GetKey(KeyCode.D)) h = 1;
            transform.position += Vector3.right * h * moveSpeed * Time.deltaTime;

            if (Input.GetKeyDown(KeyCode.W) && IsGrounded())
                velocity = jumpForce;

            if (Input.GetKeyDown(KeyCode.S))
            {
                transform.position += Vector3.down * 0.3f;
                velocity = -1f;
            }

            velocity -= gravity * Time.deltaTime;
            transform.position += Vector3.up * velocity * Time.deltaTime;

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

        // 空气墙：左右不超出墙面边界
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, -halfWall, halfWall);
        transform.position = p;

        if (transform.position.y <= fallThresholdY)
            Respawn();
    }

    void Respawn()
    {
        GameObject wall = GameObject.Find("Wall");
        Transform parent = wall != null ? wall.transform : null;

        isActive = true;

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
