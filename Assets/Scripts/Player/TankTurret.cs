using UnityEngine;

// Вешать на корневой объект танка. Плавно доводит башню и ствол до точки прицеливания.
// Точку задаёт TankCamera (у игрока) или EnemyTankAI (у врага).
public class TankTurret : MonoBehaviour
{
    [SerializeField] private Transform turret;          // объект Turret, крутится влево-вправо
    [SerializeField] private Transform gun;             // объект Gun, поднимается и опускается
    [SerializeField] private Transform sight;           // откуда смотрит снайперский прицел (не обязательно)
    [SerializeField] private float rotateSpeed = 45f;   // градусов в секунду
    [SerializeField] private float elevateSpeed = 25f;
    [SerializeField] private float gunUp = 20f;         // максимум вверх
    [SerializeField] private float gunDown = 8f;        // максимум вниз

    private Vector3 aimPoint;
    private bool hasAim;
    private float yaw;
    private float elevation;

    public Transform Turret => turret;
    public Transform Gun => gun;
    public Transform Sight => sight;
    public float RotateSpeed => rotateSpeed;
    public float SpeedFactor { get; set; } = 1f; // 0 - башню заклинило, меняет TankDamage
    public float TraverseAmount { get; private set; } // 0 - башня стоит, 1 - крутится на полной скорости

    // На сколько градусов ствол ещё не доведён до цели
    public float AimError => hasAim ? Vector3.Angle(gun.forward, aimPoint - gun.position) : 180f;

    private void Awake()
    {
        if (turret == null || gun == null)
        {
            Debug.LogError("TankTurret: не назначены Turret или Gun", this);
            enabled = false;
            return;
        }
        yaw = turret.localEulerAngles.y;
    }

    public void AimAt(Vector3 point)
    {
        aimPoint = point;
        hasAim = true;
    }

    private void LateUpdate()
    {
        if (!hasAim || Time.deltaTime <= 0f) return;

        // Считаем в координатах корпуса: корпус повернулся - башня поехала вместе с ним
        Vector3 toTarget = transform.InverseTransformDirection(aimPoint - turret.position);
        float targetYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
        float newYaw = Mathf.MoveTowardsAngle(yaw, targetYaw, rotateSpeed * SpeedFactor * Time.deltaTime);
        TraverseAmount = Mathf.Abs(Mathf.DeltaAngle(yaw, newYaw)) / (rotateSpeed * Time.deltaTime);
        yaw = newYaw;
        turret.localRotation = Quaternion.Euler(0f, yaw, 0f);

        Vector3 fromGun = transform.InverseTransformDirection(aimPoint - gun.position);
        float flat = new Vector2(fromGun.x, fromGun.z).magnitude;
        float targetElevation = Mathf.Clamp(Mathf.Atan2(fromGun.y, flat) * Mathf.Rad2Deg, -gunDown, gunUp);
        elevation = Mathf.MoveTowards(elevation, targetElevation, elevateSpeed * Time.deltaTime);
        gun.localRotation = Quaternion.Euler(-elevation, 0f, 0f);
    }
}
