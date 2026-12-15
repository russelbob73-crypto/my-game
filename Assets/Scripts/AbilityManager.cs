using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Abilities: Magnet, Stasis (draw), Round Bomb, Square Bomb.
/// TAP R = switch to abilities (click uses the ability).
/// TAP F = switch back to sword (click swings).
/// HOLD R: time stops, move mouse left/right to choose, release R to equip
/// (BOTW-style quick select). Number keys 1-4 still work as shortcuts.
/// Attach to Player.
/// </summary>
public class AbilityManager : MonoBehaviour
{
    public enum Ability { Magnet, Stasis, RoundBomb, SquareBomb }
    public Ability current = Ability.Magnet;
    public Text abilityText;

    public static bool WheelOpen { get; private set; }
    /// True = click uses ability, False = click swings sword.
    public static bool AbilityMode { get; private set; }
    public static void SetSwordMode() => AbilityMode = false;

    private static readonly string[] Names =
        { "Magnet", "Stasis", "Round Bomb", "Square Bomb" };

    private int wheelIndex;
    private float rPressedAt = -99f;
    private bool rHeld;
    private float mouseAccum;
    private GameObject wheelPanel;
    private Image[] wheelSlots = new Image[4];
    private Text[] wheelLabels = new Text[4];

    void Start() => BuildWheelUI();

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || Inventory.IsOpen) return;

        if (!WheelOpen)
        {
            if (kb.digit1Key.wasPressedThisFrame) current = Ability.Magnet;
            if (kb.digit2Key.wasPressedThisFrame) current = Ability.Stasis;
            if (kb.digit3Key.wasPressedThisFrame) current = Ability.RoundBomb;
            if (kb.digit4Key.wasPressedThisFrame) current = Ability.SquareBomb;
        }

        if (kb.rKey.wasPressedThisFrame && !Inventory.WheelOpen)
        {
            rHeld = true;
            rPressedAt = Time.unscaledTime;
        }
        if (rHeld && !WheelOpen && kb.rKey.isPressed
            && Time.unscaledTime - rPressedAt > 0.25f && !Inventory.WheelOpen)
        {
            WheelOpen = true;
            wheelIndex = (int)current;
            mouseAccum = 0f;
            Time.timeScale = 0f; // time stops while choosing
            BuildWheelUI(); // rebuild fresh so it always shows
            if (wheelPanel != null) wheelPanel.SetActive(true);
            RefreshWheel();
        }

        if (WheelOpen && mouse != null)
        {
            mouseAccum += mouse.delta.ReadValue().x;
            while (mouseAccum > 60f) { mouseAccum -= 60f; Step(1); }
            while (mouseAccum < -60f) { mouseAccum += 60f; Step(-1); }
        }

        if (kb.rKey.wasReleasedThisFrame)
        {
            if (WheelOpen)
            {
                current = (Ability)wheelIndex;
                WheelOpen = false;
                Time.timeScale = 1f;
                if (wheelPanel != null) wheelPanel.SetActive(false);
            }
            AbilityMode = true; // tap or wheel: abilities active
            rHeld = false;
        }

        if (abilityText != null)
            abilityText.text = current switch
            {
                Ability.Magnet => "Magnet (click: grab/release metal)",
                Ability.Stasis => "Stasis (hold Left Mouse: draw with crosshair, release: freeze)",
                Ability.RoundBomb => "Round Bomb (B: place, B again: detonate)",
                _ => "Square Bomb (B: place, B again: detonate)",
            };
    }

    void Step(int dir)
    {
        // Stop at the ends like a wall — no looping around.
        wheelIndex = Mathf.Clamp(wheelIndex + dir, 0, Names.Length - 1);
        RefreshWheel();
    }

    void RefreshWheel()
    {
        for (int i = 0; i < 4; i++)
        {
            bool selected = i == wheelIndex;
            if (wheelSlots[i] != null)
                wheelSlots[i].color = selected
                    ? new Color(0.2f, 0.75f, 0.95f, 0.95f)
                    : new Color(0f, 0f, 0f, 0.6f);
            if (wheelLabels[i] != null)
                wheelLabels[i].color = selected ? Color.black : Color.white;
        }
    }

    void BuildWheelUI()
    {
        if (wheelPanel != null)
        {
            // Reuse existing UI; just make sure it's visible and on top.
            Canvas existing = wheelPanel.GetComponentInParent<Canvas>(true);
            if (existing != null) { existing.enabled = true; existing.sortingOrder = 30; }
            return;
        }
        GameObject canvasObj = new GameObject("Ability Wheel UI");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        wheelPanel = new GameObject("Ability Wheel");
        wheelPanel.transform.SetParent(canvasObj.transform, false);
        Image panelBg = wheelPanel.AddComponent<Image>();
        panelBg.color = new Color(0.05f, 0.08f, 0.12f, 0.85f);
        RectTransform prt = wheelPanel.GetComponent<RectTransform>();
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
        prt.pivot = new Vector2(0.5f, 0.5f);
        prt.sizeDelta = new Vector2(1100, 240);

        Text title = MakeText(wheelPanel.transform, 30);
        title.text = "Abilities — move mouse ◀ ▶, release R to equip";
        Place(title.rectTransform, new Vector2(0, 88), new Vector2(1080, 44));

        for (int i = 0; i < 4; i++)
        {
            GameObject slot = new GameObject("Ability " + Names[i]);
            slot.transform.SetParent(wheelPanel.transform, false);
            Image img = slot.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.6f);
            Place(slot.GetComponent<RectTransform>(),
                new Vector2((i - 1.5f) * 272f, -12f), new Vector2(260, 100));
            wheelSlots[i] = img;

            Text label = MakeText(slot.transform, 24);
            label.text = Names[i];
            RectTransform lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            wheelLabels[i] = label;
        }
        wheelPanel.SetActive(false);
    }

    static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }

    Text MakeText(Transform parent, int fontSize)
    {
        GameObject obj = new GameObject("Text");
        obj.transform.SetParent(parent, false);
        Text text = obj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        Shadow shadow = obj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(2, -2);
        return text;
    }
}
