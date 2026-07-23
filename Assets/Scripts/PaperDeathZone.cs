using System.Collections.Generic;
using UnityEngine;

public class PaperDeathZone : MonoBehaviour
{
    [SerializeField] private Vector2[] points;

    public IReadOnlyList<Vector2> Points => points;

    public void Configure(IList<Vector2> sourcePoints)
    {
        if (sourcePoints == null || sourcePoints.Count < 3)
        {
            points = new Vector2[0];
            return;
        }

        points = new Vector2[sourcePoints.Count];
        for (int index = 0; index < sourcePoints.Count; index++)
        {
            points[index] = sourcePoints[index];
        }
    }

    public bool Contains(Vector2 point)
    {
        if (points == null || points.Length < 3)
        {
            return false;
        }

        bool inside = false;
        int previousIndex = points.Length - 1;
        for (int index = 0; index < points.Length; index++)
        {
            Vector2 current = points[index];
            Vector2 previous = points[previousIndex];
            bool crosses = (current.y > point.y) !=
                           (previous.y > point.y);
            if (crosses)
            {
                float intersectionX = previous.x +
                    (point.y - previous.y) *
                    (current.x - previous.x) /
                    (current.y - previous.y);
                if (point.x < intersectionX)
                {
                    inside = !inside;
                }
            }

            previousIndex = index;
        }

        return inside;
    }
}
