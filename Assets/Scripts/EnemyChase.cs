using UnityEngine;

/// <summary>
/// Enemy that notices the player and chases, then attacks on contact.
/// Moves with a CharacterController, so walls, the cliff, the metal box
/// and the player all block it — no phasing through anything.
/// If the player is blocking with a shield and facing the enemy, the
/// hit is blocked (shield loses durability instead of the player
/// losing a heart).
/// Attach to enemy (tag "Enemy") with Health.
/// </summary>
[RequireComponent(typeof(Health))]
public class EnemyChase : MonoBehaviour
{
    public Transform player;
    public float detectionRange = 14f;
    public float attackRange = 1.7f;
    public float moveSpeed = 2.6f;
    public float attackCooldown = 1.2f;
    public int attackDamage = 1;

    private CharacterController controller;
    private float verticalVelocity;
    private float nextAttackTime;

    void Start()
    {
        // Solid body: CharacterController collides with walls/objects/player.
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule != null) Destroy(capsule);
        controller = GetComponent<CharacterController>();
        if (controller == null) controller = gameObject.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.5f;
        controller.center = Vector3.zero;
        if (GetComponent<EnemyAnimator>() == null) gameObject.AddComponent<EnemyAnimator>();

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
    }

    void Update()
    {
        if (player == null || controller == null) return;

        if (controller.isGrounded) verticalVelocity = -2f;
        else verticalVelocity += -20f * Time.deltaTime;

        float dist = Vector3.Distance(transform.position, player.position);
        Vector3 move = Vector3.up * verticalVelocity;

        if (dist <= detectionRange)
        {
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0;
            if (toPlayer.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(toPlayer), 8f * Time.deltaTime);

            if (dist > attackRange)
            {
                move += toPlayer.normalized * moveSpeed;
            }
            else if (Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                Attack();
            }
        }

        controller.Move(move * Time.deltaTime);

        // Never overlap the player.
        Vector3 flat = transform.position - player.position;
        flat.y = 0;
        if (flat.magnitude < 1.1f && flat.sqrMagnitude > 0.0001f)
            controller.Move(flat.normalized * (1.1f - flat.magnitude));
    }

    void Attack()
    {
        Inventory inv = player.GetComponent<Inventory>();
        Vector3 toEnemy = (transform.position - player.position).normalized;
        bool facingEnemy = Vector3.Dot(player.forward, toEnemy) > 0.3f;
        if (inv != null && inv.IsBlocking && facingEnemy)
        {
            inv.DamageShield();
            Debug.Log("Blocked with shield!");
            return;
        }
        player.GetComponent<Health>()?.TakeDamage(attackDamage);
    }
}
