using UnityEngine;

public enum SnapPointType { Enter, Exit }

public class SnapPoint : MonoBehaviour
{
    public SnapPointType pointType;
    [SerializeField] private GameObject _closeCapObject;

    public void ToggleCaps(bool active)
    {
        if (_closeCapObject) _closeCapObject.SetActive(active);
    }
}
