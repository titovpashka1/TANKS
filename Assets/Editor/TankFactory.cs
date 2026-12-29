using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Собирает три танка игрока: модель, модули, характеристики. Уже навешанные эффекты сохраняет.
public static class TankFactory
{
    private const string PrefabFolder = "Assets/Prefabs/Tanks/";
    private const string DataFolder = "Assets/ScriptableObjects/";
    private const string ShellPath = "Assets/Prefabs/Shell.prefab";
    private const string EnemyPath = "Assets/Prefabs/EnemyTank.prefab";

    private static readonly string[] EffectFields =
    {
        "shootEffectPrefab", "shootSound", "destroyEffectPrefab", "destroySound",
        "fireEffectPrefab", "smokeEffectPrefab", "wreckEffectPrefab"
    };

    private class Spec
    {
        public string Id, Name, Class, Description;
        public float Length, Width, Height, TrackWidth, TrackHeight;
        public Vector3 Turret;                    // ширина, высота, длина башни
        public float TurretZ, GunLength, GunRadius;
        public Color Main, Second, Dark;
        public float Health, Front, Side, Rear;
        public float Damage, Penetration, Reload, MinSpread, AimTime;
        public float Speed, Reverse, Acceleration, Turn, TurretSpeed, Mass;
    }

    private static readonly Spec[] Specs =
    {
        new Spec
        {
            Id = "Tank_Light", Name = "РЫСЬ", Class = "Лёгкий танк",
            Description = "Быстрый и вёрткий, но броня тонкая.\nЗаходи врагам в борт и корму, не стой на месте.",
            Length = 3.4f, Width = 2f, Height = 1f, TrackWidth = 0.38f, TrackHeight = 0.7f,
            Turret = new Vector3(1.15f, 0.48f, 1.3f), TurretZ = 0.1f, GunLength = 1.7f, GunRadius = 0.06f,
            Main = new Color(0.52f, 0.46f, 0.31f), Second = new Color(0.40f, 0.36f, 0.22f), Dark = new Color(0.27f, 0.22f, 0.15f),
            Health = 700f, Front = 60f, Side = 30f, Rear = 20f,
            Damage = 140f, Penetration = 105f, Reload = 2.2f, MinSpread = 0.4f, AimTime = 1.4f,
            Speed = 16f, Reverse = 7f, Acceleration = 8f, Turn = 80f, TurretSpeed = 65f, Mass = 20f
        },
        new Spec
        {
            Id = "Tank_Medium", Name = "ВОЛК", Class = "Средний танк",
            Description = "Всего в меру: скорость, броня и пушка.\nЛучший выбор для первого боя.",
            Length = 3.9f, Width = 2.3f, Height = 1.15f, TrackWidth = 0.45f, TrackHeight = 0.8f,
            Turret = new Vector3(1.4f, 0.56f, 1.6f), TurretZ = 0.15f, GunLength = 2.1f, GunRadius = 0.075f,
            Main = new Color(0.29f, 0.35f, 0.19f), Second = new Color(0.22f, 0.26f, 0.13f), Dark = new Color(0.24f, 0.18f, 0.11f),
            Health = 1000f, Front = 100f, Side = 50f, Rear = 30f,
            Damage = 250f, Penetration = 125f, Reload = 3.5f, MinSpread = 0.35f, AimTime = 2f,
            Speed = 11f, Reverse = 5f, Acceleration = 5f, Turn = 55f, TurretSpeed = 45f, Mass = 30f
        },
        new Spec
        {
            Id = "Tank_Heavy", Name = "МЕДВЕДЬ", Class = "Тяжёлый танк",
            Description = "Толстый лоб и мощная пушка, но медленный.\nДержи врага спереди и доворачивай корпус углом.",
            Length = 4.6f, Width = 2.8f, Height = 1.35f, TrackWidth = 0.58f, TrackHeight = 0.92f,
            Turret = new Vector3(1.75f, 0.68f, 2f), TurretZ = 0.05f, GunLength = 2.5f, GunRadius = 0.1f,
            Main = new Color(0.36f, 0.37f, 0.36f), Second = new Color(0.27f, 0.28f, 0.28f), Dark = new Color(0.17f, 0.18f, 0.18f),
            Health = 1700f, Front = 120f, Side = 80f, Rear = 50f,
            Damage = 420f, Penetration = 165f, Reload = 6.5f, MinSpread = 0.42f, AimTime = 2.6f,
            Speed = 7.5f, Reverse = 3.5f, Acceleration = 3.2f, Turn = 36f, TurretSpeed = 28f, Mass = 50f
        }
    };

