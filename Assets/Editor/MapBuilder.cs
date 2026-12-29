using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TankFactory;

// Карта 320 на 320 метров: деревня, ферма, завод, лес, дороги и холмы вокруг.
public class MapBuilder
{
    public const float PlaySize = 320f;

    private const float TerrainSize = 640f;
    private const float TerrainHeight = 60f;
    private const float Edge = PlaySize / 2f;
    private const string TerrainPath = "Assets/Art/Models/Generated/BattleTerrain.asset";

    public static readonly Vector3 Spawn = new Vector3(0f, 0.1f, -135f);

    // Маршруты врагов прежние, деревня стоит на старом месте
    public static readonly Vector3[][] Routes =
    {
        new[] { new Vector3(-10f, 0f, 20f), new Vector3(12f, 0f, 20f) },
        new[] { new Vector3(-38f, 0f, -10f), new Vector3(-38f, 0f, 30f) },
        new[] { new Vector3(36f, 0f, -10f), new Vector3(36f, 0f, 35f) },
        new[] { new Vector3(-30f, 0f, 45f), new Vector3(-5f, 0f, 45f) },
        new[] { new Vector3(10f, 0f, 48f), new Vector3(30f, 0f, 45f) },
    };

    private static readonly Vector2[][] Roads =
    {
        new[] { new Vector2(4f, -172f), new Vector2(3f, -110f), new Vector2(-1f, -60f), new Vector2(0f, -30f), new Vector2(9f, -9f), new Vector2(11f, 12f), new Vector2(7f, 60f), new Vector2(14f, 110f), new Vector2(8f, 172f) },
        new[] { new Vector2(-172f, -50f), new Vector2(-110f, -44f), new Vector2(-55f, -34f), new Vector2(0f, -30f), new Vector2(50f, -32f), new Vector2(105f, -48f), new Vector2(172f, -42f) },
        new[] { new Vector2(-110f, -44f), new Vector2(-104f, 0f), new Vector2(-100f, 40f), new Vector2(-70f, 72f), new Vector2(7f, 64f) },
        new[] { new Vector2(105f, -48f), new Vector2(98f, 0f), new Vector2(96f, 45f), new Vector2(60f, 70f), new Vector2(7f, 64f) },
    };

    private readonly System.Random random = new System.Random(2026);
    private readonly List<Rect> blocked = new List<Rect>();       // дома и стены
    private readonly List<Rect> minimapHouses = new List<Rect>();
    private readonly List<Vector2> minimapTrees = new List<Vector2>();
    private Transform arena;
    private Terrain terrain;

    private Material plaster, brick, roof, concrete, wood, corrugated, rock, leaves, pine, bark, windowGlass, frame, hay, rust;

    public Texture2D Minimap { get; private set; }

    public void Build()
    {
        LoadMaterials();
        arena = new GameObject("Arena").transform;

        // Сначала постройки: они отмечают места, где не нужны трава и деревья
        BuildVillage();
        BuildFarm();
        BuildFactory();
        BuildCovers();
        BuildTerrain();
        BuildNature();
        BuildBorder();
        DrawMinimap();
    }

    private void LoadMaterials()
    {
        plaster = TextureKit.Lit("Map_Plaster", TextureKit.Plaster(), 0.33f, Color.white);
        brick = TextureKit.Lit("Map_Brick", TextureKit.Brick(), 0.5f, Color.white);
        roof = TextureKit.Lit("Map_Roof", TextureKit.Roof(), 0.4f, Color.white);
        concrete = TextureKit.Lit("Map_Concrete", TextureKit.Concrete(), 0.33f, Color.white);
        wood = TextureKit.Lit("Map_Wood", TextureKit.Wood(), 0.8f, Color.white);
        corrugated = TextureKit.Lit("Map_Corrugated", TextureKit.Corrugated(), 0.4f, new Color(0.62f, 0.68f, 0.70f), 0.35f, 0.2f);
        rust = TextureKit.Lit("Map_ContainerRed", TextureKit.Corrugated(), 0.4f, new Color(0.62f, 0.25f, 0.17f), 0.3f, 0.2f);
        rock = TextureKit.Lit("Map_Rock", TextureKit.Rock(), 0.4f, Color.white);
        leaves = TextureKit.Lit("Map_Leaves", TextureKit.Leaves(), 0.5f, Color.white, 0.05f);
        pine = TextureKit.Lit("Map_Pine", TextureKit.Leaves(), 0.6f, new Color(0.55f, 0.72f, 0.62f), 0.05f);
        bark = TextureKit.Lit("Map_Bark", TextureKit.Wood(), 1.5f, new Color(0.62f, 0.55f, 0.48f), 0.05f);
        hay = TextureKit.Lit("Map_Hay", TextureKit.Dirt(), 0.8f, new Color(1f, 0.86f, 0.42f), 0.05f);
        windowGlass = TextureKit.Lit("Map_Window", (Texture2D)null, 1f, new Color(0.06f, 0.08f, 0.10f), 0.9f, 0f);
        frame = TextureKit.Lit("Map_Frame", (Texture2D)null, 1f, new Color(0.72f, 0.70f, 0.64f), 0.2f, 0f);
    }

