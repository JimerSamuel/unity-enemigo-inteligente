using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CharacterAssetIntegrator
{
    private const string FbxPath = "Assets/Characters/NathanDrake/NathanDrake.fbx";
    private const string TexturesFolder = "Assets/Characters/NathanDrake/Textures";
    private const string MaterialsFolder = "Assets/Characters/NathanDrake/Materials";
    private const string ControllerPath = "Assets/Animations/PlayerCharacter.controller";
    private const string ScenePath = "Assets/Scenes/EnemyDemoScene.unity";

    [MenuItem("Tools/Integrar Personaje Nathan Drake")]
    public static void IntegrateNathanDrake()
    {
        AssetDatabase.Refresh();
        BindExternalMaterials();

        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbxAsset == null)
        {
            Debug.LogError("No se pudo cargar " + FbxPath);
            return;
        }

        Transform[] allTransforms = fbxAsset.GetComponentsInChildren<Transform>(true);
        SkinnedMeshRenderer[] skinned = fbxAsset.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        MeshRenderer[] staticMeshes = fbxAsset.GetComponentsInChildren<MeshRenderer>(true);

        Debug.Log($"[NathanDrake] Total Transforms: {allTransforms.Length} | SkinnedMeshRenderers: {skinned.Length} | MeshRenderers: {staticMeshes.Length}");
        foreach (Transform t in allTransforms.Take(60))
        {
            Debug.Log($"[NathanDrake] Node: {t.name} (parent: {(t.parent != null ? t.parent.name : "ROOT")})");
        }

        ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (importer != null && skinned.Length == 0)
        {
            importer.animationType = ModelImporterAnimationType.None;
            importer.SaveAndReimport();
            Debug.Log("[NathanDrake] El FBX no contiene huesos (SkinnedMeshRenderer = 0); es una malla estatica en T-Pose.");
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Avatar>().FirstOrDefault();

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject playerObj = GameObject.Find("Player");
        if (playerObj == null)
        {
            Debug.LogError("No se encontro Player en la escena.");
            return;
        }

        Transform oldModel = playerObj.transform.Find("Model");
        if (oldModel != null)
        {
            Object.DestroyImmediate(oldModel.gameObject);
        }

        GameObject modelContainer = new GameObject("Model");
        modelContainer.transform.SetParent(playerObj.transform, false);

        GameObject drakeInstance = PrefabUtility.InstantiatePrefab(fbxAsset) as GameObject;
        drakeInstance.name = "NathanDrake";
        drakeInstance.transform.SetParent(modelContainer.transform, false);
        drakeInstance.transform.localPosition = Vector3.zero;
        drakeInstance.transform.localRotation = Quaternion.identity;
        drakeInstance.transform.localScale = Vector3.one;

        Transform dirtyVariant = drakeInstance.transform.Find("hero-dirty-beatup");
        if (dirtyVariant != null)
        {
            dirtyVariant.gameObject.SetActive(false);
        }

        NormalizeCharacterTransform(drakeInstance, 1.80f);

        Animator animator = drakeInstance.GetComponent<Animator>();
        if (animator == null)
        {
            animator = drakeInstance.AddComponent<Animator>();
        }
        if (avatar != null && avatar.isValid && avatar.isHuman)
        {
            animator.avatar = avatar;
        }
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        PlayerMovement movement = playerObj.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            SerializedObject so = new SerializedObject(movement);
            SerializedProperty animProp = so.FindProperty("animator");
            if (animProp != null)
            {
                animProp.objectReferenceValue = animator;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    [MenuItem("Tools/Configurar Animaciones Idle y Walking")]
    public static void SetupAnimationsForBothCharacters()
    {
        AssetDatabase.Refresh();

        string idleFbxPath = "Assets/Animations/Clips/Breathing_Idle.fbx";
        string walkFbxPath = "Assets/Animations/Clips/Walking.fbx";

        AnimationClip idleClip = ImportHumanoidClip(idleFbxPath, true);
        AnimationClip walkClip = ImportHumanoidClip(walkFbxPath, true);

        if (idleClip == null || walkClip == null)
        {
            Debug.LogError("[Animaciones] No se pudieron extraer los clips de Breathing_Idle.fbx o Walking.fbx.");
            return;
        }

        UpdatePlayerAnimator(idleClip, walkClip);
        AnimatorController enemyController = BuildEnemyAnimator(idleClip, walkClip);

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject enemyObj = GameObject.Find("Enemy");
        if (enemyObj != null)
        {
            Transform modelSlot = enemyObj.transform.Find("Model");
            if (modelSlot == null)
            {
                GameObject slotObj = new GameObject("Model");
                slotObj.transform.SetParent(enemyObj.transform, false);
                modelSlot = slotObj.transform;
            }

            Animator enemyAnimator = modelSlot.GetComponent<Animator>();
            if (enemyAnimator == null)
            {
                enemyAnimator = modelSlot.gameObject.AddComponent<Animator>();
            }
            enemyAnimator.runtimeAnimatorController = enemyController;
            enemyAnimator.applyRootMotion = false;

            EnemyAI enemyAI = enemyObj.GetComponent<EnemyAI>();
            if (enemyAI != null)
            {
                SerializedObject so = new SerializedObject(enemyAI);
                SerializedProperty animProp = so.FindProperty("animator");
                if (animProp != null)
                {
                    animProp.objectReferenceValue = enemyAnimator;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Animaciones] Breathing_Idle y Walking conectados en PlayerCharacter.controller y EnemyCharacter.controller.");
    }

    private static AnimationClip ImportHumanoidClip(string fbxPath, bool loop)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("[Animaciones] No se encontro ModelImporter en " + fbxPath);
            return null;
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.SaveAndReimport();

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
        }

        if (clips != null && clips.Length > 0)
        {
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].loopTime = loop;
                clips[i].loopPose = loop;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        AnimationClip clip = subAssets
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        Avatar avatar = subAssets.OfType<Avatar>().FirstOrDefault();
        GameObject fbxGo = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        int skinnedCount = fbxGo != null ? fbxGo.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length : 0;

        Debug.Log($"[Animaciones] {Path.GetFileName(fbxPath)} -> Clip: {(clip != null ? clip.name : "NULL")} | AvatarHuman: {(avatar != null && avatar.isHuman)} | SkinnedMeshes: {skinnedCount}");
        return clip;
    }

    private static void UpdatePlayerAnimator(AnimationClip idleClip, AnimationClip walkClip)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError("[Animaciones] No se encontro " + ControllerPath);
            return;
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in sm.states)
        {
            if (child.state.name == "Idle")
            {
                child.state.motion = idleClip;
            }
            else if (child.state.name == "Walking")
            {
                child.state.motion = walkClip;
                child.state.speed = 1.0f;
            }
            else if (child.state.name == "Running")
            {
                child.state.motion = walkClip;
                child.state.speed = 1.5f;
            }
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }

    private static AnimatorController BuildEnemyAnimator(AnimationClip idleClip, AnimationClip walkClip)
    {
        string enemyControllerPath = "Assets/Animations/EnemyCharacter.controller";
        if (File.Exists(enemyControllerPath))
        {
            AssetDatabase.DeleteAsset(enemyControllerPath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(enemyControllerPath);
        controller.AddParameter("isWalking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("isChasing", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState idleState = sm.AddState("Idle", new Vector3(260, 120, 0));
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        AnimatorState walkState = sm.AddState("Walking", new Vector3(540, 40, 0));
        walkState.motion = walkClip;
        walkState.speed = 1.0f;

        AnimatorState chaseState = sm.AddState("Chasing", new Vector3(540, 200, 0));
        chaseState.motion = walkClip;
        chaseState.speed = 1.45f;

        AddEnemyTransition(idleState, walkState, ("isWalking", AnimatorConditionMode.If));
        AddEnemyTransition(idleState, chaseState, ("isChasing", AnimatorConditionMode.If));

        AddEnemyTransition(walkState, idleState, ("isWalking", AnimatorConditionMode.IfNot), ("isChasing", AnimatorConditionMode.IfNot));
        AddEnemyTransition(walkState, chaseState, ("isChasing", AnimatorConditionMode.If));

        AddEnemyTransition(chaseState, walkState, ("isWalking", AnimatorConditionMode.If), ("isChasing", AnimatorConditionMode.IfNot));
        AddEnemyTransition(chaseState, idleState, ("isWalking", AnimatorConditionMode.IfNot), ("isChasing", AnimatorConditionMode.IfNot));

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    [MenuItem("Tools/Integrar Enemigo Goon Sully")]
    public static void IntegrateGoonSully()
    {
        const string objPath = "Assets/Characters/GoonSully/goon_sully_lowpoly.obj";
        const string texPath = "Assets/Characters/GoonSully/Textures/goon_sully_lowpoly.png";
        const string matFolder = "Assets/Characters/GoonSully/Materials";
        const string matPath = "Assets/Characters/GoonSully/Materials/GoonSullyMat.mat";
        const string enemyControllerPath = "Assets/Animations/EnemyCharacter.controller";

        if (!AssetDatabase.IsValidFolder(matFolder))
        {
            AssetDatabase.CreateFolder("Assets/Characters/GoonSully", "Materials");
        }

        AssetDatabase.Refresh();

        TextureImporter texImporter = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (texImporter != null)
        {
            texImporter.maxTextureSize = 2048;
            texImporter.SaveAndReimport();
        }

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        Material sullyMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (sullyMat == null)
        {
            sullyMat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(sullyMat, matPath);
        }
        sullyMat.mainTexture = tex;
        sullyMat.color = Color.white;
        sullyMat.SetFloat("_Metallic", 0.05f);
        sullyMat.SetFloat("_Glossiness", 0.22f);
        EditorUtility.SetDirty(sullyMat);

        ModelImporter modelImporter = AssetImporter.GetAtPath(objPath) as ModelImporter;
        if (modelImporter != null)
        {
            modelImporter.animationType = ModelImporterAnimationType.None;
            modelImporter.SaveAndReimport();
        }

        GameObject sullyAsset = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
        if (sullyAsset == null)
        {
            Debug.LogError("[GoonSully] No se pudo cargar " + objPath);
            return;
        }

        AnimatorController enemyController = AssetDatabase.LoadAssetAtPath<AnimatorController>(enemyControllerPath);

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject enemyObj = GameObject.Find("Enemy");
        if (enemyObj == null)
        {
            Debug.LogError("[GoonSully] No se encontro Enemy en la escena.");
            return;
        }

        Transform oldChassis = enemyObj.transform.Find("Chassis");
        if (oldChassis != null)
        {
            oldChassis.gameObject.SetActive(false);
        }

        Transform oldModel = enemyObj.transform.Find("Model");
        if (oldModel != null)
        {
            Object.DestroyImmediate(oldModel.gameObject);
        }

        GameObject modelContainer = new GameObject("Model");
        modelContainer.transform.SetParent(enemyObj.transform, false);

        GameObject sullyInstance = PrefabUtility.InstantiatePrefab(sullyAsset) as GameObject;
        sullyInstance.name = "GoonSully";
        sullyInstance.transform.SetParent(modelContainer.transform, false);
        sullyInstance.transform.localPosition = Vector3.zero;
        sullyInstance.transform.localRotation = Quaternion.identity;
        sullyInstance.transform.localScale = Vector3.one;

        Renderer[] renderers = sullyInstance.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            Material[] mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = sullyMat;
            }
            r.sharedMaterials = mats;
        }

        NormalizeCharacterTransform(sullyInstance, 1.85f);

        Animator animator = sullyInstance.GetComponent<Animator>();
        if (animator == null)
        {
            animator = sullyInstance.AddComponent<Animator>();
        }
        animator.runtimeAnimatorController = enemyController;
        animator.applyRootMotion = false;

        EnemyAI enemyAI = enemyObj.GetComponent<EnemyAI>();
        if (enemyAI != null)
        {
            SerializedObject so = new SerializedObject(enemyAI);
            SerializedProperty animProp = so.FindProperty("animator");
            if (animProp != null)
            {
                animProp.objectReferenceValue = animator;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[GoonSully] Integracion completada en EnemyDemoScene.unity | Renderers: {renderers.Length} | Escala: {sullyInstance.transform.localScale.x:F4}");
    }

    [MenuItem("Tools/Integrar Jugador Vanguard")]
    public static void IntegrateVanguardPlayer()
    {
        const string vanguardFbxPath = "Assets/Characters/Vanguard/Vanguard.fbx";
        const string vanguardTexFolder = "Assets/Characters/Vanguard/Textures";

        if (!AssetDatabase.IsValidFolder(vanguardTexFolder))
        {
            AssetDatabase.CreateFolder("Assets/Characters/Vanguard", "Textures");
        }

        AssetDatabase.Refresh();

        ModelImporter importer = AssetImporter.GetAtPath(vanguardFbxPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("[Vanguard] No se encontro ModelImporter en " + vanguardFbxPath);
            return;
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.ExtractTextures(vanguardTexFolder);
        importer.SaveAndReimport();

        GameObject vanguardAsset = AssetDatabase.LoadAssetAtPath<GameObject>(vanguardFbxPath);
        UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(vanguardFbxPath);
        Avatar avatar = subAssets.OfType<Avatar>().FirstOrDefault();
        int skinnedCount = vanguardAsset != null ? vanguardAsset.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length : 0;

        Debug.Log($"[Vanguard] Avatar: {(avatar != null ? avatar.name : "NULL")} | isValid: {(avatar != null && avatar.isValid)} | isHuman: {(avatar != null && avatar.isHuman)} | SkinnedMeshes: {skinnedCount}");

        if (vanguardAsset == null)
        {
            Debug.LogError("[Vanguard] No se pudo cargar el GameObject.");
            return;
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject playerObj = GameObject.Find("Player");
        if (playerObj == null)
        {
            Debug.LogError("[Vanguard] No se encontro Player en la escena.");
            return;
        }

        Transform oldModel = playerObj.transform.Find("Model");
        if (oldModel != null)
        {
            Object.DestroyImmediate(oldModel.gameObject);
        }

        GameObject modelContainer = new GameObject("Model");
        modelContainer.transform.SetParent(playerObj.transform, false);

        GameObject vanguardInstance = PrefabUtility.InstantiatePrefab(vanguardAsset) as GameObject;
        vanguardInstance.name = "Vanguard";
        vanguardInstance.transform.SetParent(modelContainer.transform, false);
        vanguardInstance.transform.localPosition = Vector3.zero;
        vanguardInstance.transform.localRotation = Quaternion.identity;
        vanguardInstance.transform.localScale = Vector3.one;

        NormalizeCharacterTransform(vanguardInstance, 1.80f);

        Animator animator = vanguardInstance.GetComponent<Animator>();
        if (animator == null)
        {
            animator = vanguardInstance.AddComponent<Animator>();
        }
        if (avatar != null)
        {
            animator.avatar = avatar;
        }
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        PlayerMovement movement = playerObj.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            SerializedObject so = new SerializedObject(movement);
            SerializedProperty animProp = so.FindProperty("animator");
            if (animProp != null)
            {
                animProp.objectReferenceValue = animator;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Vanguard] Integracion completada en EnemyDemoScene.unity | Escala: {vanguardInstance.transform.localScale.x:F4}");
    }

    [MenuItem("Tools/Integrar Enemigo Vampire")]
    public static void IntegrateVampireEnemy()
    {
        const string vampireFbxPath = "Assets/Characters/Vampire/Vampire.fbx";
        const string vampireTexFolder = "Assets/Characters/Vampire/Textures";
        const string enemyControllerPath = "Assets/Animations/EnemyCharacter.controller";

        if (!AssetDatabase.IsValidFolder(vampireTexFolder))
        {
            AssetDatabase.CreateFolder("Assets/Characters/Vampire", "Textures");
        }

        AssetDatabase.Refresh();

        ModelImporter importer = AssetImporter.GetAtPath(vampireFbxPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("[Vampire] No se encontro ModelImporter en " + vampireFbxPath);
            return;
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.ExtractTextures(vampireTexFolder);
        importer.SaveAndReimport();

        GameObject vampireAsset = AssetDatabase.LoadAssetAtPath<GameObject>(vampireFbxPath);
        UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(vampireFbxPath);
        Avatar avatar = subAssets.OfType<Avatar>().FirstOrDefault();
        int skinnedCount = vampireAsset != null ? vampireAsset.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length : 0;

        Debug.Log($"[Vampire] Avatar: {(avatar != null ? avatar.name : "NULL")} | isValid: {(avatar != null && avatar.isValid)} | isHuman: {(avatar != null && avatar.isHuman)} | SkinnedMeshes: {skinnedCount}");

        if (vampireAsset == null)
        {
            Debug.LogError("[Vampire] No se pudo cargar el GameObject.");
            return;
        }

        AnimatorController enemyController = AssetDatabase.LoadAssetAtPath<AnimatorController>(enemyControllerPath);

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject enemyObj = GameObject.Find("Enemy");
        if (enemyObj == null)
        {
            Debug.LogError("[Vampire] No se encontro Enemy en la escena.");
            return;
        }

        Transform oldChassis = enemyObj.transform.Find("Chassis");
        if (oldChassis != null)
        {
            oldChassis.gameObject.SetActive(false);
        }

        Transform oldModel = enemyObj.transform.Find("Model");
        if (oldModel != null)
        {
            Object.DestroyImmediate(oldModel.gameObject);
        }

        GameObject modelContainer = new GameObject("Model");
        modelContainer.transform.SetParent(enemyObj.transform, false);

        GameObject vampireInstance = PrefabUtility.InstantiatePrefab(vampireAsset) as GameObject;
        vampireInstance.name = "Vampire";
        vampireInstance.transform.SetParent(modelContainer.transform, false);
        vampireInstance.transform.localPosition = Vector3.zero;
        vampireInstance.transform.localRotation = Quaternion.identity;
        vampireInstance.transform.localScale = Vector3.one;

        NormalizeCharacterTransform(vampireInstance, 1.85f);

        Animator animator = vampireInstance.GetComponent<Animator>();
        if (animator == null)
        {
            animator = vampireInstance.AddComponent<Animator>();
        }
        if (avatar != null)
        {
            animator.avatar = avatar;
        }
        animator.runtimeAnimatorController = enemyController;
        animator.applyRootMotion = false;

        EnemyAI enemyAI = enemyObj.GetComponent<EnemyAI>();
        if (enemyAI != null)
        {
            SerializedObject so = new SerializedObject(enemyAI);
            SerializedProperty animProp = so.FindProperty("animator");
            if (animProp != null)
            {
                animProp.objectReferenceValue = animator;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Vampire] Integracion completada en EnemyDemoScene.unity | Escala: {vampireInstance.transform.localScale.x:F4}");
    }

    [MenuItem("Tools/Configurar Animacion Run")]
    public static void SetupRunAnimation()
    {
        AssetDatabase.Refresh();

        const string runFbxPath = "Assets/Animations/Clips/Run.fbx";
        const string enemyControllerPath = "Assets/Animations/EnemyCharacter.controller";

        AnimationClip runClip = ImportHumanoidClip(runFbxPath, true);
        if (runClip == null)
        {
            Debug.LogError("[Run] No se pudo extraer el clip de Run.fbx.");
            return;
        }

        AnimatorController playerController = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (playerController != null)
        {
            foreach (ChildAnimatorState child in playerController.layers[0].stateMachine.states)
            {
                if (child.state.name == "Running")
                {
                    child.state.motion = runClip;
                    child.state.speed = 1.0f;
                }
            }
            EditorUtility.SetDirty(playerController);
        }

        AnimatorController enemyController = AssetDatabase.LoadAssetAtPath<AnimatorController>(enemyControllerPath);
        if (enemyController != null)
        {
            foreach (ChildAnimatorState child in enemyController.layers[0].stateMachine.states)
            {
                if (child.state.name == "Chasing")
                {
                    child.state.motion = runClip;
                    child.state.speed = 1.0f;
                }
            }
            EditorUtility.SetDirty(enemyController);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Run] Clip '{runClip.name}' asignado a Running (Player) y Chasing (Enemy).");
    }

    [MenuItem("Tools/Configurar Animacion Jump")]
    public static void SetupJumpAnimation()
    {
        AssetDatabase.Refresh();

        const string jumpFbxPath = "Assets/Animations/Clips/Jump.fbx";

        AnimationClip jumpClip = ImportHumanoidClip(jumpFbxPath, false);
        if (jumpClip == null)
        {
            Debug.LogError("[Jump] No se pudo extraer el clip de Jump.fbx.");
            return;
        }

        AnimatorController playerController = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (playerController != null)
        {
            foreach (ChildAnimatorState child in playerController.layers[0].stateMachine.states)
            {
                if (child.state.name == "Jump")
                {
                    child.state.motion = jumpClip;
                    child.state.speed = 1.0f;
                }
            }
            EditorUtility.SetDirty(playerController);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Jump] Clip '{jumpClip.name}' asignado al estado Jump en PlayerCharacter.controller.");
    }

    private static void AddEnemyTransition(AnimatorState from, AnimatorState to, params (string param, AnimatorConditionMode mode)[] conditions)
    {
        AnimatorStateTransition tr = from.AddTransition(to);
        tr.hasExitTime = false;
        tr.duration = 0.1f;
        foreach (var cond in conditions)
        {
            tr.AddCondition(cond.mode, 0f, cond.param);
        }
    }

    private static void BindExternalMaterials()
    {
        string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder });
        Dictionary<string, Texture2D> texByBase = new Dictionary<string, Texture2D>();
        foreach (string guid in texGuids)
        {
            string texPath = AssetDatabase.GUIDToAssetPath(guid);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null) continue;
            string key = Path.GetFileNameWithoutExtension(texPath).ToLowerInvariant();
            if (key.EndsWith(".tga"))
            {
                key = key.Substring(0, key.Length - 4);
            }
            texByBase[key] = tex;
        }

        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { MaterialsFolder });
        foreach (string guid in matGuids)
        {
            string matPath = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) continue;

            string key = mat.name.ToLowerInvariant();
            if (texByBase.TryGetValue(key, out Texture2D tex))
            {
                mat.mainTexture = tex;
                mat.color = Color.white;
                bool isMetal = key.Contains("buckle") || key.Contains("necklace");
                bool isEye = key.Contains("eye");
                mat.SetFloat("_Metallic", isMetal ? 0.75f : 0.05f);
                mat.SetFloat("_Glossiness", isEye ? 0.85f : (isMetal ? 0.7f : 0.22f));
                EditorUtility.SetDirty(mat);
                Debug.Log($"[NathanDrake] Vinculado {mat.name}.mat -> {tex.name}");
            }
            else
            {
                Debug.LogWarning($"[NathanDrake] Sin textura para material {mat.name}");
            }
        }

        AssetDatabase.SaveAssets();
    }

    private static void NormalizeCharacterTransform(GameObject instance, float targetHeight)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        if (bounds.size.y > 0.001f)
        {
            float scaleFactor = targetHeight / bounds.size.y;
            instance.transform.localScale = Vector3.one * scaleFactor;
        }

        renderers = instance.GetComponentsInChildren<Renderer>();
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        Vector3 localPos = instance.transform.localPosition;
        localPos.y -= bounds.min.y;
        instance.transform.localPosition = localPos;
    }
}
