using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Вешать на любой объект сцены (у нас это HUD). Рисует прицел, перезарядку, прочность, модули, миникарту и итог боя.
public class BattleHud : MonoBehaviour
{
    [SerializeField] private TankCamera tankCamera;
    [SerializeField] private Texture2D minimap;        // картинка карты, вид сверху
    [SerializeField] private float mapSize = 320f;     // сколько метров помещается на миникарте
    [SerializeField] private string hangarScene = "Hangar";

    private const float MessageTime = 2f;

    private static readonly string[] ModuleNames =
        { "Двигатель", "Боеукладка", "Орудие", "Башня", "Левая гусеница", "Правая гусеница" };

    private Camera cam;
    private TankShooting shooting;
    private TankHealth player;
    private TankDamage damage; // в старой сцене его нет
    private bool paused;
    private Texture2D ring;
    private GUIStyle style;
    private string message = "";
    private Color messageColor;
    private float messageUntil;

    private void Start()
    {
        if (tankCamera == null || tankCamera.Target == null)
        {
            Debug.LogError("BattleHud: не назначена Tank Camera или у неё нет Target", this);
            enabled = false;
            return;
        }
        cam = tankCamera.GetComponent<Camera>();
        shooting = tankCamera.Target.GetComponent<TankShooting>();
        player = tankCamera.Target.GetComponent<TankHealth>();
        damage = tankCamera.Target.GetComponent<TankDamage>();
        ring = CreateRing(256, 3f);
    }

    private void OnEnable()
    {
        TankHealth.ShellHit += OnShellHit;
        TankDamage.ModuleChanged += OnModuleChanged;
        TankDamage.FireChanged += OnFireChanged;
    }

    private void OnDisable()
    {
        TankHealth.ShellHit -= OnShellHit;
        TankDamage.ModuleChanged -= OnModuleChanged;
        TankDamage.FireChanged -= OnFireChanged;
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        if (ring != null) Destroy(ring);
    }

