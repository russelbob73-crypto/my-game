using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click first shrine for Ronin's Zelda-like game.
///
/// In Unity: Tools -> Build Shrine
///
/// Builds a roofed shrine east of the plateau (entrance facing the
/// player spawn) with the three-room puzzle from the design doc:
///   1. Bomb the cracked door to get in.
///   2. Magnet the metal block onto the gold plate to open the gate.
///   3. Boulders roll down a ramp — draw-Stasis freezes them ALL,
///      then walk up past them to the chest and exit pad.
/// Safe to run twice: if a "Shrine" already exists it does nothing.
/// Saves the scene afterwards, same as Build Plateau.
/// </summary>
public static class ShrineBuilder
{
    private static GameObject root;

    private static readonly Color Stone = new Color(0.42f, 0.44f, 0.5f);
    private static readonly Color DarkStone = new Color(0.3f, 0.32f, 0.38f);
    private static readonly Color FloorStone = new Color(0.36f, 0.38f, 0.44f);
    private static readonly Color CrackedColor = new Color(0.75f, 0.6f, 0.45f);
    private static readonly Color MetalColor = new Color(0.6f, 0.62f, 0.68f);
    private static readonly Color Gold = new Color(0.85f, 0.7f, 0.25f);
    private static readonly Color GlowTeal = new Color(0.2f, 0.9f, 0.85f);
    private static readonly Color ChestWood = new Color(0.45f, 0.3f, 0.16f);

