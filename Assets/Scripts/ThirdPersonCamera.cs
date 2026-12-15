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

    void LateUpdate()
    {
        if (target == null) return;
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

        Vector3 focus = target.position + Vector3.up * height;

        // Don't go through walls/ceilings: pull in before the first surface.
        // If that squeezes the camera too close (low ceiling), flatten the
        // pitch so it slides down behind the player instead of into the roof.
        float usePitch = smoothedPitch;
        Vector3 desiredDir = Vector3.back;
        float allowed = distance;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            Quaternion rot = Quaternion.Euler(usePitch, smoothedYaw, 0f);
            desiredDir = -(rot * Vector3.forward);
            allowed = distance;
            foreach (RaycastHit hit in Physics.SphereCastAll(focus, 0.35f, desiredDir, distance))
            {
                if (hit.transform == target || hit.transform.IsChildOf(target)) continue;
                if (hit.collider.isTrigger) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(1.1f, hit.distance - 0.25f));
            }
            if (allowed >= 3f || usePitch <= -5f) break;
            usePitch = Mathf.Max(-5f, usePitch - 12f);
        }
        // Zoom in fast when a wall is close, ease back out slowly.
        float distK = 1f - Mathf.Exp(-(allowed < currentDistance ? 18f : 4f) * Time.deltaTime);
        currentDistance = Mathf.Lerp(currentDistance, allowed, distK);

        transform.position = focus + desiredDir * currentDistance;
        transform.LookAt(focus);
    }
}