    // ---------- Постройки ----------

    private void BuildVillage()
    {
        House("House 1", -20f, -15f, new Vector3(10f, 5.5f, 8f), plaster);
        House("House 2", 18f, -18f, new Vector3(8f, 5f, 12f), brick);
        House("House 3", 0f, 5f, new Vector3(12f, 6.5f, 8f), plaster);
        House("House 4", -25f, 20f, new Vector3(8f, 5.5f, 12f), brick);
        House("House 5", 24f, 18f, new Vector3(12f, 5.5f, 8f), plaster);
        House("House 6", -47f, 0f, new Vector3(8f, 5f, 8f), brick);
        House("House 7", 48f, -5f, new Vector3(8f, 5f, 10f), plaster);
        House("House 8", -22f, 84f, new Vector3(10f, 5f, 8f), plaster);
        House("House 9", 32f, 86f, new Vector3(9f, 5.5f, 11f), brick);
        House("House 10", -24f, -56f, new Vector3(9f, 5f, 9f), plaster);
        House("House 11", 28f, -60f, new Vector3(11f, 5.5f, 8f), brick);
        Ruin("Ruin 1", 62f, 34f);
        Ruin("Ruin 2", -64f, 36f);
        Ruin("Ruin 3", 40f, -96f);
    }

    private void BuildFarm()
    {
        Warehouse("Barn", -125f, 30f, new Vector3(14f, 6f, 24f), wood, true);
        House("Farm House", -122f, 72f, new Vector3(11f, 5f, 8f), plaster);
        for (int i = 0; i < 9; i++)
            HayBale("Hay " + (i + 1), new Vector2(-88f + i % 3 * 5f, 8f + i / 3 * 9f));
        FenceLine(new Vector2(-142f, 5f), new Vector2(-112f, 5f));
        FenceLine(new Vector2(-142f, 5f), new Vector2(-142f, 60f));
        FenceLine(new Vector2(-92f, 38f), new Vector2(-72f, 38f));
        FenceLine(new Vector2(-32f, 32f), new Vector2(-32f, 40f));
        FenceLine(new Vector2(20f, -51f), new Vector2(46f, -51f));
    }

    private void BuildFactory()
    {
        Warehouse("Warehouse 1", 126f, 14f, new Vector3(20f, 8f, 32f), corrugated, false);
        Warehouse("Warehouse 2", 124f, 66f, new Vector3(26f, 7f, 16f), corrugated, false);

        MeshKit kit = new MeshKit();
        kit.Cylinder(Vector3.zero, Vector3.up, 26f, 2.2f, 1.4f, 20);
        kit.Cylinder(Vector3.up * 25.4f, Vector3.up, 1f, 1.7f, 1.7f, 20);
        GameObject chimney = Part("Chimney", arena, new Vector3(108f, 0f, 44f), kit.Save("Map_Chimney"), brick);
        AddConvex(chimney);
        Block(108f, 44f, 5f, 5f);

        Vector3[] containers =
        {
            new Vector3(82f, 0f, 14f), new Vector3(82f, 90f, 22f), new Vector3(108f, 0f, -8f), new Vector3(112f, 0f, -8f),
            new Vector3(146f, 0f, 40f), new Vector3(80f, 20f, 46f), new Vector3(142f, 90f, -16f), new Vector3(110f, 90f, -20f)
        };
        kit = new MeshKit();
        kit.Box(new Vector3(0f, 1.3f, 0f), new Vector3(2.5f, 2.6f, 6f));
        Mesh mesh = kit.Save("Map_Container");
        for (int i = 0; i < containers.Length; i++)
        {
            GameObject container = Part("Container " + (i + 1), arena, new Vector3(containers[i].x, 0f, containers[i].z), mesh,
                i % 2 == 0 ? rust : corrugated);
            container.transform.rotation = Quaternion.Euler(0f, containers[i].y, 0f);
            FitBox(container);
            Block(containers[i].x, containers[i].z, 7f, 7f);
        }
    }

