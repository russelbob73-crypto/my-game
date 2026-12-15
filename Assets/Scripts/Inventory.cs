using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Zelda-style sword & shield inventory.
/// TAB opens/closes the inventory (game pauses), click an item to equip it.
/// LEFT CLICK = swing sword. HOLD F = weapon quick-select, HOLD Q = shield
/// quick-select: time stops, move mouse left/right, release to equip.
/// Selection stops at the ends like a wall (no looping).
/// Hold RIGHT MOUSE = block with shield.
/// Weapons/shields have durability and break. Pickups add new gear.
/// Attach to Player (auto-attached by PlayerController3D).
/// </summary>
public class Inventory : MonoBehaviour
{
    public enum ItemKind { Weapon, Shield }

    [System.Serializable]
    public class Item
    {
        public string name;
        public ItemKind kind;
        public int damage;          // weapons only
        public int durability;
        public int maxDurability;
        public Item(string n, ItemKind k, int dmg, int dur)
        {
            name = n; kind = k; damage = dmg;
            durability = dur; maxDurability = dur;
        }
    }

    public static bool IsOpen { get; private set; }
    public static bool WheelOpen { get; private set; }

    public List<Item> items = new List<Item>();
    public Item EquippedWeapon { get; private set; }
    public Item EquippedShield { get; private set; }
    public bool IsBlocking { get; private set; }

    private GameObject panel;
    private GameObject wheelPanel;
    private readonly System.Collections.Generic.List<Image> wheelSlots = new System.Collections.Generic.List<Image>();
    private readonly System.Collections.Generic.List<Text> wheelLabels = new System.Collections.Generic.List<Text>();
    private readonly System.Collections.Generic.List<Item> wheelItems = new System.Collections.Generic.List<Item>();
    private int wheelIndex;
    private float mouseAccum;
    private float fPressedAt = -99f;
    private bool fHeld;
    private ItemKind wheelKind = ItemKind.Weapon;
    private bool wheelIsShield;
    private Text equippedText;
    private string flashMessage = "";
    private float flashUntil;

    void Start()
    {
        AddItem(new Item("Traveler's Sword", ItemKind.Weapon, 1, 20), equip: true);
        AddItem(new Item("Wooden Shield", ItemKind.Shield, 0, 15), equip: true);
        EnsureGearVisuals();
        BuildUI();
    }

    public void AddItem(Item item, bool equip = false)
    {
        items.Add(item);
        if (equip || (item.kind == ItemKind.Weapon && EquippedWeapon == null))
            EquippedWeapon = item.kind == ItemKind.Weapon ? item : EquippedWeapon;
        if (equip || (item.kind == ItemKind.Shield && EquippedShield == null))
            EquippedShield = item.kind == ItemKind.Shield ? item : EquippedShield;
        Flash($"Got {item.name}!");
        RefreshPanel();
    }

    public void Equip(Item item)
    {
        if (item.kind == ItemKind.Weapon) EquippedWeapon = item;
        else EquippedShield = item;
        RefreshPanel();
    }

    /// Returns true if the weapon broke on this hit.
    public bool DamageWeapon()
    {
        if (EquippedWeapon == null) return false;
        EquippedWeapon.durability--;
        if (EquippedWeapon.durability > 0) return false;
        Flash($"{EquippedWeapon.name} broke!");
        items.Remove(EquippedWeapon);
        EquippedWeapon = items.Find(i => i.kind == ItemKind.Weapon);
        RefreshPanel();
        return true;
    }

    public void DamageShield()
    {
        if (EquippedShield == null) return;
        EquippedShield.durability--;
        if (EquippedShield.durability > 0) return;
        Flash($"{EquippedShield.name} broke!");
        items.Remove(EquippedShield);
        EquippedShield = items.Find(i => i.kind == ItemKind.Shield);
        RefreshPanel();
    }

