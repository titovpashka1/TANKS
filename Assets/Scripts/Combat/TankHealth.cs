using System;
using System.Collections.Generic;
using UnityEngine;

public enum HitResult { Penetrated, Blocked, Ricochet }

// Вешать на корневой объект любого танка. Прочность и броня как в WoT.
public class TankHealth : MonoBehaviour
{
    [SerializeField] private bool isPlayer;
    [SerializeField] private float maxHealth = 1000f;

    [Header("Броня, мм")]
    [SerializeField] private float armorFront = 100f;
    [SerializeField] private float armorSide = 50f;
    [SerializeField] private float armorRear = 30f;
    [SerializeField] private float ricochetAngle = 70f; // под таким углом снаряд отскакивает

    [Header("Эффекты уничтожения (можно оставить пустыми)")]
    [SerializeField] private GameObject destroyEffectPrefab;
    [SerializeField] private float destroyEffectLifetime = 5f;
    [SerializeField] private AudioClip destroySound;

    // Все танки на поле, живые и подбитые
    public static readonly List<TankHealth> All = new List<TankHealth>();

    // Кто стрелял, в кого попал, результат, урон
    public static event Action<GameObject, TankHealth, HitResult, float> ShellHit;

    public bool IsPlayer => isPlayer;
    public bool IsDead { get; private set; }
    public float Health { get; private set; }
    public float MaxHealth => maxHealth;

    private void Awake() => Health = maxHealth;
    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    public void TakeShell(GameObject attacker, float damage, float penetration, Vector3 direction, RaycastHit hit)
    {
        if (IsDead) return;

        float angle = Vector3.Angle(-direction, hit.normal);
        HitResult result;
        float dealt = 0f;

        if (angle > ricochetAngle)
        {
            result = HitResult.Ricochet;
        }
        else
        {
            // Чем острее угол, тем толще броня на пути снаряда
            float effectiveArmor = GetArmor(hit) / Mathf.Cos(angle * Mathf.Deg2Rad);
            result = penetration >= effectiveArmor ? HitResult.Penetrated : HitResult.Blocked;
        }

        if (result == HitResult.Penetrated)
        {
            dealt = Mathf.Min(damage, Health);
            Health -= dealt;
        }

        ShellHit?.Invoke(attacker, this, result, dealt);
        if (Health <= 0f) Die();
    }

    private float GetArmor(RaycastHit hit)
    {
        // Считаем сторону у той детали, в которую попали: у башни свой лоб, у корпуса свой
        Vector3 normal = hit.collider.transform.InverseTransformDirection(hit.normal);
        if (normal.z > 0.7f) return armorFront;
        if (normal.z < -0.7f) return armorRear;
        return armorSide;
    }

    private void Die()
    {
        IsDead = true;

        foreach (MonoBehaviour script in GetComponents<MonoBehaviour>())
            if (script != this) script.enabled = false;

        if (TryGetComponent(out Rigidbody rb) && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // Обгоревший корпус остаётся на поле как укрытие
        foreach (MeshRenderer part in GetComponentsInChildren<MeshRenderer>())
            part.material.color = new Color(0.08f, 0.08f, 0.08f);

        if (destroyEffectPrefab != null)
            Destroy(Instantiate(destroyEffectPrefab, transform.position, Quaternion.identity), destroyEffectLifetime);
        if (destroySound != null)
            AudioSource.PlayClipAtPoint(destroySound, transform.position);
    }
}
