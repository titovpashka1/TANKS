using UnityEngine;
using UnityEngine.InputSystem;

// Вешать на корневой объект танка (Player).
// ЛКМ - выстрел, можно зажать.
public class TankShooting : MonoBehaviour
{
    [Header("Стрельба")]
    [SerializeField] private Shell shellPrefab;     // префаб снаряда
    [SerializeField] private Transform firePoint;   // точка на конце дула, синяя стрелка (Z) смотрит вперёд
    [SerializeField] private float reloadTime = 0.6f;

    [Header("Эффекты выстрела (можно оставить пустыми)")]
    [SerializeField] private GameObject shootEffectPrefab; // вспышка, дым
    [SerializeField] private float shootEffectLifetime = 2f;
    [SerializeField] private AudioClip shootSound;

    private float nextShotTime;

    private void Update()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.isPressed) return;
        if (Time.time < nextShotTime) return;

        nextShotTime = Time.time + reloadTime;
        Shoot();
    }

    private void Shoot()
    {
        if (shellPrefab == null || firePoint == null)
        {
            Debug.LogWarning("TankShooting: не назначен Shell Prefab или Fire Point", this);
            return;
        }

        Shell shell = Instantiate(shellPrefab, firePoint.position, firePoint.rotation);
        shell.Launch(gameObject);

        if (shootEffectPrefab != null)
        {
            // Эффект становится ребёнком дула, чтобы двигаться вместе с ним
            GameObject effect = Instantiate(shootEffectPrefab, firePoint.position, firePoint.rotation, firePoint);
            Destroy(effect, shootEffectLifetime);
        }

        if (shootSound != null)
            AudioSource.PlayClipAtPoint(shootSound, firePoint.position);
    }
}