    private void Update()
    {
        bool over = IsBattleOver();

        // Курсор отпущен (Esc) - игра стоит на паузе
        paused = Cursor.lockState != CursorLockMode.Locked && !over;
        Time.timeScale = paused ? 0f : 1f;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !(over || paused)) return;
        if (keyboard.rKey.wasPressedThisFrame && over) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        if (keyboard.hKey.wasPressedThisFrame && Application.CanStreamedLevelBeLoaded(hangarScene))
            SceneManager.LoadScene(hangarScene);
    }

    private void OnModuleChanged(TankDamage tank, TankModule module, ModuleState state)
    {
        string name = ModuleNames[(int)module];
        if (tank == damage)
        {
            if (state == ModuleState.Destroyed) Show(name + ": выведено из строя!", new Color(1f, 0.35f, 0.3f));
            else if (state == ModuleState.Damaged) Show(name + ": повреждение", new Color(1f, 0.7f, 0.2f));
        }
        else if (state == ModuleState.Destroyed)
        {
            Show(module == TankModule.Ammo ? "Взрыв боеукладки!" : "У врага выбито: " + name.ToLower(), Color.green);
        }
    }

    private void OnFireChanged(TankDamage tank, bool burning)
    {
        if (tank == damage) Show(burning ? "ПОЖАР! Жми 5" : "Пожар потушен", burning ? new Color(1f, 0.4f, 0.1f) : Color.white);
        else if (burning) Show("Враг горит!", Color.green);
    }

    private void OnShellHit(GameObject attacker, TankHealth victim, HitResult result, float damage)
    {
        if (player == null) return;

        if (attacker == player.gameObject)
        {
            if (result == HitResult.Penetrated)
                Show(victim.Health <= 0f ? "Уничтожен!" : "Пробитие!  -" + Mathf.RoundToInt(damage), Color.green);
            else
                Show(result == HitResult.Ricochet ? "Рикошет!" : "Броня не пробита", Color.yellow);
        }
        else if (victim == player)
        {
            if (result == HitResult.Penetrated)
                Show("В нас попали!  -" + Mathf.RoundToInt(damage), new Color(1f, 0.35f, 0.3f));
            else
                Show("Наша броня выдержала", Color.white);
        }
    }

    private void Show(string text, Color color)
    {
        message = text;
        messageColor = color;
        messageUntil = Time.time + MessageTime;
    }

    private static int EnemiesAlive()
    {
        int count = 0;
        foreach (TankHealth tank in TankHealth.All)
            if (!tank.IsPlayer && !tank.IsDead) count++;
        return count;
    }

    private bool IsBattleOver() => player != null && (player.IsDead || EnemiesAlive() == 0);

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || player == null) return;

        style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        float ui = Screen.height / 1080f;
        Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;

        if (paused)
        {
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.55f));
            Label(new Rect(center.x - 400f * ui, center.y - 90f * ui, 800f * ui, 80f * ui), "ПАУЗА", 64f * ui, Color.white);
            Label(new Rect(center.x - 400f * ui, center.y, 800f * ui, 40f * ui), "Клик мышью - в бой        H - в ангар", 28f * ui, Color.white);
            return;
        }

        DrawEnemyBars(ui);
        DrawMinimap(ui);
        if (damage != null && !player.IsDead) DrawModules(ui);

        if (!player.IsDead)
        {
            DrawCrosshair(center, ui);
            DrawGunCircle(ui);

            float left = shooting.ReloadLeft;
            Label(new Rect(center.x - 150f * ui, center.y + 70f * ui, 300f * ui, 40f * ui),
                left > 0f ? left.ToString("0.0") + " с" : "ГОТОВ", 24f * ui,
                left > 0f ? new Color(1f, 0.6f, 0.2f) : Color.green);
        }

        // Прочность игрока слева внизу
        Rect bar = new Rect(40f * ui, Screen.height - 80f * ui, 360f * ui, 36f * ui);
        Bar(bar, player.Health / player.MaxHealth, new Color(0.3f, 0.8f, 0.3f));
        Label(bar, Mathf.CeilToInt(player.Health) + " / " + Mathf.CeilToInt(player.MaxHealth), 22f * ui, Color.white);

        Label(new Rect(center.x - 200f * ui, 20f * ui, 400f * ui, 40f * ui),
            "Врагов осталось: " + EnemiesAlive(), 26f * ui, Color.white);

        if (Time.time < messageUntil)
            Label(new Rect(center.x - 300f * ui, center.y - 160f * ui, 600f * ui, 50f * ui), message, 32f * ui, messageColor);

        if (IsBattleOver())
        {
            Label(new Rect(center.x - 400f * ui, center.y - 330f * ui, 800f * ui, 100f * ui),
                player.IsDead ? "ПОРАЖЕНИЕ" : "ПОБЕДА!", 80f * ui, player.IsDead ? Color.red : Color.yellow);
            Label(new Rect(center.x - 300f * ui, center.y - 240f * ui, 600f * ui, 40f * ui), "R - новый бой        H - в ангар", 28f * ui, Color.white);
        }
    }

    // Крестик - куда целимся
    private static void DrawCrosshair(Vector2 center, float ui)
    {
        float size = 14f * ui;
        float width = Mathf.Max(1f, 2f * ui);
        Fill(new Rect(center.x - size, center.y - width / 2f, size * 2f, width), Color.white);
        Fill(new Rect(center.x - width / 2f, center.y - size, width, size * 2f), Color.white);
    }

    // Круг - куда на самом деле смотрит ствол, размер равен разбросу
    private void DrawGunCircle(float ui)
    {
        Vector3 screen = cam.WorldToScreenPoint(shooting.GetGunPoint(500f));
        if (screen.z <= 0f) return;

        float radius = Mathf.Tan(shooting.Spread * Mathf.Deg2Rad) / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)
                       * Screen.height * 0.5f;
        radius = Mathf.Max(radius, 8f * ui);
        GUI.color = shooting.ReloadLeft > 0f ? new Color(1f, 0.6f, 0.2f) : Color.green;
        GUI.DrawTexture(new Rect(screen.x - radius, Screen.height - screen.y - radius, radius * 2f, radius * 2f), ring);
        GUI.color = Color.white;
    }

    private void DrawEnemyBars(float ui)
    {
        foreach (TankHealth tank in TankHealth.All)
        {
            if (tank.IsPlayer || tank.IsDead) continue;

            Vector3 top = tank.transform.position + Vector3.up * 2.2f;
            Vector3 screen = cam.WorldToScreenPoint(top);
            if (screen.z <= 0f) continue;

            // Врага за стеной не показываем
            Vector3 toTank = top - cam.transform.position;
            if (TankRaycast.Cast(cam.transform.position, toTank.normalized, toTank.magnitude, player.transform, out RaycastHit hit)
                && !hit.transform.IsChildOf(tank.transform)) continue;

            Rect bar = new Rect(screen.x - 50f * ui, Screen.height - screen.y - 5f * ui, 100f * ui, 10f * ui);
            Bar(bar, tank.Health / tank.MaxHealth, new Color(0.9f, 0.25f, 0.2f));
        }
    }

    private void DrawModules(float ui)
    {
        float height = 26f * ui;
        float y = Screen.height - 100f * ui - height * (ModuleNames.Length + 1);
        style.alignment = TextAnchor.MiddleLeft;

        for (int i = 0; i < ModuleNames.Length; i++)
        {
            ModuleState state = damage.GetState((TankModule)i);
            Color color = state == ModuleState.Ok ? new Color(0.75f, 0.85f, 0.75f)
                : state == ModuleState.Damaged ? new Color(1f, 0.7f, 0.2f) : new Color(1f, 0.25f, 0.2f);
            Fill(new Rect(40f * ui, y + height * i + 7f * ui, 12f * ui, 12f * ui), color);
            Label(new Rect(62f * ui, y + height * i, 300f * ui, height), ModuleNames[i], 18f * ui, color);
        }

        string kits = "4 Ремкомплект" + Cooldown(damage.RepairKitLeft) + "     5 Огнетушитель" + Cooldown(damage.ExtinguisherLeft);
        Label(new Rect(40f * ui, y + height * ModuleNames.Length, 600f * ui, height), kits, 18f * ui,
            damage.Burning ? new Color(1f, 0.4f, 0.1f) : Color.white);
        style.alignment = TextAnchor.MiddleCenter;
    }

    private static string Cooldown(float left) => left > 0f ? " (" + Mathf.CeilToInt(left) + ")" : "";

    private void DrawMinimap(float ui)
    {
        if (minimap == null) return;

        float size = 270f * ui;
        Rect map = new Rect(Screen.width - size - 20f * ui, Screen.height - size - 20f * ui, size, size);
        Fill(new Rect(map.x - 3f, map.y - 3f, size + 6f, size + 6f), new Color(0f, 0f, 0f, 0.7f));
        GUI.color = new Color(1f, 1f, 1f, 0.9f);
        GUI.DrawTexture(map, minimap);
        GUI.color = Color.white;

        foreach (TankHealth tank in TankHealth.All)
        {
            if (tank.IsPlayer) continue;
            Dot(map, tank.transform.position, 9f * ui, tank.IsDead ? new Color(0.15f, 0.15f, 0.15f) : new Color(1f, 0.2f, 0.15f));
        }

        // Полоска показывает, куда смотрит камера
        Vector3 look = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        for (int i = 1; i <= 6; i++) Dot(map, player.transform.position + look * (i * 6f), 3f * ui, Color.white);
        Dot(map, player.transform.position, 11f * ui, new Color(0.3f, 1f, 0.3f));
    }

    private void Dot(Rect map, Vector3 world, float size, Color color)
    {
        float x = map.x + Mathf.Clamp01(world.x / mapSize + 0.5f) * map.width;
        float y = map.y + (1f - Mathf.Clamp01(world.z / mapSize + 0.5f)) * map.height;
        Fill(new Rect(x - size / 2f, y - size / 2f, size, size), color);
    }

    private static void Bar(Rect rect, float value, Color color)
    {
        Fill(rect, new Color(0f, 0f, 0f, 0.6f));
        Fill(new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * Mathf.Clamp01(value), rect.height - 4f), color);
    }

    private static void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void Label(Rect rect, string text, float size, Color color)
    {
        style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size));
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
        GUI.color = color;
        GUI.Label(rect, text, style);
        GUI.color = Color.white;
    }

    private static Texture2D CreateRing(int size, float thickness)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] pixels = new Color[size * size];
        float half = size * 0.5f;
        float radius = half - thickness - 1f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float fromRing = Mathf.Abs(new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude - radius);
            pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(thickness - fromRing));
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}
