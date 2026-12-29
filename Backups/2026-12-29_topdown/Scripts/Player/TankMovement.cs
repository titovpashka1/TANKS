using UnityEngine;
using UnityEngine.InputSystem;

// Вешать на корневой объект танка (Player).
// W/S - вперёд и назад, A/D - поворот корпуса.
[RequireComponent(typeof(Rigidbody))]
public class TankMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 8f;      // метров в секунду
    [SerializeField] private float turnSpeed = 120f;    // градусов в секунду
    [SerializeField] private float acceleration = 20f;  // насколько резко разгоняется и тормозит

    private Rigidbody rb;
    private float moveInput;
    private float turnInput;
    private float currentSpeed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        // Чтобы танк не переворачивался при столкновениях
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        moveInput = keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue();
        turnInput = keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue();
    }

    private void FixedUpdate()
    {
        currentSpeed = Mathf.MoveTowards(currentSpeed, moveInput * moveSpeed, acceleration * Time.fixedDeltaTime);

        // Скорость по Y не трогаем, за неё отвечает гравитация
        Vector3 velocity = transform.forward * currentSpeed;
        velocity.y = rb.linearVelocity.y;
        rb.linearVelocity = velocity;

        rb.angularVelocity = new Vector3(0f, turnInput * turnSpeed * Mathf.Deg2Rad, 0f);
    }
}
