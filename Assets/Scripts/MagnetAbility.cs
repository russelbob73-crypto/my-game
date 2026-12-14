using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Magnesis-style magnet: aim at a metal object, press F to grab it,
/// it floats in front of you. Scroll wheel pushes/pulls it, F releases.
/// Metal objects: tag "Metal" + Rigidbody + Collider.
/// Attach to Player (needs AbilityManager).
/// </summary>
public class MagnetAbility : MonoBehaviour
{
    public float range = 18f;
    public float holdDistance = 6f;
    public float minDistance = 3f;
    public float maxDistance = 14f;
    public float moveSpeed = 10f;

    private AbilityManager abilities;
    private Rigidbody held;
    private bool heldWasKinematic;

    void Start() => abilities = GetComponent<AbilityManager>();

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || abilities == null) return;
        if (abilities.current != AbilityManager.Ability.Magnet)
        {
            if (held != null) Release();
            return;
        }

        if (kb.fKey.wasPressedThisFrame)
        {
            if (held != null) Release();
            else TryGrab();
        }

        if (held != null && mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                holdDistance = Mathf.Clamp(holdDistance + Mathf.Sign(scroll), minDistance, maxDistance);
        }
    }

    void FixedUpdate()
    {
        if (held == null) return;
        Vector3 target = Camera.main.transform.position
                       + Camera.main.transform.forward * holdDistance;
        held.MovePosition(Vector3.Lerp(held.position, target, moveSpeed * Time.fixedDeltaTime));
    }

    void TryGrab()
    {
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, range)) return;
        if (!hit.collider.CompareTag("Metal")) return;
        held = hit.collider.GetComponent<Rigidbody>();
        if (held == null) return;
        heldWasKinematic = held.isKinematic;
        held.isKinematic = true;
        holdDistance = Mathf.Clamp(hit.distance, minDistance, maxDistance);
        Debug.Log($"Magnet grabbed {held.gameObject.name}");
    }

    void Release()
    {
        held.isKinematic = heldWasKinematic;
        held = null;
    }
}
