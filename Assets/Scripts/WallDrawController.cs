using UnityEngine;
using System.Collections.Generic;

public class WallDrawController : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public Transform wallTransform;

    [Header("Drawing")]
    public Material pathMaterial;
    public KeyCode drawModKey = KeyCode.F;
    public KeyCode clearKey = KeyCode.Q;

    [Header("Path Properties")]
    public float segmentSpacing = 0.3f;
    public float segmentWidth = 0.5f;
    public float segmentHeight = 0.08f;
    public float segmentDepth = 0.3f;       // 往 Z 正方向突出墙面的深度
    public float wallSurfaceZ = 7.9f;       // 墙表面 Z 坐标

    private List<GameObject> segments = new List<GameObject>();
    private Vector3 lastPoint;

    void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (pathMaterial == null)
        {
            pathMaterial = new Material(Shader.Find("Standard"));
            pathMaterial.color = Color.green;
            pathMaterial.EnableKeyword("_EMISSION");
            pathMaterial.SetColor("_EmissionColor", Color.green * 1.5f);
        }
        if (wallTransform == null)
        {
            GameObject w = GameObject.Find("Wall");
            if (w != null) wallTransform = w.transform;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(clearKey)) ClearPath();

        if (Input.GetMouseButton(0) && Input.GetKey(drawModKey))
            DrawOnWall();
        else
            lastPoint = Vector3.zero;
    }

    void DrawOnWall()
    {
        if (wallTransform == null) return;

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, 100f);

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.gameObject == wallTransform.gameObject)
            {
                Vector3 wallPoint = hit.point;

                if (lastPoint == Vector3.zero ||
                    Vector3.Distance(wallPoint, lastPoint) > segmentSpacing)
                {
                    AddSegment(wallPoint);
                    lastPoint = wallPoint;
                }
                break;
            }
        }
    }

    void AddSegment(Vector3 wallWorldPos)
    {
        // 把路径方块放在墙表面（齐平）
        Vector3 pos = wallWorldPos;
        pos.z = wallSurfaceZ;

        GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        seg.name = "Path_" + segments.Count;
        seg.transform.position = pos;
        seg.transform.localScale = new Vector3(segmentWidth, segmentHeight, segmentDepth);

        // 保留碰撞箱！让 WallWalker 能踩上去
        Renderer r = seg.GetComponent<Renderer>();
        if (r != null) r.material = pathMaterial;

        // 设为 Scene2Only 层确保它不会干扰主场景射线
        // 或者用默认层，让 WallWalker 能检测到

        segments.Add(seg);
    }

    void ClearPath()
    {
        foreach (GameObject seg in segments)
        {
            if (seg != null) DestroyImmediate(seg);
        }
        segments.Clear();
    }
}
