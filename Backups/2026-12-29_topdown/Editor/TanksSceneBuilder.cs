using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Меню Tools > TANKS > Build Scene: собирает арену и танк в открытой сцене.
// Уже существующие префаб снаряда и материалы не перезаписывает.
public static class TanksSceneBuilder
{
    private const string ShellPath = "Assets/Prefabs/Shell.prefab";
    private const string MaterialsPath = "Assets/Art/Materials/";

    [MenuItem("Tools/TANKS/Build Scene")]
    private static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("TANKS", "Сначала останови Play.", "OK");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        GameObject oldPlayer = FindRoot(scene, "Player");
        GameObject oldArena = FindRoot(scene, "Arena");
        if ((oldPlayer != null || oldArena != null) &&
            !EditorUtility.DisplayDialog("TANKS",
                "В сцене уже есть Player или Arena. Заменить их новыми? Всё, что на них навешано, пропадёт.",
                "Заменить", "Отмена"))
            return;

        Undo.SetCurrentGroupName("Build TANKS Scene");
        if (oldPlayer != null) Undo.DestroyObjectImmediate(oldPlayer);
        if (oldArena != null) Undo.DestroyObjectImmediate(oldArena);

        BuildArena();
        GameObject player = BuildPlayer(GetShellPrefab());
        PlaceCamera();

        Selection.activeGameObject = player;
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        bool saved = EditorSceneManager.SaveScene(scene);
        Debug.Log(saved ? "TANKS: сцена собрана и сохранена" : "TANKS: сцена собрана, но НЕ сохранена, нажми Ctrl+S");
    }

    private static void BuildArena()
    {
        Material groundMat = GetMaterial("Ground", new Color(0.45f, 0.42f, 0.35f));
        Material wallMat = GetMaterial("Wall", new Color(0.55f, 0.55f, 0.58f));

        Transform arena = new GameObject("Arena").transform;

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(arena, false);
        ground.transform.localScale = new Vector3(4.4f, 1f, 3.2f);
        ground.GetComponent<Renderer>().sharedMaterial = groundMat;

        // Стены толщиной от 2 метров, чтобы дуло не просовывалось насквозь
        Cube("Border Left", arena, new Vector3(-21f, 1f, 0f), new Vector3(2f, 2f, 32f), wallMat);
        Cube("Border Right", arena, new Vector3(21f, 1f, 0f), new Vector3(2f, 2f, 32f), wallMat);
        Cube("Border Top", arena, new Vector3(0f, 1f, 15f), new Vector3(40f, 2f, 2f), wallMat);
        Cube("Border Bottom", arena, new Vector3(0f, 1f, -15f), new Vector3(40f, 2f, 2f), wallMat);

        Cube("Wall 1", arena, new Vector3(-8f, 1f, 4f), new Vector3(6f, 2f, 2f), wallMat);
        Cube("Wall 2", arena, new Vector3(8f, 1f, -3f), new Vector3(6f, 2f, 2f), wallMat);
        Cube("Wall 3", arena, new Vector3(-13f, 1f, -5f), new Vector3(2f, 2f, 6f), wallMat);
        Cube("Wall 4", arena, new Vector3(13f, 1f, 6f), new Vector3(2f, 2f, 6f), wallMat);

        Undo.RegisterCreatedObjectUndo(arena.gameObject, "Create Arena");
    }

    private static GameObject BuildPlayer(Shell shellPrefab)
    {
        Material tankMat = GetMaterial("Tank", new Color(0.25f, 0.45f, 0.2f));
        Material barrelMat = GetMaterial("Barrel", new Color(0.15f, 0.2f, 0.15f));

        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(0f, 0f, -8f);
        Cube("Body", player.transform, new Vector3(0f, 0.4f, 0f), new Vector3(2f, 0.8f, 3f), tankMat);

        Transform turret = Empty("Turret", player.transform, new Vector3(0f, 1.05f, 0f));
        Cube("Head", turret, Vector3.zero, new Vector3(1.2f, 0.5f, 1.2f), tankMat);
        GameObject barrel = Cube("Barrel", turret, new Vector3(0f, 0f, 1.35f), new Vector3(0.25f, 0.25f, 1.6f), barrelMat);
        // Без коллайдера дуло не толкает танк, когда упирается в стену
        Object.DestroyImmediate(barrel.GetComponent<Collider>());
        Transform firePoint = Empty("FirePoint", turret, new Vector3(0f, 0f, 2.4f));

        player.AddComponent<TankMovement>(); // Rigidbody добавится сам
        SetReference(player.AddComponent<TankTurret>(), "turret", turret);
        TankShooting shooting = player.AddComponent<TankShooting>();
        SetReference(shooting, "firePoint", firePoint);
        SetReference(shooting, "shellPrefab", shellPrefab);

        Undo.RegisterCreatedObjectUndo(player, "Create Player");
        return player;
    }

    private static Shell GetShellPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
        if (prefab == null)
        {
            GameObject temp = Cube("Shell", null, Vector3.zero, new Vector3(0.3f, 0.3f, 0.5f),
                GetMaterial("Shell", new Color(1f, 0.75f, 0.2f)));
            temp.AddComponent<Shell>(); // Rigidbody добавится сам
            temp.GetComponent<Rigidbody>().useGravity = false;
            prefab = PrefabUtility.SaveAsPrefabAsset(temp, ShellPath);
            Object.DestroyImmediate(temp);
        }

        Shell shell = prefab.GetComponent<Shell>();
        if (shell == null) Debug.LogError("TANKS: на " + ShellPath + " нет скрипта Shell", prefab);
        return shell;
    }

    private static void PlaceCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("TANKS: нет камеры с тегом MainCamera, башня не будет целиться");
            return;
        }

        Undo.RecordObject(cam.transform, "Place Camera");
        cam.transform.SetPositionAndRotation(new Vector3(0f, 26f, -15f), Quaternion.Euler(60f, 0f, 0f));
    }

    private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        return cube;
    }

    private static Transform Empty(string name, Transform parent, Vector3 position)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        return t;
    }

    private static Material GetMaterial(string name, Color color)
    {
        string path = MaterialsPath + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void SetReference(Component component, string field, Object value)
    {
        SerializedObject so = new SerializedObject(component);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name) return root;
        return null;
    }
}
