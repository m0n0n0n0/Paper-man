using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class PaperLinePlatform : MonoBehaviour
{
    [SerializeField] private Vector2 startPoint = new Vector2(-0.5f, 0f);
    [SerializeField] private Vector2 endPoint = new Vector2(0.5f, 0f);
    [SerializeField] private Vector2[] routePoints;
    [SerializeField] private float lineWidth = 0.04f;
    [SerializeField] private bool isFreeDrawnPath;

    private LineRenderer lineRenderer;
    private readonly List<Vector2> runtimePoints = new List<Vector2>();
    private Transform supportSpaceOverride;
    private bool runtimePathConfigured;
    private static Material fallbackMaterial;

    private void Awake()
    {
        LoadAuthoredRoute();
        RefreshRenderer();
    }

    private void Reset()
    {
        RefreshRenderer();
    }

    private void OnValidate()
    {
        LoadAuthoredRoute();
        RefreshRenderer();
    }

    public void Configure(Vector2 start, Vector2 end)
    {
        runtimePathConfigured = true;
        startPoint = start;
        endPoint = end;
        if (runtimePoints.Count >= 2)
        {
            runtimePoints[runtimePoints.Count - 1] = end;
        }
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

        List<Vector2> points = GetSurfacePoints();
        bool found = false;
        float bestHeight = float.NegativeInfinity;
        float bestDistance = float.PositiveInfinity;
        for (int index = 0; index < points.Count - 1; index++)
        {
            Vector2 start = points[index];
            Vector2 end = points[index + 1];
            float deltaX = end.x - start.x;
            if (Mathf.Abs(deltaX) < 0.0001f)
            {
                continue;
            }

            float t = (surfaceLocalX - start.x) / deltaX;
            if (t < 0f || t > 1f)
            {
                continue;
            }

            float candidateHeight = Mathf.Lerp(start.y, end.y, t);
            float candidateDistance = float.IsNaN(referenceHeight)
                ? -candidateHeight
                : Mathf.Abs(candidateHeight - referenceHeight);
            if (found && candidateDistance > bestDistance)
            {
                continue;
            }

            bestDistance = candidateDistance;
            bestHeight = candidateHeight;
            height = candidateHeight;
            slopeAngle = Mathf.Abs(
                Mathf.Atan2(end.y - start.y, deltaX) * Mathf.Rad2Deg
            );
            downhillDirection = end.y > start.y ? -1f : 1f;
            found = true;
        }

        return found;
    }

    private Vector2 ToSurfacePoint(Vector2 lineLocalPoint)
    {
        Vector3 worldPoint = transform.TransformPoint(
            new Vector3(lineLocalPoint.x, 0f, lineLocalPoint.y)
        );
        Transform supportRoot = GetSupportSpaceRoot();
        if (supportRoot == null)
        {
            return lineLocalPoint;
        }

        Vector3 surfacePoint = supportRoot.InverseTransformPoint(worldPoint);
        return new Vector2(surfacePoint.x, surfacePoint.z);
    }

    private Transform GetSupportSpaceRoot()
    {
        if (supportSpaceOverride != null)
        {
            return supportSpaceOverride;
        }

        PaperPhysicsSpace physicsSpace =
            GetComponentInParent<PaperPhysicsSpace>();
        if (physicsSpace != null)
        {
            return physicsSpace.transform;
        }

        if (transform.parent == null)
        {
            return null;
        }

        if (transform.parent.GetComponent<PaperDrawableSurface>() != null)
        {
            return transform.parent;
        }

        if (transform.parent.parent != null &&
            transform.parent.parent.GetComponent<PaperDrawableSurface>() != null)
        {
            return transform.parent.parent;
        }

        return transform.parent;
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
        List<Vector2> points = runtimePoints.Count >= 2
            ? runtimePoints
            : new List<Vector2> { startPoint, endPoint };
        lineRenderer.positionCount = points.Count;
        for (int index = 0; index < points.Count; index++)
        {
            lineRenderer.SetPosition(
                index,
                new Vector3(points[index].x, 0f, points[index].y)
            );
        }
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.numCapVertices = 4;
        lineRenderer.sortingOrder = 100;
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;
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

    public bool UsesFreeDrawnSupport =>
        runtimePathConfigured || isFreeDrawnPath;

    public void SetFreeDrawnPath(bool value)
    {
        isFreeDrawnPath = value;
    }

    public float LineWidth => lineWidth;

    public void SetLineWidth(float width)
    {
        lineWidth = Mathf.Max(0.0001f, width);
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
        }

        if (lineRenderer != null)
        {
            lineRenderer.startWidth = lineWidth;
            lineRenderer.endWidth = lineWidth;
        }
    }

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
            transform.TransformPoint(new Vector3(startPoint.x, 0f, startPoint.y)),
            transform.TransformPoint(new Vector3(endPoint.x, 0f, endPoint.y))
        );
    }
}
