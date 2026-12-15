using UnityEngine;

/// <summary>
/// Remote bomb. Attach to a Sphere (round, rolls) or Cube (square, stays put)
/// prefab with Rigidbody + Collider. Detonate() explodes: physics blast,
/// damages enemies, breaks objects tagged "Cracked".
/// </summary>
public class Bomb : MonoBehaviour
{
    public float blastRadius = 5f;
    public float blastForce = 700f;
    public int damage = 2;

    public void Detonate()
    {
        foreach (Collider hit in Physics.OverlapSphere(transform.position, blastRadius))
        {
            if (hit.CompareTag("Cracked"))
            {
                Destroy(hit.gameObject);
                continue;
            }
            Rigidbody rb = hit.GetComponent<Rigidbody>();
            if (rb != null && !hit.CompareTag("Player"))
                rb.AddExplosionForce(blastForce, transform.position, blastRadius, 1f);
            if (hit.CompareTag("Enemy"))
                hit.GetComponent<Health>()?.TakeDamage(damage);
            if (hit.CompareTag("Player"))
            {
                Vector3 shove = (hit.transform.position - transform.position).normalized
                    * 38f + Vector3.up * 24f; // OBLIVION
                hit.GetComponent<Health>()?.TakeDamage(1, shove, true);
            }
        }
        // TODO: explosion particles + sound here
        Destroy(gameObject);
    }
}
