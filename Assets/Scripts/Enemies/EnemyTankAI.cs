using UnityEngine;

// Вешать на корневой объект врага. Ездит между точками, а увидев игрока, останавливается и стреляет.
[RequireComponent(typeof(TankMovement), typeof(TankTurret), typeof(TankShooting))]
public class EnemyTankAI : MonoBehaviour
{
    [SerializeField] private Vector3[] patrolPoints;     // точки маршрута в координатах сцены
    [SerializeField] private float viewDistance = 50f;
    [SerializeField] private float shootAngle = 1.5f;    // стреляет, когда ствол доведён до цели
    [SerializeField] private float reactionTime = 1.2f;  // сколько секунд целится, прежде чем выстрелить

    private TankMovement movement;
    private TankTurret turret;
    private TankShooting shooting;
    private TankHealth player;
    private int pointIndex;
    private float seenTime;

    private void Awake()
    {
        movement = GetComponent<TankMovement>();
        turret = GetComponent<TankTurret>();
        shooting = GetComponent<TankShooting>();
    }

    private void Update()
    {
        if (player == null) player = TankHealth.All.Find(tank => tank.IsPlayer);

        if (player != null && !player.IsDead && TrySee(out Vector3 visiblePoint))
        {
            seenTime += Time.deltaTime;
            movement.SetInput(0f, 0f);
            turret.AimAt(visiblePoint);
            if (seenTime >= reactionTime && turret.AimError < shootAngle) shooting.TryFire();
            return;
        }

        seenTime = 0f;
        turret.AimAt(turret.Gun.position + transform.forward * 50f);
        Patrol();
    }

    private bool TrySee(out Vector3 point)
    {
        // Сначала пробуем корпус, а если он за укрытием - башню
        point = player.transform.position + Vector3.up * 0.4f;
        if (IsVisible(point)) return true;
        point = player.transform.position + Vector3.up * 1.05f;
        return IsVisible(point);
    }

    private bool IsVisible(Vector3 point)
    {
        Vector3 origin = turret.Gun.position;
        return TankRaycast.Cast(origin, (point - origin).normalized, viewDistance, transform, out RaycastHit hit)
               && hit.transform.IsChildOf(player.transform);
    }

    private void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            movement.SetInput(0f, 0f);
            return;
        }

        Vector3 toPoint = patrolPoints[pointIndex] - transform.position;
        toPoint.y = 0f;
        if (toPoint.magnitude < 2f)
        {
            pointIndex = (pointIndex + 1) % patrolPoints.Length;
            return;
        }

        float angle = Vector3.SignedAngle(transform.forward, toPoint, Vector3.up);
        movement.SetInput(Mathf.Abs(angle) < 15f ? 1f : 0f, angle / 20f);
    }
}
