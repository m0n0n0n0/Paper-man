using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public class SceneCreatorTool : EditorWindow
{
    [MenuItem("Tools/Create Scene")]
    static void CreateScene()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        if (currentScene.isDirty)
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        newScene.name = "MainScene";

        GameObject lightObj = new GameObject("DirectionalLight");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        lightObj.transform.rotation = Quaternion.Euler(50, -30, 0);
        light.intensity = 0.8f;

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.position = new Vector3(0, -0.5f, 0);
        floor.transform.localScale = new Vector3(16, 1, 16);
        SetColor(floor, new Color(0.7f, 0.7f, 0.7f));

        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Wall";
        wall.transform.position = new Vector3(0, 5, 8);
        wall.transform.localScale = new Vector3(12, 10, 0.3f);
        SetColor(wall, new Color(0.5f, 0.5f, 0.5f));

        GameObject player = CreateStickMan("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(0, 1, -3);
        player.AddComponent<ZPlayerController>();

        Camera mainCam = Camera.main;
        GameObject mainCamObj;
        if (mainCam == null)
        {
            mainCamObj = new GameObject("MainCamera");
            mainCam = mainCamObj.AddComponent<Camera>();
            mainCamObj.tag = "MainCamera";
        }
        else { mainCamObj = mainCam.gameObject; }

        mainCam.transform.position = new Vector3(0, 5, -8);
        mainCam.transform.LookAt(new Vector3(0, 1.2f, 0));
        mainCamObj.AddComponent<CameraController>().target = player.transform;

        Selection.activeGameObject = player;

        if (!System.IO.Directory.Exists("Assets/Scenes"))
            System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(newScene, "Assets/Scenes/MainScene.unity");
        AssetDatabase.Refresh();

        Debug.Log("Done!");
    }

            [MenuItem("Tools/Setup Drawing & Walker")]
    static void SetupDrawingAndWalker()
    {
        // 精准清理：遍历场景中所有 GameObject，只删名字叫 WallWalker 的
        // 在 Hierarchy 中遍历
        WallWalker[] walkers = GameObject.FindObjectsOfType<WallWalker>();
        while (walkers.Length > 0)
        {
            GameObject.DestroyImmediate(walkers[0].gameObject);
            walkers = GameObject.FindObjectsOfType<WallWalker>();
        }

        WallWalker.isActive = false;

        GameObject wall = GameObject.Find("Wall");
        Camera cam = Camera.main;

        if (cam == null)
        {
            Debug.LogError("找不到主摄像机！");
            return;
        }

        WallDrawController wdc = cam.gameObject.GetComponent<WallDrawController>();
        if (wdc == null)
            wdc = cam.gameObject.AddComponent<WallDrawController>();
        wdc.mainCamera = cam;
        wdc.wallTransform = wall != null ? wall.transform : null;

        // 创建唯一的 Walker
        GameObject walker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        walker.name = "WallWalker";
        walker.transform.position = new Vector3(0, 10, 7.9f);
        walker.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
        DestroyImmediate(walker.GetComponent<Collider>());
        SphereCollider sc = walker.AddComponent<SphereCollider>();
        sc.radius = 0.2f;
        walker.AddComponent<WallWalker>();

        Renderer r = walker.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = Color.red;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.red * 1.5f);
            r.material = mat;
        }

        if (wall != null)
            walker.transform.SetParent(wall.transform, true);

        Selection.activeGameObject = walker;
        Debug.Log("✅ 已清理所有旧 Walker，创建唯一 Walker");
    }
    [MenuItem("Tools/Resize Wall (Height x2)")]
    static void ResizeWall()
    {
        GameObject wall = GameObject.Find("Wall");
        if (wall == null)
        {
            Debug.LogError("找不到墙！先运行 Tools → Create Scene");
            return;
        }
        wall.transform.position = new Vector3(0, 5, 8);
        wall.transform.localScale = new Vector3(12, 10, 0.3f);
        Debug.Log("✅ 墙已加高到 Y=0~10");
    }
static GameObject CreateStickMan(string name)
    {
        GameObject root = new GameObject(name);
        float headR = 0.25f;
        Color c = new Color(0.1f, 0.1f, 0.1f);

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(root.transform);
        head.transform.localPosition = new Vector3(0, 1.8f, 0);
        head.transform.localScale = Vector3.one * headR * 2;
        DestroyImmediate(head.GetComponent<Collider>());
        SetColor(head, c);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Body";
        body.transform.SetParent(root.transform);
        body.transform.localPosition = new Vector3(0, 0.9f, 0);
        body.transform.localScale = new Vector3(0.06f, 0.9f, 0.06f);
        DestroyImmediate(body.GetComponent<Collider>());
        SetColor(body, c);

        GameObject la = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        la.name = "LeftArm";
        la.transform.SetParent(root.transform);
        la.transform.localPosition = new Vector3(-0.45f, 1.4f, 0);
        la.transform.localScale = new Vector3(0.04f, 0.5f, 0.04f);
        la.transform.localEulerAngles = new Vector3(0, 0, 20);
        DestroyImmediate(la.GetComponent<Collider>());
        SetColor(la, c);

        GameObject ra = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ra.name = "RightArm";
        ra.transform.SetParent(root.transform);
        ra.transform.localPosition = new Vector3(0.45f, 1.4f, 0);
        ra.transform.localScale = new Vector3(0.04f, 0.5f, 0.04f);
        ra.transform.localEulerAngles = new Vector3(0, 0, -20);
        DestroyImmediate(ra.GetComponent<Collider>());
        SetColor(ra, c);

        GameObject ll = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ll.name = "LeftLeg";
        ll.transform.SetParent(root.transform);
        ll.transform.localPosition = new Vector3(-0.12f, 0.3f, 0);
        ll.transform.localScale = new Vector3(0.05f, 0.5f, 0.05f);
        DestroyImmediate(ll.GetComponent<Collider>());
        SetColor(ll, c);

        GameObject rl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rl.name = "RightLeg";
        rl.transform.SetParent(root.transform);
        rl.transform.localPosition = new Vector3(0.12f, 0.3f, 0);
        rl.transform.localScale = new Vector3(0.05f, 0.5f, 0.05f);
        DestroyImmediate(rl.GetComponent<Collider>());
        SetColor(rl, c);

        return root;
    }

    static void SetColor(GameObject obj, Color color)
    {
        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            r.material = mat;
        }
    }
}







