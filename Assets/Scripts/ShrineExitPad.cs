using UnityEngine;

/// <summary>
/// Glowing pad at the end of the shrine. Step on it and you're
/// teleported back outside the shrine entrance, healed.
/// </summary>
public class ShrineExitPad : MonoBehaviour
{
    public Vector3 exitPosition = new Vector3(24f, 1.1f, 4f);

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        CharacterController controller = other.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        other.transform.position = exitPosition;
        if (controller != null) controller.enabled = true;
        Health health = other.GetComponent<Health>();
        if (health != null) health.Heal(health.maxHearts);
        Debug.Log("Shrine complete — back outside!");
    }
}
