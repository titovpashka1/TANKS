using UnityEngine;
using UnityEngine.InputSystem;

// Вешать на Main Camera. Мышь - обзор, колесо - приблизить, Shift - снайперский режим.
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(100)] // после башни, чтобы камера не дрожала
public class TankCamera : MonoBehaviour
{
    [SerializeField] private TankTurret target;          // танк игрока
    [SerializeField] private float sensitivity = 0.12f;  // градусов на пиксель мыши
    [SerializeField] private float pivotHeight = 3f;     // над танком, чтобы он не закрывал прицел
    [SerializeField] private float minDistance = 6f;
    [SerializeField] private float maxDistance = 20f;
    [SerializeField] private float normalFov = 60f;
    [SerializeField] private float sniperFov = 15f;
    [SerializeField] private float sniperHeight = 0.55f; // над центром башни

    private const float AimDistance = 500f;

    private Camera cam;
    private TankHealth targetHealth;
    private float yaw;
    private float pitch = 12f;
    private float distance = 12f;
    private Vector3 aimPoint;

    public TankTurret Target => target;
    public bool SniperMode { get; private set; }

    private Vector3 Pivot => target.transform.position + Vector3.up * pivotHeight;
    private Vector3 SniperPosition => target.Sight != null
        ? target.Sight.position
        : target.Turret.position + Vector3.up * sniperHeight;

    private void Awake() => cam = GetComponent<Camera>();

    public void SetTarget(TankTurret tank) => target = tank;

    private void Start()
    {
        if (target == null)
        {
            Debug.LogError("TankCamera: не назначен Target (танк игрока)", this);
            enabled = false;
            return;
        }
        targetHealth = target.GetComponent<TankHealth>();
        yaw = target.transform.eulerAngles.y;
        aimPoint = target.transform.position + target.transform.forward * AimDistance;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void OnDisable() => Cursor.lockState = CursorLockMode.None;

    private void LateUpdate()
    {
        if (target == null) return;
        if (SniperMode && targetHealth != null && targetHealth.IsDead) SetSniperMode(false);
        ReadInput();
        MoveCamera();
        UpdateAim();
    }

    private void ReadInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            // Esc отпускает курсор, клик по игре захватывает снова
            if (mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            return;
        }

        if (Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame && !IsTargetDead())
            SetSniperMode(!SniperMode);

        float scroll = mouse.scroll.ReadValue().y;
        if (scroll > 0f && !SniperMode)
        {
            if (distance <= minDistance) SetSniperMode(!IsTargetDead());
            else distance = Mathf.Max(minDistance, distance - 2f);
        }
        else if (scroll < 0f)
        {
            if (SniperMode) SetSniperMode(false);
            else distance = Mathf.Min(maxDistance, distance + 2f);
        }

        Vector2 delta = mouse.delta.ReadValue() * sensitivity;
        if (SniperMode) delta *= sniperFov / normalFov;
        yaw += delta.x;
        pitch = Mathf.Clamp(pitch - delta.y, -20f, SniperMode ? 25f : 60f);
    }

    private bool IsTargetDead() => targetHealth != null && targetHealth.IsDead;

    private void SetSniperMode(bool on)
    {
        SniperMode = on;

        // При переключении продолжаем смотреть в ту же точку
        Vector3 look = aimPoint - (on ? SniperPosition : Pivot);
        if (look.sqrMagnitude < 1f) return;
        Vector3 angles = Quaternion.LookRotation(look).eulerAngles;
        yaw = angles.y;
        pitch = Mathf.DeltaAngle(0f, angles.x);
    }

    private void MoveCamera()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        cam.fieldOfView = SniperMode ? sniperFov : normalFov;

        Vector3 position;
        if (SniperMode)
        {
            position = SniperPosition;
        }
        else
        {
            // Если сзади стена, камера подъезжает ближе
            Vector3 back = rotation * Vector3.back;
            float free = TankRaycast.Cast(Pivot, back, distance + 0.5f, target.transform, out RaycastHit hit)
                ? Mathf.Max(0.5f, hit.distance - 0.5f)
                : distance;
            position = Pivot + back * free;
        }

        transform.SetPositionAndRotation(position, rotation);
    }

    private void UpdateAim()
    {
        aimPoint = TankRaycast.Cast(transform.position, transform.forward, AimDistance, target.transform, out RaycastHit hit)
            ? hit.point
            : transform.position + transform.forward * AimDistance;
        target.AimAt(aimPoint);
    }
}
