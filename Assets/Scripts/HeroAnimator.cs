using UnityEngine;

/// <summary>
/// Procedural animation for the capsule hero (no model needed):
/// run bob + lean, idle breathing, jump stretch, fall pose, glide tilt,
/// climb sway, shield raises when blocking. Animates a visual child so
/// movement/camera are untouched. Auto-attached by PlayerController3D.
/// </summary>
public class HeroAnimator : MonoBehaviour
{
    private Transform visual;
    private HumanoidVisual humanoid;
    private Transform shieldVisual;
    private Vector3 shieldRest;
    private PlayerController3D player;
    private CharacterController controller;
    private Inventory inventory;
    private Vector3 lastPos;
    private float bobPhase;
    private float lean;

    void Start()
    {
        player = GetComponent<PlayerController3D>();
        controller = GetComponent<CharacterController>();
        inventory = GetComponent<Inventory>();
        lastPos = transform.position;

        // Hide the capsule, build a humanoid hero instead.
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;
        humanoid = HumanoidVisual.Build(transform,
            new Color(0.2f, 0.55f, 0.35f),   // green tunic
            new Color(0.45f, 0.35f, 0.25f),  // brown pants
            new Color(0.95f, 0.76f, 0.6f));  // skin
        visual = humanoid.transform;

        shieldVisual = transform.Find("ShieldVisual");
        if (shieldVisual != null) shieldRest = shieldVisual.localPosition;
    }

    void Update()
    {
        if (visual == null) return;
        float dt = Time.deltaTime;
        Vector3 vel = dt > 0 ? (transform.position - lastPos) / dt : Vector3.zero;
        lastPos = transform.position;
        float speed = new Vector3(vel.x, 0, vel.z).magnitude;
        bool grounded = controller != null && controller.isGrounded;

        Vector3 targetPos = Vector3.zero;
        Vector3 targetEuler = Vector3.zero;
        Vector3 targetScale = Vector3.one;

        if (player != null && player.IsGliding)
        {
            targetEuler = new Vector3(38f, 0f, Mathf.Sin(Time.time * 3f) * 6f);
            targetPos = Vector3.up * Mathf.Sin(Time.time * 4f) * 0.06f;
        }
        else if (player != null && player.IsClimbing)
        {
            bobPhase += dt * 7f;
            targetPos = new Vector3(Mathf.Sin(bobPhase) * 0.09f, Mathf.Abs(Mathf.Sin(bobPhase)) * 0.07f, 0.12f);
            targetEuler = new Vector3(-8f, 0f, Mathf.Sin(bobPhase) * 7f);
        }
        else if (!grounded)
        {
            if (vel.y > 1f) { targetScale = new Vector3(0.92f, 1.12f, 0.92f); targetEuler = new Vector3(-6f, 0f, 0f); }
            else { targetScale = new Vector3(1.05f, 0.96f, 1.05f); targetEuler = new Vector3(10f, 0f, 0f); }
        }
        else if (speed > 0.4f)
        {
            bobPhase += dt * (4f + speed * 1.6f);
            float bob = Mathf.Abs(Mathf.Sin(bobPhase)) * 0.11f;
            targetPos = Vector3.up * bob;
            lean = Mathf.Lerp(lean, Mathf.Clamp(speed * 1.6f, 0f, 15f), dt * 8f);
            targetEuler = new Vector3(lean, 0f, Mathf.Sin(bobPhase) * 4f);
            targetScale = new Vector3(1f, 1f - bob * 0.35f, 1f);
        }
        else
        {
            lean = Mathf.Lerp(lean, 0f, dt * 8f);
            float breathe = Mathf.Sin(Time.time * 2.2f) * 0.015f;
            targetScale = new Vector3(1f + breathe, 1f - breathe, 1f + breathe);
        }

        float k = 1f - Mathf.Exp(-14f * dt);
        visual.localPosition = Vector3.Lerp(visual.localPosition, targetPos, k);
        visual.localRotation = Quaternion.Slerp(visual.localRotation,
            Quaternion.Euler(targetEuler), k);
        visual.localScale = Vector3.Lerp(visual.localScale, targetScale, k);

        PoseLimbs(speed, grounded, dt);

        // Shield raises in front when blocking.
        if (shieldVisual != null)
        {
            bool blocking = inventory != null && inventory.IsBlocking;
            Vector3 shieldTarget = blocking
                ? new Vector3(-0.25f, 0.15f, 0.75f) : shieldRest;
            shieldVisual.localPosition = Vector3.Lerp(
                shieldVisual.localPosition, shieldTarget, k);
            // Turn the shield to face forward when raised (it rests sideways).
            Quaternion shieldRot = blocking
                ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            shieldVisual.localRotation = Quaternion.Slerp(
                shieldVisual.localRotation, shieldRot, k);
        }
    }

    void PoseLimbs(float speed, bool grounded, float dt)
    {
        if (humanoid == null || humanoid.IsRagdoll) return;
        float swing = 0f;
        Quaternion armL = Quaternion.identity, armR = Quaternion.identity;
        Quaternion legL = Quaternion.identity, legR = Quaternion.identity;

        if (player != null && player.IsGliding)
        {
            armL = Quaternion.Euler(0f, 0f, 75f);
            armR = Quaternion.Euler(0f, 0f, -75f);
            legL = Quaternion.Euler(12f, 0f, 6f);
            legR = Quaternion.Euler(12f, 0f, -6f);
        }
        else if (player != null && player.IsClimbing)
        {
            swing = Mathf.Sin(bobPhase) * 55f;
            armL = Quaternion.Euler(-160f + swing, 0f, 12f);
            armR = Quaternion.Euler(-160f - swing, 0f, -12f);
            legL = Quaternion.Euler(-40f - swing * 0.6f, 0f, 0f);
            legR = Quaternion.Euler(-40f + swing * 0.6f, 0f, 0f);
        }
        else if (!grounded)
        {
            armL = Quaternion.Euler(-35f, 0f, 35f);
            armR = Quaternion.Euler(-35f, 0f, -35f);
            legL = Quaternion.Euler(-25f, 0f, 0f);
            legR = Quaternion.Euler(18f, 0f, 0f);
        }
        else if (speed > 0.4f)
        {
            swing = Mathf.Sin(bobPhase) * Mathf.Clamp(speed * 9f, 18f, 55f);
            armL = Quaternion.Euler(swing, 0f, 6f);
            armR = Quaternion.Euler(-swing, 0f, -6f);
            legL = Quaternion.Euler(-swing, 0f, 0f);
            legR = Quaternion.Euler(swing, 0f, 0f);
        }
        else
        {
            float sway = Mathf.Sin(Time.time * 2.2f) * 4f;
            armL = Quaternion.Euler(sway, 0f, 5f);
            armR = Quaternion.Euler(-sway, 0f, -5f);
        }

        if (inventory != null && inventory.IsBlocking)
            armL = Quaternion.Euler(-75f, 0f, 10f); // shield arm up

        float k = 1f - Mathf.Exp(-16f * dt);
        humanoid.armL.localRotation = Quaternion.Slerp(humanoid.armL.localRotation, armL, k);
        humanoid.armR.localRotation = Quaternion.Slerp(humanoid.armR.localRotation, armR, k);
        humanoid.legL.localRotation = Quaternion.Slerp(humanoid.legL.localRotation, legL, k);
        humanoid.legR.localRotation = Quaternion.Slerp(humanoid.legR.localRotation, legR, k);
    }
}
