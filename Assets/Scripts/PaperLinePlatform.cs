using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class PaperLinePlatform : MonoBehaviour
{
    [SerializeField] private Vector2 startPoint = new Vector2(-0.5f, 0f);
    [SerializeField] private Vector2 endPoint = new Vector2(0.5f, 0f);
    [SerializeField] private float lineWidth = 0.04f;

    private LineRenderer lineRenderer;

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

    public bool TryGetHeightAtX(float surfaceLocalX, out float height)
    {
        height = 0f;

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

        float t = (surfaceLocalX - start.x) / deltaX;

        if (t < 0f || t > 1f)
        {
            return false;
        }

        height = Mathf.Lerp(start.y, end.y, t);
        return true;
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
            return;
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

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.black;
        Gizmos.DrawLine(
            transform.TransformPoint(new Vector3(startPoint.x, startPoint.y, 0f)),
            transform.TransformPoint(new Vector3(endPoint.x, endPoint.y, 0f))
        );
    }
}
