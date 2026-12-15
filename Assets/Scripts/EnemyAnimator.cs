using UnityEngine;

/// <summary>
/// Procedural enemy animation: hop + wobble while chasing, squash on
/// landing, white flash + knockback squash when hit.
/// Auto-attached by EnemyChase.
/// </summary>
public class EnemyAnimator : MonoBehaviour
{
    private Transform visual;
    private HumanoidVisual humanoid;
    private readonly System.Collections.Generic.List<Color> baseColors =
        new System.Collections.Generic.List<Color>();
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

        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;
        humanoid = HumanoidVisual.Build(transform,
            new Color(0.75f, 0.25f, 0.2f),   // red tunic
            new Color(0.25f, 0.22f, 0.3f),   // dark pants
            new Color(0.65f, 0.75f, 0.45f)); // goblin skin
        visual = humanoid.transform;
        foreach (Renderer rend in humanoid.Renderers)
            baseColors.Add(rend.material.color);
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

        if (humanoid != null && !humanoid.IsRagdoll)
        {
            float swing = speed > 0.3f ? Mathf.Sin(hopPhase) * 40f : 0f;
            float lk = 1f - Mathf.Exp(-16f * dt);
            humanoid.armL.localRotation = Quaternion.Slerp(humanoid.armL.localRotation,
                Quaternion.Euler(swing, 0f, 10f), lk);
            humanoid.armR.localRotation = Quaternion.Slerp(humanoid.armR.localRotation,
                Quaternion.Euler(-swing, 0f, -10f), lk);
            humanoid.legL.localRotation = Quaternion.Slerp(humanoid.legL.localRotation,
                Quaternion.Euler(-swing, 0f, 0f), lk);
            humanoid.legR.localRotation = Quaternion.Slerp(humanoid.legR.localRotation,
                Quaternion.Euler(swing, 0f, 0f), lk);

            bool flash = Time.time < flashUntil;
            for (int i = 0; i < humanoid.Renderers.Count && i < baseColors.Count; i++)
                humanoid.Renderers[i].material.color = flash ? Color.white : baseColors[i];
        }
    }
}
