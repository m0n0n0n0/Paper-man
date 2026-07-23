using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class PaperLinePlatform : MonoBehaviour
{
    [SerializeField] private Vector2 startPoint = new Vector2(-0.5f, 0f);
    [SerializeField] private Vector2 endPoint = new Vector2(0.5f, 0f);
    [SerializeField] private float lineWidth = 0.04f;

    private LineRenderer lineRenderer;
    private readonly List<Vector2> runtimePoints = new List<Vector2>();
    private Transform supportSpaceOverride;
    private bool runtimePathConfigured;
    private static Material fallbackMaterial;

    private void Awake()
    {
        RefreshRenderer();
    }

    private void Reset()
    {
        RefreshRenderer();
    }

    private void OnValidate()
    {
        RefreshRenderer();
    }

    public void Configure(Vector2 start, Vector2 end)
    {
        startPoint = start;
        endPoint = end;
        RefreshRenderer();
    }

    public void Configure(IList<Vector2> points)
    {
        if (points == null || points.Count < 2)
        {
            return;
        }

        runtimePoints.Clear();
        runtimePoints.AddRange(points);
        runtimePathConfigured = true;
        startPoint = runtimePoints[0];
        endPoint = runtimePoints[runtimePoints.Count - 1];
        RefreshRenderer();
    }

    public bool TryGetSupportHeightAtX(float surfaceLocalX, out float height)
    {
        if (!TryGetSurfaceAtX(
                surfaceLocalX,
                out height,
                out _,
                out _))
        {
            return false;
        }

        height += lineWidth * 0.5f;
        return true;
    }

    public bool TryGetSupportAtX(
        float surfaceLocalX,
        out float height,
        out float slopeAngle,
        out float downhillDirection)
    {
        if (!TryGetSurfaceAtX(
                surfaceLocalX,
                out height,
                out slopeAngle,
                out downhillDirection))
        {
            return false;
        }

        height += lineWidth * 0.5f;
        return true;
    }

    public bool TryGetSupportAtX(
        float surfaceLocalX,
        float referenceHeight,
        out float height,
        out float slopeAngle,
        out float downhillDirection)
    {
        return TryGetSurfaceAtX(
            surfaceLocalX,
            referenceHeight,
            out height,
            out slopeAngle,
            out downhillDirection
        ) && AddSupportThickness(ref height);
    }

    private bool AddSupportThickness(ref float height)
    {
        height += lineWidth * 0.5f;
        return true;
    }

    public bool TryGetCeilingHeightAtX(float surfaceLocalX, out float height)
    {
        if (!TryGetHeightAtX(surfaceLocalX, out height))
        {
            return false;
        }

        height -= lineWidth * 0.5f;
        return true;
    }

    public bool TryGetHeightAtX(float surfaceLocalX, out float height)
    {
        return TryGetSurfaceAtX(
            surfaceLocalX,
            out height,
            out _,
            out _
        );
    }

    private bool TryGetSurfaceAtX(
        float surfaceLocalX,
        out float height,
        out float slopeAngle,
        out float downhillDirection)
    {
        return TryGetSurfaceAtX(
            surfaceLocalX,
            float.NaN,
            out height,
            out slopeAngle,
            out downhillDirection
        );
    }

    private bool TryGetSurfaceAtX(
        float surfaceLocalX,
        float referenceHeight,
        out float height,
        out float slopeAngle,
        out float downhillDirection)
    {
        height = 0f;
        slopeAngle = 0f;
        downhillDirection = 0f;

        if (transform.parent == null)
        {
            return false;
        }

        Vector2 start = ToSurfacePoint(startPoint);
        Vector2 end = ToSurfacePoint(endPoint);
        float deltaX = end.x - start.x;

        if (Mathf.Abs(deltaX) < 0.0001f)
        {
            return false;
        }

        return found;
    }

    private Vector2 ToSurfacePoint(Vector2 lineLocalPoint)
    {
        Vector3 worldPoint = transform.TransformPoint(
            new Vector3(lineLocalPoint.x, lineLocalPoint.y, 0f)
        );
        Vector3 surfacePoint = transform.parent.InverseTransformPoint(worldPoint);
        return new Vector2(surfacePoint.x, surfacePoint.y);
    }

    private void RefreshRenderer()
    {
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
        }

        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        if (lineRenderer.sharedMaterial == null)
        {
            lineRenderer.sharedMaterial = GetFallbackMaterial();
        }

        lineRenderer.useWorldSpace = false;
        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, new Vector3(startPoint.x, startPoint.y, 0f));
        lineRenderer.SetPosition(1, new Vector3(endPoint.x, endPoint.y, 0f));
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.numCapVertices = 4;
        lineRenderer.startColor = Color.black;
        lineRenderer.endColor = Color.black;
    }

    private List<Vector2> GetSurfacePoints()
    {
        if (runtimePoints.Count >= 2)
        {
            List<Vector2> points = new List<Vector2>(runtimePoints.Count);
            for (int index = 0; index < runtimePoints.Count; index++)
            {
                points.Add(ToSurfacePoint(runtimePoints[index]));
            }
            return points;
        }

        return new List<Vector2>
        {
            ToSurfacePoint(startPoint),
            ToSurfacePoint(endPoint)
        };
    }

    private void LoadAuthoredRoute()
    {
        runtimePathConfigured = false;
        if (routePoints == null || routePoints.Length < 2)
        {
            return;
        }

        runtimePoints.Clear();
        runtimePoints.AddRange(routePoints);
        startPoint = routePoints[0];
        endPoint = routePoints[routePoints.Length - 1];
    }

    public void SetLineColor(Color color)
    {
        RefreshRenderer();
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;
    }

    public bool BelongsToSupportSpace(Transform supportRoot)
    {
        return supportRoot != null && GetSupportSpaceRoot() == supportRoot;
    }

    public void SetSupportSpace(Transform supportRoot)
    {
        supportSpaceOverride = supportRoot;
    }

    public bool IsRuntimePath => runtimePathConfigured;

    public float AuthoredPathLength
    {
        get
        {
            Vector2 previous = startPoint;
            float length = 0f;
            if (routePoints != null && routePoints.Length >= 2)
            {
                for (int index = 0; index < routePoints.Length; index++)
                {
                    length += Vector2.Distance(previous, routePoints[index]);
                    previous = routePoints[index];
                }
                return length;
            }

            return Vector2.Distance(startPoint, endPoint);
        }
    }

    private static Material GetFallbackMaterial()
    {
        if (fallbackMaterial != null)
        {
            return fallbackMaterial;
        }

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        if (shader == null)
        {
            return null;
        }

        fallbackMaterial = new Material(shader);
        return fallbackMaterial;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.black;
        Gizmos.DrawLine(
            transform.TransformPoint(new Vector3(startPoint.x, startPoint.y, 0f)),
            transform.TransformPoint(new Vector3(endPoint.x, endPoint.y, 0f))
        );
    }
}
