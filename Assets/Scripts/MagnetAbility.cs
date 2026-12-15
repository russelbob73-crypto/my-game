using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Magnesis-style magnet: aim the crosshair at a metal object, CLICK to grab it, click again to let go (F also works).
/// it floats in front of you. Scroll wheel pushes/pulls it, F releases.
/// Metal objects: tag "Metal" + Rigidbody + Collider.
/// Attach to Player (needs AbilityManager).
/// </summary>
public class MagnetAbility : MonoBehaviour
{
    public float range = 26f;
    public float holdDistance = 6f; // metres in FRONT of the player
    public float minDistance = 2.5f; // never closer than this, so it can't pass behind you
    public float maxDistance = 22f;
    public float moveSpeed = 10f;

    private AbilityManager abilities;
    private Rigidbody held;
    private bool heldWasKinematic;
    private GameObject highlighted;
    private Color highlightedOriginal;

    /// Metal object currently aimed at within range (null if none).
    public GameObject TargetInRange { get; private set; }
    public bool AimingAtFrozen { get; private set; }
    public bool IsHolding => held != null;

    void Start() => abilities = GetComponent<AbilityManager>();

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || abilities == null) return;
        if (!AbilityManager.AbilityMode || abilities.current != AbilityManager.Ability.Magnet)
        {
            if (held != null) Release();
            SetTarget(null);
            return;
        }

        SetTarget(held != null ? null : FindTarget());

        bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame
                       && Cursor.lockState == CursorLockMode.Locked;
        if (clicked || kb.fKey.wasPressedThisFrame)
        {
            if (held != null) Release();
            else TryGrab();
        }

        if (held != null && mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                holdDistance = Mathf.Clamp(holdDistance + Mathf.Sign(scroll) * 1.5f, minDistance, maxDistance);
        }
    }

    void FixedUpdate()
    {
        if (held == null) return;
        // On the crosshair ray itself (so the box sits centred in the
        // crosshair), holdDistance metres beyond the player: scrolling
        // back stops in front of you, scrolling forward reaches far.
        float camToPlayer = Vector3.Distance(Camera.main.transform.position, transform.position);
        Vector3 target = Camera.main.transform.position
                       + Camera.main.transform.forward * (camToPlayer + holdDistance);
        // Stopped by the floor (or any surface under it): never sink through.
        Collider heldCol = held.GetComponent<Collider>();
        float halfHeight = heldCol != null ? heldCol.bounds.extents.y : 0.5f;
        float floorY = float.NegativeInfinity;   // highest surface at/below target
        float nearestAbove = float.PositiveInfinity; // if target ended up under a floor
        Vector3 rayStart = new Vector3(target.x, Mathf.Max(target.y, held.position.y) + 30f, target.z);
        foreach (RaycastHit hit in Physics.RaycastAll(rayStart, Vector3.down, 90f))
        {
            if (hit.collider == heldCol) continue;
            if (hit.point.y <= target.y + 0.01f)
                floorY = Mathf.Max(floorY, hit.point.y);
            else
                nearestAbove = Mathf.Min(nearestAbove, hit.point.y);
        }
        if (floorY > float.NegativeInfinity)
            target.y = Mathf.Max(target.y, floorY + halfHeight + 0.02f);
        else if (nearestAbove < float.PositiveInfinity)
            target.y = nearestAbove + halfHeight + 0.02f; // pop back on top of the floor
        Vector3 next = Vector3.Lerp(held.position, target, moveSpeed * Time.fixedDeltaTime);
        next.y = Mathf.Max(next.y, target.y); // never dip below the clamped height

        // Collide with walls, cliff, enemy, player: stop at the surface.
        Vector3 delta = next - held.position;
        if (delta.magnitude > 0.001f && heldCol != null)
        {
            Vector3 half = heldCol.bounds.extents * 0.95f;
            float allowed = delta.magnitude;
            foreach (RaycastHit hit in Physics.BoxCastAll(held.position, half,
                         delta.normalized, held.rotation, delta.magnitude))
            {
                if (hit.collider == heldCol || hit.collider.isTrigger) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(0f, hit.distance - 0.02f));
            }
            next = held.position + delta.normalized * allowed;
            next.y = Mathf.Max(next.y, target.y);
        }
        held.MovePosition(next);
    }

    GameObject FindTarget()
    {
        AimingAtFrozen = false;
        if (Camera.main == null) return null;
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, range)) return null;
        if (!hit.collider.CompareTag("Metal")) return null;
        // Only things IN FRONT of the player, never behind.
        Vector3 toTarget = hit.collider.transform.position - transform.position;
        if (Vector3.Dot(transform.forward, toTarget.normalized) < 0.2f) return null;
        // Can't magnet something that's frozen in Stasis.
        if (hit.collider.GetComponent<StasisFrozen>() != null)
        {
            AimingAtFrozen = true;
            return null;
        }
        return hit.collider.gameObject;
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
        held.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        holdDistance = Mathf.Clamp(Vector3.Distance(transform.position, target.transform.position), minDistance, maxDistance);
        Debug.Log($"Magnet grabbed {held.gameObject.name}");
    }

    void Release()
    {
        held.isKinematic = heldWasKinematic;
        held = null;
    }
}
