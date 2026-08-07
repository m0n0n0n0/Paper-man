using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PaperVisualSurfaceMigration
{
    private const string MenuPath =
        "Tools/Paper Man/Migration/Migrate A1 And Journey To Visual Surfaces";
    private const string ContinuousMenuPath =
        "Tools/Paper Man/Migration/Finalize A1 Journey Continuous Group";
    private const string AuditMenuPath =
        "Tools/Paper Man/Migration/Audit A1 Journey Scale And Platform Bindings";
    private const string RepairScaleMenuPath =
        "Tools/Paper Man/Migration/Repair A1 Journey Gameplay Scale";
    private const string PlayerSupportAuditMenuPath =
        "Tools/Paper Man/Migration/Audit Paper Player Support";
    private const string CalibrateA1MenuPath =
        "Tools/Paper Man/Migration/Calibrate A1 From DrawnPlatform_First";
    private const string TuneA1PlaytestMenuPath =
        "Tools/Paper Man/Migration/Apply A1 Playtest Motion Tuning";
    private const string PrepareCheckpointTravelMenuPath =
        "Tools/Paper Man/Migration/Prepare Selected Backroom And Computer For Checkpoint Travel";
    private const string NormalizeCheckpointTravelScaleMenuPath =
        "Tools/Paper Man/Migration/Normalize Backroom And Computer Gameplay Scale";
    private const string PrepareCornerTravelMenuPath =
        "Tools/Paper Man/Migration/Prepare Selected Computer And Wall Turns For Corner Travel";
    private const string PrepareStreetTravelMenuPath =
        "Tools/Paper Man/Migration/Prepare Selected Wall Turn Left And Street Papers For Checkpoint Travel";
    private const string LegacyTemplatePath =
        "Assets/PaperScene/Arts/Prefab/StaticPlatform_Template.prefab";
    private const string PlatformTemplatePath =
        "Assets/PaperScene/Arts/Prefab/PaperPlatform_Template.prefab";

    [MenuItem(AuditMenuPath)]
    public static void AuditA1JourneyScaleAndPlatformBindings()
    {
        AuditVisualSurface("A1");
        AuditVisualSurface("Journey");
    }

    [MenuItem(PrepareCheckpointTravelMenuPath)]
    public static void PrepareSelectedBackroomAndComputerForCheckpointTravel()
    {
        Collider backroomCollider = FindSelectedCollider("Backroom");
        Collider computerCollider = FindSelectedCollider(
            "classic_laptop_screen"
        );
        PaperDrawableSurface journey = FindVisualSurface("Journey");
        PaperDrawableSurface backroomLegacy = FindLegacySurface(
            "Backroom_Surface"
        );
        PaperDrawableSurface computerLegacy = FindLegacySurface(
            "Surface_Computer"
        );
        PaperPlaneMover mover = Object.FindFirstObjectByType<PaperPlaneMover>();

        if (backroomCollider == null || computerCollider == null ||
            journey == null || backroomLegacy == null ||
            computerLegacy == null || mover == null)
        {
            Debug.LogError(
                "Checkpoint preparation stopped: " +
                $"BackroomCollider={backroomCollider != null}, " +
                $"ComputerCollider={computerCollider != null}, " +
                $"Journey={journey != null}, " +
                $"BackroomLegacy={backroomLegacy != null}, " +
                $"ComputerLegacy={computerLegacy != null}, " +
                $"PaperPlaneMover={mover != null}."
            );
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(
            "Prepare Backroom and Computer checkpoint travel"
        );

        PaperDrawableSurface backroom = MigrateSurface(
            backroomLegacy,
            backroomCollider
        );
        PaperDrawableSurface computer = MigrateSurface(
            computerLegacy,
            computerCollider
        );

        CreateCheckpointTransfer(
            "PaperCheckpoint_Journey_To_Backroom",
            journey,
            backroom,
            mover.transform
        );
        CreateCheckpointTransfer(
            "PaperCheckpoint_Backroom_To_Computer",
            backroom,
            computer,
            mover.transform
        );

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(journey.gameObject.scene);
        EditorSceneManager.SaveScene(journey.gameObject.scene);
        Selection.objects = new Object[] {
            backroom.gameObject,
            computer.gameObject
        };
        Debug.Log(
            "Backroom/Computer checkpoint preparation complete. " +
            "Both visual colliders are now the active paper surfaces. " +
            "Adjust the four PaperCheckpoint entry/exit transforms before " +
            "playtesting."
        );
    }

    [MenuItem(NormalizeCheckpointTravelScaleMenuPath)]
    public static void NormalizeBackroomAndComputerGameplayScale()
    {
        PaperDrawableSurface journey = FindVisualSurface("Journey");
        PaperDrawableSurface backroom = FindVisualSurface("Backroom");
        PaperDrawableSurface computer = FindVisualSurface(
            "classic_laptop_screen"
        );
        if (journey == null || backroom == null || computer == null ||
            journey.SurfaceFrame == null || backroom.SurfaceFrame == null ||
            computer.SurfaceFrame == null)
        {
            Debug.LogError(
                "Gameplay scale normalization stopped: Journey, Backroom, " +
                "or classic_laptop_screen is not a collider-backed paper " +
                "surface."
            );
            return;
        }

        float sharedWorldScale = GetSmallestPlaneAxisScale(
            journey.SurfaceFrame
        );
        if (sharedWorldScale <= 0.000001f)
        {
            Debug.LogError(
                "Gameplay scale normalization stopped: Journey frame scale " +
                "is invalid."
            );
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(
            "Normalize Backroom and Computer gameplay scale"
        );
        RepairSurfaceScalePreservingChildren(backroom, sharedWorldScale);
        RepairSurfaceScalePreservingChildren(computer, sharedWorldScale);
        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(journey.gameObject.scene);
        EditorSceneManager.SaveScene(journey.gameObject.scene);
        Debug.Log(
            "Backroom/Computer gameplay scale normalized. " +
            $"Shared world scale={sharedWorldScale:F6}; " +
            $"Backroom extents={backroom.HalfExtents}; " +
            $"Computer extents={computer.HalfExtents}."
        );
    }

    [MenuItem(PrepareCornerTravelMenuPath)]
    public static void PrepareSelectedComputerAndWallTurnsForCornerTravel()
    {
        Collider computerCollider = FindSelectedCollider(
            "classic_laptop_screen"
        );
        Collider rightTurnCollider = FindSelectedCollider("Wall_Turn_Right");
        Collider leftTurnCollider = FindSelectedCollider("Wall_Turn_Left");
        PaperDrawableSurface computer = FindVisualSurface(
            "classic_laptop_screen"
        );
        PaperDrawableSurface legacyTurn = FindLegacySurface(
            "Surface_Wall_Turn"
        );
        PaperPlaneMover mover = Object.FindFirstObjectByType<PaperPlaneMover>();

        if (computerCollider == null || rightTurnCollider == null ||
            leftTurnCollider == null || computer == null || mover == null)
        {
            Debug.LogError(
                "Corner preparation stopped. Select classic_laptop_screen, " +
                "Wall_Turn_Right, and Wall_Turn_Left together; each must " +
                "have its BoxCollider. ComputerSurface=" +
                (computer != null) + "."
            );
            return;
        }

        PaperDrawableSurface rightTurn = GetPhysicalSurface(rightTurnCollider);
        if (rightTurn == null)
        {
            if (legacyTurn == null)
            {
                Debug.LogError(
                    "Corner preparation stopped: the legacy Surface_Wall_Turn " +
                    "source was not found for Wall_Turn_Right."
                );
                return;
            }

            rightTurn = MigrateSurface(legacyTurn, rightTurnCollider);
        }

        PaperDrawableSurface leftTurn = GetPhysicalSurface(leftTurnCollider);
        if (leftTurn == null)
        {
            leftTurn = CreateEmptyVisualSurface(
                leftTurnCollider,
                rightTurn.SurfaceFrame.right,
                rightTurn.SurfaceFrame.forward,
                "Wall_Turn_Left_Platforms",
                "PaperSpawn_Wall_Turn_Left"
            );
        }

        if (rightTurn == null || leftTurn == null ||
            rightTurn.SurfaceFrame == null || leftTurn.SurfaceFrame == null)
        {
            Debug.LogError(
                "Corner preparation stopped: a Wall_Turn surface frame " +
                "could not be created."
            );
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Prepare computer and wall turn corner travel");

        float sharedWorldScale = GetSmallestPlaneAxisScale(
            computer.SurfaceFrame
        );
        RepairSurfaceScalePreservingChildren(rightTurn, sharedWorldScale);
        RepairSurfaceScalePreservingChildren(leftTurn, sharedWorldScale);
        PlaceSurfaceSpawnInsideBounds(rightTurn, "PaperSpawn_Wall_Turn_Right");
        PlaceSurfaceSpawnInsideBounds(leftTurn, "PaperSpawn_Wall_Turn_Left");

        Transform rightCameraAnchor = CreateCameraPoseAnchor(
            rightTurn.SurfaceFrame,
            "PaperCameraAnchor_WallTurn_Right",
            computer.SurfaceFrame
        );
        CreateCheckpointTransfer(
            "PaperCheckpoint_Computer_To_WallTurn_Right",
            computer,
            rightTurn,
            mover.transform,
            false,
            rightCameraAnchor
        );
        CreateCheckpointTransfer(
            "PaperCheckpoint_WallTurn_Right_To_WallTurn_Left",
            rightTurn,
            leftTurn,
            mover.transform,
            true
        );

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(computer.gameObject.scene);
        EditorSceneManager.SaveScene(computer.gameObject.scene);
        Selection.objects = new Object[] {
            computer.gameObject,
            rightTurn.gameObject,
            leftTurn.gameObject
        };
        Debug.Log(
            "Computer/Wall_Turn corner preparation complete. Both Wall_Turn " +
            "visual colliders are active paper surfaces. Move the four " +
            "PaperCheckpoint entry/exit transforms before playtesting."
        );
    }

    [MenuItem(PrepareStreetTravelMenuPath)]
    public static void PrepareSelectedWallTurnLeftAndStreetPapersForCheckpointTravel()
    {
        Collider leftTurnCollider = FindSelectedCollider("Wall_Turn_Left");
        Collider cloudsCollider = FindSelectedCollider("Clouds");
        Collider triangleCollider = FindSelectedCollider("Triangle");
        Collider lineCollider = FindSelectedCollider("Line");
        PaperPlaneMover mover = Object.FindFirstObjectByType<PaperPlaneMover>();

        PaperDrawableSurface leftTurn = GetPhysicalSurface(leftTurnCollider);
        if (leftTurnCollider == null || cloudsCollider == null ||
            triangleCollider == null || lineCollider == null ||
            leftTurn == null || leftTurn.SurfaceFrame == null || mover == null)
        {
            Debug.LogError(
                "Street checkpoint preparation stopped. Select Wall_Turn_Left, " +
                "Clouds, Triangle, and Line together; each must have its direct " +
                "BoxCollider. WallTurnLeftSurface=" + (leftTurn != null) +
                "; PaperPlaneMover=" + (mover != null) + "."
            );
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(
            "Prepare Wall Turn Left and street paper checkpoint travel"
        );

        PaperDrawableSurface clouds = GetPhysicalSurface(cloudsCollider);
        if (clouds == null)
        {
            clouds = CreateEmptyVisualSurface(
                cloudsCollider,
                leftTurn.SurfaceFrame.right,
                leftTurn.SurfaceFrame.forward,
                "Clouds_Platforms",
                "PaperSpawn_Clouds"
            );
        }

        PaperDrawableSurface triangle = GetPhysicalSurface(triangleCollider);
        if (triangle == null)
        {
            triangle = CreateEmptyVisualSurface(
                triangleCollider,
                clouds.SurfaceFrame.right,
                clouds.SurfaceFrame.forward,
                "Triangle_Platforms",
                "PaperSpawn_Triangle"
            );
        }

        PaperDrawableSurface line = GetPhysicalSurface(lineCollider);
        if (line == null)
        {
            line = CreateEmptyVisualSurface(
                lineCollider,
                triangle.SurfaceFrame.right,
                triangle.SurfaceFrame.forward,
                "Line_Platforms",
                "PaperSpawn_Line"
            );
        }

        if (clouds == null || triangle == null || line == null ||
            clouds.SurfaceFrame == null || triangle.SurfaceFrame == null ||
            line.SurfaceFrame == null)
        {
            Debug.LogError(
                "Street checkpoint preparation stopped: a Clouds, Triangle, " +
                "or Line gameplay frame could not be created."
            );
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        float sharedWorldScale = GetSmallestPlaneAxisScale(
            leftTurn.SurfaceFrame
        );
        if (sharedWorldScale <= 0.000001f)
        {
            Debug.LogError(
                "Street checkpoint preparation stopped: Wall_Turn_Left frame " +
                "scale is invalid."
            );
            Undo.CollapseUndoOperations(undoGroup);
            return;
        }

        RepairSurfaceScalePreservingChildren(clouds, sharedWorldScale);
        RepairSurfaceScalePreservingChildren(triangle, sharedWorldScale);
        RepairSurfaceScalePreservingChildren(line, sharedWorldScale);
        PlaceSurfaceSpawnInsideBounds(clouds, "PaperSpawn_Clouds");
        PlaceSurfaceSpawnInsideBounds(triangle, "PaperSpawn_Triangle");
        PlaceSurfaceSpawnInsideBounds(line, "PaperSpawn_Line");

        CreateCheckpointTransfer(
            "PaperCheckpoint_WallTurn_Left_To_Clouds",
            leftTurn,
            clouds,
            mover.transform
        );
        CreateCheckpointTransfer(
            "PaperCheckpoint_Clouds_To_Triangle",
            clouds,
            triangle,
            mover.transform
        );
        CreateCheckpointTransfer(
            "PaperCheckpoint_Triangle_To_Line",
            triangle,
            line,
            mover.transform
        );

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(leftTurn.gameObject.scene);
        EditorSceneManager.SaveScene(leftTurn.gameObject.scene);
        Selection.objects = new Object[] {
            leftTurn.gameObject,
            clouds.gameObject,
            triangle.gameObject,
            line.gameObject
        };
        Debug.Log(
            "Wall_Turn_Left/Clouds/Triangle/Line checkpoint preparation " +
            "complete. All four visual colliders are active paper surfaces. " +
            "Move the six PaperCheckpoint entry/exit transforms before " +
            "playtesting. No automatic paper or camera turn was enabled."
        );
    }


    [MenuItem(RepairScaleMenuPath)]
    public static void RepairA1JourneyGameplayScale()
    {
        PaperDrawableSurface a1 = FindVisualSurface("A1");
        PaperDrawableSurface journey = FindVisualSurface("Journey");
        if (a1 == null || journey == null ||
            a1.SurfaceFrame == null || journey.SurfaceFrame == null)
        {
            Debug.LogError(
                "Gameplay scale repair stopped: migrated A1/Journey " +
                "surfaces were not both found."
            );
            return;
        }

        float sharedWorldScale = Mathf.Min(
            GetSmallestPlaneAxisScale(a1.SurfaceFrame),
            GetSmallestPlaneAxisScale(journey.SurfaceFrame)
        );
        if (sharedWorldScale <= 0.000001f)
        {
            Debug.LogError(
                "Gameplay scale repair stopped: invalid frame scale."
            );
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Repair A1 Journey gameplay scale");
        RepairSurfaceScale(a1, sharedWorldScale);
        RepairSurfaceScale(journey, sharedWorldScale);
        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(a1.gameObject.scene);
        EditorSceneManager.SaveScene(a1.gameObject.scene);
        Debug.Log(
            "A1/Journey gameplay scale repair complete. " +
            $"Shared uniform world scale={sharedWorldScale:F6}. " +
            "Platform, player, movement, jump, collision offsets, and line " +
            "width now use the same world ratio on both surfaces."
        );
    }

    [MenuItem(PlayerSupportAuditMenuPath)]
    public static void AuditPaperPlayerSupport()
    {
        PaperPlaneMover mover = Object.FindFirstObjectByType<PaperPlaneMover>();
        if (mover == null)
        {
            Debug.LogError("[PaperSupportAudit] No PaperPlaneMover found.");
            return;
        }

        Transform movementSpace = mover.MovementSpace != null
            ? mover.MovementSpace
            : mover.transform.parent;
        PaperDrawableSurface surface = movementSpace != null
            ? movementSpace.GetComponentInParent<PaperDrawableSurface>()
            : null;
        if (movementSpace == null || surface == null)
        {
            Debug.LogError(
                "[PaperSupportAudit] Player movement space or active " +
                "PaperDrawableSurface is missing."
            );
            return;
        }

        SerializedObject moverData = new SerializedObject(mover);
        float footOffset = moverData.FindProperty("footOffset").floatValue;
        float centerOffset = moverData
            .FindProperty("collisionCenterOffset").floatValue;
        float snapDistance = moverData.FindProperty("groundSnapDistance").floatValue;
        float stepHeight = moverData.FindProperty("maximumStepHeight").floatValue;
        Vector3 playerPoint = movementSpace.InverseTransformPoint(
            mover.transform.position
        );
        float footHeight = playerPoint.z - footOffset;
        float minimumHeight = footHeight - Mathf.Max(snapDistance, 0.012f);
        float maximumHeight = footHeight + stepHeight +
            Mathf.Max(snapDistance, 0.012f);

        Debug.Log(
            "[PaperSupportAudit] " +
            $"surface={surface.name}, space={movementSpace.name}, " +
            $"playerLocal={Format(playerPoint)}, footHeight={footHeight:F4}, " +
            $"supportCenterX={playerPoint.x + centerOffset:F4}, " +
            $"initialSupportWindow=[{minimumHeight:F4}, {maximumHeight:F4}]."
        );

        PaperLinePlatform[] platforms = movementSpace
            .GetComponentsInChildren<PaperLinePlatform>(true);
        foreach (PaperLinePlatform platform in platforms)
        {
            platform.SetSupportSpace(movementSpace);
            GetPlatformBoundsInMovementSpace(
                platform,
                movementSpace,
                out float minimumX,
                out float maximumX,
                out float minimumZ,
                out float maximumZ
            );

            bool hasSupport = platform.TryGetSupportAtX(
                playerPoint.x + centerOffset,
                (minimumHeight + maximumHeight) * 0.5f,
                out float supportHeight,
                out float slopeAngle,
                out _
            );
            bool insideWindow = hasSupport &&
                supportHeight >= minimumHeight &&
                supportHeight <= maximumHeight;
            Debug.Log(
                "[PaperSupportAudit] " +
                $"{platform.name}: x=[{minimumX:F4}, {maximumX:F4}], " +
                $"z=[{minimumZ:F4}, {maximumZ:F4}], " +
                $"atPlayerX={(hasSupport ? supportHeight.ToString("F4") : "none")}, " +
                $"slope={(hasSupport ? slopeAngle.ToString("F1") : "n/a")}, " +
                $"insideSupportWindow={insideWindow}.",
                platform
            );
        }
    }

    [MenuItem(CalibrateA1MenuPath)]
    public static void CalibrateA1FromFirstPlatform()
    {
        PaperDrawableSurface a1 = FindVisualSurface("A1");
        PaperPlaneMover mover = Object.FindFirstObjectByType<PaperPlaneMover>();
        PaperLineResource lineResource =
            Object.FindFirstObjectByType<PaperLineResource>();
        PaperLineDrawer lineDrawer =
            Object.FindFirstObjectByType<PaperLineDrawer>();
        if (a1 == null || a1.SurfaceFrame == null || mover == null ||
            lineResource == null || lineDrawer == null)
        {
            Debug.LogError(
                "A1 calibration stopped: A1 surface/frame, PaperPlaneMover, " +
                "PaperLineResource, or PaperLineDrawer is missing."
            );
            return;
        }

        PaperLinePlatform first = null;
        PaperLinePlatform[] a1Platforms = a1.SurfaceFrame
            .GetComponentsInChildren<PaperLinePlatform>(true);
        foreach (PaperLinePlatform platform in a1Platforms)
        {
            if (platform != null && platform.name == "DrawnPlatform_First")
            {
                first = platform;
                break;
            }
        }

        PaperSurfaceArea area = a1.GetComponent<PaperSurfaceArea>();
        Transform spawnPoint = area != null ? area.SpawnPoint : null;
        GameObject templateObject =
            AssetDatabase.LoadAssetAtPath<GameObject>(PlatformTemplatePath);
        PaperLinePlatform template = templateObject != null
            ? templateObject.GetComponent<PaperLinePlatform>()
            : null;
        if (first == null || first.AuthoredPathLength <= 0.0001f ||
            spawnPoint == null || template == null)
        {
            Debug.LogError(
                "A1 calibration stopped: DrawnPlatform_First, " +
                "PaperSpawn_A1, or PaperPlatform_Template is missing."
            );
            return;
        }

        first.SetSupportSpace(a1.SurfaceFrame);
        GetPlatformBoundsInMovementSpace(
            first,
            a1.SurfaceFrame,
            out float minimumX,
            out float maximumX,
            out _,
            out _
        );
        float referenceLength = first.AuthoredPathLength;
        float spawnX = Mathf.Lerp(minimumX, maximumX, 0.1f);
        if (!first.TryGetSupportAtX(
                spawnX,
                out float supportHeight,
                out float spawnSlope,
                out _) || spawnSlope > 70f)
        {
            Debug.LogError(
                "A1 calibration stopped: DrawnPlatform_First has no " +
                "walkable support near its starting section."
            );
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Calibrate A1 from DrawnPlatform_First");

        template.SetLineWidth(first.LineWidth);
        EditorUtility.SetDirty(template);
        PrefabUtility.SavePrefabAsset(templateObject);

        SerializedObject moverData = new SerializedObject(mover);
        ApplyA1MotionTuning(moverData, mover, a1, referenceLength);
        SerializedProperty movementExtents =
            moverData.FindProperty("movementHalfExtents");
        if (movementExtents != null)
        {
            movementExtents.vector2Value = a1.HalfExtents;
        }
        SerializedProperty moverSpawn = moverData.FindProperty("spawnPoint");
        if (moverSpawn != null)
        {
            moverSpawn.objectReferenceValue = spawnPoint;
        }
        moverData.ApplyModifiedProperties();

        SerializedObject resourceData = new SerializedObject(lineResource);
        const float unitLengthMultiplier = 2.5f;
        SerializedProperty initialPlatform =
            resourceData.FindProperty("initialPlatform");
        initialPlatform.objectReferenceValue = first;
        SetFloat(resourceData, "initialPlatformLengthMultiplier",
            unitLengthMultiplier);
        int maximumBodyState = resourceData
            .FindProperty("maximumBodyStateIndex").intValue;
        int initialUnitCount = resourceData
            .FindProperty("initialLineUnitCount").intValue;
        int maximumUnitCount = initialUnitCount + maximumBodyState;
        float maximumAvailableLength = referenceLength *
            unitLengthMultiplier * maximumUnitCount;
        SetFloat(resourceData, "maximumLength", maximumAvailableLength);
        SetFloat(resourceData, "lineLengthMultiplier", 1f);
        SetFloat(resourceData, "stateDisplayScale",
            10f / maximumAvailableLength);
        SetFloat(resourceData, "consumedLineLength", 0f);
        resourceData.FindProperty("bodyStateIndex").intValue = 0;
        resourceData.ApplyModifiedProperties();

        SerializedObject drawerData = new SerializedObject(lineDrawer);
        drawerData.FindProperty("brushTemplate").objectReferenceValue =
            template;
        SetFloat(drawerData, "lineWidth", first.LineWidth);
        drawerData.ApplyModifiedProperties();

        WorldLineDrawer[] worldDrawers = Object.FindObjectsByType<WorldLineDrawer>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );
        foreach (WorldLineDrawer worldDrawer in worldDrawers)
        {
            SerializedObject worldDrawerData =
                new SerializedObject(worldDrawer);
            worldDrawerData.FindProperty("brushTemplate")
                .objectReferenceValue = template;
            worldDrawerData.ApplyModifiedProperties();
            EditorUtility.SetDirty(worldDrawer);
        }

        Vector3 currentPlayerPoint = a1.SurfaceFrame.InverseTransformPoint(
            mover.transform.position
        );
        Undo.RecordObject(spawnPoint, "Move PaperSpawn_A1 to first platform");
        if (spawnPoint.parent != a1.SurfaceFrame)
        {
            Undo.SetTransformParent(
                spawnPoint,
                a1.SurfaceFrame,
                "Parent PaperSpawn_A1 to A1 frame"
            );
        }
        spawnPoint.localPosition = new Vector3(
            spawnX,
            currentPlayerPoint.y,
            supportHeight
        );
        spawnPoint.localRotation = Quaternion.identity;
        spawnPoint.localScale = Vector3.one;

        Undo.RecordObject(mover.transform, "Move paper player to A1 spawn");
        mover.transform.SetParent(a1.SurfaceFrame, false);
        mover.transform.localPosition = spawnPoint.localPosition;

        RemoveLegacyStaticPlatformInstances();
        Undo.CollapseUndoOperations(undoGroup);

        EditorUtility.SetDirty(mover);
        EditorUtility.SetDirty(lineResource);
        EditorUtility.SetDirty(lineDrawer);
        EditorUtility.SetDirty(spawnPoint);
        EditorSceneManager.MarkSceneDirty(a1.gameObject.scene);
        EditorSceneManager.SaveScene(a1.gameObject.scene);
        AssetDatabase.SaveAssets();

        if (AssetDatabase.LoadAssetAtPath<GameObject>(LegacyTemplatePath) != null)
        {
            AssetDatabase.DeleteAsset(LegacyTemplatePath);
            AssetDatabase.SaveAssets();
        }

        Debug.Log(
            "A1 calibration complete. " +
            $"First length={referenceLength:F6}, moveSpeed=" +
            $"{referenceLength / 0.375f:F6}, " +
            $"jumpVelocity={referenceLength / 0.3f:F6}, " +
            $"gravity={-referenceLength / (0.3f * 0.3f):F6}, " +
            $"spawn=({spawnX:F6}, {supportHeight:F6}), " +
            $"maximum drawable length={maximumAvailableLength:F6}. " +
            "Legacy StaticPlatform prefab instances were unpacked before " +
            "the obsolete asset was removed."
        );
    }

    [MenuItem(TuneA1PlaytestMenuPath)]
    public static void ApplyA1PlaytestMotionTuning()
    {
        PaperDrawableSurface a1 = FindVisualSurface("A1");
        PaperPlaneMover mover = Object.FindFirstObjectByType<PaperPlaneMover>();
        if (a1 == null || a1.SurfaceFrame == null || mover == null)
        {
            Debug.LogError(
                "A1 playtest tuning stopped: A1 surface/frame or " +
                "PaperPlaneMover is missing."
            );
            return;
        }

        PaperLinePlatform first = FindFirstPlatform(a1.SurfaceFrame);
        if (first == null || first.AuthoredPathLength <= 0.0001f)
        {
            Debug.LogError(
                "A1 playtest tuning stopped: DrawnPlatform_First is missing."
            );
            return;
        }

        SerializedObject moverData = new SerializedObject(mover);
        ApplyA1MotionTuning(
            moverData,
            mover,
            a1,
            first.AuthoredPathLength
        );
        moverData.ApplyModifiedProperties();
        EditorUtility.SetDirty(mover);
        EditorSceneManager.MarkSceneDirty(a1.gameObject.scene);
        EditorSceneManager.SaveScene(a1.gameObject.scene);

        float referenceLength = first.AuthoredPathLength;
        Debug.Log(
            "A1 playtest motion tuning applied. " +
            $"moveSpeed={referenceLength / 0.375f:F6}, " +
            $"jumpVelocity={referenceLength / 0.3f:F6}, " +
            $"gravity={-referenceLength / (0.3f * 0.3f):F6}, " +
            $"collisionHalfWidth={referenceLength * 0.05f:F6}."
        );
    }

    private static PaperLinePlatform FindFirstPlatform(Transform surfaceFrame)
    {
        PaperLinePlatform[] platforms = surfaceFrame
            .GetComponentsInChildren<PaperLinePlatform>(true);
        foreach (PaperLinePlatform platform in platforms)
        {
            if (platform != null && platform.name == "DrawnPlatform_First")
            {
                return platform;
            }
        }

        return null;
    }

    private static void ApplyA1MotionTuning(
        SerializedObject moverData,
        PaperPlaneMover mover,
        PaperDrawableSurface a1,
        float referenceLength)
    {
        const float traversalSeconds = 0.375f;
        const float jumpApexSeconds = 0.3f;
        float jumpHeight = referenceLength * 0.5f;
        float jumpVelocity = 2f * jumpHeight / jumpApexSeconds;
        float gravity = -2f * jumpHeight /
            (jumpApexSeconds * jumpApexSeconds);

        SetFloat(moverData, "moveSpeed", referenceLength / traversalSeconds);
        SetFloat(moverData, "jumpVelocity", jumpVelocity);
        SetFloat(moverData, "gravity", gravity);
        SetFloat(moverData, "maximumFallSpeed", -jumpVelocity * 2f);
        SetFloat(moverData, "footOffset", 0f);
        SetFloat(moverData, "headOffset", referenceLength * 0.12f);
        SetFloat(moverData, "collisionCenterOffset",
            GetVisualCenterOffset(mover, a1.SurfaceFrame));
        SetFloat(moverData, "collisionHalfWidth", referenceLength * 0.05f);
        SetFloat(moverData, "maximumStepHeight", referenceLength * 0.05f);
        SetFloat(moverData, "groundSnapDistance", referenceLength * 0.04f);
        SetFloat(moverData, "steepSlopeSlideSpeed", referenceLength);
        SetFloat(moverData, "fallResetY",
            -a1.HalfExtents.y - jumpHeight);

        SerializedProperty movementExtents =
            moverData.FindProperty("movementHalfExtents");
        if (movementExtents != null)
        {
            movementExtents.vector2Value = a1.HalfExtents;
        }
    }

    private static float GetVisualCenterOffset(
        PaperPlaneMover mover,
        Transform movementSpace)
    {
        Transform visualRoot = FindChildRecursive(
            mover.transform,
            "Visual_LimbModel"
        );
        if (visualRoot == null)
        {
            Debug.LogWarning(
                "A1 playtest tuning could not find Visual_LimbModel; " +
                "collision center offset remains zero."
            );
            return 0f;
        }

        float moverX = movementSpace.InverseTransformPoint(
            mover.transform.position
        ).x;
        float visualX = movementSpace.InverseTransformPoint(
            visualRoot.position
        ).x;
        return visualX - moverX;
    }

    private static Transform FindChildRecursive(
        Transform parent,
        string childName)
    {
        Transform[] children = parent.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child != null && child.name == childName)
            {
                return child;
            }
        }

        return null;
    }

    [MenuItem(MenuPath)]
    public static void MigrateA1AndJourney()
    {
        List<PaperDrawableSurface> sourceSurfaces =
            FindSourceSurfaces();
        if (sourceSurfaces.Count != 2)
        {
            Debug.LogError(
                "Paper surface migration stopped: expected exactly the " +
                "A1 and Journey collider-backed surfaces, found " +
                sourceSurfaces.Count + "."
            );
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Migrate A1 and Journey to visual surfaces");

        List<PaperDrawableSurface> migratedSurfaces =
            new List<PaperDrawableSurface>();
        foreach (PaperDrawableSurface source in sourceSurfaces)
        {
            migratedSurfaces.Add(MigrateSurface(source));
        }

        if (migratedSurfaces.Count == 2)
        {
            float sharedWorldScale = Mathf.Min(
                GetSmallestPlaneAxisScale(
                    migratedSurfaces[0].SurfaceFrame
                ),
                GetSmallestPlaneAxisScale(
                    migratedSurfaces[1].SurfaceFrame
                )
            );
            RepairSurfaceScale(migratedSurfaces[0], sharedWorldScale);
            RepairSurfaceScale(migratedSurfaces[1], sharedWorldScale);
        }

        DisableLegacyA1JourneyGate(migratedSurfaces);
        Undo.CollapseUndoOperations(undoGroup);

        if (migratedSurfaces.Count == 2)
        {
            float normalAngle = Vector3.Angle(
                migratedSurfaces[0].SurfaceFrame.up,
                migratedSurfaces[1].SurfaceFrame.up
            );
            Debug.Log(
                "A1/Journey visual-surface migration complete. " +
                $"Surface normal angle: {normalAngle:F2} degrees. " +
                "Legacy roots were disabled, not deleted."
            );
        }

        EditorSceneManager.MarkSceneDirty(
            migratedSurfaces[0].gameObject.scene
        );
        EditorSceneManager.SaveScene(
            migratedSurfaces[0].gameObject.scene
        );
        Selection.objects = migratedSurfaces.ConvertAll(
            surface => (Object)surface.gameObject
        ).ToArray();
    }

    [MenuItem(ContinuousMenuPath)]
    public static void FinalizeA1JourneyContinuousGroup()
    {
        PaperDrawableSurface a1 = FindVisualSurface("A1");
        PaperDrawableSurface journey = FindVisualSurface("Journey");
        if (a1 == null || journey == null)
        {
            Debug.LogError(
                "Continuous group stopped: migrated A1/Journey surfaces " +
                "were not both found."
            );
            return;
        }

        float normalAngle = Vector3.Angle(
            a1.SurfaceFrame.up,
            journey.SurfaceFrame.up
        );
        float planeOffset = Mathf.Abs(Vector3.Dot(
            journey.SurfaceFrame.position - a1.SurfaceFrame.position,
            a1.SurfaceFrame.up
        ));
        float contactTolerance =
            (GetWorldThickness(a1) + GetWorldThickness(journey)) * 0.5f +
            0.002f;
        if (normalAngle > 1f || planeOffset > contactTolerance)
        {
            Debug.LogError(
                "Continuous group stopped: A1/Journey are not coplanar. " +
                $"Normal angle={normalAngle:F2}, plane offset={planeOffset:F4}, " +
                $"contact tolerance={contactTolerance:F4}."
            );
            return;
        }

        SetContinuousSurfaces(a1, journey);
        SetContinuousSurfaces(journey, a1);
        DisableMutualTransitionZones(a1, journey);

        EditorSceneManager.MarkSceneDirty(a1.gameObject.scene);
        EditorSceneManager.SaveScene(a1.gameObject.scene);
        Debug.Log(
            "A1/Journey continuous group complete. " +
            $"Normal angle={normalAngle:F2}, plane offset={planeOffset:F4}. " +
            "Their mutual transition zones are disabled, while the A1/Journey " +
            "PaperSeamGate remains active as the unlockable seam lock."
        );
    }

    private static void AuditVisualSurface(string surfaceName)
    {
        PaperDrawableSurface surface = FindVisualSurface(surfaceName);
        if (surface == null || surface.SurfaceFrame == null ||
            surface.SurfaceCollider == null)
        {
            Debug.LogError($"[PaperSurfaceAudit] {surfaceName}: surface, frame, or collider missing.");
            return;
        }

        Transform frame = surface.SurfaceFrame;
        Collider surfaceCollider = surface.SurfaceCollider;
        Debug.Log(
            $"[PaperSurfaceAudit] {surfaceName}: " +
            $"visual lossyScale={Format(surface.transform.lossyScale)}, " +
            $"frame localScale={Format(frame.localScale)}, " +
            $"frame lossyScale={Format(frame.lossyScale)}, " +
            $"collider bounds={Format(surfaceCollider.bounds.size)}."
        );

        PaperLinePlatform[] platforms =
            frame.GetComponentsInChildren<PaperLinePlatform>(true);
        foreach (PaperLinePlatform platform in platforms)
        {
            List<string> behaviors = GetAttachedBehaviorNames(platform);
            List<string> references = FindExternalReferences(platform);
            Debug.Log(
                $"[PaperSurfaceAudit] {surfaceName}/{platform.name}: " +
                $"localScale={Format(platform.transform.localScale)}, " +
                $"lossyScale={Format(platform.transform.lossyScale)}, " +
                $"extraBehaviors=[{string.Join(", ", behaviors)}], " +
                $"externalReferences=[{string.Join(", ", references)}].",
                platform
            );
        }

        Debug.Log(
            $"[PaperSurfaceAudit] {surfaceName}: platform count={platforms.Length}."
        );
    }

    private static List<string> GetAttachedBehaviorNames(
        PaperLinePlatform platform)
    {
        List<string> result = new List<string>();
        Component[] components = platform.GetComponents<Component>();
        foreach (Component component in components)
        {
            if (component == null || component is Transform ||
                component is PaperLinePlatform || component is LineRenderer ||
                component is Renderer || component is Collider ||
                component is MeshFilter)
            {
                continue;
            }

            result.Add(component.GetType().Name);
        }

        return result;
    }

    private static List<string> FindExternalReferences(
        PaperLinePlatform platform)
    {
        List<string> result = new List<string>();
        MonoBehaviour[] behaviors = Object.FindObjectsByType<MonoBehaviour>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );
        foreach (MonoBehaviour behavior in behaviors)
        {
            if (behavior == null || behavior.gameObject == platform.gameObject)
            {
                continue;
            }

            SerializedObject data = new SerializedObject(behavior);
            SerializedProperty property = data.GetIterator();
            bool enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (property.propertyType !=
                    SerializedPropertyType.ObjectReference)
                {
                    continue;
                }

                Object reference = property.objectReferenceValue;
                if (reference != platform && reference != platform.transform &&
                    reference != platform.gameObject)
                {
                    continue;
                }

                result.Add(
                    $"{behavior.GetType().Name}@{behavior.name}.{property.propertyPath}"
                );
            }
        }

        return result;
    }

    private static string Format(Vector3 value)
    {
        return $"({value.x:F6}, {value.y:F6}, {value.z:F6})";
    }

    private static float GetSmallestPlaneAxisScale(Transform frame)
    {
        return Mathf.Min(
            frame.TransformVector(Vector3.right).magnitude,
            frame.TransformVector(Vector3.forward).magnitude
        );
    }

    private static void RepairSurfaceScale(
        PaperDrawableSurface surface,
        float sharedWorldScale)
    {
        Transform frame = surface.SurfaceFrame;
        Transform parent = frame.parent;
        if (parent == null)
        {
            return;
        }

        Undo.RecordObject(frame, "Set uniform gameplay frame scale");
        frame.localScale = Vector3.one;
        Quaternion localRotation = frame.localRotation;
        Vector3 parentRight = parent.TransformVector(
            localRotation * Vector3.right
        );
        Vector3 parentUp = parent.TransformVector(
            localRotation * Vector3.up
        );
        Vector3 parentForward = parent.TransformVector(
            localRotation * Vector3.forward
        );
        frame.localScale = new Vector3(
            sharedWorldScale / parentRight.magnitude,
            sharedWorldScale / parentUp.magnitude,
            sharedWorldScale / parentForward.magnitude
        );

        Vector2 halfExtents = GetColliderHalfExtentsInFrame(
            surface.SurfaceCollider,
            frame
        );
        SerializedObject surfaceData = new SerializedObject(surface);
        surfaceData.FindProperty("halfExtents").vector2Value = halfExtents;
        surfaceData.ApplyModifiedProperties();
        EditorUtility.SetDirty(frame);
        EditorUtility.SetDirty(surface);
    }

    private static void RepairSurfaceScalePreservingChildren(
        PaperDrawableSurface surface,
        float sharedWorldScale)
    {
        Transform frame = surface != null ? surface.SurfaceFrame : null;
        if (frame == null)
        {
            return;
        }

        List<Transform> children = new List<Transform>();
        for (int index = 0; index < frame.childCount; index++)
        {
            children.Add(frame.GetChild(index));
        }

        foreach (Transform child in children)
        {
            Undo.SetTransformParent(
                child,
                null,
                "Preserve paper gameplay object world pose"
            );
        }

        RepairSurfaceScale(surface, sharedWorldScale);

        foreach (Transform child in children)
        {
            Undo.SetTransformParent(
                child,
                frame,
                "Restore paper gameplay object world pose"
            );
        }
    }

    private static Vector2 GetColliderHalfExtentsInFrame(
        Collider collider,
        Transform frame)
    {
        BoxCollider box = collider as BoxCollider;
        if (box == null)
        {
            Bounds bounds = collider.bounds;
            return new Vector2(
                bounds.extents.magnitude,
                bounds.extents.magnitude
            );
        }

        Vector3 extent = box.size * 0.5f;
        float maximumX = 0f;
        float maximumZ = 0f;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 localCorner = box.center + Vector3.Scale(
                        extent,
                        new Vector3(x, y, z)
                    );
                    Vector3 framePoint = frame.InverseTransformPoint(
                        box.transform.TransformPoint(localCorner)
                    );
                    maximumX = Mathf.Max(maximumX, Mathf.Abs(framePoint.x));
                    maximumZ = Mathf.Max(maximumZ, Mathf.Abs(framePoint.z));
                }
            }
        }

        return new Vector2(maximumX, maximumZ);
    }

    private static void GetPlatformBoundsInMovementSpace(
        PaperLinePlatform platform,
        Transform movementSpace,
        out float minimumX,
        out float maximumX,
        out float minimumZ,
        out float maximumZ)
    {
        minimumX = float.PositiveInfinity;
        maximumX = float.NegativeInfinity;
        minimumZ = float.PositiveInfinity;
        maximumZ = float.NegativeInfinity;
        SerializedObject data = new SerializedObject(platform);
        SerializedProperty route = data.FindProperty("routePoints");
        if (route != null && route.arraySize >= 2)
        {
            for (int index = 0; index < route.arraySize; index++)
            {
                AddPlatformPointToBounds(
                    platform,
                    movementSpace,
                    route.GetArrayElementAtIndex(index).vector2Value,
                    ref minimumX,
                    ref maximumX,
                    ref minimumZ,
                    ref maximumZ
                );
            }
            return;
        }

        AddPlatformPointToBounds(
            platform,
            movementSpace,
            data.FindProperty("startPoint").vector2Value,
            ref minimumX,
            ref maximumX,
            ref minimumZ,
            ref maximumZ
        );
        AddPlatformPointToBounds(
            platform,
            movementSpace,
            data.FindProperty("endPoint").vector2Value,
            ref minimumX,
            ref maximumX,
            ref minimumZ,
            ref maximumZ
        );
    }

    private static void AddPlatformPointToBounds(
        PaperLinePlatform platform,
        Transform movementSpace,
        Vector2 point,
        ref float minimumX,
        ref float maximumX,
        ref float minimumZ,
        ref float maximumZ)
    {
        Vector3 localPoint = movementSpace.InverseTransformPoint(
            platform.transform.TransformPoint(
                new Vector3(point.x, 0f, point.y)
            )
        );
        minimumX = Mathf.Min(minimumX, localPoint.x);
        maximumX = Mathf.Max(maximumX, localPoint.x);
        minimumZ = Mathf.Min(minimumZ, localPoint.z);
        maximumZ = Mathf.Max(maximumZ, localPoint.z);
    }

    private static float GetWorldThickness(PaperDrawableSurface surface)
    {
        BoxCollider box = surface != null
            ? surface.SurfaceCollider as BoxCollider
            : null;
        if (box == null)
        {
            return 0f;
        }

        Vector3 size = box.size;
        Vector3 axis = Vector3.right;
        float thickness = size.x;
        if (size.y < thickness)
        {
            thickness = size.y;
            axis = Vector3.up;
        }
        if (size.z < thickness)
        {
            thickness = size.z;
            axis = Vector3.forward;
        }

        return box.transform.TransformVector(axis * thickness).magnitude;
    }

    private static void SetFloat(
        SerializedObject data,
        string propertyName,
        float value)
    {
        SerializedProperty property = data.FindProperty(propertyName);
        if (property != null)
        {
            property.floatValue = value;
        }
    }

    private static void RemoveLegacyStaticPlatformInstances()
    {
        PaperLinePlatform[] platforms =
            Object.FindObjectsByType<PaperLinePlatform>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
        HashSet<GameObject> prefabRoots = new HashSet<GameObject>();
        foreach (PaperLinePlatform platform in platforms)
        {
            if (platform == null ||
                !PrefabUtility.IsPartOfPrefabInstance(platform.gameObject))
            {
                continue;
            }

            GameObject root = PrefabUtility.GetNearestPrefabInstanceRoot(
                platform.gameObject
            );
            if (root == null ||
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) !=
                    LegacyTemplatePath)
            {
                continue;
            }

            prefabRoots.Add(root);
        }

        foreach (GameObject root in prefabRoots)
        {
            PrefabUtility.UnpackPrefabInstance(
                root,
                PrefabUnpackMode.Completely,
                InteractionMode.AutomatedAction
            );
        }

        PaperLinePlatform[] unpackedPlatforms =
            Object.FindObjectsByType<PaperLinePlatform>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
        foreach (PaperLinePlatform platform in unpackedPlatforms)
        {
            if (platform != null &&
                platform.name == "StaticPlatform_Template")
            {
                Undo.DestroyObjectImmediate(platform.gameObject);
            }
        }
    }

    private static List<PaperDrawableSurface> FindSourceSurfaces()
    {
        PaperDrawableSurface[] allSurfaces =
            Object.FindObjectsByType<PaperDrawableSurface>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
        List<PaperDrawableSurface> result =
            new List<PaperDrawableSurface>();
        foreach (PaperDrawableSurface surface in allSurfaces)
        {
            if (surface == null || surface.SurfaceCollider == null ||
                surface.gameObject == surface.SurfaceCollider.gameObject)
            {
                continue;
            }

            string visualName = surface.SurfaceCollider.gameObject.name;
            if (visualName == "A1" || visualName == "Journey")
            {
                result.Add(surface);
            }
        }

        result.Sort((left, right) => string.CompareOrdinal(
            left.SurfaceCollider.gameObject.name,
            right.SurfaceCollider.gameObject.name
        ));
        return result;
    }

    private static PaperDrawableSurface FindVisualSurface(string name)
    {
        PaperDrawableSurface[] surfaces =
            Object.FindObjectsByType<PaperDrawableSurface>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
        foreach (PaperDrawableSurface surface in surfaces)
        {
            if (surface != null && surface.gameObject.activeInHierarchy &&
                surface.gameObject.name == name &&
                surface.SurfaceCollider != null &&
                surface.SurfaceCollider.gameObject == surface.gameObject)
            {
                return surface;
            }
        }

        return null;
    }

    private static void SetContinuousSurfaces(
        PaperDrawableSurface source,
        PaperDrawableSurface neighbor)
    {
        SerializedObject data = new SerializedObject(source);
        SerializedProperty surfaces = data.FindProperty("continuousSurfaces");
        surfaces.arraySize = 1;
        surfaces.GetArrayElementAtIndex(0).objectReferenceValue = neighbor;
        data.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(source);
    }

    private static void DisableMutualTransitionZones(
        PaperDrawableSurface first,
        PaperDrawableSurface second)
    {
        DisableZonesLeadingTo(first, second);
        DisableZonesLeadingTo(second, first);
    }

    private static void DisableZonesLeadingTo(
        PaperDrawableSurface source,
        PaperDrawableSurface target)
    {
        PaperSurfaceTransitionZone[] zones =
            source.GetComponentsInChildren<PaperSurfaceTransitionZone>(true);
        foreach (PaperSurfaceTransitionZone zone in zones)
        {
            if (zone == null || zone.PairedZone == null ||
                zone.PairedZone.Surface != target.transform)
            {
                continue;
            }

            Undo.RecordObject(zone, "Disable coplanar transition zone");
            zone.enabled = false;
            EditorUtility.SetDirty(zone);
        }
    }

    private static Collider FindSelectedCollider(string objectName)
    {
        foreach (Object selectedObject in Selection.objects)
        {
            GameObject selected = selectedObject as GameObject;
            if (selected == null || selected.name != objectName)
            {
                continue;
            }

            return selected.GetComponent<Collider>();
        }

        return null;
    }

    private static PaperDrawableSurface FindLegacySurface(string name)
    {
        PaperDrawableSurface[] surfaces =
            Object.FindObjectsByType<PaperDrawableSurface>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
        foreach (PaperDrawableSurface surface in surfaces)
        {
            if (surface != null &&
                surface.gameObject.name.Trim() == name)
            {
                return surface;
            }
        }

        return null;
    }

    private static void CreateCheckpointTransfer(
        string checkpointName,
        PaperDrawableSurface source,
        PaperDrawableSurface target,
        Transform paperRoot,
        bool alignPaperToTargetSurface = false,
        Transform cameraPoseAnchor = null,
        Vector3 paperTurnLocalEulerAngles = default)
    {
        if (source == null || target == null ||
            source.SurfaceFrame == null || target.SurfaceFrame == null)
        {
            return;
        }

        Transform sourceFrame = source.SurfaceFrame;
        Transform targetFrame = target.SurfaceFrame;
        Transform entry = FindOrCreateCheckpointTransform(
            sourceFrame,
            checkpointName + "_Entry",
            Vector3.zero
        );
        PaperSurfaceArea targetArea = target.GetComponent<PaperSurfaceArea>();
        Vector3 exitPosition = targetArea != null &&
            targetArea.SpawnPoint != null
            ? targetFrame.InverseTransformPoint(targetArea.SpawnPoint.position)
            : Vector3.zero;
        Transform exit = FindOrCreateCheckpointTransform(
            targetFrame,
            checkpointName + "_Exit",
            exitPosition
        );
        Transform gateTransform = FindOrCreateCheckpointTransform(
            sourceFrame,
            checkpointName,
            Vector3.zero
        );
        PaperSeamGate gate = gateTransform.GetComponent<PaperSeamGate>();
        if (gate == null)
        {
            gate = Undo.AddComponent<PaperSeamGate>(gateTransform.gameObject);
        }

        SerializedObject data = new SerializedObject(gate);
        data.FindProperty("paperRoot").objectReferenceValue = paperRoot;
        data.FindProperty("surfaceFrame").objectReferenceValue = sourceFrame;
        data.FindProperty("unlockZoneCenter").objectReferenceValue = null;
        data.FindProperty("unlockedTransferEntry").objectReferenceValue = entry;
        data.FindProperty("unlockedTransferExit").objectReferenceValue = exit;
        data.FindProperty("startsLocked").boolValue = false;
        data.FindProperty("isLocked").boolValue = false;
        data.FindProperty("alignPaperToTargetSurface").boolValue =
            alignPaperToTargetSurface;
        data.FindProperty("cameraPoseAnchor").objectReferenceValue =
            cameraPoseAnchor;
        data.FindProperty("paperTurnLocalEulerAngles").vector3Value =
            paperTurnLocalEulerAngles;
        data.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(gate);
    }

    private static Transform CreateCameraPoseAnchor(
        Transform parent,
        string name,
        Transform facingFrame)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            return existing;
        }

        GameObject anchorObject = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(anchorObject, "Create paper camera anchor");
        Transform anchor = anchorObject.transform;
        anchor.SetParent(parent, false);

        Vector3 normal = facingFrame.TransformDirection(Vector3.up).normalized;
        Vector3 up = facingFrame.TransformDirection(Vector3.forward).normalized;
        anchor.SetPositionAndRotation(
            parent.position + normal * 0.8f,
            Quaternion.LookRotation(-normal, up)
        );
        anchor.localScale = Vector3.one;
        return anchor;
    }

    private static PaperDrawableSurface GetPhysicalSurface(Collider collider)
    {
        if (collider == null)
        {
            return null;
        }

        PaperDrawableSurface surface = collider.GetComponent<
            PaperDrawableSurface>();
        return surface != null && surface.SurfaceCollider == collider &&
            surface.SurfaceFrame != null
            ? surface
            : null;
    }

    private static PaperDrawableSurface CreateEmptyVisualSurface(
        Collider collider,
        Vector3 previousRight,
        Vector3 previousForward,
        string frameName,
        string spawnName)
    {
        if (collider == null)
        {
            return null;
        }

        GameObject visualObject = collider.gameObject;
        ResolveColliderPlane(
            collider,
            previousRight,
            previousForward,
            out Quaternion frameRotation,
            out Vector2 halfExtents
        );

        Transform frame = visualObject.transform.Find(frameName);
        if (frame == null)
        {
            GameObject frameObject = new GameObject(frameName);
            Undo.RegisterCreatedObjectUndo(
                frameObject,
                "Create wall turn gameplay frame"
            );
            frame = frameObject.transform;
            frame.SetParent(visualObject.transform, false);
        }

        Undo.RecordObject(frame, "Align wall turn gameplay frame");
        frame.SetPositionAndRotation(
            GetColliderCenter(collider),
            frameRotation
        );
        frame.localScale = Vector3.one;

        PaperDrawableSurface surface = visualObject.GetComponent<
            PaperDrawableSurface>();
        if (surface == null)
        {
            surface = Undo.AddComponent<PaperDrawableSurface>(visualObject);
        }

        SerializedObject surfaceData = new SerializedObject(surface);
        surfaceData.FindProperty("platformRoot").objectReferenceValue = frame;
        surfaceData.FindProperty("surfaceCollider").objectReferenceValue =
            collider;
        surfaceData.FindProperty("halfExtents").vector2Value = halfExtents;
        surfaceData.ApplyModifiedPropertiesWithoutUndo();

        PaperSurfaceArea area = visualObject.GetComponent<PaperSurfaceArea>();
        if (area == null)
        {
            area = Undo.AddComponent<PaperSurfaceArea>(visualObject);
        }

        Transform spawn = FindOrCreateCheckpointTransform(
            frame,
            spawnName,
            Vector3.zero
        );
        SerializedObject areaData = new SerializedObject(area);
        areaData.FindProperty("spawnPoint").objectReferenceValue = spawn;
        areaData.FindProperty("rotatePaperOnEnter").boolValue = false;
        areaData.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(frame);
        EditorUtility.SetDirty(surface);
        EditorUtility.SetDirty(area);
        return surface;
    }

    private static void PlaceSurfaceSpawnInsideBounds(
        PaperDrawableSurface surface,
        string spawnName)
    {
        if (surface == null || surface.SurfaceFrame == null)
        {
            return;
        }

        PaperSurfaceArea area = surface.GetComponent<PaperSurfaceArea>();
        if (area == null)
        {
            area = Undo.AddComponent<PaperSurfaceArea>(surface.gameObject);
        }

        Transform spawn = area.SpawnPoint;
        if (spawn == null)
        {
            spawn = FindOrCreateCheckpointTransform(
                surface.SurfaceFrame,
                spawnName,
                Vector3.zero
            );
            SerializedObject areaData = new SerializedObject(area);
            areaData.FindProperty("spawnPoint").objectReferenceValue = spawn;
            areaData.ApplyModifiedPropertiesWithoutUndo();
        }

        Undo.RecordObject(spawn, "Place wall turn paper spawn");
        spawn.SetParent(surface.SurfaceFrame, false);
        spawn.localPosition = new Vector3(
            -surface.HalfExtents.x * 0.7f,
            0f,
            -surface.HalfExtents.y * 0.7f
        );
        spawn.localRotation = Quaternion.identity;
        spawn.localScale = Vector3.one;
        EditorUtility.SetDirty(spawn);
        EditorUtility.SetDirty(area);
    }

    private static Transform FindOrCreateCheckpointTransform(
        Transform parent,
        string name,
        Vector3 localPosition)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            return existing;
        }

        GameObject gameObject = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(gameObject, "Create paper checkpoint");
        Transform checkpoint = gameObject.transform;
        checkpoint.SetParent(parent, false);
        checkpoint.localPosition = localPosition;
        checkpoint.localRotation = Quaternion.identity;
        checkpoint.localScale = Vector3.one;
        return checkpoint;
    }

    private static PaperDrawableSurface MigrateSurface(
        PaperDrawableSurface source)
    {
        return MigrateSurface(source, source.SurfaceCollider);
    }

    private static PaperDrawableSurface MigrateSurface(
        PaperDrawableSurface source,
        Collider surfaceCollider)
    {
        if (source == null || surfaceCollider == null)
        {
            return null;
        }

        GameObject visualObject = surfaceCollider.gameObject;
        Transform sourceRoot = source.transform;
        Transform frame = source.SurfaceFrame;
        PaperSurfaceArea sourceArea =
            source.GetComponent<PaperSurfaceArea>();

        Vector3 previousRight = frame.right;
        Vector3 previousForward = frame.forward;
        ResolveColliderPlane(
            surfaceCollider,
            previousRight,
            previousForward,
            out Quaternion frameRotation,
            out Vector2 halfExtents
        );

        List<Transform> children = new List<Transform>();
        for (int index = 0; index < sourceRoot.childCount; index++)
        {
            Transform child = sourceRoot.GetChild(index);
            if (child != frame)
            {
                children.Add(child);
            }
        }

        foreach (Transform child in children)
        {
            Undo.RecordObject(child, "Move gameplay object to visual surface");
            child.SetParent(frame, true);
        }

        Undo.RecordObject(frame, "Move gameplay frame to visual paper");
        frame.SetParent(visualObject.transform, true);
        Undo.RecordObject(frame, "Align gameplay frame to visual paper");
        frame.SetPositionAndRotation(
            GetColliderCenter(surfaceCollider),
            frameRotation
        );
        frame.localScale = Vector3.one;

        PaperDrawableSurface target =
            visualObject.GetComponent<PaperDrawableSurface>();
        if (target == null)
        {
            target = Undo.AddComponent<PaperDrawableSurface>(visualObject);
        }

        SerializedObject targetSurface = new SerializedObject(target);
        targetSurface.FindProperty("platformRoot").objectReferenceValue = frame;
        targetSurface.FindProperty("surfaceCollider").objectReferenceValue =
            surfaceCollider;
        targetSurface.FindProperty("halfExtents").vector2Value = halfExtents;
        targetSurface.ApplyModifiedPropertiesWithoutUndo();

        if (sourceArea != null)
        {
            PaperSurfaceArea targetArea =
                visualObject.GetComponent<PaperSurfaceArea>();
            if (targetArea == null)
            {
                targetArea = Undo.AddComponent<PaperSurfaceArea>(visualObject);
            }

            SerializedObject sourceAreaData =
                new SerializedObject(sourceArea);
            SerializedObject targetAreaData =
                new SerializedObject(targetArea);
            targetAreaData.FindProperty("spawnPoint").objectReferenceValue =
                sourceAreaData.FindProperty("spawnPoint").objectReferenceValue;
            targetAreaData.FindProperty("rotatePaperOnEnter").boolValue =
                sourceAreaData.FindProperty("rotatePaperOnEnter").boolValue;
            targetAreaData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(targetArea);
        }

        UpdateFrameReferences(frame, sourceRoot);
        Undo.RecordObject(source.gameObject, "Disable legacy paper surface");
        source.gameObject.SetActive(false);

        EditorUtility.SetDirty(frame);
        EditorUtility.SetDirty(target);
        EditorUtility.SetDirty(visualObject);
        return target;
    }

    private static void UpdateFrameReferences(
        Transform frame,
        Transform legacySurface)
    {
        PaperSeamGate[] gates =
            frame.GetComponentsInChildren<PaperSeamGate>(true);
        foreach (PaperSeamGate gate in gates)
        {
            SerializedObject gateData = new SerializedObject(gate);
            SerializedProperty surfaceFrame =
                gateData.FindProperty("surfaceFrame");
            if (surfaceFrame.objectReferenceValue == legacySurface)
            {
                surfaceFrame.objectReferenceValue = frame;
                gateData.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(gate);
            }
        }
    }

    private static void DisableLegacyA1JourneyGate(
        List<PaperDrawableSurface> surfaces)
    {
        foreach (PaperDrawableSurface surface in surfaces)
        {
            PaperSeamGate[] gates =
                surface.GetComponentsInChildren<PaperSeamGate>(true);
            foreach (PaperSeamGate gate in gates)
            {
                if (gate.name != "PaperSeamGate_A1_Journey")
                {
                    continue;
                }

                Undo.RecordObject(gate, "Disable legacy A1 Journey gate");
                gate.enabled = false;
                EditorUtility.SetDirty(gate);
            }
        }
    }

    private static Vector3 GetColliderCenter(Collider collider)
    {
        BoxCollider box = collider as BoxCollider;
        return box != null
            ? box.transform.TransformPoint(box.center)
            : collider.bounds.center;
    }

    private static void ResolveColliderPlane(
        Collider collider,
        Vector3 previousRight,
        Vector3 previousForward,
        out Quaternion rotation,
        out Vector2 halfExtents)
    {
        BoxCollider box = collider as BoxCollider;
        if (box == null)
        {
            rotation = collider.transform.rotation;
            halfExtents = new Vector2(1f, 1f);
            return;
        }

        Vector3[] localAxes =
        {
            Vector3.right,
            Vector3.up,
            Vector3.forward
        };
        float[] sizes = { box.size.x, box.size.y, box.size.z };
        int normalIndex = 0;
        if (sizes[1] < sizes[normalIndex]) normalIndex = 1;
        if (sizes[2] < sizes[normalIndex]) normalIndex = 2;

        List<int> planeAxes = new List<int>();
        for (int index = 0; index < 3; index++)
        {
            if (index != normalIndex)
            {
                planeAxes.Add(index);
            }
        }

        Vector3 firstAxis = collider.transform.TransformDirection(
            localAxes[planeAxes[0]]
        ).normalized;
        Vector3 secondAxis = collider.transform.TransformDirection(
            localAxes[planeAxes[1]]
        ).normalized;
        bool firstIsHorizontal =
            Mathf.Abs(Vector3.Dot(firstAxis, previousRight)) >=
            Mathf.Abs(Vector3.Dot(secondAxis, previousRight));
        int horizontalIndex = firstIsHorizontal
            ? planeAxes[0]
            : planeAxes[1];
        int verticalIndex = firstIsHorizontal
            ? planeAxes[1]
            : planeAxes[0];

        Vector3 horizontal = collider.transform.TransformDirection(
            localAxes[horizontalIndex]
        ).normalized;
        Vector3 vertical = collider.transform.TransformDirection(
            localAxes[verticalIndex]
        ).normalized;
        if (Vector3.Dot(horizontal, previousRight) < 0f)
        {
            horizontal = -horizontal;
        }
        if (Vector3.Dot(vertical, previousForward) < 0f)
        {
            vertical = -vertical;
        }

        Vector3 normal = Vector3.Cross(vertical, horizontal).normalized;
        rotation = Quaternion.LookRotation(vertical, normal);
        halfExtents = new Vector2(
            sizes[horizontalIndex] * 0.5f,
            sizes[verticalIndex] * 0.5f
        );
    }
}
