using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// F = sword swing (left click is for abilities). Damage and durability
/// come from the equipped weapon in Inventory. The hitbox is created
/// automatically by Inventory; enemies need tag "Enemy" + Health.
/// </summary>
public class SwordAttack : MonoBehaviour
{
    public int damage = 1;
    public float swingCooldown = 0.45f;

    private float nextSwingTime;
    private Collider hitbox;
    private Transform swordVisual;
    private Quaternion swordRest;
    private float swingStart = -99f;

    void Start()
    {
        hitbox = GetComponent<Collider>();
        if (hitbox != null) hitbox.enabled = false;
        Transform parent = transform.parent;
        if (parent != null) swordVisual = parent.Find("SwordVisual");
        if (swordVisual != null) swordRest = swordVisual.localRotation;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || hitbox == null || Inventory.IsOpen) return;

        if (Inventory.SwingQueued && Time.time >= nextSwingTime)
        {
            Inventory inv = GetComponentInParent<Inventory>();
            if (inv != null && inv.EquippedWeapon == null) return; // no sword, no swing
            Inventory.ConsumeSwing();
            nextSwingTime = Time.time + swingCooldown;
            swingStart = Time.time;
            hitbox.enabled = true;
            Invoke(nameof(DisableHitbox), 0.18f);
        }

        // Swing animation: sweep the sword visual across.
        if (swordVisual != null)
        {
            float t = (Time.time - swingStart) / 0.25f;
            if (t < 1f)
                swordVisual.localRotation = swordRest
                    * Quaternion.Euler(0f, Mathf.Lerp(-80f, 80f, t), 0f);
            else
                swordVisual.localRotation = swordRest;
        }
    }

    void DisableHitbox() => hitbox.enabled = false;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Enemy")) return;
        Inventory inv = GetComponentInParent<Inventory>();
        int dmg = inv != null && inv.EquippedWeapon != null
            ? inv.EquippedWeapon.damage : damage;
        other.GetComponent<Health>()?.TakeDamage(dmg);
        inv?.DamageWeapon();
    }
}
