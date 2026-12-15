using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Minecraft-style third-person controller:
/// MOUSE controls which way you face (cursor locks when you click the game),
/// W = forward relative to facing, S = back, A/D = strafe left/right.
/// Shift sprint, Space jump, hold Space falling = glide,
/// walk into wall + W = climb. Sprint/climb/glide drain stamina.
/// Stasis is drawn with the crosshair: hold Left Mouse and sweep your aim.
/// Attach to Player with CharacterController. Tag "Player".
/// Camera needs ThirdPersonCamera (mouse Y controls camera pitch).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController3D : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 8.5f;
    public float jumpHeight = 1.6f;
    public float gravity = -20f;
    public float mouseSensitivity = 0.12f;

    [Header("Climbing & Gliding")]
    public float climbSpeed = 2.5f;
    public float glideFallSpeed = -2f;
    public float glideForwardSpeed = 8f;
    public LayerMask climbableMask = ~0;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float stamina;
    public float sprintDrain = 18f;
    public float climbDrain = 14f;
    public float glideDrain = 10f;
    public float staminaRegen = 25f;

    private CharacterController controller;
    private AbilityManager abilities;
    private float verticalVelocity;
    private bool isClimbing;
    private bool isMantling;
    private float mantleTimer;
    private bool isGliding;
    private float staminaRegenDelay;
    private bool staminaExhausted;

    public float Stamina01 => Mathf.Clamp01(stamina / maxStamina);
    public bool IsClimbing => isClimbing;
    public bool IsGliding => isGliding;
    public bool StaminaExhausted => staminaExhausted;
    public bool CanUseStamina => !staminaExhausted && stamina > 0f;

    /// Drain stamina over time (per-second rate). Returns false when
    /// exhausted: hitting zero locks stamina out until it fully recharges.
    public bool SpendStamina(float perSecond, float deltaTime)
    {
        if (staminaExhausted) return false;
        stamina -= perSecond * deltaTime;
        staminaRegenDelay = 0.8f;
        if (stamina <= 0f)
        {
            stamina = 0f;
            staminaExhausted = true;
            return false;
        }
        return true;
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        abilities = GetComponent<AbilityManager>();
        stamina = maxStamina;
        if (GetComponent<GameHUD>() == null) gameObject.AddComponent<GameHUD>();
        if (GetComponent<Inventory>() == null) gameObject.AddComponent<Inventory>();
        if (GetComponent<PickupInteractor>() == null) gameObject.AddComponent<PickupInteractor>();
        if (GetComponent<HeroAnimator>() == null) gameObject.AddComponent<HeroAnimator>();
        LockCursor(true);
    }

    void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null || Inventory.IsOpen || Inventory.WheelOpen || AbilityManager.WheelOpen) return;

        // Cursor stays locked always: Stasis is drawn with the crosshair.
        if (mouse.leftButton.wasPressedThisFrame
            && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);

        // --- Mouse look: mouse X turns the hero ---
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            float mouseX = mouse.delta.ReadValue().x * mouseSensitivity;
            transform.Rotate(Vector3.up * mouseX);
        }

        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed) input.y += 1;
        if (kb.sKey.isPressed) input.y -= 1;
        if (kb.dKey.isPressed) input.x += 1;
        if (kb.aKey.isPressed) input.x -= 1;
        input = Vector2.ClampMagnitude(input, 1f);

        // Minecraft movement: W is where YOU face, A/D strafe sideways
        Vector3 moveDir = transform.forward * input.y + transform.right * input.x;

        bool grounded = controller.isGrounded;
        bool usingStamina = false;

        // Wall ahead? Ignore our own colliders (sword hitbox!) or spamming
        // swings while moving makes us climb our own hitbox and fly.
        bool wallAhead = false;
        foreach (RaycastHit hit in Physics.RaycastAll(transform.position + Vector3.up,
                     transform.forward, 0.9f, climbableMask))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (hit.collider.isTrigger) continue;
            if (hit.collider.CompareTag("Unclimbable")) continue; // shrine walls etc.
            wallAhead = true;
            break;
        }
        if (wallAhead && input.y > 0.1f && CanUseStamina) isClimbing = true;
        if (grounded && input.y <= 0.1f) isClimbing = false;
        if (!CanUseStamina) isClimbing = false;

        // Reached the top: the wall ended, so mantle up onto the ledge
        // instead of climbing into the sky forever.
        if (isClimbing && !wallAhead && input.y > 0.1f)
        {
            isClimbing = false;
            isMantling = true;
            mantleTimer = 0.45f;
        }
        if (isMantling)
        {
            mantleTimer -= Time.deltaTime;
            Vector3 mantleMove = transform.forward * 3.2f + Vector3.up * 4.6f;
            controller.Move(mantleMove * Time.deltaTime);
            if (mantleTimer <= 0f) { isMantling = false; verticalVelocity = -2f; }
            RegenStamina(false);
            return;
        }

        if (isClimbing)
        {
            usingStamina = true;
            SpendStamina(climbDrain, Time.deltaTime);
            verticalVelocity = 0f;
            Vector3 climbMove = Vector3.up * (input.y * climbSpeed)
                              + transform.right * (input.x * climbSpeed * 0.7f);
            controller.Move(climbMove * Time.deltaTime);
            if (kb.spaceKey.wasPressedThisFrame)
            {
                isClimbing = false;
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                controller.Move(-transform.forward * 2f * Time.deltaTime);
            }
            RegenStamina(usingStamina);
            return;
        }

        isGliding = !grounded && verticalVelocity < 0f
                    && kb.spaceKey.isPressed && CanUseStamina;

        bool sprinting = kb.leftShiftKey.isPressed && input.y > 0.1f && CanUseStamina;
        if (sprinting) { usingStamina = true; SpendStamina(sprintDrain, Time.deltaTime); }
        float speed = sprinting ? sprintSpeed : walkSpeed;

        if (grounded)
        {
            verticalVelocity = -2f;
            if (kb.spaceKey.wasPressedThisFrame)
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        Vector3 velocity;
        if (isGliding)
        {
            usingStamina = true;
            SpendStamina(glideDrain, Time.deltaTime);
            velocity = transform.forward * glideForwardSpeed + Vector3.up * glideFallSpeed;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
            velocity = moveDir * speed + Vector3.up * verticalVelocity;
        }

        controller.Move(velocity * Time.deltaTime);
        RegenStamina(usingStamina);
    }

    void RegenStamina(bool usingStamina)
    {
        if (usingStamina) { staminaRegenDelay = 0.8f; return; }
        staminaRegenDelay -= Time.deltaTime;
        if (staminaRegenDelay <= 0f)
            stamina = Mathf.Min(stamina + staminaRegen * Time.deltaTime, maxStamina);
        if (staminaExhausted && stamina >= maxStamina) staminaExhausted = false;
        stamina = Mathf.Clamp(stamina, 0f, maxStamina);
    }
}