    void Flash(string msg) { flashMessage = msg; flashUntil = Time.time + 2.5f; }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null) return;

        if (kb.tabKey.wasPressedThisFrame && !WheelOpen && !AbilityManager.WheelOpen)
            TogglePanel(!IsOpen);

        // --- Hold F = weapon wheel, hold Q = shield wheel ---
        if (!IsOpen && !AbilityManager.WheelOpen)
        {
            if (kb.fKey.wasPressedThisFrame) { fHeld = true; wheelIsShield = false; fPressedAt = Time.unscaledTime; }
            if (kb.qKey.wasPressedThisFrame) { fHeld = true; wheelIsShield = true; fPressedAt = Time.unscaledTime; }
            bool keyHeld = wheelIsShield ? kb.qKey.isPressed : kb.fKey.isPressed;
            if (fHeld && !WheelOpen && keyHeld
                && Time.unscaledTime - fPressedAt > 0.25f)
            {
                OpenWheel(wheelIsShield ? ItemKind.Shield : ItemKind.Weapon);
            }
            if (WheelOpen && mouse != null)
            {
                mouseAccum += mouse.delta.ReadValue().x;
                while (mouseAccum > 60f) { mouseAccum -= 60f; StepWheel(1); }
                while (mouseAccum < -60f) { mouseAccum += 60f; StepWheel(-1); }
            }
            bool keyReleased = wheelIsShield
                ? kb.qKey.wasReleasedThisFrame : kb.fKey.wasReleasedThisFrame;
            if (keyReleased)
            {
                if (WheelOpen) CloseWheel(equip: true);
                else if (!wheelIsShield) AbilityManager.SetSwordMode(); // tap F = sword
                fHeld = false;
            }
        }

        IsBlocking = !IsOpen && EquippedShield != null
                     && mouse != null && mouse.rightButton.isPressed
                     && Cursor.lockState == CursorLockMode.Locked;

        if (equippedText != null)
        {
            string w = EquippedWeapon != null
                ? $"{EquippedWeapon.name}  ({EquippedWeapon.durability}/{EquippedWeapon.maxDurability})"
                : "No weapon";
            string s = EquippedShield != null
                ? $"{EquippedShield.name}  ({EquippedShield.durability}/{EquippedShield.maxDurability})"
                : "No shield";
            string flash = Time.time < flashUntil ? flashMessage + "\n" : "";
            equippedText.text = flash + $"⚔ {w}\n🛡 {s}" + (IsBlocking ? "  BLOCKING" : "");
        }
    }

    void OpenWheel(ItemKind kind)
    {
        wheelKind = kind;
        wheelItems.Clear();
        wheelItems.AddRange(items.FindAll(i => i.kind == kind));
        if (wheelItems.Count == 0) return;
        WheelOpen = true;
        Item equipped = kind == ItemKind.Weapon ? EquippedWeapon : EquippedShield;
        wheelIndex = Mathf.Max(0, wheelItems.IndexOf(equipped));
        mouseAccum = 0f;
        Time.timeScale = 0f; // time stops while choosing
        BuildWheelUI();
        if (wheelPanel != null) wheelPanel.SetActive(true);
        RefreshWheel();
    }

    void StepWheel(int dir)
    {
        if (wheelItems.Count == 0) return;
        // Stop at the ends like a wall — no looping around.
        wheelIndex = Mathf.Clamp(wheelIndex + dir, 0, wheelItems.Count - 1);
        RefreshWheel();
    }

    void CloseWheel(bool equip)
    {
        if (equip && wheelItems.Count > 0)
        {
            if (wheelKind == ItemKind.Weapon) EquippedWeapon = wheelItems[wheelIndex];
            else EquippedShield = wheelItems[wheelIndex];
            Flash($"Equipped {wheelItems[wheelIndex].name}");
        }
        WheelOpen = false;
        Time.timeScale = 1f;
        if (wheelPanel != null) wheelPanel.SetActive(false);
        RefreshPanel();
    }

    void BuildWheelUI()
    {
        if (wheelPanel != null) { RefreshWheelSlots(); return; }
        GameObject canvasObj = new GameObject("Weapon Wheel UI");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        wheelPanel = new GameObject("Weapon Wheel");
        wheelPanel.transform.SetParent(canvasObj.transform, false);
        RectTransform prt = wheelPanel.GetComponent<RectTransform>();
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
        prt.pivot = new Vector2(0.5f, 0.5f);
        prt.sizeDelta = new Vector2(1100, 240);
        RefreshWheelSlots();
    }

    void RefreshWheelSlots()
    {
        foreach (Transform child in wheelPanel.transform) Destroy(child.gameObject);
        wheelSlots.Clear(); wheelLabels.Clear();

        Text title = MakeText(wheelPanel.transform, 30, TextAnchor.MiddleCenter);
        title.text = wheelKind == ItemKind.Weapon
            ? "Weapons — move mouse ◀ ▶, release F to equip"
            : "Shields — move mouse ◀ ▶, release Q to equip";
        Place(title.rectTransform, new Vector2(0, 88), new Vector2(1080, 44));

        for (int i = 0; i < wheelItems.Count; i++)
        {
            GameObject slot = new GameObject("Weapon " + wheelItems[i].name);
            slot.transform.SetParent(wheelPanel.transform, false);
            Image img = slot.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.6f);
            float x = (i - (wheelItems.Count - 1) / 2f) * 272f;
            Place(slot.GetComponent<RectTransform>(), new Vector2(x, -12f), new Vector2(260, 100));
            wheelSlots.Add(img);

            Text label = MakeText(slot.transform, 24, TextAnchor.MiddleCenter);
            label.text = wheelKind == ItemKind.Weapon
                ? $"⚔ {wheelItems[i].name}\nDMG {wheelItems[i].damage}  ({wheelItems[i].durability}/{wheelItems[i].maxDurability})"
                : $"🛡 {wheelItems[i].name}\n({wheelItems[i].durability}/{wheelItems[i].maxDurability})";
            RectTransform lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            wheelLabels.Add(label);
        }
    }

    void RefreshWheel()
    {
        for (int i = 0; i < wheelSlots.Count; i++)
        {
            bool selected = i == wheelIndex;
            wheelSlots[i].color = selected
                ? new Color(0.2f, 0.75f, 0.95f, 0.95f)
                : new Color(0f, 0f, 0f, 0.6f);
            wheelLabels[i].color = selected ? Color.black : Color.white;
        }
    }

    void TogglePanel(bool open)
    {
        IsOpen = open;
        if (panel != null) panel.SetActive(open);
        Time.timeScale = open ? 0f : 1f;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
        if (open) RefreshPanel();
    }

    // ---------- visuals on the hero ----------
    void EnsureGearVisuals()
    {
        if (transform.Find("SwordVisual") == null)
        {
            GameObject sword = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sword.name = "SwordVisual";
            Destroy(sword.GetComponent<Collider>());
            sword.transform.SetParent(transform, false);
            sword.transform.localPosition = new Vector3(0.65f, 0.1f, 0.35f);
            sword.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
            sword.transform.localScale = new Vector3(0.07f, 0.07f, 1.1f);
            sword.GetComponent<Renderer>().material.color = new Color(0.85f, 0.87f, 0.9f);
        }
        if (transform.Find("ShieldVisual") == null)
        {
            GameObject shield = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shield.name = "ShieldVisual";
            Destroy(shield.GetComponent<Collider>());
            shield.transform.SetParent(transform, false);
            shield.transform.localPosition = new Vector3(-0.65f, 0.1f, 0.3f);
            shield.transform.localScale = new Vector3(0.08f, 0.85f, 0.65f);
            shield.GetComponent<Renderer>().material.color = new Color(0.55f, 0.38f, 0.22f);
        }
        Transform existingHitbox = transform.Find("SwordHitbox");
        if (existingHitbox != null)
        {
            existingHitbox.localPosition = new Vector3(0f, 0f, 1.5f);
            SphereCollider existingCol = existingHitbox.GetComponent<SphereCollider>();
            if (existingCol != null) existingCol.radius = 1.5f;
        }
        if (existingHitbox == null)
        {
            GameObject hitbox = new GameObject("SwordHitbox");
            hitbox.transform.SetParent(transform, false);
            hitbox.transform.localPosition = new Vector3(0f, 0f, 1.5f);
            SphereCollider col = hitbox.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.5f;
            hitbox.AddComponent<SwordAttack>();
        }
    }

    // ---------- UI ----------
    void BuildUI()
    {
        GameObject canvasObj = new GameObject("Inventory UI");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        equippedText = MakeText(canvasObj.transform, 22, TextAnchor.LowerLeft);
        RectTransform ert = equippedText.rectTransform;
        ert.anchorMin = ert.anchorMax = new Vector2(0f, 0f);
        ert.pivot = new Vector2(0f, 0f);
        ert.sizeDelta = new Vector2(520, 90);
        ert.anchoredPosition = new Vector2(24, 84);

        panel = new GameObject("Inventory Panel");
        panel.transform.SetParent(canvasObj.transform, false);
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.12f, 0.92f);
        RectTransform prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
        prt.pivot = new Vector2(0.5f, 0.5f);
        prt.sizeDelta = new Vector2(720, 560);
        panel.SetActive(false);
    }

    void RefreshPanel()
    {
        if (panel == null) return;
        foreach (Transform child in panel.transform) Destroy(child.gameObject);

        Text title = MakeText(panel.transform, 34, TextAnchor.MiddleCenter);
        title.text = "Inventory  (Tab to close, click to equip)";
        Place(title.rectTransform, new Vector2(0, 240), new Vector2(700, 50));

        Text hint = MakeText(panel.transform, 20, TextAnchor.MiddleCenter);
        hint.text = "Left Click = swing    Hold F = weapons    Hold Q = shields    Hold R = abilities    Right Mouse = block";
        Place(hint.rectTransform, new Vector2(0, 200), new Vector2(700, 36));

        float y = 140f;
        foreach (Item item in items)
        {
            Item captured = item;
            bool equipped = item == EquippedWeapon || item == EquippedShield;
            GameObject btnObj = new GameObject("Item " + item.name);
            btnObj.transform.SetParent(panel.transform, false);
            Image img = btnObj.AddComponent<Image>();
            img.color = equipped ? new Color(0.2f, 0.75f, 0.95f, 0.95f)
                                 : new Color(1f, 1f, 1f, 0.12f);
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(() => Equip(captured));
            Place(btnObj.GetComponent<RectTransform>(), new Vector2(0, y), new Vector2(620, 54));

            Text label = MakeText(btnObj.transform, 24, TextAnchor.MiddleCenter);
            label.color = equipped ? Color.black : Color.white;
            string stats = item.kind == ItemKind.Weapon
                ? $"DMG {item.damage}   Durability {item.durability}/{item.maxDurability}"
                : $"Durability {item.durability}/{item.maxDurability}";
            label.text = $"{(item.kind == ItemKind.Weapon ? "⚔" : "🛡")} {item.name}   {stats}"
                       + (equipped ? "   EQUIPPED" : "");
            RectTransform lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            y -= 66f;
        }
    }

    static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }

    Text MakeText(Transform parent, int fontSize, TextAnchor align)
    {
        GameObject obj = new GameObject("Text");
        obj.transform.SetParent(parent, false);
        Text text = obj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.alignment = align;
        text.color = Color.white;
        Shadow shadow = obj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(2, -2);
        return text;
    }
}
