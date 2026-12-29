using UnityEngine;

// Вешать на префаб снаряда. Столкновения считает лучом, поэтому не пролетает сквозь стены и броню.
public class Shell : MonoBehaviour
{
    [SerializeField] private float speed = 90f;
    [SerializeField] private float lifetime = 4f; // через сколько секунд исчезнет, если никуда не попал

    [Header("Эффекты попадания (можно оставить пустыми)")]
    [SerializeField] private GameObject hitEffectPrefab; // взрыв, искры
    [SerializeField] private float hitEffectLifetime = 2f;
    [SerializeField] private AudioClip hitSound;

    private GameObject owner;
    private float damage;
    private float penetration;
    private bool launched;

    private void Awake()
    {
        // Физика снаряду не нужна, даже если она осталась на префабе
        if (TryGetComponent(out Collider shellCollider)) shellCollider.enabled = false;
        if (TryGetComponent(out Rigidbody rb)) rb.isKinematic = true;
    }

    // gunBase - начало ствола. Проверяем и сам ствол, чтобы нельзя было стрелять сквозь стену, упёршись в неё
    public void Launch(GameObject shooter, Vector3 gunBase, float shellDamage, float shellPenetration)
    {
        owner = shooter;
        damage = shellDamage;
        penetration = shellPenetration;
        launched = true;
        Destroy(gameObject, lifetime);

        Vector3 barrel = transform.position - gunBase;
        if (TankRaycast.Cast(gunBase, barrel.normalized, barrel.magnitude, owner.transform, out RaycastHit hit))
            Hit(hit);
    }

    private void Update()
    {
        if (!launched) return;

        float step = speed * Time.deltaTime;
        Transform ignore = owner != null ? owner.transform : null;
        if (TankRaycast.Cast(transform.position, transform.forward, step, ignore, out RaycastHit hit))
            Hit(hit);
        else
            transform.position += transform.forward * step;
    }

    private void Hit(RaycastHit hit)
    {
        launched = false;
        transform.position = hit.point;

        TankHealth tank = hit.collider.GetComponentInParent<TankHealth>();
        if (tank != null) tank.TakeShell(owner, damage, penetration, transform.forward, hit);

        Destructible destructible = hit.collider.GetComponentInParent<Destructible>();
        if (destructible != null) destructible.Break(transform.forward);

        if (hitEffectPrefab != null)
            Destroy(Instantiate(hitEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal)), hitEffectLifetime);
        if (hitSound != null)
            AudioSource.PlayClipAtPoint(hitSound, hit.point);

        Destroy(gameObject);
    }
}
