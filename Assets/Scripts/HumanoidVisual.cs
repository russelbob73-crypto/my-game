using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedural humanoid built from parts (hips, torso, head, arms, legs)
/// with jointed ragdoll physics on demand. Animators pose the limbs;
/// call Ragdoll() on death and ResetRagdoll() to stand back up.
/// </summary>
public class HumanoidVisual : MonoBehaviour
{
    public Transform hips, torso, head, armL, armR, legL, legR;
    public bool IsRagdoll { get; private set; }

    private readonly List<Renderer> renderers = new List<Renderer>();
    private readonly List<(Transform t, Vector3 pos, Quaternion rot)> restPose =
        new List<(Transform, Vector3, Quaternion)>();
    private Transform originalParent;

    public static HumanoidVisual Build(Transform parent, Color tunic, Color pants, Color skin)
    {
        GameObject root = new GameObject("HumanoidVisual");
        root.transform.SetParent(parent, false);
        HumanoidVisual h = root.AddComponent<HumanoidVisual>();
        h.originalParent = parent;

        h.hips = h.Part(root.transform, "Hips", new Vector3(0, -0.15f, 0),
            new Vector3(0.55f, 0.35f, 0.35f), pants);
        h.torso = h.Part(h.hips, "Torso", new Vector3(0, 0.5f, 0),
            new Vector3(0.65f, 0.7f, 0.4f), tunic);
        h.head = h.Part(h.torso, "Head", new Vector3(0, 0.62f, 0),
            new Vector3(0.42f, 0.46f, 0.42f), skin);
        h.armL = h.Limb(h.torso, "ArmL", new Vector3(-0.46f, 0.28f, 0), tunic, skin);
        h.armR = h.Limb(h.torso, "ArmR", new Vector3(0.46f, 0.28f, 0), tunic, skin);
        h.legL = h.Leg(h.hips, "LegL", new Vector3(-0.18f, -0.15f, 0), pants);
        h.legR = h.Leg(h.hips, "LegR", new Vector3(0.18f, -0.15f, 0), pants);

        foreach (Transform t in new[] { root.transform, h.hips, h.torso, h.head,
                                        h.armL, h.armR, h.legL, h.legR })
            h.restPose.Add((t, t.localPosition, t.localRotation));
        return h;
    }

    Transform Part(Transform parent, string partName, Vector3 pos, Vector3 scale, Color color)
    {
        // Pivot stays scale 1 so children are not crunched by parent scale;
        // only the mesh child carries the size.
        GameObject pivot = new GameObject(partName);
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = pos;

        GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mesh.name = partName + "Mesh";
        Destroy(mesh.GetComponent<Collider>());
        mesh.transform.SetParent(pivot.transform, false);
        mesh.transform.localScale = scale;
        Renderer rend = mesh.GetComponent<Renderer>();
        rend.material = new Material(Shader.Find("Universal Render Pipeline/Lit")
                                     ?? Shader.Find("Standard"));
        rend.material.color = color;
        renderers.Add(rend);
        return pivot.transform;
    }

    Transform Limb(Transform parent, string partName, Vector3 shoulder, Color sleeve, Color skin)
    {
        GameObject pivot = new GameObject(partName);
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = shoulder;
        Part(pivot.transform, partName + "Mesh", new Vector3(0, -0.34f, 0),
            new Vector3(0.19f, 0.68f, 0.19f), sleeve);
        Part(pivot.transform, partName + "Hand", new Vector3(0, -0.72f, 0),
            new Vector3(0.17f, 0.17f, 0.17f), skin);
        return pivot.transform;
    }

    Transform Leg(Transform parent, string partName, Vector3 hip, Color pants)
    {
        GameObject pivot = new GameObject(partName);
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = hip;
        Part(pivot.transform, partName + "Mesh", new Vector3(0, -0.38f, 0),
            new Vector3(0.23f, 0.76f, 0.23f), pants);
        return pivot.transform;
    }

