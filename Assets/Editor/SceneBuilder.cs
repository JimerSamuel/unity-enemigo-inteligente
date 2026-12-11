using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneBuilder
{
    [MenuItem("Tools/Construir Escena Enemigo Inteligente")]
    public static void BuildDemoScene()
    {
        EnsureDirectories();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Texture2D gridTex = CreateGridTextureAsset("Assets/Materials/ArenaGrid.png");
        Material floorMat = CreateMaterialAsset("Assets/Materials/FloorMat.mat", new Color(0.14f, 0.17f, 0.22f), 0.15f, 0.35f, gridTex, new Vector2(18f, 18f));
        Material wallMat = CreateMaterialAsset("Assets/Materials/WallMat.mat", new Color(0.18f, 0.22f, 0.29f), 0.3f, 0.55f);
        Material accentCyanMat = CreateEmissiveMaterialAsset("Assets/Materials/AccentCyan.mat", new Color(0.1f, 0.85f, 1f), 1.5f);
        Material accentOrangeMat = CreateEmissiveMaterialAsset("Assets/Materials/AccentOrange.mat", new Color(1f, 0.6f, 0.12f), 1.4f);
        Material enemyArmorMat = CreateMaterialAsset("Assets/Materials/EnemyArmor.mat", new Color(0.19f, 0.22f, 0.28f), 0.65f, 0.72f);
        Material enemyTrimMat = CreateMaterialAsset("Assets/Materials/EnemyTrim.mat", new Color(0.75f, 0.22f, 0.24f), 0.4f, 0.6f);
        Material enemyVisorMat = CreateEmissiveMaterialAsset("Assets/Materials/EnemyVisor.mat", new Color(0.1f, 0.9f, 1f), 1.8f);
        Material playerSuitMat = CreateMaterialAsset("Assets/Materials/PlayerSuit.mat", new Color(0.18f, 0.52f, 0.88f), 0.2f, 0.55f);
        Material playerAccentMat = CreateMaterialAsset("Assets/Materials/PlayerAccent.mat", new Color(0.92f, 0.95f, 0.98f), 0.15f, 0.6f);
        Material playerVisorMat = CreateEmissiveMaterialAsset("Assets/Materials/PlayerVisor.mat", new Color(0.95f, 0.82f, 0.25f), 1.2f);
        Material pillarMat = CreateMaterialAsset("Assets/Materials/PillarMat.mat", new Color(0.24f, 0.28f, 0.35f), 0.45f, 0.6f);

        SetupLighting();
        BuildArenaEnvironment(floorMat, wallMat, pillarMat, accentCyanMat);

        Transform posA = CreatePatrolBeacon("posA", new Vector3(-8f, 0f, 3f), accentCyanMat, pillarMat);
        Transform posB = CreatePatrolBeacon("posB", new Vector3(8f, 0f, 3f), accentOrangeMat, pillarMat);

        GameObject playerObj = BuildPlayerCharacter(new Vector3(0f, 0f, -9f), playerSuitMat, playerAccentMat, playerVisorMat);
        GameObject enemyObj = BuildEnemySentinel(posA.position, enemyArmorMat, enemyTrimMat, enemyVisorMat);

        EnemyAI enemyAI = enemyObj.AddComponent<EnemyAI>();
        enemyAI.ConfigureReferences(posA, posB, playerObj.transform);

        EnemyRigAnimator rigAnim = enemyObj.AddComponent<EnemyRigAnimator>();
        rigAnim.Configure(enemyAI);

        GameObject coneObj = new GameObject("VisionConeVisual");
        coneObj.transform.SetParent(enemyObj.transform, false);
        VisionConeVisual coneVisual = coneObj.AddComponent<VisionConeVisual>();
        coneVisual.Configure(enemyAI);

        GameObject territoryObj = new GameObject("PatrolTerritoryVisual");
        PatrolTerritoryVisual territoryVisual = territoryObj.AddComponent<PatrolTerritoryVisual>();
        territoryVisual.Configure(enemyAI);

        PlayerController playerController = playerObj.AddComponent<PlayerController>();
        playerController.Configure(enemyAI);

        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.07f, 0.09f, 0.14f);
        cam.fieldOfView = 45f;
        camObj.AddComponent<AudioListener>();
        camObj.transform.position = new Vector3(0f, 25f, -18f);
        camObj.transform.LookAt(Vector3.zero);

        CameraFollow camFollow = camObj.AddComponent<CameraFollow>();
        camFollow.Configure(playerObj.transform);

        GameObject hudObj = new GameObject("SimulationHUD");
        SimulationHUD hud = hudObj.AddComponent<SimulationHUD>();
        hud.Configure(enemyAI, camFollow);

        string scenePath = "Assets/Scenes/EnemyDemoScene.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(scenePath, true)
        };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void EnsureDirectories()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
        {
            AssetDatabase.CreateFolder("Assets", "Scenes");
        }
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }
    }

    private static void SetupLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.32f, 0.40f, 0.55f);
        RenderSettings.ambientEquatorColor = new Color(0.20f, 0.24f, 0.32f);
        RenderSettings.ambientGroundColor = new Color(0.10f, 0.12f, 0.16f);

        GameObject sunObj = new GameObject("Directional Light");
        Light sun = sunObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.96f, 0.90f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sunObj.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
    }

    private static void BuildArenaEnvironment(Material floorMat, Material wallMat, Material pillarMat, Material accentMat)
    {
        GameObject envRoot = new GameObject("Environment");

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "ArenaFloor";
        floor.transform.SetParent(envRoot.transform, false);
        floor.transform.position = new Vector3(0f, -0.25f, 0f);
        floor.transform.localScale = new Vector3(48f, 0.5f, 48f);
        floor.GetComponent<Renderer>().sharedMaterial = floorMat;

        CreateWall(envRoot.transform, "WallNorth", new Vector3(0f, 0.9f, 24f), new Vector3(48f, 1.8f, 0.8f), wallMat, accentMat);
        CreateWall(envRoot.transform, "WallSouth", new Vector3(0f, 0.9f, -24f), new Vector3(48f, 1.8f, 0.8f), wallMat, accentMat);
        CreateWall(envRoot.transform, "WallEast", new Vector3(24f, 0.9f, 0f), new Vector3(0.8f, 1.8f, 48f), wallMat, accentMat);
        CreateWall(envRoot.transform, "WallWest", new Vector3(-24f, 0.9f, 0f), new Vector3(0.8f, 1.8f, 48f), wallMat, accentMat);

        Vector3[] pillarPositions =
        {
            new Vector3(-18f, 0f, 16f),
            new Vector3(18f, 0f, 16f),
            new Vector3(-18f, 0f, -16f),
            new Vector3(18f, 0f, -16f)
        };

        for (int i = 0; i < pillarPositions.Length; i++)
        {
            CreateCornerPillar(envRoot.transform, $"CornerPillar_{i + 1}", pillarPositions[i], pillarMat, accentMat);
        }
    }

    private static void CreateWall(Transform parent, string wallName, Vector3 pos, Vector3 scale, Material wallMat, Material accentMat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = wallName;
        wall.transform.SetParent(parent, false);
        wall.transform.position = pos;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().sharedMaterial = wallMat;

        GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        trim.name = wallName + "_Trim";
        trim.transform.SetParent(wall.transform, false);
        trim.transform.localPosition = new Vector3(0f, 0.52f, 0f);
        trim.transform.localScale = new Vector3(1.005f, 0.08f, 1.005f);
        trim.GetComponent<Renderer>().sharedMaterial = accentMat;
        Object.DestroyImmediate(trim.GetComponent<Collider>());
    }

    private static void CreateCornerPillar(Transform parent, string name, Vector3 pos, Material pillarMat, Material accentMat)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        GameObject baseCol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        baseCol.transform.SetParent(root.transform, false);
        baseCol.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        baseCol.transform.localScale = new Vector3(1.6f, 1.8f, 1.6f);
        baseCol.GetComponent<Renderer>().sharedMaterial = pillarMat;

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.transform.SetParent(root.transform, false);
        ring.transform.localPosition = new Vector3(0f, 3.3f, 0f);
        ring.transform.localScale = new Vector3(1.85f, 0.14f, 1.85f);
        ring.GetComponent<Renderer>().sharedMaterial = accentMat;
        Object.DestroyImmediate(ring.GetComponent<Collider>());
    }

    private static Transform CreatePatrolBeacon(string beaconName, Vector3 position, Material glowMat, Material baseMat)
    {
        GameObject beacon = new GameObject(beaconName);
        beacon.transform.position = position;

        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pad.name = "Pad";
        pad.transform.SetParent(beacon.transform, false);
        pad.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        pad.transform.localScale = new Vector3(1.4f, 0.05f, 1.4f);
        pad.GetComponent<Renderer>().sharedMaterial = baseMat;
        Object.DestroyImmediate(pad.GetComponent<Collider>());

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "GlowRing";
        ring.transform.SetParent(beacon.transform, false);
        ring.transform.localPosition = new Vector3(0f, 0.09f, 0f);
        ring.transform.localScale = new Vector3(1.0f, 0.04f, 1.0f);
        ring.GetComponent<Renderer>().sharedMaterial = glowMat;
        Object.DestroyImmediate(ring.GetComponent<Collider>());

        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "HologramPole";
        pole.transform.SetParent(beacon.transform, false);
        pole.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        pole.transform.localScale = new Vector3(0.12f, 1.0f, 0.12f);
        pole.GetComponent<Renderer>().sharedMaterial = glowMat;
        Object.DestroyImmediate(pole.GetComponent<Collider>());

        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "BeaconOrb";
        orb.transform.SetParent(beacon.transform, false);
        orb.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        orb.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);
        orb.GetComponent<Renderer>().sharedMaterial = glowMat;
        Object.DestroyImmediate(orb.GetComponent<Collider>());

        return beacon.transform;
    }

    private static GameObject BuildEnemySentinel(Vector3 position, Material armorMat, Material trimMat, Material visorMat)
    {
        GameObject enemy = new GameObject("Enemy");
        enemy.transform.position = position;

        GameObject chassis = new GameObject("Chassis");
        chassis.transform.SetParent(enemy.transform, false);
        chassis.transform.localPosition = new Vector3(0f, 0.15f, 0f);

        CreatePart("LowerThruster", PrimitiveType.Cylinder, chassis.transform, new Vector3(0f, 0.28f, 0f), new Vector3(0.75f, 0.22f, 0.75f), trimMat);
        CreatePart("Torso", PrimitiveType.Cube, chassis.transform, new Vector3(0f, 0.95f, 0f), new Vector3(1.05f, 0.95f, 0.85f), armorMat);
        CreatePart("ChestPlate", PrimitiveType.Cube, chassis.transform, new Vector3(0f, 1.02f, 0.44f), new Vector3(0.78f, 0.55f, 0.14f), trimMat);
        CreatePart("LeftShoulder", PrimitiveType.Sphere, chassis.transform, new Vector3(-0.72f, 1.18f, 0f), new Vector3(0.5f, 0.5f, 0.5f), trimMat);
        CreatePart("RightShoulder", PrimitiveType.Sphere, chassis.transform, new Vector3(0.72f, 1.18f, 0f), new Vector3(0.5f, 0.5f, 0.5f), trimMat);
        CreatePart("LeftArm", PrimitiveType.Capsule, chassis.transform, new Vector3(-0.78f, 0.72f, 0.1f), new Vector3(0.28f, 0.42f, 0.28f), armorMat);
        CreatePart("RightArm", PrimitiveType.Capsule, chassis.transform, new Vector3(0.78f, 0.72f, 0.1f), new Vector3(0.28f, 0.42f, 0.28f), armorMat);

        GameObject head = new GameObject("Head");
        head.transform.SetParent(chassis.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.72f, 0f);

        CreatePart("HeadShell", PrimitiveType.Cube, head.transform, Vector3.zero, new Vector3(0.76f, 0.56f, 0.76f), armorMat);
        CreatePart("Visor", PrimitiveType.Cube, head.transform, new Vector3(0f, 0.02f, 0.39f), new Vector3(0.62f, 0.20f, 0.08f), visorMat);

        GameObject radarPivot = new GameObject("RadarPivot");
        radarPivot.transform.SetParent(head.transform, false);
        radarPivot.transform.localPosition = new Vector3(0f, 0.38f, 0f);
        CreatePart("AntennaStem", PrimitiveType.Cylinder, radarPivot.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.08f, 0.14f, 0.08f), trimMat);
        CreatePart("RadarBar", PrimitiveType.Cube, radarPivot.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.65f, 0.08f, 0.12f), visorMat);

        GameObject statusCrystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
        statusCrystal.name = "StatusCrystal";
        statusCrystal.transform.SetParent(enemy.transform, false);
        statusCrystal.transform.localPosition = new Vector3(0f, 2.65f, 0f);
        statusCrystal.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
        statusCrystal.transform.localScale = new Vector3(0.32f, 0.32f, 0.32f);
        statusCrystal.GetComponent<Renderer>().sharedMaterial = visorMat;
        Object.DestroyImmediate(statusCrystal.GetComponent<Collider>());

        return enemy;
    }

    private static GameObject BuildPlayerCharacter(Vector3 position, Material suitMat, Material accentMat, Material visorMat)
    {
        GameObject player = new GameObject("Player");
        player.transform.position = position;

        GameObject pivot = new GameObject("BodyPivot");
        pivot.transform.SetParent(player.transform, false);

        CreatePart("LeftLeg", PrimitiveType.Capsule, pivot.transform, new Vector3(-0.22f, 0.42f, 0f), new Vector3(0.28f, 0.42f, 0.28f), suitMat);
        CreatePart("RightLeg", PrimitiveType.Capsule, pivot.transform, new Vector3(0.22f, 0.42f, 0f), new Vector3(0.28f, 0.42f, 0.28f), suitMat);
        CreatePart("Torso", PrimitiveType.Cube, pivot.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.76f, 0.78f, 0.46f), suitMat);
        CreatePart("Backpack", PrimitiveType.Cube, pivot.transform, new Vector3(0f, 1.08f, -0.32f), new Vector3(0.52f, 0.58f, 0.24f), accentMat);
        CreatePart("LeftArm", PrimitiveType.Capsule, pivot.transform, new Vector3(-0.52f, 1.02f, 0f), new Vector3(0.24f, 0.38f, 0.24f), accentMat);
        CreatePart("RightArm", PrimitiveType.Capsule, pivot.transform, new Vector3(0.52f, 1.02f, 0f), new Vector3(0.24f, 0.38f, 0.24f), accentMat);
        CreatePart("Head", PrimitiveType.Sphere, pivot.transform, new Vector3(0f, 1.72f, 0f), new Vector3(0.58f, 0.58f, 0.58f), accentMat);
        CreatePart("Visor", PrimitiveType.Cube, pivot.transform, new Vector3(0f, 1.74f, 0.24f), new Vector3(0.42f, 0.20f, 0.14f), visorMat);

        return player;
    }

    private static GameObject CreatePart(string partName, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        part.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        return part;
    }

    private static Texture2D CreateGridTextureAsset(string assetPath)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        Color baseColor = new Color(0.14f, 0.17f, 0.22f);
        Color majorLine = new Color(0.24f, 0.33f, 0.45f);
        Color minorLine = new Color(0.18f, 0.23f, 0.30f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isMajor = x < 4 || y < 4 || x >= size - 2 || y >= size - 2;
                bool isMinor = (x % 64 < 2) || (y % 64 < 2);
                tex.SetPixel(x, y, isMajor ? majorLine : (isMinor ? minorLine : baseColor));
            }
        }
        tex.Apply();

        byte[] pngData = tex.EncodeToPNG();
        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(fullPath, pngData);
        AssetDatabase.ImportAsset(assetPath);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    private static Material CreateMaterialAsset(string path, Color color, float metallic, float smoothness, Texture2D mainTex = null, Vector2? tiling = null)
    {
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", smoothness);
        if (mainTex != null)
        {
            mat.mainTexture = mainTex;
            if (tiling.HasValue)
            {
                mat.mainTextureScale = tiling.Value;
            }
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static Material CreateEmissiveMaterialAsset(string path, Color color, float intensity)
    {
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        mat.SetFloat("_Metallic", 0.1f);
        mat.SetFloat("_Glossiness", 0.85f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * intensity);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
