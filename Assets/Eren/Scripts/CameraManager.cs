using Unity.Cinemachine;
using UnityEngine;

public class CameraManager : MonoBehaviour
{
    public static CameraManager instance { get; private set; }
    private CinemachinePositionComposer composer;
    private float targetDistance;

    private void Awake()
    {
        if (instance && instance != this) { enabled = false; return; }
        instance = this;
        composer = GetComponentInChildren<CinemachinePositionComposer>();
        if (composer) targetDistance = composer.CameraDistance;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void ChangeCameraDistance(float distance) => targetDistance = distance;

    private void LateUpdate()
    {
        if (composer)
            composer.CameraDistance = Mathf.Lerp(composer.CameraDistance, targetDistance, 1 - Mathf.Exp(-6 * Time.deltaTime));
    }
}
