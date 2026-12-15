using UnityEngine;

/// <summary>
/// A rolling shrine boulder. Hurts the player once on contact, then
/// breaks apart. Cleans itself up after reaching the bottom of the
/// ramp or living too long. Stasis can freeze it mid-roll like any
/// other inanimate rigidbody.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ShrineBoulder : MonoBehaviour
{
    public int damage = 1;
    public float despawnZ = 20.4f;
    public float maxLifetime = 14f;

    private float bornAt;

    void Start() => bornAt = Time.time;

    void Update()
    {
        if (transform.position.z < despawnZ || Time.time - bornAt > maxLifetime)
            Destroy(gameObject);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;
        Vector3 shove = collision.relativeVelocity.normalized * -11f + Vector3.up * 5f;
        collision.gameObject.GetComponent<Health>()?.TakeDamage(damage, shove, true);
        Destroy(gameObject);
    }
}
