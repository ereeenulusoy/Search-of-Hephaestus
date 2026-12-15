using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerWeaponController : MonoBehaviour
{
    [SerializeField] private float weaponRotationSpeed = 12f;
    [Header("Bullet")]
    [SerializeField] private float bulletImpactForce = 100f;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private float bulletSpeed;
    [SerializeField] private Transform weaponHolder;
    [Header("Inventory")]
    [SerializeField] private Weapon_Data defaultWeaponData;
    [SerializeField] private int maxSlots = 3;

    private readonly List<Weapon> weaponSlots = new();
    private int walls, targets;
    private Player player;
    private Weapon currentWeapon;
    private WeaponModel model;
    private Transform aim;
    private Animator animator;
    private Quaternion restRotation;
    private enum Action { Ready, Equip, Reload, Burst }
    private Action action;
    private int queuedSlot = -1;
    private float deadline;
    private TridentBubble bubble;
    private float chargeStart;
    private bool releasePending;
    private AudioSource tridentAudio;

    public float Charge { get; private set; }
    public bool Charging => bubble != null;
    public bool Reloading => action == Action.Reload;
    public bool Full => weaponSlots.Count >= maxSlots;
    public Item_Pickup Nearby { get; private set; }
    public int Slot => weaponSlots.IndexOf(currentWeapon) + 1;
    public Weapon CurrentWeapon() => currentWeapon;
    public bool WeaponReady() => action == Action.Ready;
    public Weapon WeaponInSlots(WeaponType type)
    {
        foreach (var weapon in weaponSlots)
            if (weapon.weaponType == type) return weapon;
        return null;
    }

    private void Start()
    {
        player = GetComponent<Player>();
        walls = LayerMask.GetMask("Obstacles", "Ground");
        targets = LayerMask.GetMask("Enemy", "Obstacles");
        aim = player.aim.Aim();
        animator = GetComponentInChildren<Animator>();
        restRotation = weaponHolder.localRotation;
        tridentAudio = gameObject.AddComponent<AudioSource>();
        tridentAudio.playOnAwake = false;
        weaponSlots.Add(new Weapon(defaultWeaponData));
        EquipWeapon(0);
    }

    private void Update()
    {
        if (Time.timeScale == 0) return;
        UpdatePickup();
        var input = player.controls.Character;
        if (input.EquipSlot1.WasPressedThisFrame()) QueueSlot(0);
        if (input.EquipSlot2.WasPressedThisFrame()) QueueSlot(1);
        if (input.EquipSlot3.WasPressedThisFrame()) QueueSlot(2);

        // Clips normally complete via animation events. Recover if a transition skipped one.
        if (Time.time >= deadline)
        {
            if (action == Action.Equip) FinishEquip();
            if (Reloading) FinishReload();
        }
        if (player.movement.isStillDashing || !WeaponReady()) return;
        if (queuedSlot >= 0)
        {
            int slot = queuedSlot;
            queuedSlot = -1;
            if (weaponSlots[slot] != currentWeapon) { EquipWeapon(slot); return; }
        }
        if (input.Reload.WasPressedThisFrame() && currentWeapon.CanReload())
        {
            CancelCharge();
            action = Action.Reload;
            deadline = Time.time + 3.8f / currentWeapon.reloadSpeed;
            player.visual.PlayReloadAnimation();
            if (model.reloadSFX) model.reloadSFX.Play();
            return;
        }
        if (input.ToggleWeaponMode.WasPressedThisFrame()) currentWeapon.ToggleBurst();
        if (currentWeapon.shootType == ShootType.Charge)
        {
            if (!Charging && input.Fire.WasPressedThisFrame() && currentWeapon.CanShoot())
                BeginCharge();
            if (Charging)
            {
                Charge = Mathf.Clamp01((Time.time - chargeStart) / currentWeapon.Data.chargeSeconds);
                releasePending = !input.Fire.IsPressed();
            }
        }
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0) return;
        if (player.movement.isStillDashing || action == Action.Equip || Reloading)
        {
            weaponHolder.localRotation = Quaternion.Slerp(weaponHolder.localRotation, restRotation,
                1 - Mathf.Exp(-weaponRotationSpeed * Time.deltaTime));
            return;
        }
        Vector3 delta = aim.position - weaponHolder.position;
        // Avoid twisting the wrist backwards when the cursor crosses the near side of the muzzle.
        if (Vector3.Dot(delta, transform.forward) < .35f) delta = transform.forward;
        var rotation = Quaternion.LookRotation(delta);
        if (Charging)
            rotation *= Quaternion.Euler(Mathf.Sin(Time.time * 37) * Charge * .75f, 0, Mathf.Sin(Time.time * 26) * Charge);
        weaponHolder.rotation = Quaternion.Slerp(weaponHolder.rotation, rotation,
            1 - Mathf.Exp(-weaponRotationSpeed * Time.deltaTime));

        if (Charging) { UpdateBubble(); return; }
        if (!WeaponReady() || currentWeapon.shootType == ShootType.Charge) return;
        var fire = player.controls.Character.Fire;
        bool firing = currentWeapon.shootType == ShootType.Auto ? fire.IsPressed() : fire.WasPressedThisFrame();
        if (!firing || !currentWeapon.CanShoot()) return;
        currentWeapon.RecordShot();
        animator.SetTrigger("Fire");
        TriggerEnemyDodge();
        if (currentWeapon.BurstActivated()) StartCoroutine(BurstFire());
        else FireSingleBullet();
    }

    private void UpdatePickup()
    {
        Nearby = Item_Pickup.Closest(this);
        if (!Nearby || Full || Keyboard.current?.eKey.wasPressedThisFrame != true) return;
        weaponSlots.Add(new Weapon(Nearby.Data));
        Nearby.gameObject.SetActive(false);
        Nearby = null;
        QueueSlot(weaponSlots.Count - 1);
    }

    private void QueueSlot(int index)
    {
        if (index < weaponSlots.Count) queuedSlot = index;
    }

    private void EquipWeapon(int index)
    {
        CancelCharge();
        currentWeapon = weaponSlots[index];
        model = player.visual.CurrentWeaponModel();
        action = Action.Equip;
        deadline = Time.time + 2f / currentWeapon.equipmentSpeed;
        player.visual.PlayWeaponEquipAnimation();
        if (CameraManager.instance) CameraManager.instance.ChangeCameraDistance(currentWeapon.cameraDistance);
    }

    public void ShowWeapon()
    {
        if (action == Action.Equip) player.visual.SwitchOnCurrentWeaponModel();
    }

    public void FinishEquip()
    {
        if (action != Action.Equip) return;
        ShowWeapon();
        player.visual.ReturnRigs();
        action = Action.Ready;
    }

    public void Refill()
    {
        if (!Reloading) return;
        currentWeapon.RefillBullets();
        if (model.reloadSFX) model.reloadSFX.Stop();
        player.visual.ReturnRigs();
    }

    public void FinishReload()
    {
        if (!Reloading) return;
        Refill();
        action = Action.Ready;
    }

    private IEnumerator BurstFire()
    {
        action = Action.Burst;
        for (int i = 0; i < currentWeapon.bulletsPerShot && currentWeapon.bulletsInMagazine > 0; i++)
        {
            if (i > 0 && currentWeapon.burstFireDelay > 0)
                yield return new WaitForSeconds(currentWeapon.burstFireDelay);
            if (player.movement.isStillDashing) break;
            FireSingleBullet();
        }
        action = Action.Ready;
    }

    private void FireSingleBullet()
    {
        currentWeapon.ConsumeRound();
        if (model.fireSFX) model.fireSFX.Play();
        var shot = ObjectPool.instance.GetObject(bulletPrefab, model.gunPoint);
        Vector3 direction = currentWeapon.ApplySpread(BulletDirection());
        var body = shot.GetComponent<Rigidbody>();
        body.rotation = Quaternion.LookRotation(direction);
        body.mass = 20f / bulletSpeed;
        shot.GetComponent<Bullet>().BulletSetup(currentWeapon.gunDistance, bulletImpactForce);
        body.linearVelocity = direction * bulletSpeed;
    }

    private void BeginCharge()
    {
        var data = currentWeapon.Data;
        if (!data.bubblePrefab) return;
        chargeStart = Time.time;
        bubble = ObjectPool.instance.GetObject(data.bubblePrefab.gameObject, model.gunPoint).GetComponent<TridentBubble>();
        bubble.Inflate(model.gunPoint.position, BulletDirection(), 0);
    }

    private void UpdateBubble()
    {
        var direction = BulletDirection();
        var point = model.gunPoint.position + direction * (.12f + Charge * .25f);
        var origin = transform.position + Vector3.up * 1.35f;
        var offset = point - origin;
        if (Physics.SphereCast(origin, .12f + Charge * .26f, offset.normalized, out var hit, offset.magnitude,
                walls, QueryTriggerInteraction.Ignore))
            point = origin + offset.normalized * hit.distance;
        bubble.Inflate(point, direction, Charge);
        if (!releasePending) return;
        var data = currentWeapon.Data;
        if (Charge < data.minimumCharge) { CancelCharge(); return; }

        float progress = Mathf.InverseLerp(data.minimumCharge, 1, Charge);
        int damage = Mathf.RoundToInt(Mathf.Lerp(data.minimumDamage, data.maximumDamage, progress));
        bubble.Launch(direction, bulletSpeed * data.bubbleSpeedRatio, currentWeapon.gunDistance, bulletImpactForce, damage);
        bubble = null;
        Charge = 0;
        currentWeapon.RecordShot();
        currentWeapon.ConsumeRound();
        animator.SetTrigger("Fire");
        if (data.bubbleSound) tridentAudio.PlayOneShot(data.bubbleSound, .7f);
        TriggerEnemyDodge();
    }

    public void CancelCharge()
    {
        if (bubble) bubble.Pop();
        bubble = null;
        Charge = 0;
        releasePending = false;
    }

    private void OnDisable()
    {
        if (bubble && ObjectPool.instance) CancelCharge();
        StopAllCoroutines();
        if (action == Action.Burst) action = Action.Ready;
    }

    private Vector3 BulletDirection()
    {
        var delta = aim.position - model.gunPoint.position;
        if (!player.aim.Precise) delta.y = 0;
        return Vector3.Dot(delta, transform.forward) < .1f ? transform.forward : delta.normalized;
    }

    private void TriggerEnemyDodge()
    {
        if (Physics.Raycast(model.gunPoint.position, BulletDirection(), out var hit, currentWeapon.gunDistance,
                targets, QueryTriggerInteraction.Ignore))
            hit.collider.GetComponentInParent<Enemy_Melee>()?.ActivateDodgeRoll();
    }
}
