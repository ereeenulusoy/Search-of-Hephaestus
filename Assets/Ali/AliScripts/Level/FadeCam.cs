using System.Collections.Generic;
using UnityEngine;

// Run after the Cinemachine brain has placed the physical camera.
[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(Camera))]
public sealed class FadeCam : MonoBehaviour
{
    [SerializeField] private Renderer _playerRenderer;
    [SerializeField] private LayerMask obstacles = 1 << 7;
    [SerializeField, Min(.1f)] private float radius = 1.65f;
    [SerializeField, Min(.01f)] private float fadeSeconds = .16f;
    [SerializeField] private Shader cutawayShader;
    private Camera view;
    private Transform player;
    private RaycastHit[] hits = new RaycastHit[24];
    private readonly HashSet<Renderer> blocked = new();
    private readonly Dictionary<Renderer, Fade> fades = new();
    private readonly List<Renderer> finished = new();
    private static readonly int Focus = Shader.PropertyToID("_ForgeFocus");
    private static readonly int Reveal = Shader.PropertyToID("_Reveal");

    private sealed class Fade
    {
        public Material[] originals, variants;
        public float amount;

        public Fade(Renderer renderer, Shader shader)
        {
            originals = renderer.sharedMaterials;
            variants = (Material[]) originals.Clone();
            for (int i = 0; i < originals.Length; i++)
            {
                var source = originals[i];
                if (!source || !source.HasProperty("_BaseMap") || source.renderQueue > 2500) continue;
                variants[i] = new Material(source) { shader = shader, hideFlags = HideFlags.DontSave };
                variants[i].shaderKeywords = source.shaderKeywords;
            }
            renderer.sharedMaterials = variants;
        }

        public void Restore(Renderer renderer)
        {
            if (renderer) renderer.sharedMaterials = originals;
            for (int i = 0; i < variants.Length; i++)
                if (variants[i] != originals[i]) Destroy(variants[i]);
        }
    }

    private void Start()
    {
        view = GetComponent<Camera>();
        var hero = _playerRenderer ? _playerRenderer.GetComponentInParent<Player>() : FindAnyObjectByType<Player>();
        if (hero) player = hero.transform;
    }

    private void LateUpdate()
    {
        blocked.Clear();
        if (player && cutawayShader)
        {
            var center = player.position + Vector3.up;
            var ray = view.ScreenPointToRay(view.WorldToScreenPoint(center));
            float distance = Vector3.Dot(center - ray.origin, ray.direction);
            Shader.SetGlobalVector(Focus, new Vector4(center.x, center.y, center.z, radius));
            if (distance > 0) Collect(ray, distance);
        }

        finished.Clear();
        foreach (var pair in fades)
        {
            var renderer = pair.Key;
            var fade = pair.Value;
            fade.amount = Mathf.MoveTowards(fade.amount, blocked.Contains(renderer) ? 1 : 0,
                Time.deltaTime / fadeSeconds);
            if (!renderer || fade.amount <= 0)
            {
                fade.Restore(renderer);
                finished.Add(renderer);
                continue;
            }
            for (int i = 0; i < fade.variants.Length; i++)
                if (fade.variants[i] != fade.originals[i]) fade.variants[i].SetFloat(Reveal, fade.amount);
        }
        foreach (var renderer in finished) fades.Remove(renderer);
    }

    private void Collect(Ray ray, float distance)
    {
        int count;
        while ((count = Physics.SphereCastNonAlloc(ray, .45f, hits, distance, ~0, QueryTriggerInteraction.Ignore)) == hits.Length)
            System.Array.Resize(ref hits, hits.Length * 2);
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i].collider;
            if (hit.transform.IsChildOf(player)) continue;
            var group = hit.GetComponentInParent<ObjectFading>();
            if (group)
            {
                foreach (var renderer in group.Renderers) Add(renderer);
            }
            else if ((obstacles.value & (1 << hit.gameObject.layer)) != 0)
                Add(hit.GetComponentInParent<MeshRenderer>());
        }
    }

    private void Add(Renderer renderer)
    {
        if (!renderer || !renderer.enabled || !blocked.Add(renderer) || fades.ContainsKey(renderer)) return;
        fades.Add(renderer, new Fade(renderer, cutawayShader));
    }

    private void OnDisable()
    {
        foreach (var pair in fades) pair.Value.Restore(pair.Key);
        fades.Clear();
    }
}
