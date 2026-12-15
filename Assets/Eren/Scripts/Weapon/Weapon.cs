using UnityEngine;

public enum WeaponType { Pistolgun, Shotgun, Trident }
public enum ShootType { Single, Auto, Charge }

// Runtime state belongs to the inventory slot. The asset contains immutable tuning.
public sealed class Weapon
{
    public Weapon_Data Data { get; }
    public WeaponType weaponType => Data.weaponType;
    public ShootType shootType => Data.shootType;
    public bool burstAvailable => Data.burstAvailable;
    public bool burstActive { get; private set; }
    public int bulletsPerShot => burstActive ? Data.burstBulletsPerShot : Data.bulletsPerShot;
    public float burstFireDelay => burstActive ? Data.burstFireDelay : 0;
    public int bulletsInMagazine { get; private set; }
    public int magazineCapacity => Data.magazineCapacity;
    public float reloadSpeed => Data.reloadSpeed;
    public float equipmentSpeed => Data.equipmentSpeed;
    public float gunDistance => Data.gunDistance;
    public float cameraDistance => Data.cameraDistance;

    private float nextShot;
    private float lastSpreadUpdate = float.NegativeInfinity;
    private float spread;

    public Weapon(Weapon_Data data)
    {
        Data = data;
        bulletsInMagazine = Mathf.Clamp(data.bulletsInMagazine, 0, magazineCapacity);
        burstActive = data.burstAvailable && data.burstActive;
    }

    public bool BurstActivated() => burstActive || bulletsPerShot > 1;

    public void ToggleBurst()
    {
        if (burstAvailable) burstActive = !burstActive;
    }

    public bool CanShoot() => bulletsInMagazine > 0 && Time.time >= nextShot;

    public void RecordShot()
    {
        float rate = burstActive ? Data.burstFireRate : Data.fireRate;
        nextShot = Time.time + 1f / Mathf.Max(.01f, rate);
    }

    public Vector3 ApplySpread(Vector3 direction)
    {
        float step = burstActive ? Data.burstSpreadIncreaseRate : Data.defaultSpreadIncreaseRate;
        spread = Time.time - lastSpreadUpdate >= .6f ? Data.baseSpread : Mathf.Min(Data.maxSpread, spread + step);
        lastSpreadUpdate = Time.time;
        return Quaternion.Euler(0, Random.Range(-spread, spread), 0) * direction;
    }

    public void ConsumeRound() => bulletsInMagazine = Mathf.Max(0, bulletsInMagazine - 1);
    public bool CanReload() => bulletsInMagazine < magazineCapacity;
    public void RefillBullets() => bulletsInMagazine = magazineCapacity;
}