    private void BuildCovers()
    {
        // Бетонные блоки закрывают корпус, а башня стреляет поверх
        Vector3[] covers =
        {
            new Vector3(-14f, 0f, -40f), new Vector3(-35f, 10f, -40f), new Vector3(37f, -8f, -44f), new Vector3(-10f, 0f, 32f),
            new Vector3(20f, 0f, 34f), new Vector3(-60f, 70f, -20f), new Vector3(66f, 80f, -12f), new Vector3(-8f, 0f, -88f),
            new Vector3(16f, 15f, -84f), new Vector3(-70f, 30f, -80f), new Vector3(76f, -25f, -78f), new Vector3(-50f, 0f, 100f),
            new Vector3(52f, 0f, 108f), new Vector3(-6f, 0f, 104f), new Vector3(-100f, 90f, -78f), new Vector3(104f, 90f, -84f)
        };
        MeshKit kit = new MeshKit();
        for (int i = -1; i <= 1; i++) kit.Taper(new Vector3(i * 2.6f, 0f, 0f), new Vector3(2.5f, 0.85f, 1.3f), 0.05f, 0.35f, 0.35f);
        Mesh mesh = kit.Save("Map_Cover");
        for (int i = 0; i < covers.Length; i++)
        {
            GameObject cover = Part("Cover " + (i + 1), arena, new Vector3(covers[i].x, 0f, covers[i].z), mesh, concrete);
            cover.transform.rotation = Quaternion.Euler(0f, covers[i].y, 0f);
            FitBox(cover);
            Block(covers[i].x, covers[i].z, 9f, 9f);
        }

        // Противотанковые ежи
        kit = new MeshKit();
        foreach (Vector3 axis in new[] { new Vector3(1f, 1f, 0.3f), new Vector3(-1f, 1f, 0.5f), new Vector3(0.1f, 1f, -1.2f) })
            kit.Cylinder(new Vector3(0f, 0.65f, 0f) - axis.normalized * 0.95f, axis, 1.9f, 0.09f, 0.09f, 4);
        mesh = kit.Save("Map_Hedgehog");
        Material steel = TextureKit.Lit("TankSteel", TextureKit.Rock(), 1f, new Color(0.42f, 0.42f, 0.43f), 0.4f, 0.3f);
        for (int i = 0; i < 14; i++)
        {
            Vector2 p = new Vector2(-70f + i * 11f, -104f + (i % 3) * 3f);
            if (RoadDistance(p.x, p.y) < 6f || IsBlocked(p.x, p.y, 2f)) continue;
            GameObject hedgehog = Part("Hedgehog", arena, new Vector3(p.x, 0f, p.y), mesh, steel);
            hedgehog.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
            FitBox(hedgehog);
            Block(p.x, p.y, 2.5f, 2.5f);
        }

        // Ящики, которые можно раздавить
        for (int i = 0; i < 16; i++)
        {
            Vector2[] places = { new Vector2(12f, -24f), new Vector2(-12f, -10f), new Vector2(-16f, 25f), new Vector2(100f, 28f) };
            Vector2 p = places[i % 4] + new Vector2(i / 4 % 2 * 1.3f, i / 8 * 1.3f);
            Crate(new Vector3(p.x, 0f, p.y), Range(0f, 25f));
        }
    }

    private void House(string name, float x, float z, Vector3 size, Material walls)
    {
        Transform root = Empty(name, arena, new Vector3(x, 0f, z));
        bool ridgeAlongX = size.x > size.z;
        float wide = ridgeAlongX ? size.z : size.x, deep = ridgeAlongX ? size.x : size.z;
        float roofHeight = wide * 0.42f;
        Quaternion turn = ridgeAlongX ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        string id = "Map_" + name.Replace(" ", "");

        // Стены вместе с фронтоном и цоколем
        MeshKit kit = new MeshKit { Matrix = Matrix4x4.Rotate(turn) };
        kit.Box(new Vector3(0f, size.y / 2f, 0f), new Vector3(wide, size.y, deep));
        kit.Gable(new Vector3(0f, size.y, 0f), wide, roofHeight, deep);
        kit.Sub(1).Box(new Vector3(0f, 0.3f, 0f), new Vector3(wide + 0.2f, 0.6f, deep + 0.2f));
        GameObject body = Part("Walls", root, Vector3.zero, kit.Save(id + "_Walls"), walls, concrete);
        BoxCollider box = body.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, size.y / 2f, 0f);
        box.size = size;

