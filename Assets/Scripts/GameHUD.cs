using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// On-screen HUD, built in code so there's nothing to wire up by hand:
/// health bar + hearts (top-left), stamina bar under it, ability slots
/// (bottom-center, selected one highlighted), and a center prompt that
/// tells you what the selected ability will do right now — including
/// when a metal object is in Magnet range.
/// Attach to Player (Plateau Builder does this automatically).
/// </summary>
public class GameHUD : MonoBehaviour
{
    private PlayerController3D player;
    private Health health;
    private AbilityManager abilities;
    private MagnetAbility magnet;
    private BombAbility bombs;
    private StasisDrawAbility stasis;

    private Image healthFill;
    private Text heartsText;
    private Image staminaFill;
    private Text promptText;
    private Image[] slotBackgrounds = new Image[4];
    private Text[] slotLabels = new Text[4];

    private static readonly string[] SlotNames =
        { "1  Magnet", "2  Stasis", "3  Round Bomb", "4  Square Bomb" };

    void Start()
    {
        player = GetComponent<PlayerController3D>();
        health = GetComponent<Health>();
        abilities = GetComponent<AbilityManager>();
        magnet = GetComponent<MagnetAbility>();
        bombs = GetComponent<BombAbility>();
        stasis = GetComponent<StasisDrawAbility>();
        BuildUI();
    }

    void Update()
    {
        if (health != null && health.maxHearts > 0)
        {
            SetBar(healthFill, (float)health.currentHearts / health.maxHearts);
            heartsText.text = new string('♥', Mathf.Max(0, health.currentHearts))
                            + new string('♡', Mathf.Max(0, health.maxHearts - health.currentHearts));
        }

        if (player != null)
        {
            SetBar(staminaFill, player.Stamina01);
            staminaFill.color = player.StaminaExhausted
                ? new Color(0.55f, 0.15f, 0.15f)
                : player.Stamina01 < 0.25f
                    ? new Color(0.95f, 0.3f, 0.25f)
                    : new Color(0.35f, 0.9f, 0.4f);
        }

        if (abilities != null)
        {
            int selected = (int)abilities.current;
            for (int i = 0; i < 4; i++)
            {
                bool active = i == selected;
                slotBackgrounds[i].color = active
                    ? new Color(0.2f, 0.75f, 0.95f, 0.95f)
                    : new Color(0f, 0f, 0f, 0.55f);
                slotLabels[i].color = active ? Color.black : Color.white;
            }
            promptText.text = PromptFor(abilities.current);
        }
    }

    string PromptFor(AbilityManager.Ability ability)
    {
        switch (ability)
        {
            case AbilityManager.Ability.Magnet:
                if (magnet != null && magnet.IsHolding)
                    return "Magnet: holding — click to release, scroll push/pull";
                if (magnet != null && magnet.TargetInRange != null)
                    return $"Magnet: {magnet.TargetInRange.name} in range — click to grab";
                return magnet != null && magnet.AimingAtFrozen
                    ? "Magnet: that object is frozen in Stasis"
                    : "Magnet: aim at a metal object in front of you";
            case AbilityManager.Ability.Stasis:
                if (stasis != null && stasis.IsDrawing)
                    return "Bullet time! Sweep the crosshair over objects, release to freeze";
                if (stasis != null && Time.time - stasis.LastFreezeTime < 2.5f)
                    return stasis.LastFreezeCount > 0
                        ? $"Stasis froze {stasis.LastFreezeCount} object(s)!"
                        : "Stasis: nothing in the drawing — circle an object";
                if (stasis != null && stasis.CooldownRemaining > 0f)
                    return $"Stasis recharging… {stasis.CooldownRemaining:0.0}s";
                return "Stasis: hold Left Mouse and draw with the crosshair, release to freeze";
            default:
                if (bombs != null && bombs.HasActiveBomb)
                    return "Bomb out — B to detonate!";
                if (bombs != null && bombs.CooldownRemaining > 0f)
                    return $"Bomb recharging… {bombs.CooldownRemaining:0.0}s";
                return "B to place bomb";
        }
    }

    // ---------- UI construction ----------

    void BuildUI()
    {
        GameObject canvasObj = new GameObject("Game HUD");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // Health bar + hearts, top-left
        MakeBar(canvasObj.transform, new Vector2(24, -24), new Vector2(280, 26),
            new Color(0.9f, 0.2f, 0.25f), out healthFill);
        heartsText = MakeText(canvasObj.transform, new Vector2(24, -54),
            new Vector2(280, 34), 28, TextAnchor.MiddleLeft);
        heartsText.color = new Color(1f, 0.35f, 0.4f);

        // Stamina bar under health
        MakeBar(canvasObj.transform, new Vector2(24, -96), new Vector2(280, 18),
            new Color(0.35f, 0.9f, 0.4f), out staminaFill);

        // Center prompt (just below crosshair height)
        promptText = MakeText(canvasObj.transform, new Vector2(0, -70),
            new Vector2(900, 40), 26, TextAnchor.MiddleCenter);
        promptText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        promptText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        promptText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        promptText.rectTransform.anchoredPosition = new Vector2(0, -70);

        // Crosshair dot
        Text cross = MakeText(canvasObj.transform, Vector2.zero,
            new Vector2(40, 40), 24, TextAnchor.MiddleCenter);
        cross.text = "+";
        cross.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        cross.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        cross.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        cross.rectTransform.anchoredPosition = Vector2.zero;

        // Ability slots, bottom-center
        for (int i = 0; i < 4; i++)
        {
            GameObject slot = new GameObject("Ability Slot " + (i + 1));
            slot.transform.SetParent(canvasObj.transform, false);
            Image bg = slot.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.55f);
            RectTransform rt = slot.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(170, 44);
            rt.anchoredPosition = new Vector2((i - 1.5f) * 182f, 24f);
            slotBackgrounds[i] = bg;

            Text label = MakeText(slot.transform, Vector2.zero,
                new Vector2(170, 44), 20, TextAnchor.MiddleCenter);
            label.text = SlotNames[i];
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            slotLabels[i] = label;
        }
    }

    void MakeBar(Transform parent, Vector2 pos, Vector2 size, Color fillColor, out Image fill)
    {
        GameObject bgObj = new GameObject("Bar");
        bgObj.transform.SetParent(parent, false);
        Image bg = bgObj.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.6f);
        RectTransform rt = bgObj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(bgObj.transform, false);
        fill = fillObj.AddComponent<Image>();
        fill.color = fillColor;
        RectTransform frt = fillObj.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(2, 2);
        frt.offsetMax = new Vector2(-2, -2);
    }

    static void SetBar(Image fill, float value01)
    {
        RectTransform rt = fill.rectTransform;
        rt.anchorMax = new Vector2(Mathf.Clamp01(value01), 1f);
    }

    Text MakeText(Transform parent, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
    {
        GameObject obj = new GameObject("Text");
        obj.transform.SetParent(parent, false);
        Text text = obj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null)
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.alignment = align;
        text.color = Color.white;
        Shadow shadow = obj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(2, -2);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return text;
    }
}
