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

    void Start() => currentHearts = maxHearts;

    public void TakeDamage(int amount)
    {
        currentHearts -= amount;
        Debug.Log($"{gameObject.name} took {amount} damage. Hearts left: {currentHearts}");
        if (currentHearts <= 0)
        {
            onDeath?.Invoke();
            Destroy(gameObject);
        }
    }

    public void Heal(int amount)
    {
        currentHearts = Mathf.Min(currentHearts + amount, maxHearts);
    }
}