        // Крыша: два ската с карнизом
        kit = new MeshKit { Matrix = Matrix4x4.Rotate(turn) };
        float slope = Mathf.Atan2(roofHeight, wide / 2f) * Mathf.Rad2Deg;
        float slant = Mathf.Sqrt(roofHeight * roofHeight + wide * wide / 4f) + 0.55f;
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 middle = new Vector3(side * wide / 4f, size.y + roofHeight / 2f, 0f);
            Quaternion tilt = Quaternion.Euler(0f, 0f, -side * slope);
            Vector3 shift = tilt * new Vector3(side * 0.25f, 0.1f, 0f);
            kit.Matrix = Matrix4x4.Rotate(turn) * Matrix4x4.TRS(middle + shift, tilt, Vector3.one);
            kit.Box(Vector3.zero, new Vector3(slant, 0.16f, deep + 0.9f));
        }
        GameObject top = Part("Roof", root, Vector3.zero, kit.Save(id + "_Roof"), roof);
        AddConvex(top);

        // Окна, двери, труба
        kit = new MeshKit { Matrix = Matrix4x4.Rotate(turn) };
        foreach (int side in new[] { -1, 1 })
        {
            int count = Mathf.Max(2, Mathf.FloorToInt(deep / 3.2f));
            for (int i = 0; i < count; i++)
            {
                float along = (i + 0.5f) / count * deep - deep / 2f;
                Window(kit, new Vector3(side * wide / 2f, 2.3f, along), true);
            }
            Window(kit, new Vector3(-wide * 0.25f, 2.3f, side * deep / 2f), false);
            Window(kit, new Vector3(0f, size.y + roofHeight * 0.3f, side * deep / 2f), false);
            kit.Sub(2).Box(new Vector3(wide * 0.2f, 1.35f, side * deep / 2f), new Vector3(1.1f, 2.1f, 0.12f));
        }
        kit.Sub(3).Box(new Vector3(wide * 0.2f, size.y + roofHeight * 0.85f, deep * 0.25f), new Vector3(0.8f, roofHeight * 0.9f, 0.8f));
        Part("Details", root, Vector3.zero, kit.Save(id + "_Details"), windowGlass, frame, wood, brick);

        Block(x, z, size.x + 3f, size.z + 3f);
        minimapHouses.Add(new Rect(x - size.x / 2f, z - size.z / 2f, size.x, size.z));
    }

    private static void Window(MeshKit kit, Vector3 position, bool onSide)
    {
        Vector3 Size(float width, float height, float depth) =>
            onSide ? new Vector3(depth, height, width) : new Vector3(width, height, depth);
        kit.Sub(1).Box(position, Size(1.25f, 1.45f, 0.10f));
        kit.Sub(0).Box(position, Size(1.05f, 1.25f, 0.14f));
        kit.Sub(1).Box(position, Size(0.07f, 1.25f, 0.18f));
        kit.Sub(1).Box(position + Vector3.up * 0.15f, Size(1.05f, 0.07f, 0.18f));
        kit.Sub(1).Box(position + Vector3.down * 0.78f, Size(1.45f, 0.1f, 0.4f));
    }

    private void Warehouse(string name, float x, float z, Vector3 size, Material walls, bool barn)
    {
        Transform root = Empty(name, arena, new Vector3(x, 0f, z));
        bool ridgeAlongX = size.x > size.z;
        float wide = ridgeAlongX ? size.z : size.x, deep = ridgeAlongX ? size.x : size.z;
        Matrix4x4 turn = Matrix4x4.Rotate(ridgeAlongX ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity);
        string id = "Map_" + name.Replace(" ", "");

        MeshKit kit = new MeshKit { Matrix = turn };
        kit.Box(new Vector3(0f, size.y / 2f, 0f), new Vector3(wide, size.y, deep));
        kit.Sub(1).Box(new Vector3(0f, 0.4f, 0f), new Vector3(wide + 0.3f, 0.8f, deep + 0.3f));
        kit.Sub(2);
        foreach (int side in new[] { -1, 1 })
            kit.Box(new Vector3(0f, size.y * 0.35f, side * deep / 2f), new Vector3(wide * 0.4f, size.y * 0.7f, 0.25f));
        GameObject body = Part("Walls", root, Vector3.zero, kit.Save(id + "_Walls"), walls, concrete, barn ? wood : rust);
        BoxCollider box = body.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, size.y / 2f, 0f);
        box.size = size;

        kit = new MeshKit { Matrix = turn };
        kit.Gable(new Vector3(0f, size.y, 0f), wide + 1f, wide * (barn ? 0.4f : 0.18f), deep + 1f);
        AddConvex(Part("Roof", root, Vector3.zero, kit.Save(id + "_Roof"), barn ? roof : corrugated));

        Block(x, z, size.x + 4f, size.z + 4f);
        minimapHouses.Add(new Rect(x - size.x / 2f, z - size.z / 2f, size.x, size.z));
    }

    private void Ruin(string name, float x, float z)
    {
        Transform root = Empty(name, arena, new Vector3(x, 0f, z));
        for (int i = 0; i < 18; i++)
        {
            bool along = i < 9;
            float shift = (i % 9 - 4) * 1.2f;
            float height = Range(0.7f, 3.8f);
            Vector3 size = along ? new Vector3(1.22f, height, 0.45f) : new Vector3(0.45f, height, 1.22f);
            Vector3 position = along ? new Vector3(shift, height / 2f, 4.8f) : new Vector3(-5.2f, height / 2f, shift);
            MeshKit wall = new MeshKit();
            wall.Box(Vector3.zero, size);
            GameObject part = Part("Wall", root, position, wall.Save("Map_" + name.Replace(" ", "") + "_" + i), brick);
            FitBox(part);
        }
        for (int i = 0; i < 7; i++)
        {
            GameObject stone = Part("Rubble", root, new Vector3(Range(-3f, 3f), 0.1f, Range(-3f, 3f)), RockMesh(i % 4), brick);
            stone.transform.localScale = Vector3.one * Range(0.25f, 0.5f);
        }
        Block(x, z, 14f, 14f);
        minimapHouses.Add(new Rect(x - 5.5f, z + 4.4f, 11f, 1.5f));
        minimapHouses.Add(new Rect(x - 5.9f, z - 5.5f, 1.5f, 11f));
    }

    // ---------- Разрушаемое ----------

    private void FenceLine(Vector2 from, Vector2 to)
    {
        MeshKit kit = new MeshKit();
        kit.Box(new Vector3(0f, 0.6f, 0f), new Vector3(0.14f, 1.2f, 0.14f));
        Mesh post = kit.Save("Map_FencePost");
        kit = new MeshKit();
        kit.Box(Vector3.zero, new Vector3(3f, 0.18f, 0.06f));
        Mesh rail = kit.Save("Map_FenceRail");

        int count = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(from, to) / 3f));
        Vector2 direction = (to - from).normalized;
        for (int i = 0; i < count; i++)
        {
            Vector2 p = from + direction * (i * 3f + 1.5f);
            if (RoadDistance(p.x, p.y) < 5f || IsBlocked(p.x, p.y, 1f)) continue;
            Transform root = Empty("Fence", arena, new Vector3(p.x, 0f, p.y));
            root.rotation = Quaternion.LookRotation(new Vector3(-direction.y, 0f, direction.x));
            Part("Post", root, new Vector3(-1.45f, 0f, 0f), post, wood);
            Part("Rail", root, new Vector3(0f, 0.45f, 0.08f), rail, wood);
            Part("Rail", root, new Vector3(0f, 0.95f, 0.08f), rail, wood);
            BoxCollider box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.6f, 0f);
            box.size = new Vector3(3f, 1.2f, 0.2f);
            root.gameObject.AddComponent<Destructible>();
        }
    }

    private void Crate(Vector3 position, float angle)
    {
        MeshKit kit = new MeshKit();
        kit.Box(Vector3.zero, new Vector3(1.1f, 0.36f, 1.1f));
        Mesh slab = kit.Save("Map_CrateSlab");
        Transform root = Empty("Crate", arena, position);
        root.rotation = Quaternion.Euler(0f, angle, 0f);
        for (int i = 0; i < 3; i++) Part("Slab", root, new Vector3(0f, 0.18f + i * 0.365f, 0f), slab, wood);
        BoxCollider box = root.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.55f, 0f);
        box.size = Vector3.one * 1.1f;
        root.gameObject.AddComponent<Destructible>();
    }

    private void HayBale(string name, Vector2 p)
    {
        MeshKit kit = new MeshKit();
        kit.Cylinder(new Vector3(-0.8f, 0.85f, 0f), Vector3.right, 1.6f, 0.85f, 0.85f, 18);
        GameObject bale = Part(name, arena, new Vector3(p.x, 0f, p.y), kit.Save("Map_Hay"), hay);
        bale.transform.rotation = Quaternion.Euler(0f, Range(0f, 180f), 0f);
        FitBox(bale);
        Block(p.x, p.y, 3f, 3f);
    }

    // ---------- Земля ----------

    private void BuildTerrain()
    {
        Directory.CreateDirectory(MeshKit.Folder);
        AssetDatabase.DeleteAsset(TerrainPath);
        TerrainData data = new TerrainData { heightmapResolution = 513, alphamapResolution = 1024, baseMapResolution = 512 };
        data.size = new Vector3(TerrainSize, TerrainHeight, TerrainSize);
        AssetDatabase.CreateAsset(data, TerrainPath);

        // Поле боя ровное, за его краем поднимаются холмы
        int resolution = data.heightmapResolution;
        float[,] heights = new float[resolution, resolution];
        for (int iz = 0; iz < resolution; iz++)
        for (int ix = 0; ix < resolution; ix++)
        {
            float x = (ix / (resolution - 1f) - 0.5f) * TerrainSize, z = (iz / (resolution - 1f) - 0.5f) * TerrainSize;
            heights[iz, ix] = HillHeight(x, z) / TerrainHeight;
        }
        data.SetHeights(0, 0, heights);

        data.terrainLayers = new[]
        {
            Layer("Grass", TextureKit.Grass(), 7f), Layer("Dirt", TextureKit.Dirt(), 5f), Layer("Rock", TextureKit.Rock(), 14f)
        };

        int size = data.alphamapResolution;
        float[,,] map = new float[size, size, 3];
        for (int iz = 0; iz < size; iz++)
        for (int ix = 0; ix < size; ix++)
        {
            float x = ((ix + 0.5f) / size - 0.5f) * TerrainSize, z = ((iz + 0.5f) / size - 0.5f) * TerrainSize;
            float noise = Mathf.PerlinNoise(x * 0.25f + 500f, z * 0.25f + 500f);
            float dirt = Mathf.Clamp01((4.4f + noise * 1.6f - RoadDistance(x, z)) / 1.5f);
            if (IsBlocked(x, z, 0f)) dirt = Mathf.Max(dirt, 0.45f + noise * 0.5f);
            dirt = Mathf.Max(dirt, Mathf.Clamp01((Mathf.PerlinNoise(x * 0.03f + 90f, z * 0.03f + 40f) - 0.68f) * 5f) * 0.7f);
            float stone = Mathf.Clamp01((HillHeight(x, z) - 14f + noise * 8f) / 12f);
            map[iz, ix, 2] = stone;
            map[iz, ix, 1] = dirt * (1f - stone);
            map[iz, ix, 0] = (1f - dirt) * (1f - stone);
        }
        data.SetAlphamaps(0, 0, map);
        AddGrass(data);

        GameObject ground = Terrain.CreateTerrainGameObject(data);
        ground.name = "Ground";
        ground.transform.SetParent(arena, false);
        ground.transform.position = new Vector3(-TerrainSize / 2f, 0f, -TerrainSize / 2f);

        terrain = ground.GetComponent<Terrain>();
        terrain.materialTemplate = GraphicsSettings.currentRenderPipeline.defaultTerrainMaterial;
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 6f;
        terrain.basemapDistance = 250f;
        terrain.shadowCastingMode = ShadowCastingMode.Off;
        terrain.detailObjectDistance = 65f;
        terrain.detailObjectDensity = 0.7f;
        EditorUtility.SetDirty(data);
    }

    private static float HillHeight(float x, float z)
    {
        float outside = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - (Edge + 6f);
        if (outside <= 0f) return 0f;
        float rise = Mathf.SmoothStep(0f, 1f, outside / 95f);
        float hills = Mathf.PerlinNoise(x * 0.012f + 30f, z * 0.012f + 70f) * 0.7f + Mathf.PerlinNoise(x * 0.04f + 10f, z * 0.04f + 20f) * 0.3f;
        return rise * (8f + hills * 42f);
    }

    private static TerrainLayer Layer(string name, (Texture2D color, Texture2D normal) maps, float tile)
    {
        TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Art/Materials/Terrain_" + name + ".terrainlayer");
        if (layer != null) return layer;
        layer = new TerrainLayer
        {
            diffuseTexture = maps.color, normalMapTexture = maps.normal, tileSize = new Vector2(tile, tile), smoothness = 0f, metallic = 0f
        };
        AssetDatabase.CreateAsset(layer, "Assets/Art/Materials/Terrain_" + name + ".terrainlayer");
        return layer;
    }

    private void AddGrass(TerrainData data)
    {
        data.SetDetailResolution(1024, 16);
        data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
        data.detailPrototypes = new[]
        {
            new DetailPrototype
            {
                prototypeTexture = TextureKit.GrassBlades(), renderMode = DetailRenderMode.GrassBillboard, usePrototypeMesh = false,
                minWidth = 0.6f, maxWidth = 1.1f, minHeight = 0.25f, maxHeight = 0.55f, noiseSpread = 0.3f,
                healthyColor = new Color(0.85f, 0.95f, 0.70f), dryColor = new Color(0.95f, 0.88f, 0.60f)
            }
        };
        data.wavingGrassStrength = 0.25f;
        data.wavingGrassSpeed = 0.35f;
        data.wavingGrassAmount = 0.2f;
        data.wavingGrassTint = Color.white;

        int size = data.detailResolution;
        int[,] amount = new int[size, size];
        for (int iz = 0; iz < size; iz++)
        for (int ix = 0; ix < size; ix++)
        {
            float x = ((ix + 0.5f) / size - 0.5f) * TerrainSize, z = ((iz + 0.5f) / size - 0.5f) * TerrainSize;
            if (Mathf.Abs(x) > Edge + 25f || Mathf.Abs(z) > Edge + 25f) continue;
            if (RoadDistance(x, z) < 6f || IsBlocked(x, z, -0.5f)) continue;
            float patch = Mathf.PerlinNoise(x * 0.06f + 200f, z * 0.06f + 300f);
            if (random.NextDouble() < patch * 1.3f - 0.15f) amount[iz, ix] = patch > 0.62f ? 2 : 1;
        }
        data.SetDetailLayer(0, 0, 0, amount);
    }

    // ---------- Природа ----------

    private void BuildNature()
    {
        Transform forest = Empty("Trees", arena, Vector3.zero);
        Mesh[] broad = new Mesh[3], pines = new Mesh[3];
        for (int i = 0; i < 3; i++)
        {
            broad[i] = BroadTree(i);
            pines[i] = PineTree(i);
        }

        // На поле боя: лес на севере и юго-западе, редкие деревья в остальных местах
        int placed = 0;
        for (int attempt = 0; attempt < 4000 && placed < 230; attempt++)
        {
            float x = Range(-Edge + 4f, Edge - 4f), z = Range(-Edge + 4f, Edge - 4f);
            bool north = z > 112f, southWest = x < -60f && z < -92f, east = x > 60f && z > 88f;
            float chance = north || southWest || east ? 1f : 0.16f;
            if (random.NextDouble() > chance || !IsFree(x, z)) continue;

            bool isPine = north ? random.NextDouble() < 0.75 : random.NextDouble() < 0.3;
            GameObject tree = Tree(forest, new Vector3(x, 0f, z), isPine ? pines[placed % 3] : broad[placed % 3], isPine);
            CapsuleCollider trunk = tree.AddComponent<CapsuleCollider>();
            trunk.center = new Vector3(0f, 2f, 0f);
            trunk.radius = 0.28f;
            trunk.height = 4f;
            Set(tree.AddComponent<Destructible>(), "fallsLikeTree", true);
            Block(x, z, 3.4f, 3.4f);
            minimapTrees.Add(new Vector2(x, z));
            placed++;
        }

        // На холмах только для вида, без коллайдеров и теней
        for (int i = 0; i < 280; i++)
        {
            float angle = Range(0f, Mathf.PI * 2f), distance = Range(Edge + 14f, Edge + 120f);
            float scale = 1f / Mathf.Max(Mathf.Abs(Mathf.Cos(angle)), Mathf.Abs(Mathf.Sin(angle)));
            float x = Mathf.Cos(angle) * scale * distance, z = Mathf.Sin(angle) * scale * distance;
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) > TerrainSize / 2f - 8f || RoadDistance(x, z) < 7f) continue;
            GameObject tree = Tree(forest, new Vector3(x, HillHeight(x, z) - 0.3f, z), pines[i % 3], true);
            tree.name = "Far Tree";
            tree.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        Transform rocks = Empty("Rocks", arena, Vector3.zero);
        for (int i = 0, done = 0; i < 600 && done < 46; i++)
        {
            float x = Range(-Edge + 5f, Edge - 5f), z = Range(-Edge + 5f, Edge - 5f), scale = Range(0.7f, 2.4f);
            if (!IsFree(x, z)) continue;
            GameObject stone = Part("Rock", rocks, new Vector3(x, scale * 0.15f, z), RockMesh(done % 4), rock);
            stone.transform.localScale = Vector3.one * scale;
            stone.transform.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
            AddConvex(stone);
            Block(x, z, scale * 2.6f, scale * 2.6f);
            done++;
        }

        // Кусты: сквозь них можно ехать
        Transform bushes = Empty("Bushes", arena, Vector3.zero);
        MeshKit kit = new MeshKit();
        kit.Blob(new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 0.7f, 0.9f), 0.35f, 5);
        kit.Blob(new Vector3(0.7f, 0.35f, 0.3f), new Vector3(0.6f, 0.5f, 0.6f), 0.35f, 6);
        kit.Blob(new Vector3(-0.5f, 0.35f, -0.5f), new Vector3(0.65f, 0.5f, 0.6f), 0.35f, 7);
        Mesh bush = kit.Save("Map_Bush");
        for (int i = 0, done = 0; i < 700 && done < 120; i++)
        {
            float x = Range(-Edge + 3f, Edge - 3f), z = Range(-Edge + 3f, Edge - 3f);
            if (!IsFree(x, z)) continue;
            GameObject one = Part("Bush", bushes, new Vector3(x, 0f, z), bush, leaves);
            one.transform.localScale = Vector3.one * Range(0.7f, 1.6f);
            one.transform.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
            done++;
        }
    }

    private GameObject Tree(Transform parent, Vector3 position, Mesh mesh, bool isPine)
    {
        GameObject tree = Part("Tree", parent, position, mesh, bark, isPine ? pine : leaves);
        tree.transform.rotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
        tree.transform.localScale = Vector3.one * Range(0.8f, 1.35f);
        return tree;
    }

    private Mesh BroadTree(int index)
    {
        MeshKit kit = new MeshKit();
        kit.Cylinder(Vector3.down * 0.2f, Vector3.up, 3.6f, 0.26f, 0.15f, 8);
        kit.Cylinder(new Vector3(0f, 2.4f, 0f), new Vector3(0.8f, 1f, 0.2f), 1.5f, 0.1f, 0.05f, 6);
        kit.Cylinder(new Vector3(0f, 2.7f, 0f), new Vector3(-0.6f, 1f, -0.5f), 1.4f, 0.1f, 0.05f, 6);
        kit.Sub(1);
        kit.Blob(new Vector3(0f, 4.8f, 0f), new Vector3(1.7f, 1.5f, 1.7f), 0.35f, index * 10 + 1);
        for (int i = 0; i < 5; i++)
        {
            float a = i / 5f * Mathf.PI * 2f + index;
            kit.Blob(new Vector3(Mathf.Cos(a) * 1.25f, 3.9f + (i % 2) * 0.7f, Mathf.Sin(a) * 1.25f),
                Vector3.one * Range(0.9f, 1.25f), 0.35f, index * 10 + i + 2);
        }
        return kit.Save("Map_BroadTree" + index);
    }

    private Mesh PineTree(int index)
    {
        MeshKit kit = new MeshKit();
        kit.Cylinder(Vector3.down * 0.2f, Vector3.up, 6f, 0.24f, 0.08f, 8);
        kit.Sub(1);
        int levels = 5 + index;
        for (int i = 0; i < levels; i++)
        {
            float t = i / (float)levels;
            float radius = Mathf.Lerp(1.9f, 0.6f, t);
            Vector3 tilt = new Vector3(Range(-0.06f, 0.06f), 1f, Range(-0.06f, 0.06f));
            kit.Cylinder(new Vector3(0f, 1.5f + i * 0.95f, 0f), tilt, 1.9f, radius, 0f, 9);
        }
        return kit.Save("Map_PineTree" + index);
    }

    private static Mesh RockMesh(int index)
    {
        MeshKit kit = new MeshKit();
        kit.Blob(Vector3.zero, new Vector3(1.1f, 0.75f, 0.9f), 0.55f, 40 + index);
        return kit.Save("Map_Rock" + index);
    }

    // Невидимая граница поля: танк держит, снаряды и прицел пропускает
    private void BuildBorder()
    {
        Transform border = Empty("Border", arena, Vector3.zero);
        for (int i = 0; i < 4; i++)
        {
            Transform wall = Empty("Border " + (i + 1), border, Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 5f, Edge + 1f));
            wall.rotation = Quaternion.Euler(0f, i * 90f, 0f);
            wall.gameObject.layer = 2; // Ignore Raycast
            wall.gameObject.AddComponent<BoxCollider>().size = new Vector3(PlaySize + 4f, 10f, 2f);
        }
    }

    private void DrawMinimap()
    {
        const string name = "Minimap";
        AssetDatabase.DeleteAsset(TextureKit.Folder + name + ".png");
        Minimap = TextureKit.Draw(name, 256, false, false, (u, v) =>
        {
            float x = (u - 0.5f) * PlaySize, z = (v - 0.5f) * PlaySize;
            foreach (Rect house in minimapHouses)
                if (house.Contains(new Vector2(x, z))) return new Color(0.78f, 0.72f, 0.62f);
            foreach (Vector2 tree in minimapTrees)
                if ((tree - new Vector2(x, z)).sqrMagnitude < 5f) return new Color(0.14f, 0.24f, 0.10f);
            if (RoadDistance(x, z) < 3.5f) return new Color(0.52f, 0.44f, 0.32f);
            bool grid = Mathf.Abs(Mathf.Repeat(u * 8f + 0.5f, 1f) - 0.5f) < 0.02f || Mathf.Abs(Mathf.Repeat(v * 8f + 0.5f, 1f) - 0.5f) < 0.02f;
            return new Color(0.28f, 0.36f, 0.19f) * (grid ? 0.8f : 1f);
        });
    }

    // ---------- Помощники ----------

    private float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);

    private void Block(float x, float z, float width, float depth) =>
        blocked.Add(new Rect(x - width / 2f, z - depth / 2f, width, depth));

    private bool IsBlocked(float x, float z, float margin)
    {
        foreach (Rect r in blocked)
            if (x > r.xMin - margin && x < r.xMax + margin && z > r.yMin - margin && z < r.yMax + margin) return true;
        return false;
    }

    // Подходит ли место для дерева или камня: не дорога, не дом, не маршрут врага и не старт игрока
    private bool IsFree(float x, float z)
    {
        if (RoadDistance(x, z) < 6f || IsBlocked(x, z, 1f)) return false;
        Vector2 p = new Vector2(x, z);
        if (Vector2.Distance(p, new Vector2(Spawn.x, Spawn.z)) < 14f) return false;
        foreach (Vector3[] route in Routes)
            if (SegmentDistance(p, new Vector2(route[0].x, route[0].z), new Vector2(route[1].x, route[1].z)) < 5f) return false;
        return true;
    }

    private static float RoadDistance(float x, float z)
    {
        float best = float.MaxValue;
        Vector2 p = new Vector2(x, z);
        foreach (Vector2[] road in Roads)
            for (int i = 0; i < road.Length - 1; i++)
                best = Mathf.Min(best, SegmentDistance(p, road[i], road[i + 1]));
        return best;
    }

    private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    private static void FitBox(GameObject part)
    {
        Bounds bounds = part.GetComponent<MeshFilter>().sharedMesh.bounds;
        BoxCollider box = part.AddComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = bounds.size;
    }

    private static void AddConvex(GameObject part)
    {
        MeshCollider partCollider = part.AddComponent<MeshCollider>();
        partCollider.sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
        partCollider.convex = true;
    }
}
