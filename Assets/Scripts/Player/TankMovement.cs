using UnityEngine;
using UnityEngine.InputSystem;

// Вешать на корневой объект танка. Игрок: W/S - ход, A/D - поворот корпуса.
// У врагов галочка Player Controlled выключена, ими управляет EnemyTankAI.
[RequireComponent(typeof(Rigidbody))]
public class TankMovement : MonoBehaviour
{
    [SerializeField] private bool playerControlled = true;
    [SerializeField] private float moveSpeed = 11f;        // вперёд, метров в секунду
    [SerializeField] private float reverseSpeed = 5f;      // назад
    [SerializeField] private float acceleration = 5f;      // разгон
    [SerializeField] private float braking = 14f;          // торможение
    [SerializeField] private float turnSpeed = 55f;        // градусов в секунду
    [SerializeField] private float turnAcceleration = 140f;

    private Rigidbody rb;
    private float moveInput;
    private float turnInput;
    private float currentSpeed;
    private float currentTurn;

    public float MaxSpeed => moveSpeed;
    public float TurnSpeed => turnSpeed;
    public float PowerFactor { get; set; } = 1f; // 0 - танк обездвижен, меняет TankDamage

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        // Чтобы танк не переворачивался при столкновениях
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    public void SetInput(float move, float turn)
    {
        moveInput = Mathf.Clamp(move, -1f, 1f);
        turnInput = Mathf.Clamp(turn, -1f, 1f);
    }

    private void Update()
    {
        if (!playerControlled || Keyboard.current == null) return;

        Keyboard keyboard = Keyboard.current;
        SetInput(keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue(),
                 keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue());
    }

    private void FixedUpdate()
    {
        float targetSpeed = PowerFactor * moveInput * (moveInput >= 0f ? moveSpeed : reverseSpeed);
        bool speedingUp = targetSpeed * currentSpeed >= 0f && Mathf.Abs(targetSpeed) > Mathf.Abs(currentSpeed);
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed,
            (speedingUp ? acceleration : braking) * Time.fixedDeltaTime);
        currentTurn = Mathf.MoveTowards(currentTurn, PowerFactor * turnInput * turnSpeed, turnAcceleration * Time.fixedDeltaTime);

        // Скорость по Y не трогаем, за неё отвечает гравитация
        Vector3 velocity = transform.forward * currentSpeed;
        velocity.y = rb.linearVelocity.y;
        rb.linearVelocity = velocity;
        rb.angularVelocity = new Vector3(0f, currentTurn * Mathf.Deg2Rad, 0f);
    }
}
