using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Left-click sword swing. Create an empty GameObject "SwordHitbox" as a
/// child of Player, position it in front, add a Sphere Collider (Is Trigger),
/// attach this script. Enemies need tag "Enemy" and a Health component.
/// </summary>
public class SwordAttack : MonoBehaviour
{
    public int damage = 1;
    public float swingCooldown = 0.45f;

    private float nextSwingTime;
    private Collider hitbox;

    void Start()
    {
        hitbox = GetComponent<Collider>();
        if (hitbox != null) hitbox.enabled = false;
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || hitbox == null) return;
        // Don't swing while drawing a Stasis shape
        AbilityManager abilities = GetComponentInParent<AbilityManager>();
        if (abilities != null && (abilities.current == AbilityManager.Ability.Stasis
            || abilities.current == AbilityManager.Ability.Magnet)) return;

        if (mouse.leftButton.wasPressedThisFrame && Time.time >= nextSwingTime)
        {
            nextSwingTime = Time.time + swingCooldown;
            hitbox.enabled = true;
            Invoke(nameof(DisableHitbox), 0.18f);
            // TODO: play swing animation + sound here
        }
    }

    void DisableHitbox() => hitbox.enabled = false;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Enemy")) return;
        other.GetComponent<Health>()?.TakeDamage(damage);
    }
}
