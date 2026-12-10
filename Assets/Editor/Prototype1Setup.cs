using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú: Tools > Prototype 1 > Configurar escena
// Aplica los pasos 1, 2, 3 y 6 de la práctica sobre la escena "Prototype 1".
public static class Prototype1Setup
{
    const string ScenePath = "Assets/Scenes/Prototype 1.unity";
    const string VehiclePath = "Assets/Course Library/Vehicles/Veh_Car_Blue_Z.prefab";
    const string ObstaclesFolder = "Assets/Course Library/Obstacles/";

    // Prefab, posición (Z adelante del vehículo, X entre -3 y 3) y masa (10 a 50)
    static readonly (string prefab, Vector3 pos, float mass)[] Obstacles =
    {
        ("Barrel_02",          new Vector3( 0f, 0f,  25f), 20f),
        ("Prop_Cone_01",       new Vector3( 2f, 0f,  40f), 10f),
        ("Crate_01",           new Vector3(-2f, 0f,  60f), 30f),
        ("Barrel_02",          new Vector3( 3f, 0f,  80f), 20f),
        ("Prop_Cone_01",       new Vector3(-3f, 0f, 100f), 10f),
        ("Crate_01",           new Vector3( 1f, 0f, 120f), 30f),
        ("Prop_Spool_02",      new Vector3(-1f, 0f, 140f), 40f),
        ("SM_Rock_Boulder_01", new Vector3( 2f, 0f, 160f), 50f),
    };

    // Borra los obstáculos y vehículos sueltos que no sean el grupo "Obstacles" ni el "Player".
    [MenuItem("Tools/Prototype 1/Limpiar obstáculos y vehículos antiguos")]
    public static void CleanOld()
    {
        int removed = 0;
        foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == "Player" || root.name == "Obstacles") continue;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(root);
            if (source == null) continue;
            string path = AssetDatabase.GetAssetPath(source);
            if (path.StartsWith(ObstaclesFolder) || path.StartsWith("Assets/Course Library/Vehicles/"))
            {
                Debug.Log("Eliminado: " + root.name);
                Undo.DestroyObjectImmediate(root);
                removed++;
            }
        }
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Limpieza terminada: " + removed + " objetos eliminados (Ctrl+Z para deshacer).");
    }

    // PASO 3: el Player debe tener un Box Collider (el prefab solo trae Mesh Colliders).
    [MenuItem("Tools/Prototype 1/Agregar Box Collider al Player")]
    public static void AddBoxColliderToPlayer()
    {
        var player = GameObject.Find("Player");
        if (player == null)
        {
            EditorUtility.DisplayDialog("Prototype 1", "No hay ningún objeto \"Player\" en la escena.", "OK");
            return;
        }
        AddBoxCollider(player);
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player;
    }

    // Agrega (o reajusta) un Box Collider en la raíz que envuelve todo el modelo del vehículo.
    internal static void AddBoxCollider(GameObject player)
    {
        var box = player.GetComponent<BoxCollider>();
        if (box == null) box = Undo.AddComponent<BoxCollider>(player);
        else Undo.RecordObject(box, "Ajustar Box Collider");

        var renderers = player.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            // Bounds en espacio local del Player para que el collider gire con él
            var t = player.transform;
            var b = new Bounds(t.InverseTransformPoint(renderers[0].bounds.center), Vector3.zero);
            foreach (var r in renderers)
            {
                var rb = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = rb.center + Vector3.Scale(rb.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    b.Encapsulate(t.InverseTransformPoint(corner));
                }
            }
            box.center = b.center;
            box.size = b.size;
        }
        EditorUtility.SetDirty(box);
        Debug.Log("Box Collider del Player: center " + box.center + ", size " + box.size);
    }

    [MenuItem("Tools/Prototype 1/Configurar escena")]
    public static void Setup()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        if (GameObject.Find("Player") != null)
        {
            EditorUtility.DisplayDialog("Prototype 1",
                "Ya existe un objeto \"Player\" en la escena. No se hizo ningún cambio.", "OK");
            return;
        }

        CleanOld();

        // PASO 1: vehículo en (0,0,0), renombrado a Player
        var vehiclePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VehiclePath);
        var player = (GameObject)PrefabUtility.InstantiatePrefab(vehiclePrefab);
        Undo.RegisterCreatedObjectUndo(player, "Configurar Prototype 1");
        player.name = "Player";
        player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        player.transform.localScale = Vector3.one;

        // PASO 3: física del Player
        var rb = player.AddComponent<Rigidbody>();
        rb.mass = 1000f;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        AddBoxCollider(player);

        // PASO 4: script de conducción
        player.AddComponent<PlayerController>();

        // PASO 2 y 3: obstáculos agrupados, cada uno con Rigidbody
        var group = new GameObject("Obstacles");
        Undo.RegisterCreatedObjectUndo(group, "Configurar Prototype 1");
        foreach (var (prefabName, pos, mass) in Obstacles)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ObstaclesFolder + prefabName + ".prefab");
            var obstacle = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
            obstacle.transform.position = pos;
            var orb = obstacle.AddComponent<Rigidbody>();
            orb.mass = mass;
            if (obstacle.GetComponentInChildren<Collider>() == null)
                obstacle.AddComponent<BoxCollider>();
        }

        // PASO 5 y 6: cámara de persecución con la referencia al Player
        var cam = GameObject.Find("Main Camera");
        if (cam != null)
        {
            Undo.RecordObject(cam, "Configurar Prototype 1");
            var follow = cam.GetComponent<FollowPlayer>();
            if (follow == null) follow = Undo.AddComponent<FollowPlayer>(cam);
            follow.player = player;
            follow.offset = new Vector3(0, 5, -8);
            EditorUtility.SetDirty(follow);
        }
        else
        {
            Debug.LogWarning("No se encontró \"Main Camera\": agrega FollowPlayer a la cámara a mano.");
        }

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player;
        Debug.Log("Prototype 1 configurado: Player, " + Obstacles.Length + " obstáculos y cámara listos.");
    }
}
