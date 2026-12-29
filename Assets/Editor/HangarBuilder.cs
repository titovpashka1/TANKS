using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static TankFactory;

// Ангар: помещение, свет, платформа с танком и меню.
public static class HangarBuilder
{
    private static Font font;

    public static void Build(TankRoster roster)
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Transform platform = BuildRoom();
        BuildMenu(roster, platform);
    }

    private static Transform BuildRoom()
    {
        Material concrete = TextureKit.Lit("Hangar_Floor", TextureKit.Concrete(), 0.25f, new Color(0.75f, 0.76f, 0.78f), 0.55f);
        Material walls = TextureKit.Lit("Hangar_Wall", TextureKit.Corrugated(), 0.3f, new Color(0.36f, 0.42f, 0.46f), 0.3f, 0.2f);
        Material beams = TextureKit.Lit("Hangar_Beam", TextureKit.Rock(), 0.5f, new Color(0.45f, 0.30f, 0.16f), 0.3f, 0.2f);
        Material wood = TextureKit.Lit("Map_Wood", TextureKit.Wood(), 0.8f, Color.white);
        Material lamp = TextureKit.Lit("Hangar_Lamp", (Texture2D)null, 1f, Color.white, 0.5f, 0f);
        lamp.EnableKeyword("_EMISSION");
        lamp.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.62f) * 5f);
        lamp.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(lamp);

        Transform room = new GameObject("Hangar").transform;
        MeshKit kit = new MeshKit();
        kit.Box(new Vector3(0f, -0.25f, 0f), new Vector3(34f, 0.5f, 34f));
        kit.Sub(1);
        kit.Box(new Vector3(0f, 5f, 12f), new Vector3(34f, 10f, 0.4f));
        kit.Box(new Vector3(-14f, 5f, 0f), new Vector3(0.4f, 10f, 34f));
        kit.Box(new Vector3(14f, 5f, 0f), new Vector3(0.4f, 10f, 34f));
        kit.Box(new Vector3(0f, 9.2f, 0f), new Vector3(34f, 0.3f, 34f));
        kit.Sub(2);
        for (int i = -2; i <= 2; i++)
        {
            kit.Box(new Vector3(i * 5.5f, 4.5f, 11.6f), new Vector3(0.35f, 9f, 0.5f));
            kit.Box(new Vector3(0f, 8.7f, i * 5f), new Vector3(28f, 0.5f, 0.35f));
        }
        Part("Room", room, Vector3.zero, kit.Save("Hangar_Room"), concrete, walls, beams);

        kit = new MeshKit();
        kit.Box(Vector3.zero, new Vector3(1.2f, 1.1f, 1.2f));
        Mesh box = kit.Save("Hangar_Crate");
        Vector3[] crates =
        {
            new Vector3(-9f, 0.55f, 9f), new Vector3(-7.6f, 0.55f, 9.3f), new Vector3(-8.4f, 1.65f, 9.1f),
            new Vector3(9f, 0.55f, 8.5f), new Vector3(10.5f, 0.55f, 9f), new Vector3(9.7f, 0.55f, 6.8f)
        };
        for (int i = 0; i < crates.Length; i++)
            Part("Crate", room, crates[i], box, wood).transform.rotation = Quaternion.Euler(0f, i * 23f, 0f);

        kit = new MeshKit();
        kit.Cylinder(Vector3.zero, Vector3.up, 0.9f, 0.32f, 0.32f, 16);
        Mesh barrel = kit.Save("Hangar_Barrel");
        for (int i = 0; i < 5; i++)
            Part("Barrel", room, new Vector3(6f + i % 3 * 0.75f, 0f, 9.6f + i / 3 * 0.75f), barrel, beams);

        kit = new MeshKit();
        kit.Cylinder(Vector3.zero, Vector3.up, 0.25f, 3.5f, 3.4f, 48);
        Part("Platform Base", room, Vector3.zero, kit.Save("Hangar_Platform"), concrete);
        Transform platform = Empty("Platform", room, new Vector3(0f, 0.25f, 0f));
        platform.rotation = Quaternion.Euler(0f, 150f, 0f);

        kit = new MeshKit();
        kit.Box(Vector3.zero, new Vector3(2.4f, 0.12f, 0.35f));
        Mesh lampMesh = kit.Save("Hangar_Lamp");
        Spot(room, new Vector3(-4.5f, 8.2f, -4f), 42f, true, new Color(1f, 0.90f, 0.74f), 190f, lampMesh, lamp);
        Spot(room, new Vector3(4.5f, 8.2f, -1f), 46f, true, new Color(0.80f, 0.90f, 1f), 130f, lampMesh, lamp);
        Spot(room, new Vector3(0f, 8.2f, 6.5f), 60f, false, new Color(1f, 0.82f, 0.58f), 150f, lampMesh, lamp);

        // Подсветка стен, чтобы было видно само помещение
        foreach (Vector3 position in new[] { new Vector3(-9f, 5.5f, 7f), new Vector3(9f, 5.5f, 7f), new Vector3(-10f, 5f, -3f), new Vector3(10f, 5f, -3f) })
        {
            Light fill = new GameObject("Wall Light", typeof(Light)).GetComponent<Light>();
            fill.transform.SetParent(room, false);
            fill.transform.localPosition = position;
            fill.type = LightType.Point;
            fill.range = 16f;
            fill.color = new Color(1f, 0.85f, 0.65f);
            fill.intensity = 45f;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.45f, 0.52f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.36f, 0.38f);
        RenderSettings.ambientGroundColor = new Color(0.20f, 0.18f, 0.16f);
        RenderSettings.fog = false;
        RenderSettings.skybox = null;
        RenderSettings.reflectionIntensity = 0.3f;

        Camera cam = GameBuilder.CreateCamera(new Color(0.03f, 0.03f, 0.04f), 100f);
        cam.fieldOfView = 38f;
        cam.transform.position = new Vector3(0f, 3f, -9.6f);
        cam.transform.LookAt(new Vector3(0f, 1.1f, 0f));
        return platform;
    }

    private static void Spot(Transform parent, Vector3 position, float angle, bool shadows, Color color, float intensity, Mesh mesh, Material material)
    {
        Part("Lamp", parent, position + Vector3.up * 0.1f, mesh, material);
        GameObject spot = new GameObject("Spot Light", typeof(Light));
        spot.transform.SetParent(parent, false);
        spot.transform.localPosition = position;
        spot.transform.LookAt(new Vector3(0f, 0.6f, 0f));
        Light light = spot.GetComponent<Light>();
        light.type = LightType.Spot;
        light.spotAngle = angle + 25f;
        light.innerSpotAngle = angle * 0.6f;
        light.range = 22f;
        light.color = color;
        light.intensity = intensity;
        light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
    }

    // ---------- Меню ----------

    private static void BuildMenu(TankRoster roster, Transform platform)
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        GameObject canvasObject = new GameObject("Hangar Menu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform canvas = canvasObject.transform;

        Color dark = new Color(0.05f, 0.06f, 0.07f, 0.78f);
        Color orange = new Color(0.86f, 0.42f, 0.08f, 1f);

        Label("Title", canvas, new Vector2(0f, 1f), new Vector2(50f, -30f), new Vector2(700f, 90f), "TANKS", 72, TextAnchor.UpperLeft);

        // Слева выбор танка
        int count = roster.tanks.Length;
        Button[] tankButtons = new Button[count];
        for (int i = 0; i < count; i++)
        {
            tankButtons[i] = MakeButton("Tank " + (i + 1), canvas, new Vector2(0f, 1f), new Vector2(50f, -170f - i * 118f),
                new Vector2(360f, 104f), dark, roster.tanks[i].tankName + "\n<size=22>" + roster.tanks[i].tankClass + "</size>", 34, out _);
        }

        // Справа характеристики
        RectTransform panel = Box("Stats", canvas, new Vector2(1f, 1f), new Vector2(-50f, -50f), new Vector2(500f, 760f), dark);
        Text nameLabel = Label("Name", panel, new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(440f, 100f), "", 46, TextAnchor.UpperLeft);
        Text description = Label("Description", panel, new Vector2(0f, 1f), new Vector2(30f, -138f), new Vector2(440f, 100f), "", 22, TextAnchor.UpperLeft);

        Text[] statLabels = new Text[6];
        RectTransform[] statBars = new RectTransform[6];
        for (int i = 0; i < 6; i++)
        {
            float y = -254f - i * 80f;
            statLabels[i] = Label("Stat " + (i + 1), panel, new Vector2(0f, 1f), new Vector2(30f, y), new Vector2(440f, 32f), "", 22, TextAnchor.MiddleLeft);
            RectTransform back = Box("Bar " + (i + 1), panel, new Vector2(0f, 1f), new Vector2(30f, y - 38f), new Vector2(440f, 14f), new Color(1f, 1f, 1f, 0.12f));
            RectTransform fill = new GameObject("Fill", typeof(Image)).GetComponent<RectTransform>();
            fill.SetParent(back, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = orange;
            statBars[i] = fill;
        }

        // Внизу вход в бой
        Button battle = MakeButton("Battle", canvas, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(420f, 110f), orange, "В БОЙ!", 54, out Text battleLabel);
        Button exit = MakeButton("Exit", canvas, new Vector2(0f, 0f), new Vector2(50f, 60f), new Vector2(200f, 64f), dark, "Выход", 26, out _);
        Label("Controls", canvas, new Vector2(1f, 0f), new Vector2(-50f, 40f), new Vector2(620f, 150f),
            "WASD - ехать     Мышь - целиться     ЛКМ - огонь\nShift - снайперский прицел     Колесо - обзор\n4 - ремкомплект     5 - огнетушитель     Esc - пауза",
            20, TextAnchor.LowerRight);

        HangarMenu menu = canvasObject.AddComponent<HangarMenu>();
        Set(menu, "roster", roster);
        Set(menu, "platform", platform);
        Set(menu, "tankButtons", tankButtons);
        Set(menu, "battleButton", battle);
        Set(menu, "exitButton", exit);
        Set(menu, "battleLabel", battleLabel);
        Set(menu, "nameLabel", nameLabel);
        Set(menu, "descriptionLabel", description);
        Set(menu, "statLabels", statLabels);
        Set(menu, "statBars", statBars);
    }

    // anchor задаёт угол экрана, от него же отсчитывается position
    private static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        GameObject box = new GameObject(name, typeof(Image));
        box.GetComponent<Image>().color = color;
        return Place(box, parent, anchor, position, size);
    }

    private static RectTransform Place(GameObject item, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string text, int fontSize, TextAnchor align)
    {
        GameObject item = new GameObject(name, typeof(Text));
        Place(item, parent, anchor, position, size);
        Text label = item.GetComponent<Text>();
        label.font = font;
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = align;
        label.color = new Color(0.94f, 0.93f, 0.90f);
        label.supportRichText = true;
        label.raycastTarget = false;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        return label;
    }

    private static Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color,
        string text, int fontSize, out Text label)
    {
        RectTransform rect = Box(name, parent, anchor, position, size, color);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.88f, 0.88f, 0.88f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.65f, 0.65f, 0.65f);
        colors.selectedColor = colors.normalColor;
        button.colors = colors;

        label = Label("Label", rect, new Vector2(0.5f, 0.5f), Vector2.zero, size, text, fontSize, TextAnchor.MiddleCenter);
        label.fontStyle = FontStyle.Bold;
        return button;
    }
}