    public static void BuildAll(GameObject oldPlayer)
    {
        Directory.CreateDirectory(PrefabFolder);
        Directory.CreateDirectory(DataFolder);
        Shell shell = GetShell();

        List<TankData> cards = new List<TankData>();
        foreach (Spec spec in Specs)
        {
            string path = PrefabFolder + spec.Id + ".prefab";
            Dictionary<string, Object> effects = ReadEffects(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            foreach (KeyValuePair<string, Object> effect in ReadEffects(oldPlayer))
                if (!effects.ContainsKey(effect.Key)) effects[effect.Key] = effect.Value;

            GameObject tank = Build(spec, shell);
            foreach (KeyValuePair<string, Object> effect in effects)
                foreach (MonoBehaviour script in tank.GetComponents<MonoBehaviour>())
                    SetIfExists(script, effect.Key, effect.Value);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tank, path);
            Object.DestroyImmediate(tank);

            TankData card = LoadOrCreate<TankData>(DataFolder + spec.Id + ".asset");
            card.tankName = spec.Name;
            card.tankClass = spec.Class;
            card.description = spec.Description;
            card.prefab = prefab;
            EditorUtility.SetDirty(card);
            cards.Add(card);
        }

        TankRoster roster = LoadOrCreate<TankRoster>(DataFolder + "TankRoster.asset");
        roster.tanks = cards.ToArray();
        EditorUtility.SetDirty(roster);
        AssetDatabase.SaveAssets();
    }

    // Эффекты с прежнего танка. Если эффект лежит прямо в сцене, делаем из него префаб в папке VFX
    private static Dictionary<string, Object> ReadEffects(GameObject tank)
    {
        Dictionary<string, Object> result = new Dictionary<string, Object>();
        if (tank == null) return result;

        foreach (MonoBehaviour script in tank.GetComponents<MonoBehaviour>())
        {
            if (script == null) continue;
            SerializedObject so = new SerializedObject(script);
            foreach (string field in EffectFields)
            {
                SerializedProperty property = so.FindProperty(field);
                if (property == null || property.objectReferenceValue == null) continue;

                Object value = property.objectReferenceValue;
                if (!EditorUtility.IsPersistent(value) && value is GameObject sceneEffect)
                {
                    Directory.CreateDirectory("Assets/VFX");
                    string path = "Assets/VFX/" + field.Replace("Prefab", "") + ".prefab";
                    GameObject saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    value = saved != null ? saved : PrefabUtility.SaveAsPrefabAsset(sceneEffect, path);
                    Debug.Log("TANKS: твой эффект «" + sceneEffect.name + "» сохранён как " + path);
                }
                result[field] = value;
            }
        }
        return result;
    }

