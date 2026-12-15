using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Simple hearts-style health. Use on player and enemies.
/// </summary>
public class Health : MonoBehaviour
{
    public int maxHearts = 3;
    public int currentHearts;
    public UnityEvent onDeath;

    private Vector3 spawnPosition;
    private bool down; // ragdolled / dead, ignore further hits
    public bool IsDown => down;
    public Transform RagdollBody { get; private set; }

    void Start()
    {
        currentHearts = maxHearts;
        spawnPosition = transform.position;
    }

    public void TakeDamage(int amount) => TakeDamage(amount, Vector3.zero, false);

    /// <summary>Damage with a physical shove: player ragdolls and gets up.</summary>
    public void TakeDamage(int amount, Vector3 impulse, bool knockdown)
    {
        if (down) return;
        currentHearts -= amount;
        Debug.Log($"{gameObject.name} took {amount} damage. Hearts left: {currentHearts}");
        if (currentHearts <= 0)
        {
            onDeath?.Invoke();
            StartCoroutine(DieAndRespawn(impulse));
        }
        else if (knockdown && CompareTag("Player"))
        {
            StartCoroutine(Knockdown(impulse));
        }
    }

    IEnumerator Knockdown(Vector3 impulse)
    {
        down = true;
        HumanoidVisual humanoid = GetComponentInChildren<HumanoidVisual>();
        CharacterController cc = GetComponent<CharacterController>();
        PlayerController3D controller = GetComponent<PlayerController3D>();
        HeroAnimator animator = GetComponent<HeroAnimator>();
        if (controller != null) controller.enabled = false;
        if (animator != null) animator.enabled = false;
        if (cc != null) cc.enabled = false;
        if (humanoid != null) { humanoid.Ragdoll(impulse); RagdollBody = humanoid.hips; }

        yield return new WaitForSeconds(2.5f);

        // Get up where the body landed.
        if (humanoid != null && humanoid.hips != null)
        {
            Vector3 landed = humanoid.hips.position;
            transform.position = new Vector3(landed.x, landed.y + 1.1f, landed.z);
            yield return humanoid.AnimateGetUp(0.9f);
        }
        if (cc != null) cc.enabled = true;
        if (controller != null) controller.enabled = true;
        if (animator != null) animator.enabled = true;
        RagdollBody = null;
        down = false;
    }

    public void Heal(int amount)
    {
        currentHearts = Mathf.Min(currentHearts + amount, maxHearts);
    }

    IEnumerator DieAndRespawn(Vector3 impulse)
    {
        down = true;
        HumanoidVisual humanoid = GetComponentInChildren<HumanoidVisual>();
        CharacterController cc = GetComponent<CharacterController>();
        EnemyChase chase = GetComponent<EnemyChase>();
        PlayerController3D controller = GetComponent<PlayerController3D>();
        if (chase != null) chase.enabled = false;
        if (controller != null) controller.enabled = false;
        if (cc != null) cc.enabled = false;
        // Animators must stop, or they drag the detached corpse to origin.
        HeroAnimator heroAnim = GetComponent<HeroAnimator>();
        if (heroAnim != null) heroAnim.enabled = false;
        EnemyAnimator enemyAnim = GetComponent<EnemyAnimator>();
        if (enemyAnim != null) enemyAnim.enabled = false;

        if (humanoid != null)
            humanoid.Ragdoll(impulse != Vector3.zero
                ? impulse : -transform.forward * 3f + Vector3.up * 2f);
            RagdollBody = humanoid.hips;

        if (CompareTag("Player"))
        {
            yield return new WaitForSeconds(3f);
            // Death is a teleport home: snap, don't float across the map.
            transform.position = spawnPosition;
            if (humanoid != null) humanoid.ResetRagdoll();
            currentHearts = maxHearts;
            if (cc != null) cc.enabled = true;
            if (controller != null) controller.enabled = true;
            if (heroAnim != null) heroAnim.enabled = true;
            RagdollBody = null;
            down = false;
            Debug.Log("You died! Respawned.");
        }
        else
        {
            yield return new WaitForSeconds(5f);
            if (humanoid != null) Destroy(humanoid.gameObject);
            Destroy(gameObject);
        }
    }
}
