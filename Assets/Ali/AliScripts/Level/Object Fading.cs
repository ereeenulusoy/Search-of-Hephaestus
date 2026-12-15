using UnityEngine;

// Optional marker for compound obstacles or objects outside the obstacle layer.
public sealed class ObjectFading : MonoBehaviour
{
    private MeshRenderer[] renderers;
    public MeshRenderer[] Renderers => renderers ??= GetComponentsInChildren<MeshRenderer>(true);
}
