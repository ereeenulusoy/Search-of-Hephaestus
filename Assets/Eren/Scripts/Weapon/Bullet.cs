using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Bullet : MonoBehaviour
{
    [SerializeField] private GameObject bulletImpactVfx;
    protected Rigidbody body;
    protected Collider hitbox;
    protected MeshRenderer shell;
    private TrailRenderer trail;
    private ParticleSystem[] particles;
    private float impactForce, rangeSquared, expires;
    private Vector3 origin;
    private int damage;
    private bool flying;

    protected virtual void Awake()
    {
        body = GetComponent<Rigidbody>();
        hitbox = GetComponent<Collider>();
        shell = GetComponent<MeshRenderer>();
        trail = GetComponent<TrailRenderer>();
        particles = GetComponentsInChildren<ParticleSystem>();
    }

    public void BulletSetup(float flyDistance = 100, float impactForce = 100, int damage = 1)
    {
        this.impactForce = impactForce;
        this.damage = damage;
        origin = transform.position;
        rangeSquared = flyDistance * flyDistance;
        expires = Time.time + 12;
        flying = true;
        if (hitbox) hitbox.enabled = true;
        if (shell) shell.enabled = true;
        if (trail) { trail.Clear(); trail.emitting = true; }
        foreach (var ps in particles) ps.Play(false);
    }

    protected virtual void Update()
    {
        if (flying && ((transform.position - origin).sqrMagnitude >= rangeSquared || Time.time >= expires))
            Finish(false);
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        if (!flying) return;
        var other = collision.collider;
        if (other.TryGetComponent(out Enemy_Shield shield)) shield.ReduceDurability();
        else if (other.GetComponentInParent<Enemy>() is Enemy enemy)
        {
            Vector3 impulse = collision.relativeVelocity.normalized * impactForce;
            enemy.GetHit(damage);
            if (enemy.IsDead && collision.contactCount > 0)
                enemy.DeathImpact(impulse, collision.GetContact(0).point, other.attachedRigidbody);
        }
        Finish(true);
    }

    protected void Finish(bool impact)
    {
        if (!flying) return;
        flying = false;
        if (hitbox) hitbox.enabled = false;
        if (shell) shell.enabled = false;
        body.linearVelocity = body.angularVelocity = Vector3.zero;
        if (impact && bulletImpactVfx)
        {
            var fx = ObjectPool.instance.GetObject(bulletImpactVfx, transform);
            ObjectPool.instance.ReturnObject(fx, 1);
        }
        float linger = 0;
        if (trail) { trail.emitting = false; linger = trail.time; }
        foreach (var ps in particles)
        {
            ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            linger = Mathf.Max(linger, ps.main.startLifetime.constantMax);
        }
        OnFinished(linger);
    }

    protected virtual void OnFinished(float linger) => ObjectPool.instance.ReturnObject(gameObject, linger);
}
