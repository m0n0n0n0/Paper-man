using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class PaperDrawZone : MonoBehaviour
{
    [SerializeField] private Vector2 startPoint;
    [SerializeField] private Vector2 endPoint;
    [SerializeField] private float halfWidth = 0.04f;
    [SerializeField] private float startTolerance = 0.2f;
    [SerializeField] private Color guideColor =
        new Color(0.8f, 0.9f, 1f, 0.45f);

    private LineRenderer lineRenderer;
    private static Material fallbackMaterial;

    public bool Contains(Vector2 point)
    {
        Vector2 direction = endPoint - startPoint;
        float lengthSquared = direction.sqrMagnitude;

        if (lengthSquared <= 0.0001f)
        {
            return false;
        }

        float t = Mathf.Clamp01(
            Vector2.Dot(point - startPoint, direction) / lengthSquared
        );
        Vector2 nearestPoint = startPoint + direction * t;
        return Vector2.Distance(point, nearestPoint) <= halfWidth;
    }

    public bool CanBegin(Vector2 drawPoint, Vector2 paperFootPoint)
    {
        return Vector2.Distance(drawPoint, startPoint) <= startTolerance &&
            Vector2.Distance(paperFootPoint, startPoint) <= startTolerance;
    }

    public void Configure(Vector2 start, Vector2 end)
    {
        startPoint = start;
        endPoint = end;
        startTolerance = 0.2f;
        RefreshGuide();
    }

    private void Awake()
    {
        RefreshGuide();
    }

    private void OnValidate()
    {
        RefreshGuide();
    }

    private void RefreshGuide()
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
        lineRenderer.SetPosition(
            0,
            new Vector3(startPoint.x, startPoint.y, -0.015f)
        );
        lineRenderer.SetPosition(
            1,
            new Vector3(endPoint.x, endPoint.y, -0.015f)
        );
        lineRenderer.startWidth = halfWidth * 2f;
        lineRenderer.endWidth = halfWidth * 2f;
        lineRenderer.startColor = guideColor;
        lineRenderer.endColor = guideColor;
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
}
