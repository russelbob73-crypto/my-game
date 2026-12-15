using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Ronin's Stasis variant: HOLD Left Mouse and DRAW a shape/path on screen,
/// release to freeze ALL inanimate objects inside/near your drawing at once
/// (not just one). Frozen objects stop in mid-air for a few seconds, then
/// resume with the velocity they had — freeze a rolling boulder, walk under
/// it, or freeze several moving platforms to make a bridge.
/// Inanimate = has a Rigidbody and is not tagged Player or Enemy.
/// Attach to Player (needs AbilityManager). Optional LineRenderer draws the path.
/// </summary>
public class StasisDrawAbility : MonoBehaviour
{
    public float freezeDuration = 8f;
    public float bulletTimeScale = 0.15f;   // world slows to 15% while drawing
    public float bulletTimeStaminaDrain = 30f; // per real second
    public float cooldown = 5f;
    public float drawRadiusPixels = 90f;   // how close to your line counts as "inside"
    public LineRenderer drawLine;          // optional visual

    public bool IsDrawing => drawing;
    public float CooldownRemaining => Mathf.Max(0f, nextUseTime - Time.time);
    public int LastFreezeCount { get; private set; } = -1;
    public float LastFreezeTime { get; private set; } = -99f;

    private AbilityManager abilities;
    private PlayerController3D player;
    private readonly List<Vector2> screenPoints = new List<Vector2>();
    private bool drawing;
    private float nextUseTime;

    private struct FrozenState
    {
        public Rigidbody rb;
        public Vector3 velocity;
        public Vector3 angularVelocity;
        public bool wasKinematic;
        public Color originalColor;
        public bool hadRenderer;
    }

    void Start()
    {
        abilities = GetComponent<AbilityManager>();
        player = GetComponent<PlayerController3D>();
        if (drawLine == null)
        {
            // Build the drawing line ourselves so you can SEE your shape.
            GameObject lineObj = new GameObject("Stasis Draw Line");
            drawLine = lineObj.AddComponent<LineRenderer>();
            drawLine.startWidth = 0.09f;
            drawLine.endWidth = 0.09f;
            drawLine.material = new Material(Shader.Find("Sprites/Default"));
            drawLine.startColor = new Color(1f, 0.85f, 0.2f);
            drawLine.endColor = new Color(1f, 0.85f, 0.2f);
            drawLine.positionCount = 0;
        }
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || abilities == null) return;
        if (abilities.current != AbilityManager.Ability.Stasis)
        {
            if (drawing) { drawing = false; EndBulletTime(); }
            return;
        }
        if (Time.time < nextUseTime) return;

        if (mouse.leftButton.wasPressedThisFrame)
        {
            drawing = true;
            screenPoints.Clear();
        }
        if (drawing && mouse.leftButton.isPressed)
        {
            // Bullet time: world crawls while you draw, stamina burns fast.
            Time.timeScale = bulletTimeScale;
            Time.fixedDeltaTime = 0.02f * bulletTimeScale;
            if (player != null && !player.SpendStamina(bulletTimeStaminaDrain, Time.unscaledDeltaTime))
            {
                drawing = false;
                EndBulletTime();
                screenPoints.Clear();
                if (drawLine != null) drawLine.positionCount = 0;
                return;
            }
            Vector2 pos = mouse.position.ReadValue();
            if (screenPoints.Count == 0 || Vector2.Distance(pos, screenPoints[^1]) > 12f)
            {
                screenPoints.Add(pos);
                UpdateLine();
            }
        }
        if (drawing && mouse.leftButton.wasReleasedThisFrame)
        {
            drawing = false;
            EndBulletTime();
            FreezeDrawnObjects();
            screenPoints.Clear();
            if (drawLine != null) drawLine.positionCount = 0;
        }
    }

    void EndBulletTime()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
    }

    void OnDisable() => EndBulletTime();

    void UpdateLine()
    {
        if (drawLine == null) return;
        drawLine.positionCount = screenPoints.Count;
        for (int i = 0; i < screenPoints.Count; i++)
        {
            Vector3 world = Camera.main.ScreenToWorldPoint(
                new Vector3(screenPoints[i].x, screenPoints[i].y, 6f));
            drawLine.SetPosition(i, world);
        }
    }

    void FreezeDrawnObjects()
    {
        if (screenPoints.Count == 0) return;
        var frozen = new List<FrozenState>();

        foreach (Rigidbody rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        {
            if (rb.CompareTag("Player") || rb.CompareTag("Enemy")) continue;
            Vector3 screen = Camera.main.WorldToScreenPoint(rb.position);
            if (screen.z < 0) continue;   // behind camera
            Vector2 p = new Vector2(screen.x, screen.y);

            bool inside = false;
            foreach (Vector2 point in screenPoints)
            {
                if (Vector2.Distance(p, point) <= drawRadiusPixels) { inside = true; break; }
            }
            if (!inside) continue;

            Renderer rend = rb.GetComponent<Renderer>();
            frozen.Add(new FrozenState
            {
                rb = rb,
                velocity = rb.linearVelocity,
                angularVelocity = rb.angularVelocity,
                wasKinematic = rb.isKinematic,
                originalColor = rend != null ? rend.material.color : Color.white,
                hadRenderer = rend != null,
            });
            if (rend != null) rend.material.color = new Color(1f, 0.85f, 0.2f); // frozen gold
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        LastFreezeCount = frozen.Count;
        LastFreezeTime = Time.time;
        Debug.Log($"Stasis froze {frozen.Count} object(s)");
        if (frozen.Count > 0)
        {
            nextUseTime = Time.time + cooldown;
            StartCoroutine(UnfreezeAfter(frozen));
        }
    }

    IEnumerator UnfreezeAfter(List<FrozenState> frozen)
    {
        yield return new WaitForSeconds(freezeDuration);
        foreach (FrozenState state in frozen)
        {
            if (state.rb == null) continue;
            if (state.hadRenderer)
            {
                Renderer rend = state.rb.GetComponent<Renderer>();
                if (rend != null) rend.material.color = state.originalColor;
            }
            state.rb.isKinematic = state.wasKinematic;
            state.rb.linearVelocity = state.velocity;
            state.rb.angularVelocity = state.angularVelocity;
        }
    }
}
