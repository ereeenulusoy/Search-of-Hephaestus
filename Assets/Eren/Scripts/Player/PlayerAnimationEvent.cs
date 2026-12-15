using UnityEngine;

public class PlayerAnimationEvent : MonoBehaviour
{
    private Player player;
    private void Awake() => player = GetComponentInParent<Player>();
    public void ReloadIsOver() => player.weapon.Refill();
    public void ReloadBringAim() => player.weapon.FinishReload();
    public void ReturnRigs() => player.visual.ReturnRigs();
    public void FinishGrab() => player.weapon.FinishEquip();
    public void SwitchOnCurrentWeaponModel() => player.weapon.ShowWeapon();
}
