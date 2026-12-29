using UnityEngine;

// Превращает деталь в обломок: отцепляет, бросает и потом убирает.
public static class Debris
{
    private const int IgnoreRaycastLayer = 2; // обломки не мешают прицелу и снарядам

    public static void Throw(Transform part, Vector3 velocity, float lifetime, Transform ignoreRoot = null)
    {
        part.SetParent(null, true);
        foreach (Transform child in part.GetComponentsInChildren<Transform>())
            child.gameObject.layer = IgnoreRaycastLayer;

        Collider[] colliders = part.GetComponentsInChildren<Collider>();
        if (colliders.Length == 0)
            colliders = new Collider[] { part.gameObject.AddComponent<BoxCollider>() };

        if (ignoreRoot != null)
            foreach (Collider other in ignoreRoot.GetComponentsInChildren<Collider>())
                foreach (Collider own in colliders)
                    if (own != other) Physics.IgnoreCollision(own, other);

        if (!part.TryGetComponent(out Rigidbody rb)) rb = part.gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.linearVelocity = velocity;
        rb.angularVelocity = Random.insideUnitSphere * 6f;
        Object.Destroy(part.gameObject, lifetime);
    }
}
