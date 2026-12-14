using UnityEngine;

/// <summary>
/// Spinning collectible (rupee/gem/coin). Needs a Collider with Is Trigger.
/// </summary>
public class RupeePickup : MonoBehaviour
{
    public int value = 1;

    void Update() => transform.Rotate(Vector3.up * 120f * Time.deltaTime, Space.World);

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        Debug.Log($"Collected {value} rupee(s)!");
        // TODO: add to inventory / UI counter
        Destroy(gameObject);
    }
}