    public void SetFlash(bool flash, Color baseTint)
    {
        foreach (Renderer rend in renderers)
            if (flash) rend.material.color = Color.white;
    }

    public List<Renderer> Renderers => renderers;

    public void Ragdoll(Vector3 impulse)
    {
        if (IsRagdoll) return;
        IsRagdoll = true;
        transform.SetParent(null, true); // detach so body can fall freely

        Transform[] parts = { hips, torso, head, armL, armR, legL, legR };
        var bodies = new Dictionary<Transform, Rigidbody>();
        foreach (Transform part in parts)
        {
            Rigidbody rb = part.gameObject.AddComponent<Rigidbody>();
            rb.mass = part == torso || part == hips ? 8f : 3f;
            BoxCollider col = part.gameObject.AddComponent<BoxCollider>();
            col.size = part == armL || part == armR ? new Vector3(0.22f, 0.8f, 0.22f)
                     : part == legL || part == legR ? new Vector3(0.26f, 0.85f, 0.26f)
                     : new Vector3(0.6f, 0.6f, 0.45f);
            col.center = (part == armL || part == armR) ? new Vector3(0, -0.35f, 0)
                       : (part == legL || part == legR) ? new Vector3(0, -0.38f, 0)
                       : Vector3.zero;
            bodies[part] = rb;
        }
        // Joints: torso-hips, head-torso, arms-torso, legs-hips.
        Connect(torso, hips, bodies);
        Connect(head, torso, bodies);
        Connect(armL, torso, bodies);
        Connect(armR, torso, bodies);
        Connect(legL, hips, bodies);
        Connect(legR, hips, bodies);

        foreach (Rigidbody rb in bodies.Values)
            rb.AddForce(impulse, ForceMode.Impulse);
    }

    void Connect(Transform child, Transform parent, Dictionary<Transform, Rigidbody> bodies)
    {
        CharacterJoint joint = child.gameObject.AddComponent<CharacterJoint>();
        joint.connectedBody = bodies[parent];
        joint.enableCollision = false;
    }

    public void ResetRagdoll()
    {
        foreach (Transform part in new[] { hips, torso, head, armL, armR, legL, legR })
        {
            if (part == null) continue;
            CharacterJoint joint = part.GetComponent<CharacterJoint>();
            if (joint != null) Destroy(joint);
            Rigidbody rb = part.GetComponent<Rigidbody>();
            if (rb != null) Destroy(rb);
            BoxCollider col = part.GetComponent<BoxCollider>();
            if (col != null) Destroy(col);
        }
        transform.SetParent(originalParent, false);
        foreach (var (t, pos, rot) in restPose)
        {
            t.localPosition = pos;
            t.localRotation = rot;
            t.localScale = t == transform ? Vector3.one : t.localScale;
        }
        IsRagdoll = false;
    }

    /// <summary>Blend from the ragdoll pose back to standing over time.</summary>
    public IEnumerator AnimateGetUp(float duration)
    {
        Transform[] parts = { transform, hips, torso, head, armL, armR, legL, legR };
        var fromPos = new Vector3[parts.Length];
        var fromRot = new Quaternion[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            fromPos[i] = parts[i].position;
            fromRot[i] = parts[i].rotation;
        }
        ResetRagdoll(); // back in hierarchy at rest pose...

        var toPos = new Vector3[parts.Length];
        var toRot = new Quaternion[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            toPos[i] = parts[i].position;
            toRot[i] = parts[i].rotation;
            parts[i].position = fromPos[i];   // ...but start from the floor
            parts[i].rotation = fromRot[i];
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].position = Vector3.Lerp(fromPos[i], toPos[i], k);
                parts[i].rotation = Quaternion.Slerp(fromRot[i], toRot[i], k);
            }
            yield return null;
        }
        foreach (var (part, pos, rot) in restPose)
        {
            part.localPosition = pos;
            part.localRotation = rot;
        }
    }
}
