using UnityEngine;

[ExecuteAlways]
public class PaperSurfaceSetup : MonoBehaviour
{
    [Header("Surface Positions (World Space)")]
    public Vector3 southWallPos = new Vector3(0.36f, 1.36f, 0.435f);
    public Vector3 eastWallPos = new Vector3(2.035f, 1.36f, 2.49f);
    public Vector3 northWallPos = new Vector3(0.36f, 1.36f, 4.575f);
    public Vector3 westWallPos = new Vector3(-1.335f, 1.36f, 2.49f);

    [Header("Surface Rotations")]
    public Vector3 southWallRot = new Vector3(0, 0, 0);
    public Vector3 eastWallRot = new Vector3(0, 90, 0);
    public Vector3 northWallRot = new Vector3(0, 180, 0);
    public Vector3 westWallRot = new Vector3(0, -90, 0);

    [Header("Portal Size")]
    public Vector3 portalSize = new Vector3(0.5f, 0.5f, 0.1f);

    [ContextMenu("Create Wall Surfaces")]
    public void CreateWallSurfaces()
    {
        CreateSurface("PaperCourse_SouthWall", southWallPos, southWallRot);
        CreateSurface("PaperCourse_EastWall", eastWallPos, eastWallRot);
        CreateSurface("PaperCourse_NorthWall", northWallPos, northWallRot);
        CreateSurface("PaperCourse_WestWall", westWallPos, westWallRot);
        Debug.Log("Wall surfaces created.");
    }

    [ContextMenu("Create All Portals")]
    public void CreateAllPortals()
    {
        // Find existing surfaces
        Transform cabinetRight = GameObject.Find("PaperCourse_Right")?.transform;
        Transform southWall = GameObject.Find("PaperCourse_SouthWall")?.transform;
        Transform eastWall = GameObject.Find("PaperCourse_EastWall")?.transform;
        Transform northWall = GameObject.Find("PaperCourse_NorthWall")?.transform;
        Transform westWall = GameObject.Find("PaperCourse_WestWall")?.transform;

        if (southWall == null)
        {
            Debug.LogWarning("PaperCourse_SouthWall not found. Create wall surfaces first.");
            return;
        }

        // CabinetRight → SouthWall (D key, right edge of cabinet)
        if (cabinetRight != null && southWall != null)
        {
            CreatePortal(cabinetRight, "Portal_ToSouthWall",
                new Vector3(0.85f, 0, -0.08f), KeyCode.D, southWall);
        }

        // SouthWall → CabinetRight (A key, left edge of south wall)
        if (southWall != null && cabinetRight != null)
        {
            CreatePortal(southWall, "Portal_ToCabinetRight",
                new Vector3(-0.85f, 0, -0.04f), KeyCode.A, cabinetRight);
        }

        // SouthWall → EastWall (D key, right edge of south wall)
        if (southWall != null && eastWall != null)
        {
            CreatePortal(southWall, "Portal_ToEastWall",
                new Vector3(0.85f, 0, -0.04f), KeyCode.D, eastWall);
        }

        // EastWall → SouthWall (A key, left edge of east wall)
        if (eastWall != null && southWall != null)
        {
            CreatePortal(eastWall, "Portal_ToSouthWall",
                new Vector3(-0.85f, 0, -0.04f), KeyCode.A, southWall);
        }

        // EastWall → NorthWall (D key, right edge of east wall)
        if (eastWall != null && northWall != null)
        {
            CreatePortal(eastWall, "Portal_ToNorthWall",
                new Vector3(0.85f, 0, -0.04f), KeyCode.D, northWall);
        }

        // NorthWall → EastWall (A key, left edge of north wall)
        if (northWall != null && eastWall != null)
        {
            CreatePortal(northWall, "Portal_ToEastWall",
                new Vector3(-0.85f, 0, -0.04f), KeyCode.A, eastWall);
        }

        // NorthWall → WestWall (D key, right edge of north wall)
        if (northWall != null && westWall != null)
        {
            CreatePortal(northWall, "Portal_ToWestWall",
                new Vector3(0.85f, 0, -0.04f), KeyCode.D, westWall);
        }

        // WestWall → NorthWall (A key, left edge of west wall)
        if (westWall != null && northWall != null)
        {
            CreatePortal(westWall, "Portal_ToNorthWall",
                new Vector3(-0.85f, 0, -0.04f), KeyCode.A, northWall);
        }

        // WestWall → SouthWall (D key, right edge of west wall)
        if (westWall != null && southWall != null)
        {
            CreatePortal(westWall, "Portal_ToSouthWall",
                new Vector3(0.85f, 0, -0.04f), KeyCode.D, southWall);
        }

        // SouthWall → WestWall (A key, left edge of south wall... wait, already used)
        // SouthWall already has Portal_ToCabinetRight at left edge

        Debug.Log("All portals created.");
    }

    [ContextMenu("Setup All")]
    public void SetupAll()
    {
        CreateWallSurfaces();
        CreateAllPortals();
        Debug.Log("Full paper surface setup complete.");
    }

    private void CreateSurface(string name, Vector3 worldPos, Vector3 worldRot)
    {
        // Check if already exists
        GameObject existing = GameObject.Find(name);
        if (existing != null)
        {
            existing.transform.position = worldPos;
            existing.transform.rotation = Quaternion.Euler(worldRot);
            Debug.Log($"Updated existing surface: {name}");
            return;
        }

        GameObject surface = new GameObject(name);
        surface.transform.position = worldPos;
        surface.transform.rotation = Quaternion.Euler(worldRot);
        Debug.Log($"Created surface: {name}");
    }

    private void CreatePortal(Transform parent, string name,
        Vector3 localPos, KeyCode directionKey, Transform targetSurface)
    {
        // Check if already exists under parent
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            PaperSurfacePortal portal = existing.GetComponent<PaperSurfacePortal>();
            if (portal != null)
            {
                // Update via serialized field (can't directly set in editor script easily)
                // Just update position
                existing.localPosition = localPos;
            }
            Debug.Log($"Portal already exists: {name} under {parent.name}");
            return;
        }

        GameObject portalObj = new GameObject(name);
        portalObj.transform.SetParent(parent, false);
        portalObj.transform.localPosition = localPos;
        portalObj.transform.localRotation = Quaternion.identity;

        BoxCollider col = portalObj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = portalSize;

        PaperSurfacePortal portalComp = portalObj.AddComponent<PaperSurfacePortal>();
        // Set via reflection since we're in editor
        var targetField = typeof(PaperSurfacePortal).GetField("targetSurface",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var keyField = typeof(PaperSurfacePortal).GetField("directionKey",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        if (targetField != null) targetField.SetValue(portalComp, targetSurface);
        if (keyField != null) keyField.SetValue(portalComp, directionKey);

        Debug.Log($"Created portal: {name} under {parent.name}");
    }
}