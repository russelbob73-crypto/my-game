using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Picking stuff up: HOLD C and hover your crosshair over an item —
/// a "Pick up" label appears over the object. LEFT CLICK while holding
/// C puts it in your inventory. Nothing teleports in by walking over it.
/// Attach to Player (auto-attached by PlayerController3D).
/// </summary>
public class PickupInteractor : MonoBehaviour
{
    public float range = 13f;

    /// True while C is held and an item is targeted (sword won't swing).
    public static bool Targeting { get; private set; }

    private WeaponPickup target;
    private Text label;
    private Inventory inventory;

    void Start()
    {
        inventory = GetComponent<Inventory>();
        GameObject canvasObj = new GameObject("Pickup Label UI");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 15;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        GameObject textObj = new GameObject("Pick Up Label");
        textObj.transform.SetParent(canvasObj.transform, false);
        label = textObj.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (label.font == null) label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 28;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        Shadow shadow = textObj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(2, -2);
        RectTransform rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(700, 44);
        label.gameObject.SetActive(false);
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        target = null;
        Targeting = false;

        if (kb != null && kb.cKey.isPressed && Camera.main != null
            && !Inventory.IsOpen && !Inventory.WheelOpen && !AbilityManager.WheelOpen)
        {
            Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
            foreach (RaycastHit hit in Physics.SphereCastAll(ray, 0.4f, range))
            {
                WeaponPickup pickup = hit.collider.GetComponentInParent<WeaponPickup>();
                if (pickup == null) continue;
                // Only in front of the player.
                Vector3 toItem = pickup.transform.position - transform.position;
                if (Vector3.Dot(transform.forward, toItem.normalized) < 0.2f) continue;
                target = pickup;
                break;
            }
        }

        if (target != null)
        {
            Targeting = true;
            // Label floats over the object on screen.
            Vector3 screen = Camera.main.WorldToScreenPoint(
                target.transform.position + Vector3.up * 1.1f);
            label.gameObject.SetActive(screen.z > 0);
            label.text = $"Pick up {target.itemName}  (click)";
            label.rectTransform.anchoredPosition = new Vector2(
                (screen.x / Screen.width - 0.5f) * 1920f,
                (screen.y / Screen.height - 0.5f) * 1080f);

            if (mouse != null && mouse.leftButton.wasPressedThisFrame
                && Cursor.lockState == CursorLockMode.Locked && inventory != null)
            {
                target.Collect(inventory);
                target = null;
                Targeting = false;
                label.gameObject.SetActive(false);
            }
        }
        else if (label != null)
        {
            label.gameObject.SetActive(false);
        }
    }
}
