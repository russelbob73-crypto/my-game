using UnityEngine;

/// <summary>
/// Hold C, hover crosshair over it, click to put it in your inventory
/// (see PickupInteractor). Attach to an object with a Collider.
/// </summary>
public class WeaponPickup : MonoBehaviour
{
    public string itemName = "Knight's Sword";
    public Inventory.ItemKind kind = Inventory.ItemKind.Weapon;
    public int damage = 2;
    public int durability = 30;

    void Update() => transform.Rotate(Vector3.up * 90f * Time.deltaTime, Space.World);

    public void Collect(Inventory inv)
    {
        inv.AddItem(new Inventory.Item(itemName, kind, damage, durability));
        Destroy(gameObject);
    }
}
