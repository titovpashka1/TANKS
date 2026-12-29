using System;
using System.Collections.Generic;
using UnityEngine;

public enum HitResult { Penetrated, Blocked, Ricochet }
public enum ArmorSide { Front, Side, Rear, Top }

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

    private TankDamage modules;

    public bool IsPlayer => isPlayer;
    public bool IsDead { get; private set; }
    public float Health { get; private set; }
    public float MaxHealth => maxHealth;
    public float ArmorFront => armorFront;
    public float ArmorSideValue => armorSide;
    public float ArmorRear => armorRear;

    private void Awake()
    {
        Health = maxHealth;
        modules = GetComponent<TankDamage>();
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    public void TakeShell(GameObject attacker, float damage, float penetration, Vector3 direction, RaycastHit hit)
    {
        if (IsDead) return;

        float angle = Vector3.Angle(-direction, hit.normal);
        ArmorSide side = GetSide(hit);
        HitResult result;
        float dealt = 0f;

        if (angle > ricochetAngle)
        {
            result = HitResult.Ricochet;
        }
        else
        {
            // Чем острее угол, тем толще броня на пути снаряда
            float effectiveArmor = GetArmor(side) / Mathf.Cos(angle * Mathf.Deg2Rad);
            result = penetration >= effectiveArmor ? HitResult.Penetrated : HitResult.Blocked;
        }

        if (result == HitResult.Penetrated)
        {
            dealt = Mathf.Min(damage, Health);
            Health -= dealt;
        }

        ShellHit?.Invoke(attacker, this, result, dealt);
        if (modules != null) modules.OnShellHit(result, side, hit, direction);
        if (Health <= 0f) Die(false);
    }

    public void TakeFire(float damage)
    {
        if (IsDead) return;
        Health = Mathf.Max(0f, Health - damage);
        if (Health <= 0f) Die(false);
    }

    public void ExplodeAmmo()
    {
        if (IsDead) return;
        Health = 0f;
        Die(true);
    }

    private static ArmorSide GetSide(RaycastHit hit)
    {
        // Сторона считается у той детали, в которую попали: у башни свой лоб, у корпуса свой
        Vector3 normal = hit.collider.transform.InverseTransformDirection(hit.normal);
        if (Mathf.Abs(normal.y) > 0.85f) return ArmorSide.Top;
        if (Mathf.Abs(normal.x) > Mathf.Abs(normal.z)) return ArmorSide.Side;
        return normal.z > 0f ? ArmorSide.Front : ArmorSide.Rear;
    }

    private float GetArmor(ArmorSide side)
    {
        switch (side)
        {
            case ArmorSide.Front: return armorFront;
            case ArmorSide.Side: return armorSide;
            default: return armorRear;
        }
    }

    private void Die(bool ammoExploded)
    {
        if (IsDead) return;
        IsDead = true;

        // Обгоревший корпус остаётся на поле как укрытие
        foreach (MeshRenderer part in GetComponentsInChildren<MeshRenderer>())
            part.material.color = new Color(0.08f, 0.08f, 0.08f);

        if (modules != null) modules.OnTankDestroyed(ammoExploded);

        foreach (MonoBehaviour script in GetComponents<MonoBehaviour>())
            if (script != this) script.enabled = false;

        if (TryGetComponent(out Rigidbody rb) && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (destroyEffectPrefab != null)
            Destroy(Instantiate(destroyEffectPrefab, transform.position, Quaternion.identity), destroyEffectLifetime);
        if (destroySound != null)
            AudioSource.PlayClipAtPoint(destroySound, transform.position);
    }
}
