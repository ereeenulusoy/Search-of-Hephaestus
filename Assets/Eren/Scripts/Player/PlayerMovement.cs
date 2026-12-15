using System.Collections;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private Player player;
    private CharacterController characterController;
    private Animator animator;

    [Header("Movement")]
    [SerializeField] private float moveSpeed;
    [SerializeField] private float rotationSpeed;
    private float verticalVelocity;
    public Vector2 moveInput { get; private set; }

    [Header("Dash")]
    [SerializeField] private float dashSpeed;
    [SerializeField] private float dashDuration;
    [SerializeField] private float fadeInDuration;
    [SerializeField] private float fadeOutDuration;
    [SerializeField] private float dashCooldown;
    private float nextDash;
    public bool isDashing { get; private set; }
    public bool isStillDashing { get; private set; }
    public float DashPose { get; private set; } = 1;

    private void Start()
    {
        player = GetComponent<Player>();
        characterController = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (Time.timeScale == 0) return;
        var controls = player.controls.Character;
        moveInput = Vector2.ClampMagnitude(controls.Movement.ReadValue<Vector2>(), 1);
        Vector3 motion = new Vector3(moveInput.x, 0, moveInput.y);
        if (controls.Dash.WasPressedThisFrame() && Time.time >= nextDash && !isStillDashing && player.weapon.WeaponReady())
            StartCoroutine(Dash(motion.sqrMagnitude > .01f ? motion.normalized : -transform.forward));
        if (isDashing) return;

        Vector3 look = player.aim.GetMouseHitInfo().point - transform.position;
        look.y = 0;
        if (look.sqrMagnitude > .04f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look),
                1 - Mathf.Exp(-rotationSpeed * Time.deltaTime));
        Move(motion * moveSpeed, Time.deltaTime);
        animator.SetFloat("xVelocity", Vector3.Dot(motion, transform.right), .1f, Time.deltaTime);
        animator.SetFloat("zVelocity", Vector3.Dot(motion, transform.forward), .1f, Time.deltaTime);
    }

    private void Move(Vector3 velocity, float dt)
    {
        verticalVelocity = characterController.isGrounded ? -.5f : verticalVelocity + Physics.gravity.y * dt;
        velocity.y = verticalVelocity;
        characterController.Move(velocity * dt);
    }

    private IEnumerator Dash(Vector3 direction)
    {
        isStillDashing = isDashing = true;
        player.weapon.CancelCharge();
        animator.SetTrigger("doDash");
        float elapsed = 0;
        while (elapsed < dashDuration)
        {
            float dt = Mathf.Min(Time.deltaTime, dashDuration - elapsed);
            characterController.Move(direction * (dashSpeed * dt));
            elapsed += dt;
            DashPose = 1 - Mathf.SmoothStep(0, 1, elapsed / Mathf.Max(.01f, Mathf.Min(.16f, fadeOutDuration)));
            yield return null;
        }
        isDashing = false;
        for (elapsed = 0; elapsed < fadeInDuration; elapsed += Time.deltaTime)
        {
            DashPose = Mathf.SmoothStep(0, 1, elapsed / fadeInDuration);
            yield return null;
        }
        DashPose = 1;
        isStillDashing = false;
        nextDash = Time.time + dashCooldown;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isStillDashing = isDashing = false;
        DashPose = 1;
    }
}
