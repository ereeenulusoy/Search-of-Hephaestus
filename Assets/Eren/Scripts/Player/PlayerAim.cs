using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[DefaultExecutionOrder(-20)]
public class PlayerAim : MonoBehaviour
{
    [Header("Aim")]
    [SerializeField] private Transform aim;
    [SerializeField] private LayerMask aimLayerMask;
    [FormerlySerializedAs("isAimingPricesly")]
    [SerializeField] private bool precise;
    [SerializeField] private bool isLockingToTarget;
    [Header("Camera")]
    [SerializeField] private Transform cameraFollowTarget;
    [SerializeField] private float minCameraDistance = 1.5f;
    [SerializeField] private float maxCameraDistance = 3f;
    [SerializeField] private float cameraSensitivity = 9f;

    private Player player;
    private Camera view;
    private RaycastHit lastHit;
    public bool Precise => precise || lockedTarget;
    private Transform lockedTarget;

    private void Start()
    {
        player = GetComponent<Player>();
        view = Camera.main;
    }

    private void Update()
    {
        if (Time.timeScale == 0) return;
        if (Keyboard.current?.qKey.wasPressedThisFrame == true) precise = !precise;
        if (Keyboard.current?.fKey.wasPressedThisFrame == true) isLockingToTarget = !isLockingToTarget;

        var pointer = player.controls.Character.Aim.ReadValue<Vector2>();
        if (Physics.Raycast(view.ScreenPointToRay(pointer), out var hit, Mathf.Infinity, aimLayerMask))
            lastHit = hit;
        lockedTarget = isLockingToTarget && lastHit.transform && lastHit.transform.TryGetComponent<Target>(out _)
            ? lastHit.transform : null;
        Vector3 position = lastHit.point;
        if (lockedTarget)
            position = lockedTarget.TryGetComponent<Renderer>(out var mesh) ? mesh.bounds.center : lockedTarget.position;
        else if (!precise)
            position.y = transform.position.y + 1.5f;
        if (player.weapon.Charging)
        {
            float amplitude = .008f * player.weapon.Charge * Vector3.Distance(transform.position, position);
            position.y += Mathf.Sin(39 * Time.time) * amplitude;
        }
        aim.position = position;

        Vector3 offset = lastHit.point - transform.position;
        offset.y = 0;
        float max = player.movement.moveInput.y < -.5f ? 2 : maxCameraDistance;
        var focus = transform.position + offset.normalized * Mathf.Clamp(offset.magnitude, minCameraDistance, max);
        focus.y += 1.5f;
        cameraFollowTarget.position = Vector3.Lerp(cameraFollowTarget.position, focus, 1 - Mathf.Exp(-cameraSensitivity * Time.deltaTime));
    }

    public RaycastHit GetMouseHitInfo() => lastHit;
    public Transform Aim() => aim;
}
