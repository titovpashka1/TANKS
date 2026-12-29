using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Рисует бесшовные текстуры кодом. Готовые файлы не перезаписывает: можно заменить любую своей.
public static class TextureKit
{
    public const string Folder = "Assets/Art/Textures/";
    private const string MaterialFolder = "Assets/Art/Materials/";
    private const int Size = 512;

    // ---------- Шум ----------

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
        }
    }

    private static float Noise(float u, float v, int period, int seed)
    {
        float x = u * period, y = v * period;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int Wrap(int i) => ((i % period) + period) % period;
        float a = Mathf.Lerp(Hash(Wrap(x0), Wrap(y0), seed), Hash(Wrap(x0 + 1), Wrap(y0), seed), fx);
        float b = Mathf.Lerp(Hash(Wrap(x0), Wrap(y0 + 1), seed), Hash(Wrap(x0 + 1), Wrap(y0 + 1), seed), fx);
        return Mathf.Lerp(a, b, fy);
    }

    public static float Fbm(float u, float v, int period, int octaves, int seed)
    {
        float sum = 0f, weight = 0.5f, total = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Noise(u, v, period, seed + i) * weight;
            total += weight;
            weight *= 0.5f;
            period *= 2;
        }
        return sum / total;
    }

    // ---------- Сохранение ----------

    private static Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + name + ".png");

    public static Texture2D Draw(string name, int size, bool alpha, bool repeat, Func<float, float, Color> paint)
    {
        Texture2D ready = Load(name);
        return ready != null ? ready : Write(name, size, alpha, repeat, false, paint);
    }

    private static Texture2D Write(string name, int size, bool alpha, bool repeat, bool normal, Func<float, float, Color> paint)
    {
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            pixels[y * size + x] = paint((x + 0.5f) / size, (y + 0.5f) / size);

        Texture2D texture = new Texture2D(size, size, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
        texture.SetPixels(pixels);
        texture.Apply();
        Directory.CreateDirectory(Folder);
        string path = Folder + name + ".png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.alphaIsTransparency = alpha;
        importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.anisoLevel = 4;
        importer.SaveAndReimport();
        return Load(name);
    }

    // Цвет и карта нормалей по одной функции: a - высота
    private static (Texture2D color, Texture2D normal) Surface(string name, float bump, Func<float, float, Color> paint)
    {
        Texture2D color = Draw(name, Size, false, true, paint);
        Texture2D normal = Load(name + "_N");
        if (normal != null) return (color, normal);

        float[] heights = new float[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
            heights[y * Size + x] = paint((x + 0.5f) / Size, (y + 0.5f) / Size).a;
        float Height(int x, int y) => heights[(y + Size) % Size * Size + (x + Size) % Size];

        normal = Write(name + "_N", Size, false, true, true, (u, v) =>
        {
            int x = (int)(u * Size), y = (int)(v * Size);
            float dx = Height(x + 1, y) - Height(x - 1, y);
            float dy = Height(x, y + 1) - Height(x, y - 1);
            Vector3 n = new Vector3(-dx * bump, -dy * bump, 1f).normalized;
            return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
        });
        return (color, normal);
    }

    private static Color C(Color color, float height) => new Color(color.r, color.g, color.b, height);

    // ---------- Поверхности ----------

    public static (Texture2D, Texture2D) Grass() => Surface("Grass", 3f, (u, v) =>
    {
        float big = Fbm(u, v, 4, 4, 11), fine = Fbm(u, v, 64, 3, 12);
        Color c = Color.Lerp(new Color(0.20f, 0.27f, 0.10f), new Color(0.38f, 0.43f, 0.18f), big * 0.6f + fine * 0.5f);
        c = Color.Lerp(c, new Color(0.45f, 0.40f, 0.22f), Mathf.Clamp01((Fbm(u, v, 6, 3, 15) - 0.6f) * 3f));
        return C(c, fine);
    });

    public static (Texture2D, Texture2D) Dirt() => Surface("Dirt", 4f, (u, v) =>
    {
        float n = Fbm(u, v, 6, 5, 21), stones = Mathf.Clamp01((Noise(u, v, 48, 22) - 0.75f) * 5f);
        Color c = Color.Lerp(new Color(0.27f, 0.20f, 0.13f), new Color(0.47f, 0.38f, 0.27f), n);
        return C(Color.Lerp(c, new Color(0.5f, 0.47f, 0.42f), stones * 0.7f), n * 0.6f + stones * 0.4f);
    });

    public static (Texture2D, Texture2D) Rock() => Surface("Rock", 7f, (u, v) =>
    {
        float n = Fbm(u, v, 5, 6, 31), cracks = Mathf.Abs(Fbm(u, v, 8, 4, 32) - 0.5f) * 2f;
        float h = n * 0.6f + Mathf.Clamp01(cracks * 4f) * 0.4f;
        return C(Color.Lerp(new Color(0.22f, 0.21f, 0.20f), new Color(0.56f, 0.54f, 0.50f), h), h);
    });

    public static (Texture2D, Texture2D) Plaster() => Surface("Plaster", 1.5f, (u, v) =>
    {
        float n = Fbm(u, v, 6, 5, 41), dirt = Mathf.Clamp01((Fbm(u, v, 3, 4, 42) - 0.45f) * 2f);
        Color c = Color.Lerp(new Color(0.80f, 0.76f, 0.67f), new Color(0.68f, 0.63f, 0.54f), n);
        return C(Color.Lerp(c, new Color(0.46f, 0.41f, 0.34f), dirt * 0.5f), n);
    });

    public static (Texture2D, Texture2D) Brick() => Surface("Brick", 3f, (u, v) =>
    {
        const int rows = 12, columns = 6;
        float y = Mathf.Repeat(v, 1f) * rows;
        int row = Mathf.FloorToInt(y);
        float x = Mathf.Repeat(u + (row % 2) * 0.5f / columns, 1f) * columns;
        int column = Mathf.FloorToInt(x);
        float edge = Mathf.Min(Mathf.Min(x - column, column + 1 - x) * 2f, Mathf.Min(y - row, row + 1 - y));
        float brick = Mathf.Clamp01((edge - 0.05f) * 12f);
        float n = Fbm(u, v, 24, 3, 51);
        Color c = Color.Lerp(new Color(0.40f, 0.18f, 0.12f), new Color(0.62f, 0.32f, 0.22f), Hash(column, row, 52) * 0.6f + n * 0.4f);
        return C(Color.Lerp(new Color(0.55f, 0.52f, 0.47f) * (0.7f + n * 0.4f), c, brick), brick * 0.8f + n * 0.2f);
    });

    public static (Texture2D, Texture2D) Roof() => Surface("RoofTiles", 4f, (u, v) =>
    {
        const int rows = 8, columns = 8;
        float y = Mathf.Repeat(v, 1f) * rows;
        int row = Mathf.FloorToInt(y);
        float x = Mathf.Repeat(u + (row % 2) * 0.5f / columns, 1f) * columns;
        int column = Mathf.FloorToInt(x);
        float h = Mathf.Sin((x - column) * Mathf.PI) * 0.5f + (1f - (y - row)) * 0.5f;
        float tone = Hash(column, row, 61) * 0.5f + Fbm(u, v, 16, 3, 62) * 0.5f;
        return C(Color.Lerp(new Color(0.30f, 0.12f, 0.08f), new Color(0.58f, 0.27f, 0.17f), tone) * (0.55f + h * 0.55f), h);
    });

    public static (Texture2D, Texture2D) Concrete() => Surface("Concrete", 2f, (u, v) =>
    {
        float n = Fbm(u, v, 8, 5, 71), stain = Fbm(u, v, 3, 3, 72);
        float seam = Mathf.Min(Mathf.Repeat(u, 1f), Mathf.Repeat(v, 1f)) < 0.012f ? 0f : 1f;
        return C(Color.Lerp(new Color(0.36f, 0.36f, 0.35f), new Color(0.62f, 0.61f, 0.58f), n * 0.6f + stain * 0.4f) * (0.6f + seam * 0.4f),
            n * 0.4f + seam * 0.6f);
    });

    public static (Texture2D, Texture2D) Wood() => Surface("Wood", 3f, (u, v) =>
    {
        const int planks = 6;
        float x = Mathf.Repeat(u, 1f) * planks;
        int plank = Mathf.FloorToInt(x);
        float gap = Mathf.Clamp01(Mathf.Min(x - plank, plank + 1 - x) * 14f);
        float grain = Noise(u, v * 0.125f, 96, 81) * 0.6f + Fbm(u, v, 8, 3, 82) * 0.4f;
        Color c = Color.Lerp(new Color(0.27f, 0.18f, 0.10f), new Color(0.52f, 0.38f, 0.24f), grain * 0.7f + Hash(plank, 3, 83) * 0.3f);
        return C(c * (0.35f + gap * 0.65f), gap * 0.7f + grain * 0.3f);
    });

    public static (Texture2D, Texture2D) Corrugated() => Surface("Corrugated", 5f, (u, v) =>
    {
        float wave = Mathf.Sin(u * Mathf.PI * 2f * 8f) * 0.5f + 0.5f;
        float rust = Mathf.Clamp01((Fbm(u, v, 5, 5, 91) - 0.58f) * 5f);
        return C(Color.Lerp(Color.white * (0.62f + wave * 0.22f), new Color(0.42f, 0.24f, 0.14f), rust * 0.8f), wave);
    });

    public static (Texture2D, Texture2D) Track() => Surface("Track", 5f, (u, v) =>
    {
        float y = Mathf.Repeat(v, 1f) * 8f;
        float link = y - Mathf.Floor(y);
        float bar = link > 0.18f && link < 0.82f ? 1f : 0f;
        float pad = Mathf.Abs(u - 0.5f) < 0.38f ? 1f : 0.55f;
        float n = Fbm(u, v, 16, 4, 101);
        float h = bar * pad;
        return C(Color.Lerp(new Color(0.09f, 0.08f, 0.07f), new Color(0.30f, 0.27f, 0.24f), h * 0.6f + n * 0.4f), h);
    });

    public static (Texture2D, Texture2D) Leaves() => Surface("Leaves", 6f, (u, v) =>
    {
        float n = Fbm(u, v, 24, 3, 111);
        return C(Color.Lerp(new Color(0.09f, 0.16f, 0.05f), new Color(0.34f, 0.45f, 0.16f), n), n);
    });

    public static Texture2D Camo(string name, Color main, Color second, Color dark, int seed) =>
        Draw(name, Size, false, true, (u, v) =>
        {
            Color c = main;
            if (Fbm(u, v, 3, 3, seed) > 0.54f) c = second;
            if (Fbm(u, v, 4, 3, seed + 20) > 0.60f) c = dark;
            float wear = Fbm(u, v, 32, 3, seed + 40);
            c *= 0.82f + wear * 0.36f;
            float chips = Mathf.Clamp01((Fbm(u, v, 40, 2, seed + 60) - 0.72f) * 10f);
            return Color.Lerp(c, new Color(0.45f, 0.44f, 0.42f), chips * 0.6f);
        });

    public static Texture2D Hole() => Draw("ShellHole", 128, true, false, (u, v) =>
    {
        float x = u - 0.5f, y = v - 0.5f, r = Mathf.Sqrt(x * x + y * y) * 2f;
        float jag = Fbm(Mathf.Atan2(y, x) / (Mathf.PI * 2f) + 0.5f, 0.3f, 10, 2, 121) * 0.12f;
        if (r < 0.30f + jag) return new Color(0.01f, 0.01f, 0.01f, 1f);
        if (r < 0.42f + jag) return new Color(0.55f, 0.50f, 0.44f, 1f);
        return new Color(0.03f, 0.025f, 0.02f, Mathf.Clamp01((1f - r) * 1.5f) * 0.85f);
    });

    public static Texture2D Scratch() => Draw("ShellScratch", 128, true, false, (u, v) =>
    {
        float x = Mathf.Abs(u - 0.5f) * 2f, y = Mathf.Abs(v - 0.5f) * 2f;
        float width = 0.45f * (1f - y * y);
        float n = Noise(u, 0.5f, 24, 131);
        float a = x < width ? (1f - x / Mathf.Max(width, 0.01f)) * (0.5f + n) : 0f;
        return new Color(0.62f, 0.60f, 0.56f, Mathf.Clamp01(a * 1.4f));
    });

    public static Texture2D GrassBlades() => Draw("GrassBlades", 256, true, false, (u, v) =>
    {
        // 14 изогнутых травинок, сужаются кверху
        for (int i = 0; i < 14; i++)
        {
            float height = 0.55f + Hash(i, 1, 141) * 0.42f;
            if (v > height) continue;
            float t = v / height;
            float center = 0.15f + 0.7f * Hash(i, 2, 141) + (Hash(i, 3, 141) - 0.5f) * 0.3f * t * t;
            if (Mathf.Abs(u - center) > 0.022f * (1f - t)) continue;
            Color c = Color.Lerp(new Color(0.20f, 0.27f, 0.10f), new Color(0.50f, 0.56f, 0.26f), t * 0.8f + Hash(i, 4, 141) * 0.2f);
            return new Color(c.r, c.g, c.b, 1f);
        }
        return new Color(0.32f, 0.38f, 0.16f, 0f);
    });

    // ---------- Материалы ----------

    public static Material Lit(string name, (Texture2D color, Texture2D normal) maps, float tiling, Color tint,
        float smoothness = 0.1f, float metallic = 0f)
    {
        Material material = Lit(name, maps.color, tiling, tint, smoothness, metallic, out bool created);
        if (created && maps.normal != null)
        {
            material.SetTexture("_BumpMap", maps.normal);
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
        }
        return material;
    }

    public static Material Lit(string name, Texture2D color, float tiling, Color tint, float smoothness, float metallic) =>
        Lit(name, color, tiling, tint, smoothness, metallic, out _);

    private static Material Lit(string name, Texture2D color, float tiling, Color tint, float smoothness, float metallic, out bool created)
    {
        string path = MaterialFolder + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        created = material == null;
        if (!created) return material;

        Directory.CreateDirectory(MaterialFolder);
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (color != null) material.SetTexture("_BaseMap", color);
        material.SetTextureScale("_BaseMap", Vector2.one * tiling);
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        material.enableInstancing = true;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // Прозрачная наклейка для следов попаданий
    public static Material Decal(string name, Texture2D texture)
    {
        Material material = Lit(name, texture, 1f, Color.white, 0.05f, 0f, out bool created);
        if (!created) return material;

        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }
}
