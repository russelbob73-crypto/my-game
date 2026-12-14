using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Minecraft-style follow camera: stays behind the hero, who turns with
/// mouse X (see PlayerController3D). Mouse Y tilts camera up/down,
/// scroll zooms. Attach to Main Camera, drag Player into Target.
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

        // Behind the hero, using the hero's facing (yaw) + camera pitch
        Quaternion rot = Quaternion.Euler(pitch, target.eulerAngles.y, 0f);
        Vector3 focus = target.position + Vector3.up * height;
        transform.position = focus - rot * Vector3.forward * distance;
        transform.LookAt(focus);
    }
}
