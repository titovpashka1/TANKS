using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public enum TankModule { Engine, Ammo, Gun, TurretRing, LeftTrack, RightTrack }
public enum ModuleState { Ok, Damaged, Destroyed }

// Вешать на корневой объект танка. Динамические повреждения: модули, пожар, пробоины, отлетающие детали.
// Игрок: 4 - ремкомплект, 5 - огнетушитель.
[RequireComponent(typeof(TankHealth))]
public class TankDamage : MonoBehaviour
{
    [Header("Модули")]
    [SerializeField] private float repairTime = 8f;       // через столько секунд экипаж чинит сломанное
    [SerializeField] private float kitCooldown = 40f;
    [SerializeField] private float fireDuration = 8f;
    [SerializeField] private float fireDamagePercent = 2f; // % прочности в секунду

    [Header("Следы попаданий")]
    [SerializeField] private Material holeMaterial;
    [SerializeField] private Material scratchMaterial;
    [SerializeField] private float markSize = 0.35f;

    [Header("Детали, которые отлетают")]
    [SerializeField] private Transform[] breakableParts;
    [SerializeField] private Renderer leftTrack;
    [SerializeField] private Renderer rightTrack;

    [Header("Эффекты (можно оставить пустыми)")]
    [SerializeField] private GameObject fireEffectPrefab;  // горит, пока идёт пожар
    [SerializeField] private GameObject smokeEffectPrefab; // дымит, когда прочности меньше 30 %
    [SerializeField] private GameObject wreckEffectPrefab; // дым подбитого танка
    [SerializeField] private Transform engineEffectPoint;  // откуда идёт дым и огонь

    private const int MaxMarks = 20;

    private static readonly int ModuleCount = Enum.GetValues(typeof(TankModule)).Length;

    // Что сломалось или починилось - для сообщений на экране
    public static event Action<TankDamage, TankModule, ModuleState> ModuleChanged;
    public static event Action<TankDamage, bool> FireChanged;

    private readonly ModuleState[] states = new ModuleState[ModuleCount];
    private readonly float[] repairAt = new float[ModuleCount];
    private readonly Queue<GameObject> marks = new Queue<GameObject>();
    private readonly List<Renderer> paintedParts = new List<Renderer>();
    private readonly List<Color> paintColors = new List<Color>();

    private TankHealth health;
    private TankMovement movement;
    private TankTurret turret;
    private TankShooting shooting;
    private float fireUntil;
    private float shownHealth = 1f;
    private float nextRepairKit;
    private float nextExtinguisher;
    private GameObject fireEffect;
    private GameObject smokeEffect;

    public bool Burning { get; private set; }
    public float RepairKitLeft => Mathf.Max(0f, nextRepairKit - Time.time);
    public float ExtinguisherLeft => Mathf.Max(0f, nextExtinguisher - Time.time);
    public ModuleState GetState(TankModule module) => states[(int)module];

    private void Awake()
    {
        health = GetComponent<TankHealth>();
        movement = GetComponent<TankMovement>();
        turret = GetComponent<TankTurret>();
        shooting = GetComponent<TankShooting>();

        foreach (MeshRenderer part in GetComponentsInChildren<MeshRenderer>())
        {
            paintedParts.Add(part);
            paintColors.Add(part.sharedMaterial != null ? part.sharedMaterial.color : Color.white);
        }
    }

    private void Update()
    {
        for (int i = 0; i < ModuleCount; i++)
            if (states[i] == ModuleState.Destroyed && Time.time >= repairAt[i])
                SetState((TankModule)i, ModuleState.Damaged);

        if (Burning)
        {
            health.TakeFire(health.MaxHealth * fireDamagePercent * 0.01f * Time.deltaTime);
            if (health.IsDead) return;
            if (Time.time >= fireUntil) SetFire(false);
        }

        UpdateSoot();
        if (health.IsPlayer) ReadKits();
    }

