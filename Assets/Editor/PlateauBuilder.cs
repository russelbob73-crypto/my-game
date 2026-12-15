using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click plateau builder for Ronin's Zelda-like game.
///
/// In Unity: Tools -> Build Plateau
///
/// Creates (only if missing, so it's safe to run twice):
///   Ground, Player (capsule + CharacterController + all ability scripts),
///   Main Camera follow, a climbable Cliff, a Metal block for Magnet,
///   a Cracked wall for bombs, round + square bomb prefabs wired into
///   BombAbility, one chasing Enemy, and a few Rupees.
/// Then saves the scene to Assets/Scenes/Plateau.unity so it can't be
/// lost to an unsaved scene again.
/// </summary>
public static class PlateauBuilder
{
    [MenuItem("Tools/Build Plateau")]
    public static void BuildPlateau()
    {
        EnsureTags("Player", "Enemy", "Metal", "Cracked", "Unclimbable", "Climbable");

        // --- Ground ---
        GameObject ground = GameObject.Find("Ground");
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            SetColor(ground, new Color(0.35f, 0.65f, 0.3f));
            Undo.RegisterCreatedObjectUndo(ground, "Build Plateau");
        }

        // --- Cliff to climb / glide from ---
        if (GameObject.Find("Cliff") == null)
        {
            GameObject cliff = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cliff.name = "Cliff";
            cliff.tag = "Climbable";
            cliff.transform.position = new Vector3(0f, 3f, 16f);
            cliff.transform.localScale = new Vector3(10f, 6f, 5f);
            SetColor(cliff, new Color(0.55f, 0.5f, 0.45f));
            Undo.RegisterCreatedObjectUndo(cliff, "Build Plateau");
        }

        GameObject existingCliff = GameObject.Find("Cliff");
        if (existingCliff != null) existingCliff.tag = "Climbable";

