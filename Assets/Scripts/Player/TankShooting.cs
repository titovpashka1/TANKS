using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

// Вешать на корневой объект танка. Игрок стреляет ЛКМ, враг - через TryFire().
// Разброс растёт от движения, поворота и выстрела, а потом сводится, как в WoT.
[RequireComponent(typeof(TankTurret))]
public class TankShooting : MonoBehaviour
{
    [Header("Стрельба")]
    [SerializeField] private bool playerControlled = true;
    [SerializeField] private Shell shellPrefab;     // префаб снаряда
    [SerializeField] private Transform firePoint;   // точка на конце дула, синяя стрелка (Z) смотрит вперёд
    [SerializeField] private float reloadTime = 3.5f;
    [SerializeField] private float damage = 250f;       // разброс урона и пробития 25 %
    [SerializeField] private float penetration = 120f;  // мм

    [Header("Разброс, градусы")]
    [SerializeField] private float minSpread = 0.35f;
    [SerializeField] private float moveSpread = 1.8f;   // добавка на полном ходу
    [SerializeField] private float turnSpread = 1.2f;   // добавка при повороте корпуса
    [SerializeField] private float turretSpread = 1.2f; // добавка при повороте башни
    [SerializeField] private float shotSpread = 2f;     // добавка после выстрела
    [SerializeField] private float aimTime = 2f;        // время полного сведения, секунд

    [Header("Эффекты выстрела (можно оставить пустыми)")]
    [SerializeField] private GameObject shootEffectPrefab; // вспышка, дым
    [SerializeField] private float shootEffectLifetime = 2f;
    [SerializeField] private AudioClip shootSound;

    private const float FullSpeed = 10f; // скорость, при которой добавка от движения максимальна
    private const float FullTurn = 1f;   // то же для поворота, радиан в секунду

    private TankTurret turret;
    private Rigidbody rb;
    private float nextShotTime;

    public event Action Fired;

    // Меняет TankDamage, когда повреждены орудие или боеукладка
    public float SpreadFactor { get; set; } = 1f;
    public float ReloadFactor { get; set; } = 1f;
    public bool GunBroken { get; set; }

    public float Damage => damage;
    public float Penetration => penetration;
    public float Spread { get; private set; }
    public float ReloadLeft => Mathf.Max(0f, nextShotTime - Time.time);
    public float ReloadTime => reloadTime;

    private void Awake()
    {
        turret = GetComponent<TankTurret>();
        rb = GetComponent<Rigidbody>();
        Spread = minSpread + shotSpread;
    }

    private void Update()
    {
        UpdateSpread();

        // Пока курсор не захвачен игрой, клик не стреляет
        if (playerControlled && Cursor.lockState == CursorLockMode.Locked &&
            Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            TryFire();
    }

    private void UpdateSpread()
    {
        float target = minSpread + turretSpread * turret.TraverseAmount;
        if (rb != null)
        {
            Vector3 velocity = rb.linearVelocity;
            velocity.y = 0f;
            target += moveSpread * Mathf.Clamp01(velocity.magnitude / FullSpeed);
            target += turnSpread * Mathf.Clamp01(Mathf.Abs(rb.angularVelocity.y) / FullTurn);
        }

        target *= SpreadFactor;

        if (Spread < target)
            Spread = Mathf.MoveTowards(Spread, target, 8f * Time.deltaTime);
        else
            Spread = Mathf.Lerp(target, Spread, Mathf.Exp(-3f * Time.deltaTime / aimTime));
    }

    // Куда сейчас на самом деле смотрит ствол
    public Vector3 GetGunPoint(float maxDistance)
    {
        Transform gun = turret.Gun;
        return TankRaycast.Cast(gun.position, gun.forward, maxDistance, transform, out RaycastHit hit)
            ? hit.point
            : gun.position + gun.forward * maxDistance;
    }

    public bool TryFire()
    {
        if (GunBroken || Time.time < nextShotTime) return false;
        if (shellPrefab == null || firePoint == null)
        {
            Debug.LogWarning("TankShooting: не назначен Shell Prefab или Fire Point", this);
            return false;
        }

        nextShotTime = Time.time + reloadTime * ReloadFactor;

        Vector2 offset = Random.insideUnitCircle * Spread;
        Quaternion rotation = firePoint.rotation * Quaternion.Euler(offset.y, offset.x, 0f);
        Shell shell = Instantiate(shellPrefab, firePoint.position, rotation);
        shell.Launch(gameObject, turret.Gun.position,
            damage * Random.Range(0.75f, 1.25f), penetration * Random.Range(0.75f, 1.25f));

        Spread += shotSpread;
        Fired?.Invoke();

        if (shootEffectPrefab != null)
        {
            // Эффект становится ребёнком дула, чтобы двигаться вместе с ним
            GameObject effect = Instantiate(shootEffectPrefab, firePoint.position, firePoint.rotation, firePoint);
            Destroy(effect, shootEffectLifetime);
        }
        if (shootSound != null)
            AudioSource.PlayClipAtPoint(shootSound, firePoint.position);

        return true;
    }
}
