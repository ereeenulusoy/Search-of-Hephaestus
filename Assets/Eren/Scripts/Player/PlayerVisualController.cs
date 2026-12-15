using UnityEngine;
using UnityEngine.Animations.Rigging;

public class PlayerVisualController : MonoBehaviour
{
    [Header("Rig")]
    [SerializeField] private Rig aimRig;
    [SerializeField] private float aimRigIncreaseSpeed = 4;
    [SerializeField] private float aimRigDecreaseSpeed = 5;
    [Header("Left Hand IK")]
    [SerializeField] private Transform leftHandTarget;
    [SerializeField] private Rig leftHandIKRig;
    [SerializeField] private float leftHandIK_IncreaseSpeed = 4;
    [SerializeField] private float leftHandIK_DecreaseSpeed = 5;

    private Player player;
    private Animator anim;
    private WeaponModel[] models;
    private BackupWeaponModel[] backups;
    private WeaponModel visible;
    private bool aiming;

    private void Awake()
    {
        player = GetComponent<Player>();
        anim = GetComponentInChildren<Animator>();
        models = GetComponentsInChildren<WeaponModel>(true);
        backups = GetComponentsInChildren<BackupWeaponModel>(true);
        foreach (var model in models) model.gameObject.SetActive(false);
        foreach (var backup in backups) backup.Activate(false);
        leftHandIKRig.weight = aimRig.weight = 0;
    }

    private void Update()
    {
        // A single writer owns the two rigs throughout dash, equip and reload.
        float pose = player.movement.DashPose;
        bool ready = aiming && visible && visible == CurrentWeaponModel();
        float target = ready ? pose : 0;
        float aimRate = target > aimRig.weight ? aimRigIncreaseSpeed : aimRigDecreaseSpeed;
        float handRate = target > leftHandIKRig.weight ? leftHandIK_IncreaseSpeed : leftHandIK_DecreaseSpeed;
        aimRig.weight = Mathf.MoveTowards(aimRig.weight, target, Mathf.Max(aimRate, 4) * Time.deltaTime);
        leftHandIKRig.weight = Mathf.MoveTowards(leftHandIKRig.weight, ready && visible.holdPoint ? pose : 0,
            Mathf.Max(handRate, 5) * Time.deltaTime);
        if (visible && visible == CurrentWeaponModel())
            anim.SetLayerWeight((int)visible.holdType, Mathf.Lerp(.12f, 1, pose));
    }

    public WeaponModel CurrentWeaponModel()
    {
        foreach (var model in models)
            if (model.weaponType == player.weapon.CurrentWeapon().weaponType) return model;
        return null;
    }

    public void PlayReloadAnimation()
    {
        aiming = false;
        anim.ResetTrigger("Fire");
        anim.SetFloat("ReloadSpeed", player.weapon.CurrentWeapon().reloadSpeed);
        anim.SetTrigger("Reload");
    }

    public void PlayWeaponEquipAnimation()
    {
        aiming = false;
        var model = CurrentWeaponModel();
        anim.ResetTrigger("Reload");
        anim.ResetTrigger("Fire");
        anim.SetFloat("EquipType", (float)model.equipAnimationType);
        anim.SetFloat("EquipSpeed", player.weapon.CurrentWeapon().equipmentSpeed);
        anim.SetTrigger("EquipWeapon");
    }

    public void SwitchOnCurrentWeaponModel()
    {
        var model = CurrentWeaponModel();
        if (visible == model) return;
        leftHandIKRig.weight = 0;
        if (visible) visible.gameObject.SetActive(false);
        visible = model;
        foreach (var backup in backups)
            backup.Activate(backup.weaponType != model.weaponType && player.weapon.WeaponInSlots(backup.weaponType) != null);
        for (int i = 1; i < anim.layerCount; i++)
            anim.SetLayerWeight(i, i == (int)model.holdType ? 1 : 0);
        model.gameObject.SetActive(true);
        // These offsets were authored in the right hand's local frame.
        if (model.holdPoint)
            leftHandTarget.SetLocalPositionAndRotation(model.holdPoint.localPosition, model.holdPoint.localRotation);
    }

    public void ReturnRigs() => aiming = true;
}