        // --- Player ---
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.transform.position = new Vector3(0f, 1.1f, 0f);
            SetColor(player, new Color(0.2f, 0.55f, 0.35f));
            Undo.RegisterCreatedObjectUndo(player, "Build Plateau");
        }
        player.tag = "Player";

        CapsuleCollider capsule = player.GetComponent<CapsuleCollider>();
        if (capsule != null) Object.DestroyImmediate(capsule);
        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller == null) controller = player.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.5f;
        controller.center = Vector3.zero;

        EnsureComponent<PlayerController3D>(player);
        EnsureComponent<Health>(player);
        EnsureComponent<AbilityManager>(player);
        EnsureComponent<MagnetAbility>(player);
        EnsureComponent<StasisDrawAbility>(player);
        BombAbility bombs = EnsureComponent<BombAbility>(player);
        EnsureComponent<GameHUD>(player);
        EnsureComponent<Inventory>(player);
        bombs.roundBombPrefab = EnsureBombPrefab("RoundBomb", PrimitiveType.Sphere,
            new Color(0.25f, 0.45f, 0.95f));
        bombs.squareBombPrefab = EnsureBombPrefab("SquareBomb", PrimitiveType.Cube,
            new Color(0.25f, 0.45f, 0.95f));

        // --- Camera ---
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            Undo.RegisterCreatedObjectUndo(camObj, "Build Plateau");
        }
        ThirdPersonCamera follow = EnsureComponent<ThirdPersonCamera>(cam.gameObject);
        follow.target = player.transform;
        cam.transform.position = player.transform.position + new Vector3(0f, 3f, -7f);
        cam.transform.LookAt(player.transform.position + Vector3.up * 2f);

        // --- Light ---
        if (Object.FindFirstObjectByType<Light>() == null)
        {
            GameObject lightObj = new GameObject("Directional Light");
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Undo.RegisterCreatedObjectUndo(lightObj, "Build Plateau");
        }

        // --- Metal block (Magnet practice) ---
        if (GameObject.Find("Metal Block") == null)
        {
            GameObject metal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            metal.name = "Metal Block";
            metal.tag = "Metal";
            metal.transform.position = new Vector3(4f, 0.75f, 6f);
            metal.transform.localScale = Vector3.one * 1.5f;
            SetColor(metal, new Color(0.6f, 0.62f, 0.68f));
            metal.AddComponent<Rigidbody>();
            Undo.RegisterCreatedObjectUndo(metal, "Build Plateau");
        }

        // --- Cracked wall (bomb practice) ---
        if (GameObject.Find("Cracked Wall") == null)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Cracked Wall";
            wall.tag = "Cracked";
            wall.transform.position = new Vector3(-7f, 1.5f, 10f);
            wall.transform.localScale = new Vector3(4f, 3f, 0.6f);
            SetColor(wall, new Color(0.75f, 0.6f, 0.45f));
            Undo.RegisterCreatedObjectUndo(wall, "Build Plateau");
        }

        // --- Enemy ---
        if (GameObject.Find("Enemy") == null)
        {
            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Enemy";
            enemy.tag = "Enemy";
            enemy.transform.position = new Vector3(7f, 1f, -4f);
            SetColor(enemy, new Color(0.8f, 0.25f, 0.2f));
            EnsureComponent<Health>(enemy);
            EnemyChase chase = EnsureComponent<EnemyChase>(enemy);
            chase.player = player.transform;
            Undo.RegisterCreatedObjectUndo(enemy, "Build Plateau");
        }

        // --- Rupees: a trail up to the cliff top ---
        Vector3[] rupeeSpots =
        {
            new Vector3(0f, 1f, 5f),
            new Vector3(0f, 1f, 9f),
            new Vector3(0f, 6.8f, 15f),
            new Vector3(-3f, 6.8f, 16f),
            new Vector3(3f, 6.8f, 16f),
        };
        for (int i = 0; i < rupeeSpots.Length; i++)
        {
            string rupeeName = "Rupee " + (i + 1);
            if (GameObject.Find(rupeeName) != null) continue;
            GameObject rupee = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rupee.name = rupeeName;
            rupee.transform.position = rupeeSpots[i];
            rupee.transform.localScale = new Vector3(0.35f, 0.6f, 0.15f);
            rupee.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            SetColor(rupee, new Color(0.15f, 0.85f, 0.35f));
            Collider col = rupee.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            EnsureComponent<RupeePickup>(rupee);
            Undo.RegisterCreatedObjectUndo(rupee, "Build Plateau");
        }

        // --- Gear pickups: Knight's Sword + Iron Shield ---
        EnsurePickup("Knight's Sword Pickup", new Vector3(-4f, 1f, 2f),
            new Color(0.85f, 0.87f, 0.95f), "Knight's Sword",
            Inventory.ItemKind.Weapon, 2, 30);
        EnsurePickup("Iron Shield Pickup", new Vector3(4f, 1f, -2f),
            new Color(0.45f, 0.48f, 0.55f), "Iron Shield",
            Inventory.ItemKind.Shield, 0, 40);

        // --- Camera test tunnel: low ceiling, camera must slide behind you ---
        if (GameObject.Find("Camera Test Tunnel") == null)
        {
            GameObject tunnel = new GameObject("Camera Test Tunnel");
            Undo.RegisterCreatedObjectUndo(tunnel, "Build Plateau");
            MakeTunnelPart(tunnel.transform, "Tunnel West Wall",
                new Vector3(-14.5f, 1.3f, -6f), new Vector3(1f, 2.6f, 12f));
            MakeTunnelPart(tunnel.transform, "Tunnel East Wall",
                new Vector3(-9.5f, 1.3f, -6f), new Vector3(1f, 2.6f, 12f));
            MakeTunnelPart(tunnel.transform, "Tunnel Roof",
                new Vector3(-12f, 2.85f, -6f), new Vector3(6f, 0.5f, 12f));
            MakeTunnelPart(tunnel.transform, "Tunnel Back Wall",
                new Vector3(-12f, 1.3f, -12f), new Vector3(6f, 2.6f, 1f));
        }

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

        Selection.activeGameObject = player;
        Debug.Log("Plateau built and saved to " + path +
                  ". Press Play, click the Game view, and try mouse-look + W. " +
                  "Climb the cliff, glide off, magnet the metal block, bomb the cracked wall.");
    }

    private static void EnsurePickup(string objName, Vector3 pos, Color color,
        string itemName, Inventory.ItemKind kind, int damage, int durability)
    {
        if (GameObject.Find(objName) != null) return;
        GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pickup.name = objName;
        pickup.transform.position = pos;
        pickup.transform.localScale = new Vector3(0.18f, 0.9f, 0.45f);
        SetColor(pickup, color);
        Collider col = pickup.GetComponent<Collider>();
        if (col != null) { col.isTrigger = true; ((BoxCollider)col).size = Vector3.one * 2.2f; }
        WeaponPickup wp = pickup.AddComponent<WeaponPickup>();
        wp.itemName = itemName;
        wp.kind = kind;
        wp.damage = damage;
        wp.durability = durability;
        Undo.RegisterCreatedObjectUndo(pickup, "Build Plateau");
    }

    private static void MakeTunnelPart(Transform parent, string partName,
        Vector3 position, Vector3 scale)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(parent);
        part.transform.position = position;
        part.transform.localScale = scale;
        part.tag = "Unclimbable";
        SetColor(part, new Color(0.45f, 0.42f, 0.5f));
    }

    private static T EnsureComponent<T>(GameObject obj) where T : Component
    {
        T existing = obj.GetComponent<T>();
        return existing != null ? existing : obj.AddComponent<T>();
    }

    private static GameObject EnsureBombPrefab(string name, PrimitiveType shape, Color color)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        string path = "Assets/Prefabs/" + name + ".prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;

        GameObject bomb = GameObject.CreatePrimitive(shape);
        bomb.name = name;
        bomb.transform.localScale = Vector3.one * 0.6f;
        SetColor(bomb, color);
        bomb.AddComponent<Rigidbody>();
        bomb.AddComponent<Bomb>();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(bomb, path);
        Object.DestroyImmediate(bomb);
        return prefab;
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
