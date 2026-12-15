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

    void Start()
    {
        currentHearts = maxHearts;
        spawnPosition = transform.position;
    }

    public void TakeDamage(int amount)
    {
        currentHearts -= amount;
        Debug.Log($"{gameObject.name} took {amount} damage. Hearts left: {currentHearts}");
        if (currentHearts <= 0)
        {
            onDeath?.Invoke();
            StartCoroutine(DieAndRespawn());
        }
    }

    public void Heal(int amount)
    {
        currentHearts = Mathf.Min(currentHearts + amount, maxHearts);
    }

    IEnumerator DieAndRespawn()
    {
        HumanoidVisual humanoid = GetComponentInChildren<HumanoidVisual>();
        CharacterController cc = GetComponent<CharacterController>();
        EnemyChase chase = GetComponent<EnemyChase>();
        PlayerController3D controller = GetComponent<PlayerController3D>();
        if (chase != null) chase.enabled = false;
        if (controller != null) controller.enabled = false;
        if (cc != null) cc.enabled = false;

        if (humanoid != null)
            humanoid.Ragdoll(-transform.forward * 3f + Vector3.up * 2f);

        if (CompareTag("Player"))
        {
            yield return new WaitForSeconds(1.8f);
            if (humanoid != null) humanoid.ResetRagdoll();
            transform.position = spawnPosition;
            currentHearts = maxHearts;
            if (cc != null) cc.enabled = true;
            if (controller != null) controller.enabled = true;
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
