using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static TankFactory;

// Меню Tools > TANKS > Build Hangar + Battle: создаёт сцены Hangar и Battle.
// Старую SampleScene не меняет, только берёт оттуда эффекты, навешанные на Player.
public static class GameBuilder
{
    private const string OldScene = "Assets/Scenes/SampleScene.unity";
    private const string HangarScene = "Assets/Scenes/Hangar.unity";
    private const string BattleScene = "Assets/Scenes/Battle.unity";
    private const string RosterPath = "Assets/ScriptableObjects/TankRoster.asset";
    private const string PipelinePath = "Assets/Settings/PC_RPAsset.asset";

    [MenuItem("Tools/TANKS/Build Hangar + Battle")]
    private static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("TANKS", "Сначала останови Play.", "OK");
            return;
        }
        if (File.Exists(BattleScene) && !EditorUtility.DisplayDialog("TANKS",
                "Сцены Battle и Hangar уже есть. Собрать заново?\n\nВсё, что ты расставил в них руками, пропадёт. " +
                "Эффекты на префабах останутся.", "Собрать заново", "Отмена"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        try
        {
            Progress("Танки", 0.05f);
            BuildTanks();
            TuneGraphics();

            Progress("Карта", 0.4f);
            BuildBattle();

            Progress("Ангар", 0.85f);
            BuildHangar();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(HangarScene, true),
                new EditorBuildSettingsScene(BattleScene, true),
                new EditorBuildSettingsScene(OldScene, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("TANKS: ангар и бой собраны, жми Play");
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorUtility.DisplayDialog("TANKS", "Сборка прервалась: " + error.Message + "\n\nПодробности в Console.", "OK");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    [MenuItem("Tools/TANKS/Build Hangar Only")]
    private static void BuildHangarOnly()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("TANKS", "Сначала останови Play.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildHangar();
        AssetDatabase.SaveAssets();
        Debug.Log("TANKS: ангар собран, жми Play");
    }

    private static void BuildHangar()
    {
        NewScene();
        HangarBuilder.Build(LoadRoster());
        CreateVolume("HangarProfile", 0.1f, 0.35f);
        SaveScene(HangarScene);
    }

    // Новая сцена выгружает ассеты из памяти, поэтому список танков загружаем заново перед каждым использованием
    private static TankRoster LoadRoster()
    {
        TankRoster roster = AssetDatabase.LoadAssetAtPath<TankRoster>(RosterPath);
        if (roster == null) throw new FileNotFoundException("нет списка танков " + RosterPath + ", запусти Build Hangar + Battle");
        return roster;
    }

    private static void Progress(string text, float value) => EditorUtility.DisplayProgressBar("TANKS", text + "...", value);

    private static void BuildTanks()
    {
        GameObject oldPlayer = null;
        if (File.Exists(OldScene))
        {
            Scene old = EditorSceneManager.OpenScene(OldScene, OpenSceneMode.Single);
            foreach (GameObject root in old.GetRootGameObjects())
                if (root.name == "Player") oldPlayer = root;
        }
        else
        {
            NewScene();
        }
        BuildAll(oldPlayer);
    }

    private static void BuildBattle()
    {
        NewScene();
        MapBuilder map = new MapBuilder();
        map.Build();
        Progress("Свет и враги", 0.75f);

        // Солнце, небо и дымка
        Light sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.92f, 0.78f);
        sun.intensity = 1.7f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(36f, -42f, 0f);
        RenderSettings.sun = sun;
        RenderSettings.skybox = Sky();
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.46f, 0.54f, 0.66f);
        RenderSettings.ambientEquatorColor = new Color(0.40f, 0.41f, 0.38f);
        RenderSettings.ambientGroundColor = new Color(0.20f, 0.18f, 0.14f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0032f;
        RenderSettings.fogColor = new Color(0.66f, 0.73f, 0.80f);
        CreateVolume("BattleProfile", 0.15f, 0.22f);

        // Камера, старт, интерфейс
        Camera cam = CreateCamera(Color.black, 900f);
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.transform.SetPositionAndRotation(MapBuilder.Spawn + new Vector3(0f, 5.5f, -12f), Quaternion.Euler(12f, 0f, 0f));
        TankCamera tankCamera = cam.gameObject.AddComponent<TankCamera>();
        Transform spawn = Empty("Player Spawn", null, MapBuilder.Spawn);

        BattleManager manager = new GameObject("Battle Manager").AddComponent<BattleManager>();
        Set(manager, "roster", LoadRoster());
        Set(manager, "spawnPoint", spawn);
        Set(manager, "tankCamera", tankCamera);

        BattleHud hud = new GameObject("HUD").AddComponent<BattleHud>();
        Set(hud, "tankCamera", tankCamera);
        Set(hud, "minimap", map.Minimap);
        Set(hud, "mapSize", MapBuilder.PlaySize);

        PlaceEnemies();
        SaveScene(BattleScene);
    }

    private static void PlaceEnemies()
    {
        GameObject prefab = PrepareEnemy();
        if (prefab == null)
        {
            Debug.LogError("TANKS: нет префаба Assets/Prefabs/EnemyTank, бой собран без врагов");
            return;
        }

        Transform enemies = new GameObject("Enemies").transform;
        for (int i = 0; i < MapBuilder.Routes.Length; i++)
        {
            Vector3[] route = MapBuilder.Routes[i];
            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, enemies);
            enemy.name = "Enemy " + (i + 1);
            enemy.transform.SetPositionAndRotation(route[0] + Vector3.up * 0.05f, Quaternion.Euler(0f, 180f, 0f));

            SerializedObject so = new SerializedObject(enemy.GetComponent<EnemyTankAI>());
            SerializedProperty points = so.FindProperty("patrolPoints");
            points.arraySize = route.Length;
            for (int p = 0; p < route.Length; p++) points.GetArrayElementAtIndex(p).vector3Value = route[p];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ---------- Графика ----------

    public static Camera CreateCamera(Color background, float far)
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
        Camera cam = cameraObject.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = far;

        UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        return cam;
    }

    private static void CreateVolume(string profileName, float exposure, float vignetteAmount)
    {
        string path = "Assets/Settings/" + profileName + ".asset";
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            AddEffect<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);

            Bloom bloom = AddEffect<Bloom>(profile);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);

            ColorAdjustments colors = AddEffect<ColorAdjustments>(profile);
            colors.postExposure.Override(exposure);
            colors.contrast.Override(8f);
            colors.saturation.Override(6f);

            AddEffect<WhiteBalance>(profile).temperature.Override(6f);

            Vignette vignette = AddEffect<Vignette>(profile);
            vignette.intensity.Override(vignetteAmount);
            vignette.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);
        }

        Volume volume = new GameObject("Post Processing", typeof(Volume)).GetComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    private static T AddEffect<T>(VolumeProfile profile) where T : VolumeComponent
    {
        T effect = profile.Add<T>();
        effect.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(effect, profile);
        return effect;
    }

    private static Material Sky()
    {
        const string path = "Assets/Art/Materials/Sky.mat";
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (sky != null) return sky;
        sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunSize", 0.035f);
        sky.SetFloat("_AtmosphereThickness", 0.85f);
        sky.SetColor("_SkyTint", new Color(0.47f, 0.52f, 0.56f));
        sky.SetColor("_GroundColor", new Color(0.55f, 0.58f, 0.60f));
        sky.SetFloat("_Exposure", 1.15f);
        AssetDatabase.CreateAsset(sky, path);
        return sky;
    }

    // Тени дальше и чётче: карта стала больше
    private static void TuneGraphics()
    {
        RenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
        if (pipeline == null) return;
        SerializedObject so = new SerializedObject(pipeline);
        SerializedProperty distance = so.FindProperty("m_ShadowDistance");
        SerializedProperty resolution = so.FindProperty("m_MainLightShadowmapResolution");
        if (distance != null) distance.floatValue = 130f;
        if (resolution != null) resolution.intValue = 4096;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pipeline);
    }

    private static void NewScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

    private static void SaveScene(string path)
    {
        if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path))
            throw new IOException("не удалось сохранить сцену " + path);
    }
}
