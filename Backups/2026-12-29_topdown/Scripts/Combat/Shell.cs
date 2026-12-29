using UnityEngine;

// Вешать на префаб снаряда. Нужен коллайдер с выключенной галочкой Is Trigger.
[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class Shell : MonoBehaviour
{
    [SerializeField] private float speed = 25f;
    [SerializeField] private float lifetime = 4f; // через сколько секунд исчезнет, если никуда не попал

    [Header("Эффекты попадания (можно оставить пустыми)")]
    [SerializeField] private GameObject hitEffectPrefab; // взрыв, искры
    [SerializeField] private float hitEffectLifetime = 2f;
    [SerializeField] private AudioClip hitSound;

    private bool hasHit;

    // Вызывается сразу после создания. owner - тот, кто выстрелил
    public void Launch(GameObject owner)
    {
        // Снаряд не должен врезаться в свой же танк
        Collider shellCollider = GetComponent<Collider>();
        foreach (Collider ownerCollider in owner.GetComponentsInChildren<Collider>())
            Physics.IgnoreCollision(shellCollider, ownerCollider);

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // не пролетает сквозь тонкие стены
        rb.linearVelocity = transform.forward * speed;

        Destroy(gameObject, lifetime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit) return;
        hasHit = true;

        ContactPoint contact = collision.GetContact(0);

        if (hitEffectPrefab != null)
        {
            // Эффект направлен от поверхности, в которую попали
            GameObject effect = Instantiate(hitEffectPrefab, contact.point, Quaternion.LookRotation(contact.normal));
            Destroy(effect, hitEffectLifetime);
        }

        if (hitSound != null)
            AudioSource.PlayClipAtPoint(hitSound, contact.point);

        Destroy(gameObject);
    }
}
