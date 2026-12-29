using UnityEngine;

// Вешать на корневой объект танка. Крутит катки, двигает гусеницы и откатывает ствол при выстреле.
[RequireComponent(typeof(Rigidbody))]
public class TankVisuals : MonoBehaviour
{
    [SerializeField] private Transform[] leftWheels;
    [SerializeField] private Transform[] rightWheels;
    [SerializeField] private Renderer leftTrack;
    [SerializeField] private Renderer rightTrack;
    [SerializeField] private float wheelRadius = 0.33f;
    [SerializeField] private float halfWidth = 1f;    // от центра танка до гусеницы
    [SerializeField] private Transform barrel;
    [SerializeField] private float recoil = 0.35f;    // откат ствола, метров

    private Rigidbody rb;
    private TankShooting shooting;
    private Vector3 barrelRest;
    private float recoilNow;
    private float leftOffset;
    private float rightOffset;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        shooting = GetComponent<TankShooting>();
        if (barrel != null) barrelRest = barrel.localPosition;
    }

    private void OnEnable()
    {
        if (shooting != null) shooting.Fired += OnFired;
    }

    private void OnDisable()
    {
        if (shooting != null) shooting.Fired -= OnFired;
    }

    private void OnFired() => recoilNow = recoil;

    private void LateUpdate()
    {
        float speed = Vector3.Dot(rb.linearVelocity, transform.forward);
        float turn = rb.angularVelocity.y * halfWidth; // при повороте вправо левая гусеница быстрее
        Roll(leftWheels, leftTrack, speed + turn, ref leftOffset);
        Roll(rightWheels, rightTrack, speed - turn, ref rightOffset);

        if (barrel == null) return;
        recoilNow = Mathf.MoveTowards(recoilNow, 0f, recoil * 2.5f * Time.deltaTime);
        barrel.localPosition = barrelRest + Vector3.back * recoilNow;
    }

    private void Roll(Transform[] wheels, Renderer track, float speed, ref float offset)
    {
        if (Mathf.Abs(speed) < 0.02f) return;

        float angle = speed / wheelRadius * Mathf.Rad2Deg * Time.deltaTime;
        foreach (Transform wheel in wheels) wheel.Rotate(angle, 0f, 0f, Space.Self);

        offset = Mathf.Repeat(offset - speed * Time.deltaTime, 1f);
        if (track != null) track.material.mainTextureOffset = new Vector2(0f, offset);
    }
}
