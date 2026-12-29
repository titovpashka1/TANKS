using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Меню Tools > TANKS > Build WoT Battle: собирает бой в открытой сцене.
// Player не пересоздаётся, поэтому навешанные на него эффекты остаются.
// Существующие префабы и материалы не перезаписываются (у снаряда меняется только скорость).
public static class TanksSceneBuilder
{
    private const string ShellPath = "Assets/Prefabs/Shell.prefab";
    private const string EnemyPath = "Assets/Prefabs/EnemyTank.prefab";
    private const string MaterialsPath = "Assets/Art/Materials/";

    [MenuItem("Tools/TANKS/Build WoT Battle")]
    private static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("TANKS", "Сначала останови Play.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("TANKS",
                "Собрать бой в стиле WoT?\n\nОбъекты Arena, Enemies и HUD будут заменены новыми. " +
                "Player и его эффекты останутся.", "Собрать", "Отмена"))
            return;

        Scene scene = SceneManager.GetActiveScene();
        Undo.SetCurrentGroupName("Build WoT Battle");
        foreach (string name in new[] { "Arena", "Enemies", "HUD" })
        {
            GameObject old = FindRoot(scene, name);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }

        Shell shell = GetShellPrefab();
        BuildArena();

        GameObject player = FindRoot(scene, "Player");
        if (player == null)
        {
            player = CreateTank(shell);
            Undo.RegisterCreatedObjectUndo(player, "Create Player");
        }
        else
        {
            Undo.RegisterFullObjectHierarchyUndo(player, "Upgrade Player");
        }

        if (!SetupPlayer(player)) return;
        BuildEnemies(player);
        SetupCameraAndHud(player);

        Selection.activeGameObject = player;
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        bool saved = EditorSceneManager.SaveScene(scene);
        Debug.Log(saved ? "TANKS: бой собран и сохранён" : "TANKS: бой собран, но НЕ сохранён, нажми Ctrl+S");
    }

    // ---------- Танки ----------

    private static GameObject CreateTank(Shell shell)
    {
        Material tankMat = GetMaterial("Tank", new Color(0.25f, 0.45f, 0.2f));
        Material barrelMat = GetMaterial("Barrel", new Color(0.15f, 0.2f, 0.15f));

        GameObject tank = new GameObject("Player");
        Cube("Body", tank.transform, new Vector3(0f, 0.4f, 0f), new Vector3(2f, 0.8f, 3f), tankMat);
        Transform turret = Empty("Turret", tank.transform, new Vector3(0f, 1.05f, 0f));
        Cube("Head", turret, Vector3.zero, new Vector3(1.2f, 0.5f, 1.2f), tankMat);
        GameObject barrel = Cube("Barrel", turret, new Vector3(0f, 0f, 1.35f), new Vector3(0.25f, 0.25f, 1.6f), barrelMat);
        Object.DestroyImmediate(barrel.GetComponent<Collider>());
        Transform firePoint = Empty("FirePoint", turret, new Vector3(0f, 0f, 2.4f));

        tank.AddComponent<TankMovement>();
        Set(tank.AddComponent<TankTurret>(), "turret", turret);
        TankShooting shooting = tank.AddComponent<TankShooting>();
        Set(shooting, "firePoint", firePoint);
        Set(shooting, "shellPrefab", shell);
        return tank;
    }

    private static bool SetupPlayer(GameObject player)
    {
        TankMovement movement = GetOrAdd<TankMovement>(player);
        TankTurret tankTurret = GetOrAdd<TankTurret>(player);
        TankShooting shooting = GetOrAdd<TankShooting>(player);
        TankHealth health = GetOrAdd<TankHealth>(player);

        Transform turret = player.transform.Find("Turret");
        if (turret == null)
        {
            EditorUtility.DisplayDialog("TANKS", "Внутри Player нет объекта Turret. Верни ему это имя и повтори.", "OK");
            return false;
        }

        // Ствол и точка выстрела переезжают в Gun, чтобы пушка могла подниматься
        Transform gun = turret.Find("Gun");
        if (gun == null) gun = Empty("Gun", turret, new Vector3(0f, 0f, 0.6f));
        foreach (string name in new[] { "Barrel", "FirePoint" })
        {
            Transform part = turret.Find(name);
            if (part != null) part.SetParent(gun, true);
        }

        player.transform.SetPositionAndRotation(new Vector3(0f, 0f, -60f), Quaternion.identity);
        player.GetComponent<Rigidbody>().mass = 30f;

        Set(movement, "playerControlled", true);
        Set(movement, "moveSpeed", 11f);
        Set(movement, "acceleration", 5f);
        Set(movement, "turnSpeed", 55f);

        Set(tankTurret, "turret", turret);
        Set(tankTurret, "gun", gun);
        Set(tankTurret, "rotateSpeed", 45f);

        Set(shooting, "playerControlled", true);
        Set(shooting, "reloadTime", 3.5f);

        Set(health, "isPlayer", true);
        return true;
    }

    private static void BuildEnemies(GameObject player)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath);
        if (prefab == null) prefab = CreateEnemyPrefab(player);

        Transform enemies = new GameObject("Enemies").transform;
        Vector3[][] routes =
        {
            new[] { new Vector3(-10f, 0f, 20f), new Vector3(12f, 0f, 20f) },
            new[] { new Vector3(-38f, 0f, -10f), new Vector3(-38f, 0f, 30f) },
            new[] { new Vector3(36f, 0f, -10f), new Vector3(36f, 0f, 35f) },
            new[] { new Vector3(-30f, 0f, 45f), new Vector3(-5f, 0f, 45f) },
            new[] { new Vector3(10f, 0f, 48f), new Vector3(30f, 0f, 45f) },
        };

        for (int i = 0; i < routes.Length; i++)
        {
            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, enemies);
            enemy.name = "Enemy " + (i + 1);
            enemy.transform.SetPositionAndRotation(routes[i][0], Quaternion.Euler(0f, 180f, 0f));

            SerializedObject so = new SerializedObject(enemy.GetComponent<EnemyTankAI>());
            SerializedProperty points = so.FindProperty("patrolPoints");
            points.arraySize = routes[i].Length;
            for (int p = 0; p < routes[i].Length; p++)
                points.GetArrayElementAtIndex(p).vector3Value = routes[i][p];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        Undo.RegisterCreatedObjectUndo(enemies.gameObject, "Create Enemies");
    }

    private static GameObject CreateEnemyPrefab(GameObject player)
    {
        // Враг - копия игрока, вместе с уже навешанными эффектами
        GameObject enemy = Object.Instantiate(player);
        enemy.name = "EnemyTank";
        enemy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        Material material = GetMaterial("EnemyTank", new Color(0.5f, 0.22f, 0.16f));
        foreach (MeshRenderer part in enemy.GetComponentsInChildren<MeshRenderer>())
            if (part.name != "Barrel") part.sharedMaterial = material;

        TankMovement movement = enemy.GetComponent<TankMovement>();
        Set(movement, "playerControlled", false);
        Set(movement, "moveSpeed", 5f);

        TankShooting shooting = enemy.GetComponent<TankShooting>();
        Set(shooting, "playerControlled", false);
        Set(shooting, "reloadTime", 5f);
        Set(shooting, "damage", 120f);
        Set(shooting, "penetration", 100f);
        Set(shooting, "minSpread", 0.9f);
        Set(enemy.GetComponent<TankTurret>(), "rotateSpeed", 30f);

        TankHealth health = enemy.GetComponent<TankHealth>();
        Set(health, "isPlayer", false);
        Set(health, "maxHealth", 600f);

        enemy.AddComponent<EnemyTankAI>();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(enemy, EnemyPath);
        Object.DestroyImmediate(enemy);
        return prefab;
    }

    private static Shell GetShellPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
        if (prefab == null)
        {
            GameObject temp = Cube("Shell", null, Vector3.zero, new Vector3(0.3f, 0.3f, 0.5f),
                GetMaterial("Shell", new Color(1f, 0.75f, 0.2f)));
            Object.DestroyImmediate(temp.GetComponent<Collider>());
            temp.AddComponent<Shell>();
            prefab = PrefabUtility.SaveAsPrefabAsset(temp, ShellPath);
            Object.DestroyImmediate(temp);
        }

        Shell shell = prefab.GetComponent<Shell>();
        if (shell == null)
        {
            Debug.LogError("TANKS: на " + ShellPath + " нет скрипта Shell", prefab);
            return null;
        }
        Set(shell, "speed", 90f);
        EditorUtility.SetDirty(prefab);
        return shell;
    }

    // ---------- Камера и интерфейс ----------

    private static void SetupCameraAndHud(GameObject player)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            Undo.RegisterCreatedObjectUndo(cameraObject, "Create Camera");
            cam = cameraObject.GetComponent<Camera>();
        }

        Undo.RegisterFullObjectHierarchyUndo(cam.gameObject, "Setup Camera");
        TankCamera tankCamera = GetOrAdd<TankCamera>(cam.gameObject);
        Set(tankCamera, "target", player.GetComponent<TankTurret>());
        cam.transform.SetPositionAndRotation(new Vector3(0f, 5.5f, -72f), Quaternion.Euler(12f, 0f, 0f));

        GameObject hud = new GameObject("HUD");
        Set(hud.AddComponent<BattleHud>(), "tankCamera", tankCamera);
        Undo.RegisterCreatedObjectUndo(hud, "Create HUD");
    }

    // ---------- Карта 140 на 140 метров ----------

    private static void BuildArena()
    {
        Material ground = GetMaterial("Grass", new Color(0.33f, 0.4f, 0.22f));
        Material wall = GetMaterial("Wall", new Color(0.55f, 0.55f, 0.58f));
        Material house = GetMaterial("House", new Color(0.62f, 0.5f, 0.38f));
        Material roof = GetMaterial("Roof", new Color(0.42f, 0.2f, 0.15f));
        Material trunk = GetMaterial("Trunk", new Color(0.3f, 0.2f, 0.12f));
        Material leaves = GetMaterial("Leaves", new Color(0.18f, 0.36f, 0.14f));

        Transform arena = new GameObject("Arena").transform;

        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Ground";
        plane.transform.SetParent(arena, false);
        plane.transform.localScale = new Vector3(14.4f, 1f, 14.4f);
        plane.GetComponent<Renderer>().sharedMaterial = ground;

        Cube("Border Left", arena, new Vector3(-71f, 2f, 0f), new Vector3(2f, 4f, 144f), wall);
        Cube("Border Right", arena, new Vector3(71f, 2f, 0f), new Vector3(2f, 4f, 144f), wall);
        Cube("Border Top", arena, new Vector3(0f, 2f, 71f), new Vector3(140f, 4f, 2f), wall);
        Cube("Border Bottom", arena, new Vector3(0f, 2f, -71f), new Vector3(140f, 4f, 2f), wall);

        House("House 1", arena, -20f, -15f, new Vector3(10f, 6f, 8f), house, roof);
        House("House 2", arena, 18f, -18f, new Vector3(8f, 5f, 12f), house, roof);
        House("House 3", arena, 0f, 5f, new Vector3(12f, 7f, 8f), house, roof);
        House("House 4", arena, -25f, 20f, new Vector3(8f, 6f, 12f), house, roof);
        House("House 5", arena, 24f, 18f, new Vector3(12f, 6f, 8f), house, roof);
        House("House 6", arena, -45f, 0f, new Vector3(8f, 5f, 8f), house, roof);
        House("House 7", arena, 46f, -5f, new Vector3(8f, 5f, 10f), house, roof);

        // Низкие стенки закрывают корпус, а башня может стрелять поверх
        Vector2[] covers =
        {
            new Vector2(0f, -38f), new Vector2(-35f, -35f), new Vector2(35f, -38f),
            new Vector2(-10f, 32f), new Vector2(12f, 34f)
        };
        for (int i = 0; i < covers.Length; i++)
            Cube("Cover " + (i + 1), arena, new Vector3(covers[i].x, 0.4f, covers[i].y), new Vector3(9f, 0.8f, 1.5f), wall);

        Vector2[] trees =
        {
            new Vector2(-55f, -50f), new Vector2(-50f, 40f), new Vector2(55f, 45f), new Vector2(52f, -45f),
            new Vector2(-60f, 15f), new Vector2(60f, 20f), new Vector2(-14f, -48f), new Vector2(16f, -52f),
            new Vector2(-38f, 52f), new Vector2(38f, 54f)
        };
        for (int i = 0; i < trees.Length; i++) Tree("Tree " + (i + 1), arena, trees[i], trunk, leaves);

        Undo.RegisterCreatedObjectUndo(arena.gameObject, "Create Arena");
    }

    private static void House(string name, Transform parent, float x, float z, Vector3 size, Material walls, Material roof)
    {
        Transform root = Empty(name, parent, new Vector3(x, 0f, z));
        Cube("Walls", root, new Vector3(0f, size.y / 2f, 0f), size, walls);
        Cube("Roof", root, new Vector3(0f, size.y + 0.25f, 0f), new Vector3(size.x + 1f, 0.5f, size.z + 1f), roof);
    }

    private static void Tree(string name, Transform parent, Vector2 position, Material trunkMat, Material leavesMat)
    {
        Transform root = Empty(name, parent, new Vector3(position.x, 0f, position.y));

        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(root, false);
        trunk.transform.localPosition = new Vector3(0f, 2f, 0f);
        trunk.transform.localScale = new Vector3(0.6f, 2f, 0.6f);
        trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

        GameObject leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leaves.name = "Leaves";
        leaves.transform.SetParent(root, false);
        leaves.transform.localPosition = new Vector3(0f, 5f, 0f);
        leaves.transform.localScale = new Vector3(4f, 4f, 4f);
        leaves.GetComponent<Renderer>().sharedMaterial = leavesMat;
        Object.DestroyImmediate(leaves.GetComponent<Collider>());
    }

    // ---------- Помощники ----------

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
        material.SetFloat("_Smoothness", 0.1f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    private static void Set(Component component, string field, object value)
    {
        SerializedObject so = new SerializedObject(component);
        SerializedProperty property = so.FindProperty(field);
        if (property == null)
        {
            Debug.LogError("TANKS: у " + component.GetType().Name + " нет поля " + field);
            return;
        }

        if (value is float number) property.floatValue = number;
        else if (value is bool flag) property.boolValue = flag;
        else property.objectReferenceValue = (Object)value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name) return root;
        return null;
    }
}
