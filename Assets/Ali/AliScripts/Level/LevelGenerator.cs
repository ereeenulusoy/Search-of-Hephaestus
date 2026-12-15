using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class LevelGenerator : MonoBehaviour
{
    [SerializeField] private Transform lastLevelPart;
    [SerializeField] private Transform corridorPrefab;
    [SerializeField] private List<Transform> levelParts;
    [SerializeField] private SnapPoint nextSnapPoint;
    [SerializeField, Min(0)] private int maxAllowedSequencedCorridor;
    [SerializeField, Min(1)] private int maxAttempts = 24;
    [SerializeField, Min(0)] private float generationCooldown;
    [SerializeField] private NavMeshSurface navMeshSurface;

    private readonly List<Transform> generatedLevelPart = new();
    private readonly List<LevelPart> remaining = new();
    private readonly List<LevelPart> candidates = new();
    private Transform staging;
    private LevelPart boss;
    private int attempts, steps;
    private bool disconnected;
    private bool generating;

    private void Start()
    {
        staging = new GameObject("Room staging").transform;
        staging.SetParent(transform, false);
        staging.gameObject.SetActive(false);
        InitializeGeneration();
    }

    private void Update()
    {
        if (Keyboard.current?.f2Key.wasPressedThisFrame == true) InitializeGeneration();
    }

    [ContextMenu("Restart Generation")]
    private void InitializeGeneration()
    {
        if (!Application.isPlaying || !staging) return;
        StopAllCoroutines();
        foreach (var part in candidates)
        {
            if (!part) continue;
            part.gameObject.SetActive(false);
            Destroy(part.gameObject);
        }
        generatedLevelPart.Clear();
        candidates.Clear();
        remaining.Clear();
        generating = false;
        if (!nextSnapPoint || !navMeshSurface || !Valid(lastLevelPart) ||
            levelParts.Exists(p => !Valid(p)) || (maxAllowedSequencedCorridor > 0 && !Valid(corridorPrefab)))
        {
            Debug.LogError("Missing room, LevelPart, initial socket or NavMesh surface.", this);
            return;
        }
        foreach (var prefab in levelParts) remaining.Add(Prepare(prefab));
        boss = Prepare(lastLevelPart);
        generating = true;
        StartCoroutine(Generate());
    }

    private static bool Valid(Transform prefab) => prefab && prefab.TryGetComponent<LevelPart>(out _);

    private LevelPart Prepare(Transform prefab)
    {
        // Instantiate once under an inactive parent. Agents can't wake before the bake.
        var part = Instantiate(prefab.GetComponent<LevelPart>(), staging);
        foreach (var enemy in part.GetComponentsInChildren<Enemy>(true)) enemy.gameObject.SetActive(false);
        candidates.Add(part);
        return part;
    }

    private IEnumerator Generate()
    {
        for (attempts = 1; attempts <= maxAttempts; attempts++)
        {
            steps = 0;
            disconnected = false;
            yield return Connect(nextSnapPoint, 0);
            if (!generating) yield break;
            yield return null;
        }
        generating = false;
        Debug.LogError("No connected layout found. Check room sockets and overlap volumes.", this);
    }

    private IEnumerator Connect(SnapPoint socket, int corridors)
    {
        // Limit the work per frame and per search, including malformed or impossible layouts.
        if (++steps % 8 == 0) yield return null;
        bool final = remaining.Count == 0;
        int count = final ? 1 : remaining.Count;
        int first = Random.Range(0, count);
        for (int i = 0; i <= count; i++)
        {
            if (steps > 64 || disconnected) yield break;
            bool corridor = i == count;
            if (corridor && corridors >= maxAllowedSequencedCorridor) break;
            int index = (first + i) % count;
            LevelPart part = corridor ? Prepare(corridorPrefab) : final ? boss : remaining[index];
            bool terminal = final && !corridor;
            Physics.SyncTransforms();
            if (part.SnapAndAlignPartTo(socket) && !part.DetectCollision())
            {
                var exits = part.ExitPoints();
                int start = Random.Range(0, exits.Count);
                for (int j = 0; j < (terminal ? 1 : exits.Count); j++)
                {
                    SnapPoint exit = terminal ? null : exits[(start + j) % exits.Count];
                    part.CloseOtherOneWithCap(exit);
                    part.transform.SetParent(null, true);
                    part.gameObject.SetActive(true);
                    generatedLevelPart.Add(part.transform);
                    if (terminal)
                    {
                        if (TryFinalizeLevel()) { generating = false; yield break; }
                        disconnected = true;
                        generatedLevelPart.RemoveAt(generatedLevelPart.Count - 1);
                        part.transform.SetParent(staging, true);
                        yield break;
                    }

                    if (!corridor) remaining.RemoveAt(index);
                    if (generationCooldown > 0) yield return new WaitForSeconds(generationCooldown);
                    yield return Connect(exit, corridor ? corridors + 1 : 0);
                    if (!generating) yield break;

                    // Undo just this branch. Keep all previously connected rooms and their sockets.
                    if (!corridor) remaining.Insert(index, part);
                    generatedLevelPart.RemoveAt(generatedLevelPart.Count - 1);
                    part.transform.SetParent(staging, true);
                    if (disconnected) break;
                }
            }
            if (corridor)
            {
                candidates.Remove(part);
                Destroy(part.gameObject);
            }
        }
    }

    private bool TryFinalizeLevel()
    {
        Physics.SyncTransforms();
        navMeshSurface.BuildNavMesh();
        var filter = new NavMeshQueryFilter { agentTypeID = navMeshSurface.agentTypeID, areaMask = NavMesh.AllAreas };
        Vector3 start = nextSnapPoint.transform.position - nextSnapPoint.transform.forward * 2;
        if (!NavMesh.SamplePosition(start, out var origin, 3, filter)) return false;

        // Baking can leave isolated islands even when there is no overlap at a doorway.
        // Validate the whole route before enabling the first agent.
        var spawns = new List<(NavMeshAgent agent, Vector3 position)>();
        var path = new NavMeshPath();
        foreach (var room in generatedLevelPart)
        {
            foreach (var enemy in room.GetComponentsInChildren<Enemy>(true))
            {
                if (!enemy.TryGetComponent(out NavMeshAgent agent)) continue;
                filter.areaMask = agent.areaMask;
                if (agent.agentTypeID != filter.agentTypeID ||
                    !NavMesh.SamplePosition(enemy.transform.position, out var hit, 4, filter) ||
                    !NavMesh.CalculatePath(origin.position, hit.position, filter, path) ||
                    path.status != NavMeshPathStatus.PathComplete)
                    return false;
                spawns.Add((agent, hit.position));
            }
        }
        foreach (var spawn in spawns)
        {
            spawn.agent.transform.position = spawn.position;
            spawn.agent.enabled = true;
            spawn.agent.gameObject.SetActive(true);
        }
        return true;
    }
}
