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
    private GameObject highlighted;
    private Color highlightedOriginal;

    /// Metal object currently aimed at within range (null if none).
    public GameObject TargetInRange { get; private set; }
    public bool IsHolding => held != null;

    void Start() => abilities = GetComponent<AbilityManager>();

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || abilities == null) return;
        if (abilities.current != AbilityManager.Ability.Magnet)
        {
            if (held != null) Release();
            SetTarget(null);
            return;
        }

        SetTarget(held != null ? null : FindTarget());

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

    GameObject FindTarget()
    {
        if (Camera.main == null) return null;
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, range)) return null;
        return hit.collider.CompareTag("Metal") ? hit.collider.gameObject : null;
    }

    void SetTarget(GameObject target)
    {
        TargetInRange = target;
        if (highlighted == target) return;
        if (highlighted != null)
        {
            Renderer old = highlighted.GetComponent<Renderer>();
            if (old != null) old.material.color = highlightedOriginal;
        }
        highlighted = target;
        if (highlighted != null)
        {
            Renderer rend = highlighted.GetComponent<Renderer>();
            if (rend != null)
            {
                highlightedOriginal = rend.material.color;
                rend.material.color = new Color(1f, 0.85f, 0.2f); // glowing gold = in range
            }
        }
    }

    void TryGrab()
    {
        GameObject target = FindTarget();
        if (target == null) return;
        held = target.GetComponent<Rigidbody>();
        if (held == null) return;
        heldWasKinematic = held.isKinematic;
        held.isKinematic = true;
        holdDistance = Mathf.Clamp(Vector3.Distance(Camera.main.transform.position, target.transform.position), minDistance, maxDistance);
        Debug.Log($"Magnet grabbed {held.gameObject.name}");
    }

    void Release()
    {
        held.isKinematic = heldWasKinematic;
        held = null;
    }
}
