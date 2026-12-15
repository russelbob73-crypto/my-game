using UnityEngine;

/// <summary>
/// Drops a fresh boulder at the top of the shrine ramp every few
/// seconds, but only while the player is actually in the boulder
/// room (between the gate and the chest platform). The intended
/// solve: draw-Stasis freezes ALL the rolling boulders at once,
/// then walk up the ramp past them.
/// </summary>
public class BoulderSpawner : MonoBehaviour
{
    public float spawnInterval = 4f;
    public float boulderRadius = 0.8f;
    public Vector3 initialVelocity = new Vector3(0f, 0f, -2.5f);

    // The room the player has to be in for boulders to roll.
    public Vector3 roomMin = new Vector3(18f, -1f, 19f);
    public Vector3 roomMax = new Vector3(30f, 8f, 34f);

    private Transform player;
    private float nextSpawnTime;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        nextSpawnTime = Time.time + 1f;
    }

    void Update()
    {
        if (player == null || Time.time < nextSpawnTime) return;
        Vector3 pos = player.position;
        bool inRoom = pos.x > roomMin.x && pos.x < roomMax.x
                   && pos.y > roomMin.y && pos.y < roomMax.y
                   && pos.z > roomMin.z && pos.z < roomMax.z;
        if (!inRoom) return;

        nextSpawnTime = Time.time + spawnInterval;
        SpawnBoulder();
    }

    void SpawnBoulder()
    {
        GameObject boulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        boulder.name = "Shrine Boulder";
        boulder.transform.position = transform.position;
        boulder.transform.localScale = Vector3.one * (boulderRadius * 2f);

        Renderer renderer = boulder.GetComponent<Renderer>();
        if (renderer != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null)
            {
                Material material = new Material(shader);
                Color color = new Color(0.45f, 0.42f, 0.4f);
                material.color = color;
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                renderer.sharedMaterial = material;
            }
        }

        Rigidbody rb = boulder.AddComponent<Rigidbody>();
        rb.mass = 5f;
        rb.linearVelocity = initialVelocity;
        boulder.AddComponent<ShrineBoulder>();
    }
}