    private static Shell GetShell()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
        if (prefab == null)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(temp.GetComponent<Collider>());
            temp.transform.localScale = new Vector3(0.12f, 0.12f, 0.5f);
            temp.AddComponent<Shell>();
            prefab = PrefabUtility.SaveAsPrefabAsset(temp, ShellPath);
            Object.DestroyImmediate(temp);
        }
        return prefab.GetComponent<Shell>();
    }

    // Врагам добавляются только повреждения, остальное не меняется
    public static GameObject PrepareEnemy()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath);
        if (prefab == null || prefab.GetComponent<TankDamage>() != null) return prefab;

        using (PrefabUtility.EditPrefabContentsScope scope = new PrefabUtility.EditPrefabContentsScope(EnemyPath))
        {
            TankDamage damage = scope.prefabContentsRoot.AddComponent<TankDamage>();
            Set(damage, "holeMaterial", HoleMaterial());
            Set(damage, "scratchMaterial", ScratchMaterial());
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPath);
    }

    private static Material HoleMaterial() => TextureKit.Decal("ShellHole", TextureKit.Hole());
    private static Material ScratchMaterial() => TextureKit.Decal("ShellScratch", TextureKit.Scratch());

    // ---------- Сборка модели ----------

    private static GameObject Build(Spec s, Shell shell)
    {
        Texture2D camoTexture = TextureKit.Camo(s.Id + "_Camo", s.Main, s.Second, s.Dark, s.Id.Length * 13);
        Material paint = TextureKit.Lit(s.Id + "_Paint", camoTexture, 0.4f, Color.white, 0.25f, 0f);
        Material steel = TextureKit.Lit("TankSteel", TextureKit.Rock(), 1f, new Color(0.42f, 0.42f, 0.43f), 0.4f, 0.3f);
        Material rubber = TextureKit.Lit("TankTrack", TextureKit.Track(), 1f, Color.white, 0.25f, 0.2f);
        Material glass = TextureKit.Lit("LampGlass", (Texture2D)null, 1f, new Color(0.95f, 0.92f, 0.78f), 0.9f, 0f);

        float w = s.Width, l = s.Length, h = s.Height, tw = s.TrackWidth, th = s.TrackHeight;
        float deck = th * 0.88f; // где начинается верхняя часть корпуса
        float trackX = w / 2f - tw / 2f;

        GameObject root = new GameObject(s.Id);

        // Корпус
        MeshKit kit = new MeshKit();
        kit.Taper(new Vector3(0f, deck, 0f), new Vector3(w, h - deck, l), w * 0.06f, l * 0.1f, l * 0.03f);
        GameObject body = Part("Body", root.transform, Vector3.zero, kit.Save(s.Id + "_Hull"), paint);
        AddHullCollider(body, TankPartKind.Hull);

        kit = new MeshKit();
        kit.Taper(new Vector3(0f, 0.2f, 0f), new Vector3(w - tw * 2f - 0.04f, deck - 0.2f, l * 0.92f), 0f, -l * 0.03f, 0f);
        GameObject lower = Part("LowerHull", root.transform, Vector3.zero, kit.Save(s.Id + "_LowerHull"), paint);
        AddBoxCollider(lower, TankPartKind.Hull);

        // Мелочи на корпусе: решётка двигателя, люк, крюки, выхлоп
        kit = new MeshKit();
        for (int i = 0; i < 6; i++)
            kit.Box(new Vector3(0f, h + 0.02f, -l * 0.44f + i * l * 0.035f), new Vector3(w * 0.55f, 0.05f, l * 0.018f));
        kit.Cylinder(new Vector3(-w * 0.24f, h, l * 0.24f), Vector3.up, 0.05f, 0.17f, 0.15f, 12);
        foreach (int side in new[] { -1, 1 })
        {
            kit.Box(new Vector3(side * w * 0.2f, deck * 0.75f, l * 0.48f), new Vector3(0.08f, 0.14f, 0.12f));
            kit.Cylinder(new Vector3(side * w * 0.28f, h * 0.85f, -l * 0.49f), new Vector3(0f, 0.25f, -1f), 0.24f, 0.07f, 0.08f, 10);
        }
        Part("HullDetails", root.transform, Vector3.zero, kit.Save(s.Id + "_HullDetails"), steel);

        kit = new MeshKit();
        foreach (int side in new[] { -1, 1 })
            kit.Cylinder(new Vector3(side * w * 0.38f, deck + (h - deck) * 0.45f, l * 0.40f), Vector3.forward, 0.09f, 0.08f, 0.09f, 12);
        Part("Lamps", root.transform, Vector3.zero, kit.Save(s.Id + "_Lamps"), glass);

        // Ходовая
        kit = new MeshKit();
        kit.TrackLoop(tw, th, l * 0.98f, 0.06f);
        Mesh trackMesh = kit.Save(s.Id + "_Track");
        GameObject leftTrack = Part("TrackLeft", root.transform, new Vector3(-trackX, 0f, 0f), trackMesh, rubber);
        GameObject rightTrack = Part("TrackRight", root.transform, new Vector3(trackX, 0f, 0f), trackMesh, rubber);
        AddBoxCollider(leftTrack, TankPartKind.LeftTrack);
        AddBoxCollider(rightTrack, TankPartKind.RightTrack);

        float wheelRadius = th / 2f - 0.07f;
        kit = new MeshKit();
        kit.Cylinder(new Vector3(-tw * 0.4f, 0f, 0f), Vector3.right, tw * 0.8f, wheelRadius, wheelRadius, 18);
        foreach (int side in new[] { -1, 1 })
        {
            kit.Cylinder(new Vector3(side * tw * 0.4f, 0f, 0f), Vector3.right * side, 0.05f, wheelRadius * 0.35f, wheelRadius * 0.3f, 10);
            for (int i = 0; i < 6; i++) // болты, по ним видно, что каток крутится
            {
                float a = Mathf.PI * 2f * i / 6f;
                Vector3 bolt = new Vector3(side * tw * 0.4f, Mathf.Sin(a) * wheelRadius * 0.62f, Mathf.Cos(a) * wheelRadius * 0.62f);
                kit.Cylinder(bolt, Vector3.right * side, 0.03f, wheelRadius * 0.12f, wheelRadius * 0.1f, 6);
            }
        }
        Mesh wheelMesh = kit.Save(s.Id + "_Wheel");
        float reach = l * 0.49f - th / 2f;
        int wheelCount = Mathf.FloorToInt(reach * 2f / (wheelRadius * 2.08f)) + 1;
        Transform[] leftWheels = new Transform[wheelCount], rightWheels = new Transform[wheelCount];
        for (int i = 0; i < wheelCount; i++)
        {
            float z = Mathf.Lerp(-reach, reach, i / (float)(wheelCount - 1));
            leftWheels[i] = Part("Wheel L" + (i + 1), root.transform, new Vector3(-trackX, th / 2f, z), wheelMesh, steel).transform;
            rightWheels[i] = Part("Wheel R" + (i + 1), root.transform, new Vector3(trackX, th / 2f, z), wheelMesh, steel).transform;
        }

        // Детали, которые отлетают от попаданий
        List<Transform> breakable = new List<Transform>();
        kit = new MeshKit();
        kit.Box(Vector3.zero, new Vector3(0.04f, th * 0.52f, l * 0.27f));
        Mesh skirt = kit.Save(s.Id + "_Skirt");
        kit = new MeshKit();
        kit.Box(Vector3.zero, new Vector3(w * 0.14f, 0.2f, l * 0.2f));
        kit.Box(new Vector3(0f, 0.11f, 0f), new Vector3(w * 0.145f, 0.03f, l * 0.205f));
        Mesh box = kit.Save(s.Id + "_Box");
        kit = new MeshKit();
        kit.Cylinder(new Vector3(-w * 0.17f, 0f, 0f), Vector3.right, w * 0.34f, 0.15f, 0.15f, 14);
        Mesh drum = kit.Save(s.Id + "_Drum");

        foreach (int side in new[] { -1, 1 })
        {
            for (int i = -1; i <= 1; i++)
                breakable.Add(Part("Skirt", root.transform,
                    new Vector3(side * (w / 2f + 0.03f), th * 0.72f, i * l * 0.285f), skirt, paint).transform);
            breakable.Add(Part("ToolBox", root.transform, new Vector3(side * w * 0.36f, h + 0.1f, -l * 0.2f), box, paint).transform);
            breakable.Add(Part("FuelDrum", root.transform, new Vector3(side * w * 0.2f, h + 0.1f, -l * 0.47f), drum, steel).transform);
        }

        // Башня
        Transform turret = Empty("Turret", root.transform, new Vector3(0f, h, s.TurretZ));
        Vector3 t = s.Turret;
        kit = new MeshKit();
        kit.Taper(Vector3.zero, t, t.x * 0.12f, t.z * 0.16f, t.z * 0.08f);
        GameObject head = Part("Head", turret, Vector3.zero, kit.Save(s.Id + "_Turret"), paint);
        AddHullCollider(head, TankPartKind.Turret);

        kit = new MeshKit();
        kit.Cylinder(new Vector3(-t.x * 0.2f, t.y, -t.z * 0.12f), Vector3.up, 0.14f, 0.21f, 0.19f, 14);
        kit.Cylinder(new Vector3(-t.x * 0.2f, t.y + 0.14f, -t.z * 0.12f), Vector3.up, 0.04f, 0.16f, 0.14f, 14);
        kit.Cylinder(new Vector3(t.x * 0.22f, t.y, -t.z * 0.05f), Vector3.up, 0.04f, 0.17f, 0.15f, 12);
        kit.Cylinder(new Vector3(t.x * 0.3f, t.y, -t.z * 0.35f), Vector3.up, 1.3f, 0.014f, 0.006f, 5);
        Part("TurretDetails", turret, Vector3.zero, kit.Save(s.Id + "_TurretDetails"), steel);

        kit = new MeshKit();
        kit.Taper(new Vector3(0f, -0.13f, 0f), new Vector3(t.x * 0.7f, 0.26f, 0.28f), 0.02f, 0f, 0f);
        breakable.Add(Part("Stowage", turret, new Vector3(0f, t.y * 0.5f, -t.z * 0.5f - 0.12f), kit.Save(s.Id + "_Stowage"), paint).transform);

        Transform sight = Empty("Sight", turret, new Vector3(0f, t.y + 0.25f, 0f));

        // Орудие
        Transform gun = Empty("Gun", turret, new Vector3(0f, t.y * 0.5f, t.z * 0.36f));
        float r = s.GunRadius;
        kit = new MeshKit();
        kit.Taper(new Vector3(0f, -t.y * 0.32f, t.z * 0.08f), new Vector3(t.x * 0.42f, t.y * 0.64f, t.z * 0.16f), 0.03f, 0.03f, 0f);
        Part("Mantlet", gun, Vector3.zero, kit.Save(s.Id + "_Mantlet"), paint);

        kit = new MeshKit();
        kit.Cylinder(Vector3.zero, Vector3.forward, s.GunLength, r * 1.25f, r * 0.9f, 16);
        kit.Cylinder(new Vector3(0f, 0f, s.GunLength * 0.5f), Vector3.forward, s.GunLength * 0.16f, r * 1.5f, r * 1.5f, 16);
        kit.Cylinder(new Vector3(0f, 0f, s.GunLength - 0.02f), Vector3.forward, r * 4f, r * 1.7f, r * 1.6f, 12);
        Transform barrel = Part("Barrel", gun, new Vector3(0f, 0f, t.z * 0.1f), kit.Save(s.Id + "_Barrel"), paint).transform;
        Transform firePoint = Empty("FirePoint", gun, new Vector3(0f, 0f, t.z * 0.1f + s.GunLength + r * 4f + 0.05f));
        Transform engine = Empty("EnginePoint", root.transform, new Vector3(0f, h + 0.05f, -l * 0.35f));

        // Скрипты и характеристики
        TankMovement movement = root.AddComponent<TankMovement>();
        root.GetComponent<Rigidbody>().mass = s.Mass;
        Set(movement, "playerControlled", true);
        Set(movement, "moveSpeed", s.Speed);
        Set(movement, "reverseSpeed", s.Reverse);
        Set(movement, "acceleration", s.Acceleration);
        Set(movement, "turnSpeed", s.Turn);

        TankTurret tankTurret = root.AddComponent<TankTurret>();
        Set(tankTurret, "turret", turret);
        Set(tankTurret, "gun", gun);
        Set(tankTurret, "sight", sight);
        Set(tankTurret, "rotateSpeed", s.TurretSpeed);

        TankShooting shooting = root.AddComponent<TankShooting>();
        Set(shooting, "playerControlled", true);
        Set(shooting, "shellPrefab", shell);
        Set(shooting, "firePoint", firePoint);
        Set(shooting, "reloadTime", s.Reload);
        Set(shooting, "damage", s.Damage);
        Set(shooting, "penetration", s.Penetration);
        Set(shooting, "minSpread", s.MinSpread);
        Set(shooting, "aimTime", s.AimTime);

        TankHealth health = root.AddComponent<TankHealth>();
        Set(health, "isPlayer", true);
        Set(health, "maxHealth", s.Health);
        Set(health, "armorFront", s.Front);
        Set(health, "armorSide", s.Side);
        Set(health, "armorRear", s.Rear);

        TankDamage damage = root.AddComponent<TankDamage>();
        Set(damage, "holeMaterial", HoleMaterial());
        Set(damage, "scratchMaterial", ScratchMaterial());
        Set(damage, "leftTrack", leftTrack.GetComponent<MeshRenderer>());
        Set(damage, "rightTrack", rightTrack.GetComponent<MeshRenderer>());
        Set(damage, "engineEffectPoint", engine);
        Set(damage, "breakableParts", breakable.ToArray());

        TankVisuals visuals = root.AddComponent<TankVisuals>();
        Set(visuals, "leftWheels", leftWheels);
        Set(visuals, "rightWheels", rightWheels);
        Set(visuals, "leftTrack", leftTrack.GetComponent<MeshRenderer>());
        Set(visuals, "rightTrack", rightTrack.GetComponent<MeshRenderer>());
        Set(visuals, "wheelRadius", wheelRadius);
        Set(visuals, "halfWidth", trackX);
        Set(visuals, "barrel", barrel);
        return root;
    }

    private static void AddHullCollider(GameObject part, TankPartKind kind)
    {
        MeshCollider partCollider = part.AddComponent<MeshCollider>();
        partCollider.sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
        partCollider.convex = true;
        SetEnum(part.AddComponent<TankPart>(), "kind", (int)kind);
    }

    private static void AddBoxCollider(GameObject part, TankPartKind kind)
    {
        Bounds bounds = part.GetComponent<MeshFilter>().sharedMesh.bounds;
        BoxCollider partCollider = part.AddComponent<BoxCollider>();
        partCollider.center = bounds.center;
        partCollider.size = bounds.size;
        SetEnum(part.AddComponent<TankPart>(), "kind", (int)kind);
    }

    // ---------- Помощники (нужны и карте, и ангару) ----------

    public static GameObject Part(string name, Transform parent, Vector3 position, Mesh mesh, params Material[] materials)
    {
        GameObject part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.GetComponent<MeshRenderer>().sharedMaterials = materials;
        return part;
    }

    public static Transform Empty(string name, Transform parent, Vector3 position)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        return t;
    }

    public static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    public static void Set(Component component, string field, object value)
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
        else if (value is Object[] list)
        {
            property.arraySize = list.Length;
            for (int i = 0; i < list.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        }
        else property.objectReferenceValue = (Object)value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetEnum(Component component, string field, int value)
    {
        SerializedObject so = new SerializedObject(component);
        so.FindProperty(field).enumValueIndex = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetIfExists(Component component, string field, Object value)
    {
        SerializedObject so = new SerializedObject(component);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) return;
        property.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
