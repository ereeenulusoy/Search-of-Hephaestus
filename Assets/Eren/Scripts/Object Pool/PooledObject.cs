using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PooledObject : MonoBehaviour
{
    internal ObjectPool Owner { get; private set; }
    internal GameObject Prefab { get; private set; }
    private bool leased;
    private Coroutine pending;
    private Rigidbody body;
    private TrailRenderer[] trails;
    private ParticleSystem[] particles;

    internal void Initialize(ObjectPool owner, GameObject prefab)
    {
        Owner = owner;
        Prefab = prefab;
        body = GetComponent<Rigidbody>();
        trails = GetComponentsInChildren<TrailRenderer>(true);
        particles = GetComponentsInChildren<ParticleSystem>(true);
    }

    internal void Take(Transform target)
    {
        leased = true;
        transform.SetParent(null, false);
        transform.localScale = Prefab.transform.localScale;
        transform.SetPositionAndRotation(target.position, target.rotation);
        gameObject.SetActive(true);
        if (body && !body.isKinematic)
        {
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = target.position;
            body.rotation = target.rotation;
        }
        foreach (var trail in trails)
        {
            trail.Clear();
            trail.emitting = true;
        }
        foreach (var ps in particles)
        {
            ps.Clear(false);
            if (ps.main.playOnAwake && ps.gameObject.activeInHierarchy) ps.Play(false);
        }
    }

    internal void Release(float delay)
    {
        if (!leased) return;
        if (delay > 0)
        {
            pending ??= StartCoroutine(ReturnLater(delay));
            return;
        }
        // A return scheduled by a previous shot must never survive the next Take.
        leased = false;
        if (pending != null) StopCoroutine(pending);
        pending = null;
        Owner.Store(this);
    }

    private IEnumerator ReturnLater(float delay)
    {
        yield return new WaitForSeconds(delay);
        pending = null;
        Release(0);
    }
}
