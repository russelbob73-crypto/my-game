using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Two remote bomb types like BOTW: round (rolls downhill) and
/// square (stays where placed). Press B to place, B again to detonate.
/// Create two prefabs: Sphere + Rigidbody + Bomb (round),
/// Cube + Rigidbody + Bomb (square). Drag them into the slots.
/// Attach to Player (needs AbilityManager).
/// </summary>
public class BombAbility : MonoBehaviour
{
    public GameObject roundBombPrefab;
    public GameObject squareBombPrefab;
    public float cooldown = 3f;

    public bool HasActiveBomb => activeBomb != null;
    public float CooldownRemaining => Mathf.Max(0f, nextUseTime - Time.time);

    private AbilityManager abilities;
    private Bomb activeBomb;
    private float nextUseTime;

    void Start() => abilities = GetComponent<AbilityManager>();

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || abilities == null) return;
        bool bombSelected = abilities.current == AbilityManager.Ability.RoundBomb
                         || abilities.current == AbilityManager.Ability.SquareBomb;
        if (!bombSelected || !kb.bKey.wasPressedThisFrame) return;

        if (activeBomb != null)
        {
            activeBomb.Detonate();
            activeBomb = null;
            nextUseTime = Time.time + cooldown;
            return;
        }
        if (Time.time < nextUseTime) return;

        GameObject prefab = abilities.current == AbilityManager.Ability.RoundBomb
            ? roundBombPrefab : squareBombPrefab;
        if (prefab == null) { Debug.LogWarning("Bomb prefab not assigned!"); return; }

        Vector3 spawn = transform.position + transform.forward * 1.2f + Vector3.up * 0.5f;
        activeBomb = Instantiate(prefab, spawn, Quaternion.identity).GetComponent<Bomb>();
    }
}
