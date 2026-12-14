using UnityEngine;

/// <summary>
/// Enemy that notices the player and chases, then attacks on contact.
/// Attach to enemy (tag "Enemy") with a Collider and Health.
/// Drag Player into the Player slot, or leave empty to auto-find by tag.
/// </summary>
public class EnemyChase : MonoBehaviour
{
    public Transform player;
    public float detectionRange = 10f;
    public float attackRange = 1.6f;
    public float moveSpeed = 2.6f;
    public float attackCooldown = 1.2f;

    private float nextAttackTime;

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
    }

    void Update()
    {
        if (player == null) return;
        float dist = Vector3.Distance(transform.position, player.position);
        if (dist > detectionRange) return;

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0;
        if (toPlayer.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(toPlayer), 8f * Time.deltaTime);

        if (dist > attackRange)
        {
            transform.position += toPlayer.normalized * moveSpeed * Time.deltaTime;
        }
        else if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            player.GetComponent<Health>()?.TakeDamage(1);
            // TODO: play attack animation here
        }
    }
}
