using UnityEngine;

/// <summary>
/// Shrine pressure plate. Only a metal object (tag "Metal") holds it down,
/// so the player has to Magnet the shrine block onto it. While pressed,
/// the linked gate slides down into the floor; take the block off and
/// the gate rises again.
/// </summary>
public class ShrineSwitch : MonoBehaviour
{
    public Transform gate;
    public float gateTravel = 4.6f;
    public float gateSpeed = 3.5f;

    public bool IsPressed { get; private set; }

    private Vector3 gateClosedPos;
    private Vector3 plateRestPos;
    private Renderer plateRenderer;
    private Color restColor = new Color(0.85f, 0.7f, 0.25f);
    private Color pressedColor = new Color(0.3f, 0.9f, 0.45f);

    void Start()
    {
        plateRestPos = transform.position;
        plateRenderer = GetComponent<Renderer>();
        if (gate != null) gateClosedPos = gate.position;
    }

    void FixedUpdate()
    {
        IsPressed = false;
        Collider[] hits = Physics.OverlapBox(
            transform.position + Vector3.up * 0.7f,
            new Vector3(1.05f, 0.7f, 1.05f));
        foreach (Collider hit in hits)
        {
            if (hit.CompareTag("Metal")) { IsPressed = true; break; }
        }
    }

    void Update()
    {
        // Plate sinks a little and turns green while held down.
        Vector3 plateTarget = plateRestPos + (IsPressed ? Vector3.down * 0.08f : Vector3.zero);
        transform.position = Vector3.Lerp(transform.position, plateTarget, 10f * Time.deltaTime);
        if (plateRenderer != null)
            plateRenderer.material.color = IsPressed ? pressedColor : restColor;

        if (gate != null)
        {
            Vector3 gateTarget = gateClosedPos + (IsPressed ? Vector3.down * gateTravel : Vector3.zero);
            gate.position = Vector3.MoveTowards(gate.position, gateTarget, gateSpeed * Time.deltaTime);
        }
    }
}
