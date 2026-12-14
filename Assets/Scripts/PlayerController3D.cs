using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Breath of the Wild-style third-person controller:
/// WASD move (camera-relative), Shift sprint, Space jump,
/// hold Space while falling to glide, walk into a wall + W to climb.
/// Sprinting / climbing / gliding drain stamina.
/// Attach to Player with a CharacterController. Tag player "Player".
/// Camera needs ThirdPersonCamera script.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController3D : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 8.5f;
    public float jumpHeight = 1.6f;
    public float gravity = -20f;
    public float turnSpeed = 12f;

    [Header("Climbing & Gliding")]
    public float climbSpeed = 2.5f;
    public float glideFallSpeed = -2f;
    public float glideForwardSpeed = 8f;
    public LayerMask climbableMask = ~0;   // everything climbable by default

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float stamina;                  // read by StaminaWheel UI
    public float sprintDrain = 18f;
    public float climbDrain = 14f;
    public float glideDrain = 10f;
    public float staminaRegen = 25f;

    private CharacterController controller;
    private Transform cam;
    private float verticalVelocity;
    private bool isClimbing;
    private bool isGliding;
    private float staminaRegenDelay;

    public float Stamina01 => Mathf.Clamp01(stamina / maxStamina);
    public bool IsClimbing => isClimbing;
    public bool IsGliding => isGliding;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        cam = Camera.main.transform;
        stamina = maxStamina;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed) input.y += 1;
        if (kb.sKey.isPressed) input.y -= 1;
        if (kb.dKey.isPressed) input.x += 1;
        if (kb.aKey.isPressed) input.x -= 1;
        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 camForward = cam.forward; camForward.y = 0; camForward.Normalize();
        Vector3 camRight = cam.right; camRight.y = 0; camRight.Normalize();
        Vector3 moveDir = camForward * input.y + camRight * input.x;

        bool grounded = controller.isGrounded;
        bool usingStamina = false;

        // --- Climbing: facing a wall and pressing forward ---
        bool wallAhead = Physics.Raycast(transform.position + Vector3.up,
            transform.forward, 0.9f, climbableMask);
        if (!grounded || (wallAhead && input.y > 0.1f))
        {
            if (wallAhead && input.y > 0.1f && stamina > 0f) isClimbing = true;
        }
        if (grounded && input.y <= 0.1f) isClimbing = false;
        if (stamina <= 0f) isClimbing = false;

        if (isClimbing)
        {
            usingStamina = true;
            stamina -= climbDrain * Time.deltaTime;
            verticalVelocity = 0f;
            Vector3 climbMove = Vector3.up * (input.y * climbSpeed)
                              + transform.right * (input.x * climbSpeed * 0.7f);
            controller.Move(climbMove * Time.deltaTime);

            if (kb.spaceKey.wasPressedThisFrame)   // jump off the wall
            {
                isClimbing = false;
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                controller.Move(-transform.forward * 2f * Time.deltaTime);
            }
            RegenStamina(usingStamina);
            return;
        }

        // --- Gliding: airborne, falling, holding Space ---
        isGliding = !grounded && verticalVelocity < 0f
                    && kb.spaceKey.isPressed && stamina > 0f;

        if (moveDir.sqrMagnitude > 0.01f && !isGliding)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        bool sprinting = kb.leftShiftKey.isPressed && input.sqrMagnitude > 0.01f && stamina > 0f;
        if (sprinting) { usingStamina = true; stamina -= sprintDrain * Time.deltaTime; }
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
            stamina -= glideDrain * Time.deltaTime;
            // Steer the glide with A/D, drift forward
            if (input.x != 0f) transform.Rotate(Vector3.up * input.x * 60f * Time.deltaTime);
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
        stamina = Mathf.Clamp(stamina, 0f, maxStamina);
    }
}
