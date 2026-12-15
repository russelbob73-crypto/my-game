using UnityEngine;

/// <summary>
/// Procedural enemy animation: hop + wobble while chasing, squash on
/// landing, white flash + knockback squash when hit.
/// Auto-attached by EnemyChase.
/// </summary>
public class EnemyAnimator : MonoBehaviour
{
    private Transform visual;
    private MeshRenderer visualRenderer;
    private Color baseColor;
    private Health health;
    private int lastHearts;
    private Vector3 lastPos;
    private float hopPhase;
    private float flashUntil;
    private float squashUntil;

    void Start()
    {
        health = GetComponent<Health>();
        lastHearts = health != null ? health.currentHearts : 0;
        lastPos = transform.position;

        MeshFilter mf = GetComponent<MeshFilter>();
        MeshRenderer mr = GetComponent<MeshRenderer>();
        GameObject vis = new GameObject("EnemyVisual");
        vis.transform.SetParent(transform, false);
        if (mf != null) vis.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
        if (mr != null)
        {
            visualRenderer = vis.AddComponent<MeshRenderer>();
            visualRenderer.material = new Material(mr.sharedMaterial);
            baseColor = visualRenderer.material.color;
            mr.enabled = false;
        }
        visual = vis.transform;
    }

    void Update()
    {
        if (visual == null) return;
        float dt = Time.deltaTime;
        Vector3 vel = dt > 0 ? (transform.position - lastPos) / dt : Vector3.zero;
        lastPos = transform.position;
        float speed = new Vector3(vel.x, 0, vel.z).magnitude;

        if (health != null && health.currentHearts < lastHearts)
        {
            flashUntil = Time.time + 0.15f;
            squashUntil = Time.time + 0.25f;
        }
        if (health != null) lastHearts = health.currentHearts;

        Vector3 targetPos = Vector3.zero;
        Vector3 targetEuler = Vector3.zero;
        Vector3 targetScale = Vector3.one;

        if (speed > 0.3f)
        {
            hopPhase += dt * 9f;
            targetPos = Vector3.up * Mathf.Abs(Mathf.Sin(hopPhase)) * 0.22f;
            targetEuler = new Vector3(8f, 0f, Mathf.Sin(hopPhase) * 8f);
        }
        else
        {
            float breathe = Mathf.Sin(Time.time * 2.6f) * 0.02f;
            targetScale = new Vector3(1f + breathe, 1f - breathe, 1f + breathe);
        }

        if (Time.time < squashUntil)
            targetScale = new Vector3(1.25f, 0.72f, 1.25f);

        float k = 1f - Mathf.Exp(-16f * dt);
        visual.localPosition = Vector3.Lerp(visual.localPosition, targetPos, k);
        visual.localRotation = Quaternion.Slerp(visual.localRotation,
            Quaternion.Euler(targetEuler), k);
        visual.localScale = Vector3.Lerp(visual.localScale, targetScale, k);

        if (visualRenderer != null)
            visualRenderer.material.color = Time.time < flashUntil
                ? Color.white : baseColor;
    }
}