    [MenuItem("Tools/Build Shrine")]
    public static void BuildShrine()
    {
        EnsureTags("Player", "Enemy", "Metal", "Cracked", "Unclimbable", "Climbable");
        GameObject existing = GameObject.Find("Shrine");
        if (existing != null)
        {
            // Shrine walls are unclimbable (smooth ancient stone).
            foreach (Transform child in existing.transform)
            {
                if (child.CompareTag("Untagged")) child.tag = "Unclimbable";
                // Raised ceiling so the camera fits at the top of the shrine.
                if (child.name == "Shrine Roof")
                    child.position = new Vector3(child.position.x, 9.75f, child.position.z);
                if (child.name.Contains("Wall") && child.name != "Shrine Cracked Door")
                {
                    child.position = new Vector3(child.position.x, 4.75f, child.position.z);
                    child.localScale = new Vector3(child.localScale.x, 9.5f, child.localScale.z);
                }
                if (child.name == "Entrance Lintel")
                {
                    child.position = new Vector3(child.position.x, 8.25f, child.position.z);
                    child.localScale = new Vector3(child.localScale.x, 2.5f, child.localScale.z);
                }
            }
            Debug.Log("Shrine already built — marked its walls Unclimbable. " +
                      "Delete the Shrine object first if you want to rebuild it.");
            return;
        }

        root = new GameObject("Shrine");
        Undo.RegisterCreatedObjectUndo(root, "Build Shrine");

        // Shrine footprint: x 18..30, z 8..42, entrance on the south
        // wall (z = 8) facing back toward the plateau spawn.
        Box("Shrine Floor", new Vector3(24f, -0.25f, 25f), new Vector3(12f, 0.5f, 35f), FloorStone);
        Box("Shrine Roof", new Vector3(24f, 9.75f, 25f), new Vector3(12f, 0.5f, 35f), DarkStone);
        Box("Shrine West Wall", new Vector3(18.5f, 4.75f, 25f), new Vector3(1f, 9.5f, 35f), Stone);
        Box("Shrine East Wall", new Vector3(29.5f, 4.75f, 25f), new Vector3(1f, 9.5f, 35f), Stone);
        Box("Shrine Back Wall", new Vector3(24f, 4.75f, 42f), new Vector3(12f, 9.5f, 1f), Stone);

        // --- Entrance wall with a cracked door to bomb ---
        Box("Entrance Wall Left", new Vector3(20.5f, 4.75f, 8f), new Vector3(3f, 9.5f, 1f), Stone);
        Box("Entrance Wall Right", new Vector3(27.5f, 4.75f, 8f), new Vector3(3f, 9.5f, 1f), Stone);
        Box("Entrance Lintel", new Vector3(24f, 8.25f, 8f), new Vector3(4f, 2.5f, 1f), Stone);
        GameObject crackedDoor = Box("Shrine Cracked Door", new Vector3(24f, 2.5f, 8f),
            new Vector3(4f, 5f, 0.6f), CrackedColor);
        crackedDoor.tag = "Cracked";

        // Entrance pillars + glowing arch so it reads as a shrine.
        Box("Entrance Pillar Left", new Vector3(21.3f, 3f, 6.8f), new Vector3(1f, 6f, 1f), DarkStone);
        Box("Entrance Pillar Right", new Vector3(26.7f, 3f, 6.8f), new Vector3(1f, 6f, 1f), DarkStone);
        Box("Entrance Arch", new Vector3(24f, 6.4f, 6.8f), new Vector3(6.4f, 0.8f, 1f), DarkStone);
        Box("Entrance Glow Strip", new Vector3(24f, 5.85f, 6.75f), new Vector3(6.4f, 0.18f, 1.05f), GlowTeal);
        Sign("The First Shrine", new Vector3(24f, 7.3f, 6.6f), 0.11f);
        Torch(new Vector3(21.3f, 4.6f, 6.1f));
        Torch(new Vector3(26.7f, 4.6f, 6.1f));

        // Rupee trail from the plateau toward the entrance.
        TrailRupee(1, new Vector3(10f, 1f, 3f));
        TrailRupee(2, new Vector3(16f, 1f, 4f));
        TrailRupee(3, new Vector3(21f, 1f, 4.5f));
        TrailRupee(4, new Vector3(24f, 1f, 4.5f));

        // --- Room 1: Magnet block onto the plate opens the gate ---
        GameObject metal = Box("Shrine Metal Block", new Vector3(21f, 0.75f, 13f),
            Vector3.one * 1.5f, MetalColor);
        metal.tag = "Metal";
        metal.AddComponent<Rigidbody>();

        GameObject plate = Box("Shrine Pressure Plate", new Vector3(27f, 0.08f, 17f),
            new Vector3(2.4f, 0.16f, 2.4f), Gold);

        // Partition at z = 20 with a 3-wide gate in the middle.
        Box("Gate Wall Left", new Vector3(20.75f, 3.5f, 20f), new Vector3(3.5f, 7f, 1f), Stone);
        Box("Gate Wall Right", new Vector3(27.25f, 3.5f, 20f), new Vector3(3.5f, 7f, 1f), Stone);
        Box("Gate Lintel", new Vector3(24f, 5.75f, 20f), new Vector3(3f, 2.5f, 1f), Stone);
        GameObject gate = Box("Shrine Gate", new Vector3(24f, 2.25f, 20f),
            new Vector3(3f, 4.5f, 0.5f), GlowTeal);

        ShrineSwitch plateSwitch = plate.AddComponent<ShrineSwitch>();
        plateSwitch.gate = gate.transform;

        Sign("Magnet the metal block\nonto the gold plate", new Vector3(24f, 5.9f, 19.4f), 0.09f);
        Torch(new Vector3(19.6f, 4.2f, 14f));
        Torch(new Vector3(28.4f, 4.2f, 14f));

        // --- Room 2: boulder ramp, solved with draw-Stasis ---
        GameObject ramp = Box("Boulder Ramp", new Vector3(24f, 1.8f, 28f),
            new Vector3(6f, 0.5f, 13f), FloorStone);
        ramp.transform.rotation = Quaternion.Euler(-18f, 0f, 0f);

        // Dodge pillars beside the ramp.
        Box("Dodge Pillar 1", new Vector3(20.2f, 1.5f, 24.5f), new Vector3(1.2f, 3f, 1.2f), DarkStone);
        Box("Dodge Pillar 2", new Vector3(27.8f, 1.5f, 24.5f), new Vector3(1.2f, 3f, 1.2f), DarkStone);
        Box("Dodge Pillar 3", new Vector3(20.2f, 1.5f, 29f), new Vector3(1.2f, 3f, 1.2f), DarkStone);
        Box("Dodge Pillar 4", new Vector3(27.8f, 1.5f, 29f), new Vector3(1.2f, 3f, 1.2f), DarkStone);

        GameObject spawner = new GameObject("Boulder Spawner");
        spawner.transform.SetParent(root.transform);
        spawner.transform.position = new Vector3(24f, 5.4f, 33.2f);
        spawner.AddComponent<BoulderSpawner>();

        Sign("Draw Stasis around\nALL the boulders", new Vector3(24f, 6.1f, 20.6f), 0.09f);
        Torch(new Vector3(19.6f, 4.2f, 27f));
        Torch(new Vector3(28.4f, 4.2f, 27f));

        // --- Chest platform at the top of the ramp ---
        Box("Chest Platform", new Vector3(24f, 1.9f, 38f), new Vector3(10f, 3.8f, 8f), Stone);
        // Overhang lips so the platform can't just be climbed from the
        // side floors, skipping the boulders.
        Box("Platform Lip Left", new Vector3(20f, 3.55f, 33.55f), new Vector3(2f, 0.5f, 1.1f), DarkStone);
        Box("Platform Lip Right", new Vector3(28f, 3.55f, 33.55f), new Vector3(2f, 0.5f, 1.1f), DarkStone);

        GameObject chest = Box("Shrine Chest", new Vector3(24f, 4.25f, 39.8f),
            new Vector3(1.6f, 0.9f, 1.1f), ChestWood);
        Box("Chest Gold Band", new Vector3(24f, 4.25f, 39.22f), new Vector3(0.3f, 0.92f, 0.06f), Gold);

        GameObject lidPivot = new GameObject("Chest Lid Pivot");
        lidPivot.transform.SetParent(root.transform);
        lidPivot.transform.position = new Vector3(24f, 4.7f, 40.35f);
        GameObject lid = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lid.name = "Chest Lid";
        lid.transform.SetParent(lidPivot.transform);
        lid.transform.localPosition = new Vector3(0f, 0.25f, -0.55f);
        lid.transform.localScale = new Vector3(1.6f, 0.5f, 1.1f);
        SetColor(lid, ChestWood);

        ShrineChest chestScript = chest.AddComponent<ShrineChest>();
        chestScript.lid = lidPivot.transform;

        GameObject exitPad = Box("Shrine Exit Pad", new Vector3(27f, 3.9f, 40f),
            new Vector3(2f, 0.2f, 2f), GlowTeal);
        Collider padCollider = exitPad.GetComponent<Collider>();
        if (padCollider != null) padCollider.isTrigger = true;
        exitPad.AddComponent<ShrineExitPad>();

        Sign("You made it!", new Vector3(24f, 6.2f, 41.4f), 0.1f);
        Torch(new Vector3(20.5f, 5.6f, 40.5f));
        Torch(new Vector3(27.5f, 5.6f, 40.5f));

        // --- Save the scene so it survives this time ---
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
        var scene = EditorSceneManager.GetActiveScene();
        string path = string.IsNullOrEmpty(scene.path)
            ? "Assets/Scenes/Plateau.unity"
            : scene.path;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = root;
        Debug.Log("Shrine built and saved to " + path +
                  ". It's east of spawn — follow the rupee trail. " +
                  "Bomb the cracked door, Magnet the block onto the plate, " +
                  "Stasis the boulders, open the chest.");
    }

