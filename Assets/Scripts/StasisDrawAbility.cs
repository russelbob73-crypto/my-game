using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Ronin's Stasis variant: HOLD Left Mouse and DRAW with your CROSSHAIR
/// (sweep your aim around the objects), release to freeze ALL inanimate
/// objects your crosshair path passed over, all at once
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
    public float drawRadiusMetres = 1.6f;  // how close to your crosshair path counts
    public LineRenderer drawLine;          // optional visual

    public bool IsDrawing => drawing;
    public float CooldownRemaining => Mathf.Max(0f, nextUseTime - Time.time);
    public int LastFreezeCount { get; private set; } = -1;
    public float LastFreezeTime { get; private set; } = -99f;

    private AbilityManager abilities;
    private PlayerController3D player;
    private readonly List<(Vector3 origin, Vector3 dir)> drawRays = new List<(Vector3, Vector3)>();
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
        if (!AbilityManager.AbilityMode || abilities.current != AbilityManager.Ability.Stasis)
        {
            if (drawing) { drawing = false; EndBulletTime(); }
            return;
        }
        if (Time.time < nextUseTime) return;

        if (mouse.leftButton.wasPressedThisFrame)
        {
            drawing = true;
            drawRays.Clear();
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
                drawRays.Clear();
                if (drawLine != null) drawLine.positionCount = 0;
                return;
            }
            // The crosshair is the pen: record where it's pointing.
            Vector3 origin = Camera.main.transform.position;
            Vector3 dir = Camera.main.transform.forward;
            if (drawRays.Count == 0 || Vector3.Angle(dir, drawRays[^1].dir) > 1.5f)
            {
                drawRays.Add((origin, dir));
                UpdateLine();
            }
        }
        if (drawing && mouse.leftButton.wasReleasedThisFrame)
        {
            drawing = false;
            EndBulletTime();
            FreezeDrawnObjects();
            drawRays.Clear();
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
        drawLine.positionCount = drawRays.Count;
        for (int i = 0; i < drawRays.Count; i++)
            drawLine.SetPosition(i, drawRays[i].origin + drawRays[i].dir * 12f);
    }

    void FreezeDrawnObjects()
    {
        if (drawRays.Count == 0) return;
        var frozen = new List<FrozenState>();

        foreach (Rigidbody rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        {
            if (rb.CompareTag("Player") || rb.CompareTag("Enemy")) continue;
            // Inside = the crosshair path passed near this object.
            bool inside = false;
            foreach (var ray in drawRays)
            {
                Vector3 toObj = rb.position - ray.origin;
                float along = Vector3.Dot(toObj, ray.dir);
                if (along < 0f || along > 45f) continue;
                float distToRay = (toObj - ray.dir * along).magnitude;
                float allowed = Mathf.Max(drawRadiusMetres, along * 0.09f);
                if (distToRay <= allowed) { inside = true; break; }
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
            if (rb.GetComponent<StasisFrozen>() == null) rb.gameObject.AddComponent<StasisFrozen>();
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
            StasisFrozen marker = state.rb.GetComponent<StasisFrozen>();
            if (marker != null) Destroy(marker);
            state.rb.isKinematic = state.wasKinematic;
            state.rb.linearVelocity = state.velocity;
            state.rb.angularVelocity = state.angularVelocity;
        }
    }
}


/// Marker added while an object is frozen by Stasis (Magnet checks this).
public class StasisFrozen : MonoBehaviour { }
