using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Вешать на любой объект сцены (у нас это HUD). Рисует прицел, сведение, перезарядку, прочность и итог боя.
public class BattleHud : MonoBehaviour
{
    [SerializeField] private TankCamera tankCamera;

    private const float MessageTime = 2f;

    private Camera cam;
    private TankShooting shooting;
    private TankHealth player;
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
        ring = CreateRing(256, 3f);
    }

    private void OnEnable() => TankHealth.ShellHit += OnShellHit;
    private void OnDisable() => TankHealth.ShellHit -= OnShellHit;

    private void OnDestroy()
    {
        if (ring != null) Destroy(ring);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && IsBattleOver())
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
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

        DrawEnemyBars(ui);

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
            Label(new Rect(center.x - 300f * ui, center.y - 240f * ui, 600f * ui, 40f * ui), "R - новый бой", 28f * ui, Color.white);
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
        Vector3 screen = cam.WorldToScreenPoint(shooting.GetGunPoint(300f));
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
