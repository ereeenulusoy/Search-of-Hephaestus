using System.Collections.Generic;
using UnityEngine;

public class Item_Pickup : MonoBehaviour
{
    [SerializeField] private Weapon_Data weaponData;
    [SerializeField, Min(.1f)] private float reach = 2.15f;
    public Weapon_Data Data => weaponData;
    private static readonly HashSet<Item_Pickup> available = new();

    private void OnEnable() => available.Add(this);
    private void OnDisable() => available.Remove(this);

    // Display stands can block the character controller before it touches the trigger.
    public static Item_Pickup Closest(PlayerWeaponController player)
    {
        Item_Pickup nearest = null;
        float best = float.PositiveInfinity;
        Vector3 hand = player.transform.position + Vector3.up;
        foreach (var item in available)
        {
            if (!item || !item.Data || player.WeaponInSlots(item.Data.weaponType) != null) continue;
            float distance = (item.transform.position - hand).sqrMagnitude;
            if (distance > item.reach * item.reach || distance >= best) continue;
            best = distance;
            nearest = item;
        }
        return nearest;
    }
}
