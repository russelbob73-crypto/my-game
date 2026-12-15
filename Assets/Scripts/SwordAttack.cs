using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// LEFT CLICK = sword swing, except when the click is doing an ability:
/// Magnet selected with a target in range / holding (grab/release), or
/// Stasis selected (drawing). Damage and durability
/// come from the equipped weapon in Inventory. The hitbox is created
/// automatically by Inventory; enemies need tag "Enemy" + Health.
/// </summary>
public class SwordAttack : MonoBehaviour
{
    public int damage = 1;
    public float swingCooldown = 0.75f;

    private float nextSwingTime;
    private Collider hitbox;
    private Transform swordVisual;
    private Quaternion swordRest;
    private float swingStart = -99f;

    void Start()
    {
        hitbox = GetComponent<Collider>();
        if (hitbox != null)
        {
            hitbox.enabled = false;
            // Never collide with our own body, or spamming swings while
            // moving lets the CharacterController climb its own hitbox.
            CharacterController body = GetComponentInParent<CharacterController>();
            if (body != null) Physics.IgnoreCollision(hitbox, body);
        }
        Transform parent = transform.parent;
        if (parent != null) swordVisual = parent.Find("SwordVisual");
        if (swordVisual != null) swordRest = swordVisual.localRotation;
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || hitbox == null || Inventory.IsOpen
            || Inventory.WheelOpen || AbilityManager.WheelOpen) return;

        // Left click swings, unless it's grabbing/releasing with Magnet
        // or drawing with Stasis.
        AbilityManager abilities = GetComponentInParent<AbilityManager>();
        MagnetAbility magnet = GetComponentInParent<MagnetAbility>();
        bool clickIsAbility = PickupInteractor.Targeting || (AbilityManager.AbilityMode && abilities != null &&
            (abilities.current == AbilityManager.Ability.Stasis
             || (abilities.current == AbilityManager.Ability.Magnet
                 && magnet != null && (magnet.IsHolding || magnet.TargetInRange != null))));

        if (!clickIsAbility && mouse.leftButton.wasPressedThisFrame
            && Cursor.lockState == CursorLockMode.Locked
            && Time.time >= nextSwingTime)
        {
            Inventory inv = GetComponentInParent<Inventory>();
            if (inv != null && inv.EquippedWeapon == null) return; // no sword, no swing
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
