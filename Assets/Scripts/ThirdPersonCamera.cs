using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Minecraft-style follow camera with a little personality: the hero
/// turns instantly with mouse X, the camera follows with a slight delay
/// so movement feels weighty. Mouse Y tilts, scroll zooms. The camera
/// pulls in close instead of clipping through walls (shrines, indoors).
/// Attach to Main Camera, drag Player into Target.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 7f;
    public float minDistance = 3f;
    public float maxDistance = 12f;
    public float height = 2.2f;
    public float sensitivity = 0.12f;

    private float pitch = 18f;
    private float smoothedYaw;
    private float smoothedPitch = 18f;
    private float currentDistance = 7f;
    private bool initialized;
    private bool wasDown;
    private float blendT = 1f;
    private Vector3 blendFromPos;
    private Quaternion blendFromRot;

    void LateUpdate()
    {
        if (target == null) return;
        // Locked in place while the hero ragdolls; resumes when he gets up.
        Health health = target.GetComponent<Health>();
        bool down = health != null && health.IsDown;
        if (down)
        {
            wasDown = true;
            // Cinematic corpse cam: drift above and behind the body,
            // facing the way it's flying, in a slow smooth motion.
            Transform body = health.RagdollBody;
            if (body != null)
            {
                Rigidbody rb = body.GetComponent<Rigidbody>();
                Vector3 vel = rb != null ? rb.linearVelocity : Vector3.zero;
                Vector3 flat = new Vector3(vel.x, 0f, vel.z);
                Vector3 behind = flat.sqrMagnitude > 1f
                    ? -flat.normalized : -body.forward;
                Vector3 desired = body.position + behind * 6.5f + Vector3.up * 4f;
                // Lock onto the body fast; only the angle drifts slowly.
                float posK = 1f - Mathf.Exp(-10f * Time.deltaTime);
                float rotK = 1f - Mathf.Exp(-2.2f * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, desired, posK);
                Quaternion look = Quaternion.LookRotation(
                    (body.position + Vector3.up * 0.5f) - transform.position);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, rotK);
            }
            return;
        }
        if (wasDown)
        {
            // Ease back onto the hero instead of teleporting.
            wasDown = false;
            // Long teleport (death respawn): snap instead of flying home.
            blendT = Vector3.Distance(transform.position, target.position) > 15f ? 1f : 0f;
            blendFromPos = transform.position;
            blendFromRot = transform.rotation;
            smoothedYaw = target.eulerAngles.y;
        }
        var mouse = Mouse.current;
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            pitch -= mouse.delta.ReadValue().y * sensitivity;
            pitch = Mathf.Clamp(pitch, -20f, 65f);
            float scroll = mouse.scroll.ReadValue().y;
            AbilityManager abilities = target.GetComponent<AbilityManager>();
            bool magnetSelected = abilities != null
                && abilities.current == AbilityManager.Ability.Magnet;
            if (!magnetSelected && Mathf.Abs(scroll) > 0.01f)
                distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * 0.7f, minDistance, maxDistance);
        }

        if (!initialized)
        {
            smoothedYaw = target.eulerAngles.y;
            currentDistance = distance;
            initialized = true;
        }

        // Personality: camera yaw/pitch lag a touch behind the hero.
        float yawK = 1f - Mathf.Exp(-7f * Time.deltaTime);
        smoothedYaw = Mathf.LerpAngle(smoothedYaw, target.eulerAngles.y, yawK);
        smoothedPitch = Mathf.Lerp(smoothedPitch, pitch, yawK);

        // Focus at head height, low enough to fit under low ceilings.
        Vector3 focus = target.position + Vector3.up * 0.45f; // chest/head height, fits under ceilings

        // Don't go through walls/ceilings. Try the full distance; if the
        // camera would be inside geometry, step closer, and flatten the
        // pitch so it slides down behind the player under low ceilings.
        float usePitch = smoothedPitch;
        Vector3 desiredDir = Vector3.back;
        float allowed = 1.1f;
        for (int attempt = 0; attempt < 7; attempt++)
        {
            Quaternion rot = Quaternion.Euler(usePitch, smoothedYaw, 0f);
            desiredDir = -(rot * Vector3.forward);
            allowed = FindClearDistance(focus, desiredDir, distance);
            if (allowed >= 3f || usePitch <= -12f) break;
            usePitch = Mathf.Max(-12f, usePitch - 12f);
        }

        // Zoom in fast when a wall is close, ease back out slowly.
        float distK = 1f - Mathf.Exp(-(allowed < currentDistance ? 18f : 4f) * Time.deltaTime);
        currentDistance = Mathf.Lerp(currentDistance, allowed, distK);
        // Hard guarantee: never render from inside geometry.
        if (!IsClear(focus + desiredDir * currentDistance))
            currentDistance = allowed;

        transform.position = focus + desiredDir * currentDistance;
        // Look slightly above the hero so he sits low in frame and the
        // crosshair appears in front of him, not on his back.
        transform.LookAt(focus + Vector3.up * 0.85f);
        if (blendT < 1f)
        {
            blendT = Mathf.Min(1f, blendT + Time.deltaTime / 1.2f);
            float k = Mathf.SmoothStep(0f, 1f, blendT);
            transform.position = Vector3.Lerp(blendFromPos, transform.position, k);
            transform.rotation = Quaternion.Slerp(blendFromRot, transform.rotation, k);
        }
    }

    float FindClearDistance(Vector3 focus, Vector3 dir, float maxDist)
    {
        float allowed = maxDist;
        foreach (RaycastHit hit in Physics.SphereCastAll(focus, 0.35f, dir, maxDist))
        {
            if (hit.transform == target || hit.transform.IsChildOf(target)) continue;
            if (hit.collider.isTrigger) continue;
            allowed = Mathf.Min(allowed, Mathf.Max(1.1f, hit.distance - 0.25f));
        }
        // SphereCast misses geometry the origin starts inside, so also
        // step in until the camera position itself is clear.
        while (allowed > 1.1f && !IsClear(focus + dir * allowed))
            allowed -= 0.25f;
        return Mathf.Max(1.1f, allowed);
    }

    bool IsClear(Vector3 pos)
    {
        foreach (Collider col in Physics.OverlapSphere(pos, 0.32f))
        {
            if (col.transform == target || col.transform.IsChildOf(target)) continue;
            if (col.isTrigger) continue;
            return false;
        }
        return true;
    }
}
