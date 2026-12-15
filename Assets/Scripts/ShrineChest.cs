using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The shrine reward chest. Walk up and press E: the lid swings open,
/// five rupees pop out to collect, and the player heals to full.
/// (What the "real" shrine reward should be is still Ronin's call;
/// rupees + a heal is the placeholder.)
/// </summary>
public class ShrineChest : MonoBehaviour
{
    public Transform lid;
    public float interactRange = 3f;
    public int rupeeCount = 5;

    private Transform player;
    private bool opened;
    private float lidAngle;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (lid != null && opened && lidAngle < 100f)
        {
            lidAngle = Mathf.Min(100f, lidAngle + 160f * Time.deltaTime);
            lid.localRotation = Quaternion.Euler(lidAngle, 0f, 0f);
        }

        if (opened || player == null) return;
        if (Vector3.Distance(player.position, transform.position) > interactRange) return;

        var kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame) Open();
    }

    void Open()
    {
        opened = true;
        Debug.Log("Shrine chest opened!");

        Health health = player.GetComponent<Health>();
        if (health != null) health.Heal(health.maxHearts);

        for (int i = 0; i < rupeeCount; i++)
        {
            float angle = (i / (float)rupeeCount) * Mathf.PI * 2f;
            Vector3 spot = transform.position
                + new Vector3(Mathf.Cos(angle) * 1.6f, 0.4f, Mathf.Sin(angle) * 1.6f);
            GameObject rupee = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rupee.name = "Shrine Rupee " + (i + 1);
            rupee.transform.position = spot;
            rupee.transform.localScale = new Vector3(0.35f, 0.6f, 0.15f);
            rupee.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            Renderer renderer = rupee.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader != null)
                {
                    Material material = new Material(shader);
                    Color color = new Color(0.15f, 0.85f, 0.35f);
                    material.color = color;
                    if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                    renderer.sharedMaterial = material;
                }
            }
            Collider col = rupee.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            RupeePickup pickup = rupee.AddComponent<RupeePickup>();
            pickup.value = 5;
        }
    }

    void OnGUI()
    {
        if (opened || player == null) return;
        if (Vector3.Distance(player.position, transform.position) > interactRange) return;
        GUI.Label(new Rect(Screen.width / 2f - 90f, Screen.height * 0.62f, 180f, 30f),
            "E — Open chest");
    }
}
