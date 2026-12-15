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
            if (CompareTag("Player"))
            {
                // Respawn at the start with full hearts.
                currentHearts = maxHearts;
                CharacterController cc = GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                transform.position = spawnPosition;
                if (cc != null) cc.enabled = true;
                Debug.Log("You died! Respawned.");
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    public void Heal(int amount)
    {
        currentHearts = Mathf.Min(currentHearts + amount, maxHearts);
    }
}