    private void ReadKits()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || Time.timeScale == 0f) return;

        if (keyboard.digit4Key.wasPressedThisFrame && RepairKitLeft <= 0f && HasBrokenModules())
        {
            nextRepairKit = Time.time + kitCooldown;
            for (int i = 0; i < ModuleCount; i++) SetState((TankModule)i, ModuleState.Ok);
        }
        if (keyboard.digit5Key.wasPressedThisFrame && ExtinguisherLeft <= 0f && Burning)
        {
            nextExtinguisher = Time.time + kitCooldown;
            SetFire(false);
        }
    }

    private bool HasBrokenModules() => Array.Exists(states, state => state != ModuleState.Ok);

    // ---------- Попадания ----------

    public void OnShellHit(HitResult result, ArmorSide side, RaycastHit hit, Vector3 direction)
    {
        TankPartKind part = GetPart(hit, side);
        AddMark(result, part, hit, direction);
        if (health.Health <= 0f) return;

        if (result != HitResult.Ricochet) ThrowNearestPart(hit.point, hit.normal);

        // Гусеница страдает, даже если броня не пробита
        bool trackHit = part == TankPartKind.LeftTrack || part == TankPartKind.RightTrack;
        if (trackHit && result != HitResult.Ricochet)
            Damage(part == TankPartKind.LeftTrack ? TankModule.LeftTrack : TankModule.RightTrack, 0.6f);

        if (result != HitResult.Penetrated) return;

        if (part == TankPartKind.Turret)
        {
            if (Random.value < 0.35f) Damage(TankModule.Gun, 0.3f);
            if (Random.value < 0.35f) Damage(TankModule.TurretRing, 0.3f);
            if (side == ArmorSide.Rear && Random.value < 0.35f) Damage(TankModule.Ammo, 0.2f);
        }
        else if (side == ArmorSide.Rear)
        {
            if (Random.value < 0.6f) Damage(TankModule.Engine, 0.4f);
            if (Random.value < 0.35f) SetFire(true);
        }
        else if (side == ArmorSide.Side)
        {
            if (Random.value < 0.25f) Damage(TankModule.Engine, 0.3f);
            if (Random.value < 0.25f) Damage(TankModule.Ammo, 0.2f);
            if (Random.value < 0.12f) SetFire(true);
        }
    }

    private TankPartKind GetPart(RaycastHit hit, ArmorSide side)
    {
        if (hit.collider.TryGetComponent(out TankPart part)) return part.Kind;
        if (turret != null && turret.Turret != null && hit.collider.transform.IsChildOf(turret.Turret)) return TankPartKind.Turret;

        // У простых танков из кубов отдельных гусениц нет: ими считается низ борта
        Vector3 local = transform.InverseTransformPoint(hit.point);
        if (side == ArmorSide.Side && local.y < 0.4f)
            return local.x < 0f ? TankPartKind.LeftTrack : TankPartKind.RightTrack;
        return TankPartKind.Hull;
    }

    private void Damage(TankModule module, float destroyChance)
    {
        ModuleState current = GetState(module);
        if (current == ModuleState.Destroyed) return;

        bool destroyed = current == ModuleState.Damaged || Random.value < destroyChance;
        SetState(module, destroyed ? ModuleState.Destroyed : ModuleState.Damaged);
        if (destroyed && module == TankModule.Engine && Random.value < 0.4f) SetFire(true);
    }

    private void SetState(TankModule module, ModuleState state)
    {
        int index = (int)module;
        if (states[index] == state) return;

        ModuleState before = states[index];
        states[index] = state;
        if (state == ModuleState.Destroyed) repairAt[index] = Time.time + repairTime;

        if (module == TankModule.LeftTrack) ShowTrack(leftTrack, before, state);
        if (module == TankModule.RightTrack) ShowTrack(rightTrack, before, state);

        ApplyEffects();
        ModuleChanged?.Invoke(this, module, state);
        if (module == TankModule.Ammo && state == ModuleState.Destroyed) health.ExplodeAmmo();
    }

    private void ApplyEffects()
    {
        bool tracksBroken = GetState(TankModule.LeftTrack) == ModuleState.Destroyed ||
                            GetState(TankModule.RightTrack) == ModuleState.Destroyed;
        float engine = Pick(TankModule.Engine, 1f, 0.55f, 0f);

        if (movement != null) movement.PowerFactor = tracksBroken ? 0f : engine;
        if (turret != null) turret.SpeedFactor = Pick(TankModule.TurretRing, 1f, 0.5f, 0f);
        if (shooting != null)
        {
            shooting.SpreadFactor = Pick(TankModule.Gun, 1f, 1.8f, 1.8f);
            shooting.GunBroken = GetState(TankModule.Gun) == ModuleState.Destroyed;
            shooting.ReloadFactor = Pick(TankModule.Ammo, 1f, 1.6f, 1.6f);
        }
    }

    private float Pick(TankModule module, float ok, float damaged, float destroyed)
    {
        switch (GetState(module))
        {
            case ModuleState.Ok: return ok;
            case ModuleState.Damaged: return damaged;
            default: return destroyed;
        }
    }

    private void SetFire(bool on)
    {
        if (on) fireUntil = Time.time + fireDuration;
        if (Burning == on) return;
        Burning = on;

        if (on) fireEffect = SpawnOnEngine(fireEffectPrefab);
        else if (fireEffect != null) Destroy(fireEffect);
        FireChanged?.Invoke(this, on);
    }

    // ---------- Внешний вид ----------

    private void AddMark(HitResult result, TankPartKind part, RaycastHit hit, Vector3 direction)
    {
        Material material = result == HitResult.Penetrated ? holeMaterial : scratchMaterial;
        if (material == null) return;

        GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Quad);
        mark.name = "Hit Mark";
        Collider markCollider = mark.GetComponent<Collider>();
        markCollider.enabled = false;
        Destroy(markCollider);

        MeshRenderer markRenderer = mark.GetComponent<MeshRenderer>();
        markRenderer.sharedMaterial = material;
        markRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Царапина вытянута по полёту снаряда, пробоина круглая и повёрнута случайно
        Vector3 along = Vector3.ProjectOnPlane(direction, hit.normal);
        bool stretched = result != HitResult.Penetrated && along.sqrMagnitude > 0.01f;
        Quaternion rotation = Quaternion.LookRotation(-hit.normal, stretched ? along : Vector3.up);
        if (!stretched) rotation *= Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        mark.transform.SetPositionAndRotation(hit.point + hit.normal * 0.015f, rotation);
        mark.transform.localScale = new Vector3(markSize, stretched ? markSize * 2f : markSize, 1f);
        bool onTurret = part == TankPartKind.Turret && turret != null && turret.Turret != null;
        mark.transform.SetParent(onTurret ? turret.Turret : transform, true);

        marks.Enqueue(mark);
        if (marks.Count > MaxMarks)
        {
            GameObject oldest = marks.Dequeue();
            if (oldest != null) Destroy(oldest);
        }
    }

    private void ThrowNearestPart(Vector3 point, Vector3 normal)
    {
        if (breakableParts == null) return;

        int nearest = -1;
        float best = 1.2f;
        for (int i = 0; i < breakableParts.Length; i++)
        {
            if (breakableParts[i] == null) continue;
            float distance = Vector3.Distance(breakableParts[i].position, point);
            if (distance >= best) continue;
            best = distance;
            nearest = i;
        }
        if (nearest < 0) return;

        Debris.Throw(breakableParts[nearest], normal * 4f + Vector3.up * 3f, 12f, transform);
        breakableParts[nearest] = null;
    }

    private void ShowTrack(Renderer track, ModuleState before, ModuleState now)
    {
        if (track == null) return;
        if (now != ModuleState.Destroyed)
        {
            track.enabled = true;
            return;
        }
        if (before == ModuleState.Destroyed) return;

        // Слетевшая гусеница остаётся лежать на земле
        Bounds bounds = track.localBounds;
        GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Quad);
        strip.name = "Broken Track";
        Collider stripCollider = strip.GetComponent<Collider>();
        stripCollider.enabled = false;
        Destroy(stripCollider);
        strip.GetComponent<MeshRenderer>().sharedMaterial = track.sharedMaterial;

        Vector3 position = track.transform.TransformPoint(bounds.center) - transform.forward * 0.8f;
        position.y = transform.position.y + 0.03f;
        strip.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, transform.eulerAngles.y + 6f, 0f));
        strip.transform.localScale = new Vector3(bounds.size.x, bounds.size.z * 1.3f, 1f);
        Destroy(strip, 30f);
        track.enabled = false;
    }

    private void UpdateSoot()
    {
        float value = health.Health / health.MaxHealth;

        if (smokeEffect == null && value < 0.3f) smokeEffect = SpawnOnEngine(smokeEffectPrefab);

        if (shownHealth - value < 0.02f) return;
        shownHealth = value;

        // Чем меньше прочности, тем закопчённее танк
        float soot = Mathf.Lerp(0.4f, 1f, value);
        for (int i = 0; i < paintedParts.Count; i++)
        {
            if (paintedParts[i] == null) continue;
            Color color = paintColors[i] * soot;
            color.a = paintColors[i].a;
            paintedParts[i].material.color = color;
        }
    }

    private GameObject SpawnOnEngine(GameObject prefab)
    {
        if (prefab == null) return null;
        Transform point = engineEffectPoint != null ? engineEffectPoint : transform;
        return Instantiate(prefab, point.position, point.rotation, point);
    }

    public void OnTankDestroyed(bool ammoExploded)
    {
        if (fireEffect != null) Destroy(fireEffect);
        if (smokeEffect != null) Destroy(smokeEffect);
        Burning = false;
        SpawnOnEngine(wreckEffectPrefab);

        // Взрыв боеукладки срывает башню всегда, обычная гибель - через раз
        if (turret == null || turret.Turret == null || (!ammoExploded && Random.value < 0.5f)) return;
        Vector3 velocity = Vector3.up * (ammoExploded ? 11f : 6f) + Random.insideUnitSphere * 2f;
        Debris.Throw(turret.Turret, velocity, 60f, transform);
    }
}
