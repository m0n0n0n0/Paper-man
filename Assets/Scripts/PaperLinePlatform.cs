using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class PaperLinePlatform : MonoBehaviour
{
    [SerializeField] private Vector2 startPoint = new Vector2(-0.5f, 0f);
    [SerializeField] private Vector2 endPoint = new Vector2(0.5f, 0f);
    [SerializeField] private Vector2[] routePoints;
    [SerializeField] private float lineWidth = 0.04f;

    private LineRenderer lineRenderer;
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

        float t = (surfaceLocalX - start.x) / deltaX;

        if (t < 0f || t > 1f)
        {
            return false;
        }

        height = Mathf.Lerp(start.y, end.y, t);
        slopeAngle = Mathf.Abs(
            Mathf.Atan2(end.y - start.y, deltaX) * Mathf.Rad2Deg
        );
        downhillDirection = end.y > start.y ? -1f : 1f;
        return true;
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

    public void SetLineColor(Color color)
    {
        RefreshRenderer();
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;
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
