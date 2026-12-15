using UnityEngine;

/// <summary>
/// Walk over it to add a weapon/shield to your inventory.
/// Attach to an object with a trigger Collider.
/// </summary>
public class WeaponPickup : MonoBehaviour
{
    public string itemName = "Knight's Sword";
    public Inventory.ItemKind kind = Inventory.ItemKind.Weapon;
    public int damage = 2;
    public int durability = 30;

    void Update() => transform.Rotate(Vector3.up * 90f * Time.deltaTime, Space.World);

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        Inventory inv = other.GetComponent<Inventory>();
        if (inv == null) return;
        inv.AddItem(new Inventory.Item(itemName, kind, damage, durability));
        Destroy(gameObject);
    }
}
