using UnityEngine;

public class Enemy_Axe : MonoBehaviour
{
    [SerializeField] private GameObject impactFx;
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Transform axeVisual;

    private Transform target;
    private float speed, aimUntil;
    private Quaternion restRotation;

    private void Awake() => restRotation = axeVisual.localRotation;

    public void AxeSetup(float flySpeed, Transform player, float aimTime)
    {
        target = player;
        speed = flySpeed;
        aimUntil = Time.time + aimTime;
        axeVisual.localRotation = restRotation;
        Aim();
        ObjectPool.instance.ReturnObject(gameObject, 6f);
    }

    private void Aim()
    {
        var direction = target.position + Vector3.up - rb.position;
        if (direction.sqrMagnitude < .001f) return;
        rb.linearVelocity = direction.normalized * speed;
        rb.rotation = Quaternion.LookRotation(direction);
    }

    private void FixedUpdate()
    {
        if (target && Time.time < aimUntil) Aim();
        axeVisual.Rotate(Vector3.right, 1600 * Time.fixedDeltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!gameObject.activeSelf || other.isTrigger || other.GetComponentInParent<Enemy>()) return;
        if (impactFx) ObjectPool.instance.ReturnObject(ObjectPool.instance.GetObject(impactFx, transform), 1f);
        ObjectPool.instance.ReturnObject(gameObject);
    }
}
