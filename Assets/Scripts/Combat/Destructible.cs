using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Вешать на объект с коллайдером: забор, ящик, дерево. Ломается от снаряда или если наехать танком.
public class Destructible : MonoBehaviour
{
    [SerializeField] private bool fallsLikeTree;

    [Header("Эффекты (можно оставить пустыми)")]
    [SerializeField] private GameObject breakEffectPrefab;
    [SerializeField] private float breakEffectLifetime = 3f;
    [SerializeField] private AudioClip breakSound;

    private bool broken;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.rigidbody == null || !collision.rigidbody.TryGetComponent(out TankMovement _)) return;
        Vector3 push = transform.position - collision.rigidbody.position;
        push.y = 0f;
        Break(push.normalized);
    }

    public void Break(Vector3 direction)
    {
        if (broken) return;
        broken = true;

        foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;

        if (breakEffectPrefab != null)
            Destroy(Instantiate(breakEffectPrefab, transform.position, Quaternion.identity), breakEffectLifetime);
        if (breakSound != null)
            AudioSource.PlayClipAtPoint(breakSound, transform.position);

        if (fallsLikeTree) StartCoroutine(Fall(direction));
        else FallApart(direction);
    }

    private IEnumerator Fall(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) direction = Vector3.forward;
        Vector3 axis = Vector3.Cross(Vector3.up, direction.normalized);
        Quaternion start = transform.rotation;

        float angle = 0f;
        float speed = 10f;
        while (angle < 84f)
        {
            speed += 130f * Time.deltaTime; // падает всё быстрее
            angle = Mathf.Min(84f, angle + speed * Time.deltaTime);
            transform.rotation = Quaternion.AngleAxis(angle, axis) * start;
            yield return null;
        }
        Destroy(gameObject, 20f);
    }

    private void FallApart(Vector3 direction)
    {
        List<Transform> pieces = new List<Transform>();
        foreach (Transform child in transform) pieces.Add(child);
        foreach (Transform piece in pieces)
            Debris.Throw(piece, direction * Random.Range(2f, 5f) + Vector3.up * Random.Range(1f, 4f), Random.Range(5f, 8f));
        Destroy(gameObject);
    }
}
