using UnityEngine;

public class PaperSurfaceArea : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool rotatePaperOnEnter;

    public Transform SpawnPoint => spawnPoint;
    public bool RotatePaperOnEnter => rotatePaperOnEnter;
    public bool HasDeathZone =>
        GetComponentInChildren<PaperDeathZone>(true) != null;

    public bool IsInsideDeathZone(Vector3 worldPoint)
    {
        PaperDrawableSurface surface = GetComponent<PaperDrawableSurface>();
        if (surface == null || surface.SurfaceFrame == null)
        {
            return false;
        }

        Vector3 localPoint =
            surface.SurfaceFrame.InverseTransformPoint(worldPoint);
        Vector2 surfacePoint = new Vector2(localPoint.x, localPoint.z);

        PaperDeathZone[] zones =
            GetComponentsInChildren<PaperDeathZone>(true);
        foreach (PaperDeathZone zone in zones)
        {
            if (zone != null && zone.Contains(surfacePoint))
            {
                return true;
            }
        }

        return false;
    }
}
