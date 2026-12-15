using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(PlayerWeaponController))]
public sealed class ForgeHud : MonoBehaviour
{
    [SerializeField] private Font lettering;
    private static readonly Color Brass = new Color32(255, 199, 115, 255);
    private static readonly Color Ivory = new Color32(255, 244, 215, 255);
    private static readonly Color Aqua = new Color32(91, 232, 237, 255);
    private static readonly Color Warning = new Color32(255, 135, 85, 255);
    private PlayerWeaponController controller;
    private Canvas canvas;
    private RectTransform prompt, gauge;
    private Text title, count, capacity, instruction, pickup, pressure;
    private Image magazine, fill, notch;
    private CanvasGroup subtitle;
    private Text line;
    private float lineStart;
    private int lastSlot, lastAmmo = -1, lastPressure = -1;
    private int collected = 1;

    private void Start()
    {
        controller = GetComponent<PlayerWeaponController>();
        var root = new GameObject("Forge HUD", typeof(Canvas), typeof(CanvasScaler));
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        var scale = root.GetComponent<CanvasScaler>();
        scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1600, 900);
        scale.matchWidthOrHeight = .5f;

        var meter = Plate("Armoury", new Vector2(1,0), -205, 85, 350, 116);
        title = Label(meter, "Weapon", -56, 22, 183, 34, 23, Brass, TextAnchor.MiddleLeft);
        instruction = Label(meter, "Mode", -51, -7, 193, 26, 16, Ivory, TextAnchor.MiddleLeft);
        count = Label(meter, "Rounds", 68, 12, 72, 60, 44, Ivory, TextAnchor.MiddleRight);
        capacity = Label(meter, "Capacity", 130, 6, 50, 32, 19, Brass);
        magazine = Bar(meter, -146, -31, 292, 7, Brass);
        for (int i = 1; i < 20; i++) Strip(meter, -146 + 14.6f * i, -31, 2, 9, new Color32(18,31,36,255));

        prompt = Plate("Pickup", new Vector2(.5f,0), 0, 127, 354, 74);
        Strip(prompt, -126, 0, 40, 40, Brass);
        Label(prompt, "Key", -126, 0, 40, 40, 25, new Color32(29,31,27,255)).text = "E";
        pickup = Label(prompt, "Pick up", 28, 0, 240, 40, 23, Ivory);

        gauge = Plate("Steam pressure", new Vector2(.5f,.5f), 0, -110, 226, 70);
        pressure = Label(gauge, "Pressure", 0, 9, 184, 28, 17, Ivory);
        fill = Bar(gauge, -87, -12, 174, 8, Aqua);
        notch = Strip(gauge, 0, -12, 3, 16, Ivory);

        var plaque = Plate("Hephaestus", new Vector2(.5f,1), 0, -68, 630, 88);
        subtitle = plaque.gameObject.AddComponent<CanvasGroup>();
        Label(plaque, "Speaker", 0, 15, 540, 24, 16, Brass).text = "H E P H A E S T U S";
        line = Label(plaque, "Aside", 0, -11, 570, 32, 21, Ivory);
        Say("Ares kilidi değiştirmiş. Kilidi de ben yapmıştım.");
    }

    private void Say(string text)
    {
        line.text = text;
        lineStart = Time.time;
    }

    private void LateUpdate()
    {
        canvas.enabled = Time.timeScale > 0;
        var weapon = controller.CurrentWeapon();
        if (!canvas.enabled || weapon == null) return;
        if (lastSlot != controller.Slot)
        {
            lastSlot = controller.Slot;
            lastAmmo = -1;
            title.text = lastSlot + "   " + NameOf(weapon.weaponType);
            capacity.text = "/ " + weapon.magazineCapacity;
            if (lastSlot > collected)
            {
                collected = lastSlot;
                Say(weapon.weaponType == WeaponType.Trident
                    ? "Poseidon ödünç vermişti. Üç asır önce."
                    : "Garanti hâlâ geçerli. Ustası benim.");
            }
        }
        subtitle.alpha = Mathf.Clamp01(Mathf.Min((Time.time - lineStart) * 5, (4.4f - Time.time + lineStart) * 2));
        if (lastAmmo != weapon.bulletsInMagazine)
        {
            lastAmmo = weapon.bulletsInMagazine;
            count.text = lastAmmo.ToString("00");
            float fraction = (float)lastAmmo / Mathf.Max(1, weapon.magazineCapacity);
            magazine.rectTransform.localScale = new Vector3(fraction, 1, 1);
            count.color = fraction <= .2f ? Warning : Ivory;
            magazine.color = fraction <= .2f ? Warning : Brass;
        }
        instruction.text = controller.Reloading ? "DOLDURULUYOR" : !controller.WeaponReady() ? "HAZIRLANIYOR" :
            lastAmmo == 0 ? "R   DOLDUR" : weapon.shootType == ShootType.Charge ? "BASILI TUT  /  BIRAK" :
            weapon.burstAvailable ? (weapon.burstActive ? "T   SERİ ATIŞ" : "T   OTOMATİK") : "TEK ATIŞ";
        var item = controller.Nearby;
        prompt.gameObject.SetActive(item && !controller.Charging);
        if (item) pickup.text = controller.Full ? "ENVANTER DOLU" : item.Data.weaponType == WeaponType.Trident ? "TRIDENT AL" : "POMPALI AL";

        gauge.gameObject.SetActive(controller.Charging);
        if (!controller.Charging) { lastPressure = -1; return; }
        float charge = controller.Charge;
        float min = weapon.Data.minimumCharge;
        fill.rectTransform.localScale = new Vector3(charge, 1, 1);
        fill.color = charge < min ? Warning : Aqua;
        notch.rectTransform.anchoredPosition = new Vector2(174 * (min - .5f), -12);
        int percent = Mathf.FloorToInt(charge * 100);
        if (percent == lastPressure) return;
        lastPressure = percent;
        pressure.text = charge < min ? "DÜŞÜK BASINÇ" : charge >= 1 ? "TAM BASINÇ" : "BASINÇ   %" + percent;
    }

    private static string NameOf(WeaponType type) => type switch
    {
        WeaponType.Trident => "TRIDENT",
        WeaponType.Shotgun => "POMPALI",
        _ => "TABANCA"
    };

    private static RectTransform Rect(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private RectTransform Plate(string name, Vector2 anchor, float x, float y, float w, float h)
    {
        var rect = Rect(canvas.transform, name, anchor, x, y, w, h);
        rect.gameObject.AddComponent<ForgePlate>().raycastTarget = false;
        return rect;
    }

    private Text Label(Transform parent, string name, float x, float y, float w, float h, int size,
        Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var label = Rect(parent, name, Vector2.one * .5f, x, y, w, h).gameObject.AddComponent<Text>();
        label.font = lettering;
        label.fontSize = size;
        label.alignment = alignment;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    private static Image Strip(Transform parent, float x, float y, float w, float h, Color color)
    {
        var image = Rect(parent, "Inlay", Vector2.one * .5f, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Image Bar(Transform parent, float x, float y, float w, float h, Color color)
    {
        Strip(parent, x + w/2, y, w, h, new Color32(56,64,63,255));
        var bar = Strip(parent, x + w/2, y, w, h, color);
        bar.rectTransform.pivot = new Vector2(0, .5f);
        bar.rectTransform.anchoredPosition = new Vector2(x, y);
        return bar;
    }

    private void OnDisable() { if (canvas) canvas.enabled = false; }
    private void OnDestroy() { if (canvas) Destroy(canvas.gameObject); }
}
