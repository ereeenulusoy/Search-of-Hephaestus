using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(SphereCollider), typeof(MeshRenderer))]
public sealed class TridentBubble : Bullet
{
    private static readonly int Threshold = Shader.PropertyToID("_Treshold");
    private readonly Transform[] beads = new Transform[10];
    private MaterialPropertyBlock properties;
    private float pressure, popTime;
    private enum Phase { Charging, Flying, Popping }
    private Phase phase;
    private Vector3 baseScale;
    private const float SplashDuration = .36f;

    protected override void Awake()
    {
        base.Awake();
        baseScale = transform.localScale;
        properties = new MaterialPropertyBlock();
        var mesh = GetComponent<MeshFilter>().sharedMesh;
        for (int i = 0; i < beads.Length; i++)
        {
            var bead = new GameObject("Foam", typeof(MeshFilter), typeof(MeshRenderer));
            bead.transform.SetParent(transform, false);
            bead.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = bead.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = shell.sharedMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            beads[i] = bead.transform;
        }
    }

    public void Inflate(Vector3 position, Vector3 direction, float amount)
    {
        phase = Phase.Charging;
        hitbox.enabled = false;
        shell.enabled = true;
        body.isKinematic = true;
        pressure = Mathf.Clamp01(amount);
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
        transform.localScale = baseScale * Mathf.Lerp(.35f, 1.35f, Mathf.Sqrt(pressure));
        properties.SetFloat(Threshold, Mathf.Lerp(1f, .15f, pressure));
        shell.SetPropertyBlock(properties);
        AnimateBeads();
    }

    public void Launch(Vector3 direction, float speed, float range, float force, int damage)
    {
        phase = Phase.Flying;
        body.position = transform.position;
        body.isKinematic = false;
        BulletSetup(range, force, damage);
        body.linearVelocity = direction * speed;
    }

    public void Pop()
    {
        phase = Phase.Popping;
        popTime = Time.time;
        shell.enabled = false;
        hitbox.enabled = false;
        body.isKinematic = true;
        ObjectPool.instance.ReturnObject(gameObject, SplashDuration);
    }

    protected override void OnFinished(float linger) => Pop();

    protected override void Update()
    {
        if (phase == Phase.Flying) base.Update();
        if (phase != Phase.Charging) AnimateBeads();
    }

    private void AnimateBeads()
    {
        float t = Mathf.Clamp01((Time.time - popTime) / SplashDuration);
        for (int i = 0; i < beads.Length; i++)
        {
            float angle = i * 2.4f;
            float u = Mathf.Repeat(Time.time * 1.6f + i * .37f, 1);
            Vector3 radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            float size = .07f + .07f * (i % 3);
            if (phase == Phase.Popping)
            {
                var spray = radial + Vector3.forward * ((i % 4 - 1.5f) * .46f);
                beads[i].localPosition = spray * (.2f + t * .86f) + Vector3.up * (.5f - t) * t;
                size *= 1 - t * t;
            }
            else
            {
                float z = phase == Phase.Flying ? -u * 1.25f : -.45f + u * .5f;
                beads[i].localPosition = radial * (.4f - u * .17f) + Vector3.forward * z;
                size *= Mathf.Sin(u * Mathf.PI);
            }
            beads[i].localScale = Vector3.one * size;
        }
    }
}
