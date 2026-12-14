using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Orbit camera that follows the player. Hold Right Mouse Button and
/// move the mouse to look around; scroll to zoom.
/// Attach to Main Camera, drag Player into Target.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 7f;
    public float minDistance = 3f;
    public float maxDistance = 12f;
    public float height = 2.2f;
    public float sensitivity = 0.18f;

    private float yaw;
    private float pitch = 18f;

    void Start()
    {
        if (target != null) yaw = target.eulerAngles.y;
    }

    void LateUpdate()
    {
        if (target == null) return;
        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * sensitivity;
                pitch -= delta.y * sensitivity;
                pitch = Mathf.Clamp(pitch, -10f, 60f);
            }
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * 0.7f, minDistance, maxDistance);
        }

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + Vector3.up * height;
        transform.position = focus - rot * Vector3.forward * distance;
        transform.LookAt(focus);
    }
}
