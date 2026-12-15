using System.Collections.Generic;
using UnityEngine;

public class LevelPart : MonoBehaviour
{
    [Header("Intersection check")]
    [SerializeField] private Transform _boxCastOriginPoint;
    [SerializeField] private Vector3 _boxCastSize;
    [SerializeField] private Vector3 _boxCastOffset;

    public bool SnapAndAlignPartTo(SnapPoint target)
    {
        var entrances = Points(SnapPointType.Enter);
        if (entrances.Count == 0 || !target) return false;
        var entrance = entrances[Random.Range(0, entrances.Count)];
        var facing = target.transform.rotation * Quaternion.Euler(0, 180, 0);
        transform.rotation = facing * Quaternion.Inverse(entrance.transform.rotation) * transform.rotation;
        transform.position += target.transform.position - entrance.transform.position + target.transform.forward * .015f;
        return true;
    }

    public List<SnapPoint> ExitPoints() => Points(SnapPointType.Exit);

    private List<SnapPoint> Points(SnapPointType type)
    {
        var points = new List<SnapPoint>();
        foreach (var point in GetComponentsInChildren<SnapPoint>(true))
            if (point.pointType == type && point.gameObject.activeSelf) points.Add(point);
        return points;
    }

    public void CloseOtherOneWithCap(SnapPoint selected)
    {
        foreach (var point in GetComponentsInChildren<SnapPoint>(true))
            if (point.gameObject.activeSelf) point.ToggleCaps(point.pointType == SnapPointType.Exit && point != selected);
    }

    public bool DetectCollision()
    {
        if (!_boxCastOriginPoint) return true;
        Vector3 center = _boxCastOriginPoint.TransformPoint(_boxCastOffset);
        foreach (var hit in Physics.OverlapBox(center, _boxCastSize * .5f, _boxCastOriginPoint.rotation,
                     Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(transform) || hit.GetComponentInParent<SnapPoint>()) continue;
            if (hit.attachedRigidbody || hit.GetComponentInParent<Player>()) continue;
            return true;
        }
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        if (!_boxCastOriginPoint) return;
        var old = Gizmos.matrix;
        Gizmos.color = Color.red;
        Gizmos.matrix = Matrix4x4.TRS(_boxCastOriginPoint.TransformPoint(_boxCastOffset),
            _boxCastOriginPoint.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, _boxCastSize);
        Gizmos.matrix = old;
    }
}
