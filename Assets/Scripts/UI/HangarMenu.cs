using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ангар: выбор танка, характеристики и вход в бой. Танк на платформе крутится мышью.
public class HangarMenu : MonoBehaviour
{
    [SerializeField] private TankRoster roster;
    [SerializeField] private Transform platform;       // сюда ставится выбранный танк
    [SerializeField] private string battleScene = "Battle";

    [Header("Интерфейс")]
    [SerializeField] private Button[] tankButtons;     // по одной на танк, порядок как в списке
    [SerializeField] private Button battleButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private Text battleLabel;
    [SerializeField] private Text nameLabel;
    [SerializeField] private Text descriptionLabel;
    [SerializeField] private Text[] statLabels;        // 6 строк: прочность, броня, урон, пробитие, скорость, башня
    [SerializeField] private RectTransform[] statBars;

    [SerializeField] private Color normalColor = new Color(0.16f, 0.18f, 0.2f, 0.9f);
    [SerializeField] private Color selectedColor = new Color(0.75f, 0.42f, 0.1f, 1f);

    private GameObject preview;
    private bool dragging;

    private void Awake()
    {
        // Всё меню целиком помещается в окно любой формы, а якоря держат элементы у своих углов
        if (TryGetComponent(out CanvasScaler scaler)) scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        DynamicGI.UpdateEnvironment();

        if (roster == null || roster.Selected == null)
        {
            Debug.LogError("HangarMenu: в поле Roster нужен Assets/ScriptableObjects/TankRoster", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < tankButtons.Length; i++)
        {
            int index = i;
            bool exists = i < roster.tanks.Length;
            tankButtons[i].gameObject.SetActive(exists);
            if (exists) tankButtons[i].onClick.AddListener(() => Select(index));
        }
        battleButton.onClick.AddListener(EnterBattle);
        exitButton.onClick.AddListener(Exit);
        Select(roster.SelectedIndex);
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame)
                dragging = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
            if (!mouse.leftButton.isPressed) dragging = false;
        }

        float turn = dragging ? -mouse.delta.ReadValue().x * 0.3f : 12f * Time.deltaTime;
        platform.Rotate(0f, turn, 0f, Space.World);

        if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) EnterBattle();
    }

    private void Select(int index)
    {
        roster.SelectedIndex = index;
        TankData data = roster.tanks[index];

        for (int i = 0; i < tankButtons.Length; i++)
            tankButtons[i].image.color = i == index ? selectedColor : normalColor;

        nameLabel.text = data.tankName + "\n<size=24>" + data.tankClass + "</size>";
        descriptionLabel.text = data.description;
        ShowStats(data.prefab);
        ShowPreview(data.prefab);
    }

    private void ShowStats(GameObject prefab)
    {
        TankHealth health = prefab.GetComponent<TankHealth>();
        TankShooting shooting = prefab.GetComponent<TankShooting>();
        TankMovement movement = prefab.GetComponent<TankMovement>();
        TankTurret turret = prefab.GetComponent<TankTurret>();

        SetStat(0, "Прочность", health.MaxHealth.ToString("0"), health.MaxHealth / 2000f);
        SetStat(1, "Броня лоб / борт / корма",
            $"{health.ArmorFront:0} / {health.ArmorSideValue:0} / {health.ArmorRear:0} мм", health.ArmorFront / 200f);
        SetStat(2, "Урон, перезарядка", $"{shooting.Damage:0}, {shooting.ReloadTime:0.0} с", shooting.Damage / 500f);
        SetStat(3, "Пробитие", $"{shooting.Penetration:0} мм", shooting.Penetration / 200f);
        SetStat(4, "Скорость", $"{movement.MaxSpeed * 3.6f:0} км/ч", movement.MaxSpeed / 18f);
        SetStat(5, "Поворот башни", $"{turret.RotateSpeed:0} °/с", turret.RotateSpeed / 75f);
    }

    private void SetStat(int index, string title, string value, float fill)
    {
        statLabels[index].text = title + ":  <b>" + value + "</b>";
        statBars[index].anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
    }

    private void ShowPreview(GameObject prefab)
    {
        if (preview != null) Destroy(preview);

        preview = Instantiate(prefab, platform.position, platform.rotation, platform);
        foreach (MonoBehaviour script in preview.GetComponents<MonoBehaviour>()) script.enabled = false;
        Rigidbody rb = preview.GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.None;
        rb.isKinematic = true;
    }

    private void EnterBattle()
    {
        battleButton.interactable = false;
        battleLabel.text = "ЗАГРУЗКА...";
        SceneManager.LoadScene(battleScene);
    }

    private static void Exit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
