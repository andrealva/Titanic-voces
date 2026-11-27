// -----------------------------------------------------------------------------
// PruebaControlesSceneBuilder.cs
// Herramienta de Editor: menú "Titanic > Crear escena de prueba".
// Genera la escena PruebaControles con suelo, plataformas, jugador,
// cámara con seguimiento, física, y UI de instrucciones.
// Protege la escena existente frente a sobrescrituras accidentales.
// -----------------------------------------------------------------------------
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

public static class PruebaControlesSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/PruebaControles.unity";
    private const string GroundLayerName = "Ground";

    [MenuItem("Titanic/Crear escena de prueba")]
    public static void CrearEscena()
    {
        // ── 1. Proteger escena existente ───────────────────────────────────
        if (System.IO.File.Exists(ScenePath))
        {
            bool overwrite = EditorUtility.DisplayDialog(
                "Escena existente",
                $"Ya existe una escena en:\n{ScenePath}\n\n¿Deseas sobrescribirla?",
                "Sobrescribir", "Cancelar");

            if (!overwrite) return;
        }

        // Asegurar que la carpeta de escenas exista.
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        // ── 2. Crear escena nueva ──────────────────────────────────────────
        var scene = EditorSceneManager.NewScene(
            NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // ── 3. Configurar la capa Ground ───────────────────────────────────
        int groundLayerIndex = EnsureLayerExists(GroundLayerName);

        // ── 4. Construir el entorno ────────────────────────────────────────
        // Color de fondo oscuro (noche en el Atlántico).
        Camera.main.backgroundColor = new Color(0.05f, 0.08f, 0.15f);
        Camera.main.orthographic = true;
        Camera.main.orthographicSize = 7f;

        // Suelo principal
        var suelo = CreatePlatform("Suelo", new Vector3(0, -2, 0),
                                   new Vector3(20, 1, 1),
                                   new Color(0.35f, 0.25f, 0.15f),
                                   groundLayerIndex);

        // Plataformas escalonadas
        var plat1 = CreatePlatform("Plataforma_1", new Vector3(-4, 0, 0),
                                   new Vector3(3, 0.4f, 1),
                                   new Color(0.45f, 0.35f, 0.2f),
                                   groundLayerIndex);

        var plat2 = CreatePlatform("Plataforma_2", new Vector3(2, 2, 0),
                                   new Vector3(3, 0.4f, 1),
                                   new Color(0.45f, 0.35f, 0.2f),
                                   groundLayerIndex);

        var plat3 = CreatePlatform("Plataforma_3", new Vector3(7, 4, 0),
                                   new Vector3(3, 0.4f, 1),
                                   new Color(0.45f, 0.35f, 0.2f),
                                   groundLayerIndex);

        // Pared vertical para probar que no cuenta como suelo
        var pared = CreatePlatform("Pared", new Vector3(-7, 0.5f, 0),
                                   new Vector3(0.4f, 6, 1),
                                   new Color(0.3f, 0.3f, 0.3f),
                                   groundLayerIndex);

        // ── 5. Crear el jugador ────────────────────────────────────────────
        var playerGO = CreatePlayer(groundLayerIndex);

        // ── 6. Configurar la cámara ────────────────────────────────────────
        var cam = Camera.main;
        cam.transform.position = new Vector3(0, 2, -10);

        var follow = cam.gameObject.AddComponent<CameraFollow2D>();
        follow.target = playerGO.transform;

        // ── 7. UI de instrucciones ─────────────────────────────────────────
        var uiGO = new GameObject("InstruccionesUI");
        uiGO.AddComponent<InstruccionesUI>();

        // ── 8. Guardar la escena ───────────────────────────────────────────
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        Debug.Log($"[Titanic] Escena de prueba creada en {ScenePath}. ¡Pulsa Play para probar!");
        EditorUtility.DisplayDialog(
            "Escena creada",
            $"Escena de prueba guardada en:\n{ScenePath}\n\nPulsa Play ▶ para probarla.",
            "OK");
    }

    // ====================================================================
    // Helpers
    // ====================================================================

    /// <summary>Crea una plataforma (cubo 2D) con sprite, collider y color.</summary>
    private static GameObject CreatePlatform(string name, Vector3 position,
                                              Vector3 scale, Color color,
                                              int layerIndex)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        go.layer = layerIndex;

        // Reemplazar MeshCollider por BoxCollider2D (plataformas 2D).
        Object.DestroyImmediate(go.GetComponent<MeshCollider>());
        go.AddComponent<BoxCollider2D>();

        // Colorear el material.
        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            // Crear material nuevo para no alterar el material por defecto compartido.
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = color;
            renderer.sharedMaterial = mat;
        }

        return go;
    }

    /// <summary>Crea el personaje jugador con todos sus componentes.</summary>
    private static GameObject CreatePlayer(int groundLayerIndex)
    {
        // Cuerpo visible (cuadrado de color).
        var player = GameObject.CreatePrimitive(PrimitiveType.Quad);
        player.name = "Jugador";
        player.transform.position = new Vector3(0, 0, 0);
        player.transform.localScale = new Vector3(0.8f, 1f, 1f);

        // Eliminar MeshCollider 3D y añadir CapsuleCollider2D.
        Object.DestroyImmediate(player.GetComponent<MeshCollider>());
        var capsule = player.AddComponent<CapsuleCollider2D>();
        capsule.size = new Vector2(0.7f, 0.95f);
        capsule.direction = CapsuleDirection2D.Vertical;

        // Colorear de azul marino.
        var renderer = player.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(0.2f, 0.4f, 0.8f);
            renderer.sharedMaterial = mat;
        }

        // Rigidbody2D
        var rb = player.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // Ground Check (hijo vacío bajo los pies).
        var groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(player.transform);
        groundCheck.transform.localPosition = new Vector3(0, -0.5f, 0);

        // PlayerMotor
        var motor = player.AddComponent<PlayerMotor>();

        // Asignar campos serializados mediante SerializedObject.
        SetSerializedFields(motor, groundCheck.transform, groundLayerIndex);

        // KeyboardInputProvider
        var keyboard = player.AddComponent<KeyboardInputProvider>();
        AssignInputActionsAsset(keyboard);

        // PlayerRespawn
        var respawn = player.AddComponent<PlayerRespawn>();

        return player;
    }

    /// <summary>Asigna groundCheck, groundCheckRadius y groundLayer al motor.</summary>
    private static void SetSerializedFields(PlayerMotor motor,
                                             Transform groundCheckTransform,
                                             int groundLayerIndex)
    {
        var so = new SerializedObject(motor);

        var propGroundCheck = so.FindProperty("groundCheck");
        if (propGroundCheck != null)
            propGroundCheck.objectReferenceValue = groundCheckTransform;

        var propRadius = so.FindProperty("groundCheckRadius");
        if (propRadius != null)
            propRadius.floatValue = 0.15f;

        var propLayer = so.FindProperty("groundLayer");
        if (propLayer != null)
            propLayer.intValue = 1 << groundLayerIndex;

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Busca el InputActionAsset del proyecto y lo asigna al proveedor.</summary>
    private static void AssignInputActionsAsset(KeyboardInputProvider provider)
    {
        // Buscar el asset existente en el proyecto.
        string[] guids = AssetDatabase.FindAssets("t:InputActionAsset");
        if (guids.Length == 0)
        {
            Debug.LogWarning("[Titanic] No se encontró un InputActionAsset. " +
                             "Asígnalo manualmente en KeyboardInputProvider.");
            return;
        }

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);

        var so = new SerializedObject(provider);
        var propInput = so.FindProperty("inputActions");
        if (propInput != null)
            propInput.objectReferenceValue = asset;

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// Asegura que existe la capa con el nombre indicado.
    /// Devuelve su índice.
    /// </summary>
    private static int EnsureLayerExists(string layerName)
    {
        // Comprobar si la capa ya existe.
        int existingIndex = LayerMask.NameToLayer(layerName);
        if (existingIndex != -1) return existingIndex;

        // Buscar un slot libre en las capas de usuario (8–31).
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        SerializedProperty layersProp = tagManager.FindProperty("layers");

        for (int i = 8; i < 32; i++)
        {
            SerializedProperty layerProp = layersProp.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(layerProp.stringValue))
            {
                layerProp.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                Debug.Log($"[Titanic] Capa '{layerName}' creada en slot {i}.");
                return i;
            }
        }

        Debug.LogError($"[Titanic] No hay slots de capa libres para '{layerName}'.");
        return 0; // Fallback a Default.
    }
}
#endif