    private static GameObject Box(string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(root.transform);
        box.transform.position = position;
        box.transform.localScale = scale;
        box.tag = "Unclimbable";
        SetColor(box, color);
        return box;
    }

    private static void Torch(Vector3 position)
    {
        GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flame.name = "Shrine Torch";
        flame.transform.SetParent(root.transform);
        flame.transform.position = position;
        flame.transform.localScale = Vector3.one * 0.35f;
        SetColor(flame, new Color(1f, 0.6f, 0.2f));
        Collider col = flame.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);

        GameObject lightObj = new GameObject("Shrine Torch Light");
        lightObj.transform.SetParent(root.transform);
        lightObj.transform.position = position;
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.65f, 0.35f);
        light.intensity = 12f;
        light.range = 11f;
    }

    private static void Sign(string text, Vector3 position, float characterSize)
    {
        GameObject sign = new GameObject("Shrine Sign");
        sign.transform.SetParent(root.transform);
        sign.transform.position = position;
        // Face south, toward a player walking north through the shrine.
        sign.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        TextMesh mesh = sign.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.fontSize = 64;
        mesh.characterSize = characterSize;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = Color.white;
    }

    private static void TrailRupee(int number, Vector3 position)
    {
        GameObject rupee = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rupee.name = "Shrine Trail Rupee " + number;
        rupee.transform.SetParent(root.transform);
        rupee.transform.position = position;
        rupee.transform.localScale = new Vector3(0.35f, 0.6f, 0.15f);
        rupee.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
        SetColor(rupee, new Color(0.15f, 0.85f, 0.35f));
        Collider col = rupee.GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
        rupee.AddComponent<RupeePickup>();
    }

    private static void SetColor(GameObject obj, Color color)
    {
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer == null) return;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return;
        Material material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        renderer.sharedMaterial = material;
    }

    private static void EnsureTags(params string[] tags)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets.Length == 0) return;
        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        foreach (string tag in tags)
        {
            bool exists = false;
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                {
                    exists = true;
                    break;
                }
            }
            if (exists) continue;
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
        }
        tagManager.ApplyModifiedProperties();
    }
}
