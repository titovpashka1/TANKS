using UnityEngine;
using UnityEngine.InputSystem;

// Вешать на корневой объект танка (Player).
// Поворачивает башню в сторону курсора мыши.
public class TankTurret : MonoBehaviour
{
    [SerializeField] private Transform turret;         // сюда перетащить объект Turret
    [SerializeField] private float rotateSpeed = 240f; // градусов в секунду

    private Camera cam;

    private void Awake()
    {
        cam = Camera.main; // камера с тегом MainCamera
    }

    private void LateUpdate()
    {
        if (turret == null || cam == null || Mouse.current == null) return;

        // Ищем точку под курсором на высоте башни
        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane plane = new Plane(Vector3.up, turret.position);
        if (!plane.Raycast(ray, out float distance)) return;

        Vector3 direction = ray.GetPoint(distance) - turret.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) return;

        Quaternion target = Quaternion.LookRotation(direction);
        turret.rotation = Quaternion.RotateTowards(turret.rotation, target, rotateSpeed * Time.deltaTime);
    }
}
